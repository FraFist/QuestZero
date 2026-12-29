using System;
using System.IO;
using System.Linq;
using QuestZero.Scenario;
using QuestZero.Tracciamento;
using QuestZero.Tracciamento.Unity;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace QuestZero.Vr
{
    /// <summary>
    /// Percorso del partecipante. Sul pannello d'ingresso: codice (RF-11), informativa (RNF-18), scenario trovato
    /// e comandi (RF-10). Poi, con una dissolvenza: scenario, risultato, ripetizione (RF-3).
    /// Lo scenario lo decide la sessione: la sua scena ha per nome lo scenarioId (RNF-14).
    /// </summary>
    public sealed class FlussoApp : MonoBehaviour
    {
        [SerializeField] Giocatore giocatore;
        [SerializeField] Sipario sipario;
        [Tooltip("Compare davanti agli occhi durante lo scenario")]
        [SerializeField] Pannello pannello;
        [SerializeField] PannelloProgressi progressi;

        [Header("Ingresso")]
        [SerializeField] Ingresso ingresso;
        [SerializeField] Transform partenza;
        [SerializeField] TextAsset informativa;

        GestoreScenario _gestore;

        InputAction _interrompi, _ricentra;
        IRegistroEventi _registro;
        bool _staIniziando;

        void Awake()
        {
            // Pulsante menu del controller sinistro: interruzione sempre disponibile (RNF-16).
            _interrompi = new InputAction(type: InputActionType.Button);
            _interrompi.AddBinding("<XRController>{LeftHand}/{MenuButton}");
            _interrompi.AddBinding("<XRController>{LeftHand}/menu");
            _interrompi.performed += _ =>
            {
                if (_gestore != null) _gestore.Interrompi();
            };
            _interrompi.Enable();

            // B sul controller destro, Y sul sinistro. A e X no: A nel magazzino fa saltare.
            _ricentra = new InputAction(type: InputActionType.Button);
            _ricentra.AddBinding("<XRController>/{SecondaryButton}");
            _ricentra.performed += _ =>
            {
                if (ingresso.isActiveAndEnabled) ingresso.Ricentra(giocatore.Testa);
            };
            _ricentra.Enable();

            ingresso.Entra += ingresso.ChiediCodice;
            ingresso.Indietro += MostraHome;
            ingresso.Riprendi += SessionePronta;
            ingresso.Prova += ProvaSenzaCodice;
            ingresso.CodiceCompleto += Verifica;
            pannello.Nascondi();
            ingresso.Nascondi();
            giocatore.PuoMuoversi = false; // fuori dallo scenario non c'è un pavimento
        }

        // Aspetta che il visore dia la posizione della testa, per mettergli il pannello davanti.
        async void Start()
        {
            await Awaitable.WaitForSecondsAsync(1);
            if (this == null) return;
            giocatore.Sposta(partenza);
            MostraHome();
            ingresso.Ricentra(giocatore.Testa);
            await sipario.Apri();
        }

        void OnDestroy()
        {
            _interrompi.Dispose();
            _ricentra.Dispose();
        }

        void Davanti(string titolo, string testo, params (string, Action)[] voci)
        {
            pannello.Mostra(titolo, testo, voci);
            pannello.PortaDavanti(giocatore.Testa);
        }

        void Avviso(string titolo, string testo) => Davanti(titolo, testo, ("Ho capito", pannello.Nascondi));

        // --- Ingresso ---

        void MostraHome() => ingresso.MostraHome(ClientQuestZero.Istanza.Sessione != null, DiProva);

        /// <summary>Nell'editor e nelle build di sviluppo si può provare lo scenario senza backend.</summary>
        static bool DiProva => Application.isEditor || Debug.isDebugBuild;

        async void ProvaSenzaCodice()
        {
            _registro = new RegistroDiProva();
            if (!await CaricaScenario(PrimoScenario())) return;
            _gestore.ScegliSituazione(null);
            ScenarioTrovato();
        }

        async void Verifica(string codice)
        {
            ingresso.MostraAttesa("Connessione in corso…");
            EsitoAbbinamento esito;
            try
            {
                esito = await ClientQuestZero.Istanza.AbbinaAsync(codice);
            }
            catch (OperationCanceledException)
            {
                return; // l'app si sta chiudendo
            }
            catch (Exception e)
            {
                Debug.LogException(e); // per esempio il disco pieno
                esito = EsitoAbbinamento.ProblemaTemporaneo;
            }
            switch (esito)
            {
                case EsitoAbbinamento.Abbinato: SessionePronta(); break;
                case EsitoAbbinamento.FormatoErrato: ingresso.CodiceRifiutato("Inserisci 6 cifre"); break;
                case EsitoAbbinamento.CodiceNonValido:
                    ingresso.CodiceRifiutato("Codice non valido, chiedi un nuovo codice al formatore"); break;
                case EsitoAbbinamento.TroppiTentativi: ingresso.CodiceRifiutato("Riprova tra qualche minuto"); break;
                default: ingresso.CodiceRifiutato("Connessione assente, riprova tra qualche secondo"); break;
            }
        }

        async void SessionePronta()
        {
            var client = ClientQuestZero.Istanza;
            if (!await CaricaScenario(client.Sessione.ScenarioId)) return;
            if (!_gestore.ScegliSituazione(client.Sessione.SituationId))
            {
                ingresso.CodiceRifiutato("Questa situazione non è su questo visore");
                return;
            }
            var eventi = client.CreaRegistratore(_gestore.Scenario.Versione);
            _registro = eventi;
            if (!client.Sessione.PrivacyRichiesta)
            {
                ScenarioTrovato();
                return;
            }
            ingresso.MostraMessaggio("Informativa sulla privacy", informativa.text,
                ("Accetto", () =>
                {
                    eventi.InformativaAccettata();
                    ScenarioTrovato();
                }),
                ("Non accetto", () => ingresso.CodiceRifiutato("Senza accettare non si può iniziare. Parlane con il formatore.")));
        }

        void ScenarioTrovato() => ingresso.MostraMessaggio("Sessione trovata",
            $"<size=130%><b>{_gestore.Scenario.Nome}</b></size>\n{_gestore.Scenario.Apprendimento}\n\n" +
            "<b>Comandi</b>\nLevetta sinistra: cammini\nLevetta destra: ti giri\n" +
            "Pulsante laterale: usi l'oggetto che punti\nPulsante menu a sinistra: interrompi",
            ("Inizia", Inizia));

        // --- Scenario ---

        /// <summary>Per provare senza backend: la prima scena dopo quella d'ingresso nell'elenco della build.</summary>
        static string PrimoScenario() => Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(1));

        /// <summary>Carica la scena dello scenario, spenta, mentre il partecipante è ancora davanti al pannello.</summary>
        async Awaitable<bool> CaricaScenario(string scenarioId)
        {
            if (_gestore != null && _gestore.Scenario.Id == scenarioId) return true;
            ingresso.MostraAttesa("Connessione in corso…");
            if (_gestore != null)
            {
                var vecchia = _gestore.gameObject.scene;
                _gestore = null;
                await SceneManager.UnloadSceneAsync(vecchia);
            }
            if (Application.CanStreamedLevelBeLoaded(scenarioId))
            {
                await SceneManager.LoadSceneAsync(scenarioId, LoadSceneMode.Additive);
                if (this == null) return false;
                _gestore = SceneManager.GetSceneByName(scenarioId).GetRootGameObjects()
                    .Select(o => o.GetComponent<GestoreScenario>()).FirstOrDefault(g => g != null);
            }
            if (_gestore == null)
            {
                ingresso.CodiceRifiutato("Questa sessione usa uno scenario che non è su questo visore");
                return false;
            }
            // Nella telefonata la conseguenza si legge sul suo pannello: un avviso a ogni risposta la interromperebbe.
            _gestore.SceltaFatta += (scelta, opzione) =>
            {
                if (_gestore.Scenario.Scelte.First(s => s.Id == scelta).Multipla) return;
                Avviso(opzione.Corretta ? "Scelta giusta" : "Scelta sbagliata", opzione.Conseguenza);
            };
            // Gli errori delle scelte e delle zone hanno già il loro avviso.
            _gestore.ErroreCommesso += e =>
            {
                if (e.Scelta == null && _gestore.Scenario.Zone.All(z => z.Id != e.Codice))
                    Avviso(e.Etichetta, e.Conseguenza);
            };
            _gestore.PassoFatto += o =>
            {
                if (o.Conseguenza != null) Avviso(o.Etichetta, o.Conseguenza);
            };
            _gestore.Messaggio += testo => Avviso("Attenzione", testo);
            _gestore.ZonaViolata += zona => Avviso(zona.Etichetta, zona.Conseguenza);
            _gestore.TroppoLontano += () => Avviso("Troppo lontano", "Avvicinati all'oggetto per usarlo.");
            _gestore.Finito += MostraRisultato;
            progressi.Collega(_gestore);
            return true;
        }

        async void Inizia()
        {
            if (_staIniziando) return; // il pulsante resta visibile durante la dissolvenza
            _staIniziando = true;
            pannello.Nascondi();
            await Passa(nelloScenario: true);
            if (this == null) return;
            _staIniziando = false;
            // Il tempo parte quando si ricomincia a vedere; da qui vale anche il pulsante di interruzione.
            _gestore.Inizia(_registro);
            await sipario.Apri();
        }

        async void NuovoCodice()
        {
            pannello.Nascondi();
            await Passa(nelloScenario: false);
            if (this == null) return;
            ingresso.ChiediCodice();
            ingresso.Ricentra(giocatore.Testa);
            await sipario.Apri();
        }

        /// <summary>Chiude il sipario e cambia luogo al buio. Il sipario resta chiuso.</summary>
        async Awaitable Passa(bool nelloScenario)
        {
            await sipario.Chiudi();
            ingresso.Nascondi();
            _gestore.MostraAmbiente(nelloScenario);
            // La scena attiva decide la luce d'ambiente.
            SceneManager.SetActiveScene(nelloScenario ? _gestore.gameObject.scene : gameObject.scene);
            giocatore.Sposta(nelloScenario ? _gestore.Partenza : partenza);
            giocatore.PuoMuoversi = nelloScenario;
            await Awaitable.NextFrameAsync(); // gli oggetti appena accesi partono al fotogramma dopo
        }

        void MostraRisultato(Risultato r)
        {
            var i = r.Indicatori;
            var titolo = r.Interrotto ? "Scenario interrotto" : r.Superato ? "Superato" : "Non superato";
            var testo = $"Errori: {i.Errori}{(i.ErroriCritici > 0 ? $" (gravi: {i.ErroriCritici})" : "")}\nTempo: {i.TempoMs / 60000}:{i.TempoMs / 1000 % 60:00}\n" +
                        $"Sequenza di sicurezza: {(i.SequenzaRispettata ? "rispettata" : "non rispettata")}\n" +
                        $"Punti: {r.Punti}   Livello: {r.Livello}";
            foreach (var e in r.Errori.GroupBy(e => e.Codice).Select(g => g.First()))
                testo += $"\n- {e.Etichetta}";
            if (ClientQuestZero.Istanza.ServeNuovoCodice)
                testo += "\n\nPer inviare i risultati serve un nuovo codice dal formatore.";
            Davanti(titolo, testo, ("Ripeti", Inizia), ("Nuovo codice", NuovoCodice));
        }
    }
}
