using System;
using System.Collections.Generic;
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
        [Tooltip("Scheda finale: compare davanti agli occhi a fine partita")]
        [SerializeField] Pannello pannello;
        [SerializeField] PannelloProgressi progressi;

        [Header("Ingresso")]
        [SerializeField] Ingresso ingresso;
        [SerializeField] Transform partenza;
        [SerializeField] TextAsset informativa;

        GestoreScenario _gestore;

        InputAction _interrompi, _ricentra;
        IRegistroEventi _registro;
        bool _staIniziando, _schedaAperta;
        /// <summary>Come comincia la sessione (RF-49).</summary>
        bool _conGuida;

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

        // --- Ingresso ---

        void MostraHome() => ingresso.MostraHome(ClientQuestZero.Istanza.Sessione != null, DiProva);

        /// <summary>Nell'editor e nelle build di sviluppo, e dal PC, si può provare lo scenario senza backend.</summary>
        static bool DiProva => Application.isEditor || Debug.isDebugBuild || ComandiPc.Attivo;

        async void ProvaSenzaCodice()
        {
            _registro = new RegistroDiProva();
            if (!await CaricaScenario(PrimoScenario())) return;
            _gestore.ScegliSituazione(null);
            _conGuida = false;
            ScenarioTrovato(provaGuida: true);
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
            // Se il backend non conosce la guida Guidata è null: non si offre.
            _conGuida = client.Sessione.Guidata == true && _gestore.TestiGuida != null;
            RegistratoreEventi eventi;
            try
            {
                eventi = client.CreaRegistratore(_gestore.Scenario.Versione);
            }
            catch (Exception e)
            {
                NonPartito(e);
                return;
            }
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

        /// <param name="provaGuida">Senza codice nessuno ha scelto come si comincia: si può provare anche la guida.</param>
        void ScenarioTrovato(bool provaGuida = false)
        {
            var titolo = _conGuida ? _gestore.TestiGuida.Titolo : "Sessione trovata";
            var testo = _conGuida ? _gestore.TestiGuida.Introduzione : _gestore.Scenario.AvvioControllo ?? _gestore.Scenario.Apprendimento;
            (string, Action)? conGuida = null;
            if (provaGuida && _gestore.TestiGuida != null) conGuida = ("Con la guida", () => Inizia(true));
            ingresso.MostraMessaggio(titolo, $"<size=130%><b>{_gestore.Scenario.Nome}</b></size>\n{testo}\n\n" + (ComandiPc.Attivo ? ComandiPc.Aiuto : Comandi),
                ("Inizia", () => Inizia(_conGuida)), conGuida);
        }

        const string Comandi =
            "<b>Comandi</b>\nLevetta sinistra: cammini\nLevetta destra: ti giri\n" +
            "Pulsante laterale: afferri o usi l'oggetto, tenendolo premuto lo porti con te\n" +
            "Grilletto: spruzzi con l'estintore o il naspo che hai in mano\n" +
            "Telefono: alla cintura, a sinistra. I tasti si toccano con il raggio e il grilletto\n" +
            "Pulsante menu a sinistra: interrompi";

        // --- Scenario ---

        /// <summary>Per provare senza backend: la prima scena dopo quella d'ingresso nell'elenco della build.</summary>
        static string PrimoScenario() => Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(1));

        /// <summary>Carica la scena dello scenario, spenta, mentre il partecipante è ancora davanti al pannello.</summary>
        async Awaitable<bool> CaricaScenario(string scenarioId)
        {
            try
            {
                return await Carica(scenarioId);
            }
            catch (Exception e)
            {
                if (this == null) return false; // l'app si sta chiudendo
                _gestore = null;
                NonPartito(e);
                return false;
            }
        }

        /// <summary>Qualcosa è andato storto prima di cominciare: si torna indietro con un avviso, senza restare in attesa.</summary>
        void NonPartito(Exception e)
        {
            Debug.LogException(e);
            ingresso.CodiceRifiutato("Non è stato possibile caricare lo scenario: riprova o torna indietro");
        }

        async Awaitable<bool> Carica(string scenarioId)
        {
            if (_gestore != null && _gestore.Scenario.Id == scenarioId) return true;
            ingresso.MostraAttesa("Caricamento del magazzino…");
            if (_gestore != null)
            {
                var vecchia = _gestore.gameObject.scene;
                _gestore = null;
                await SceneManager.UnloadSceneAsync(vecchia);
            }
            if (Application.CanStreamedLevelBeLoaded(scenarioId))
            {
                if (!SceneManager.GetSceneByName(scenarioId).isLoaded) await SceneManager.LoadSceneAsync(scenarioId, LoadSceneMode.Additive);
                if (this == null) return false;
                _gestore = SceneManager.GetSceneByName(scenarioId).GetRootGameObjects()
                    .Select(o => o.GetComponent<GestoreScenario>()).FirstOrDefault(g => g != null);
            }
            if (_gestore == null)
            {
                ingresso.CodiceRifiutato("Questa sessione usa uno scenario che non è su questo visore");
                return false;
            }
            // Durante la partita nessun messaggio: le conseguenze si vedono nella scena, i risultati nella scheda finale.
            _gestore.TroppoLontano += () => progressi.Avvisa("Avvicinati all'oggetto per usarlo.");
            _gestore.Finito += MostraRisultato;
            _gestore.GuidaCambiata += MostraFase;
            progressi.Collega(_gestore);
            return true;
        }

        async void Inizia(bool guidata)
        {
            if (_staIniziando) return; // il pulsante resta visibile durante la dissolvenza
            _staIniziando = true;
            _schedaAperta = false;
            _fase = null; // la partita prima può essere stata interrotta con la scheda aperta: la nuova va messa davanti
            pannello.Nascondi();
            await Passa(nelloScenario: true);
            if (this == null) return;
            _staIniziando = false;
            // Il tempo parte quando si ricomincia a vedere; da qui vale anche il pulsante di interruzione.
            if (guidata) _gestore.IniziaGuidata(_registro);
            else _gestore.Inizia(_registro);
            await sipario.Apri();
        }

        async void NuovoCodice()
        {
            _schedaAperta = false;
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

        SchedaFase _fase;

        /// <summary>Partita guidata: a ogni fase il gioco si ferma e la scheda spiega o commenta (RF-48).</summary>
        void MostraFase()
        {
            var guida = _gestore.Guida;
            var nuova = guida?.Scheda;
            if (nuova == _fase) return;
            var aperta = _fase != null;
            _fase = nuova;
            if (nuova != null)
            {
                pannello.Mostra(nuova.Titolo, nuova.Testo, (nuova.Pulsante, guida.Continua));
                if (!aperta) pannello.PortaDavanti(giocatore.Testa); // girando pagina resta dov'è
            }
            else if (_gestore.InCorso) pannello.Nascondi(); // a fine partita c'è già la scheda finale
            giocatore.PuoMuoversi = nuova == null;
        }

        void MostraRisultato(Risultato r) => MostraPagina(
            r.Guidata ? SchedaFinale.PagineGuida(r, _gestore.Guida.Aiuti) : SchedaFinale.Pagine(r), 0, r.Guidata);

        void MostraPagina(IReadOnlyList<(string Titolo, string Testo)> pagine, int n, bool guidata)
        {
            var testo = pagine[n].Testo;
            if (n == 0 && ClientQuestZero.Istanza.ServeNuovoCodice)
                testo += "\n\nPer inviare i risultati serve un nuovo codice dal formatore.";
            var voci = new List<(string, Action)>();
            if (n > 0) voci.Add(("Indietro", () => MostraPagina(pagine, n - 1, guidata)));
            if (n < pagine.Count - 1) voci.Add(("Avanti", () => MostraPagina(pagine, n + 1, guidata)));
            if (guidata)
            {
                voci.Add(("<b>Prova da solo</b>", () => Inizia(false)));
                voci.Add(("Ripeti con la guida", () => Inizia(true)));
            }
            else voci.Add(("Ripeti", () => Inizia(false)));
            voci.Add(("Nuovo codice", NuovoCodice));
            pannello.Mostra(pagine[n].Titolo, testo, voci.ToArray());
            // Solo la prima volta: sfogliando, la scheda resta dov'è.
            if (!_schedaAperta) pannello.PortaDavanti(giocatore.Testa);
            _schedaAperta = true;
        }
    }
}
