using System;
using System.IO;
using System.Linq;
using QuestZero.Scenario;
using QuestZero.Tracciamento;
using QuestZero.Tracciamento.Unity;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace QuestZero.Vr
{
    /// <summary>
    /// Percorso del partecipante. Nella stanza d'attesa: codice (RF-11), informativa (RNF-18) e prova dei
    /// comandi (RF-10). Poi, con una dissolvenza: scenario, risultato, ripetizione (RF-3).
    /// Lo scenario lo decide la sessione: la sua scena ha per nome lo scenarioId (RNF-14).
    /// </summary>
    public sealed class FlussoApp : MonoBehaviour
    {
        const float RaggioTraguardo = 0.5f;

        [SerializeField] Giocatore giocatore;
        [SerializeField] Sipario sipario;
        [Tooltip("Compare davanti agli occhi durante lo scenario")]
        [SerializeField] Pannello pannello;
        [SerializeField] PannelloProgressi progressi;

        [Header("Stanza d'attesa")]
        [SerializeField] GameObject stanza;
        [SerializeField] Transform partenza;
        [Tooltip("Fisso sulla parete")]
        [SerializeField] Pannello schermo;
        [SerializeField] TextAsset informativa;
        [SerializeField] Transform traguardo;
        [SerializeField] XRSimpleInteractable oggettoDiProva;

        GestoreScenario _gestore;

        InputAction _interrompi;
        IRegistroEventi _registro;
        string _codice = "";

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

            oggettoDiProva.selectEntered.AddListener(_ => ComandiProvati());
            oggettoDiProva.gameObject.SetActive(false);
            traguardo.gameObject.SetActive(false);
            pannello.Nascondi();
            schermo.Nascondi();
        }

        // Aspetta che il visore dia la posizione della testa, per mettere il partecipante davanti allo schermo.
        async void Start()
        {
            await Awaitable.WaitForSecondsAsync(1);
            if (this == null) return;
            giocatore.Sposta(partenza);
            if (ClientQuestZero.Istanza.Sessione == null) ChiediCodice("");
            else
                schermo.Mostra("Bentornato", "Su questo visore c'è già una sessione. Continua solo se è la tua.",
                    ("Continua", SessionePronta), ("Nuovo codice", () => ChiediCodice("")));
            await sipario.Apri();
        }

        void OnDestroy() => _interrompi.Dispose();

        void Davanti(string titolo, string testo, params (string, Action)[] voci)
        {
            pannello.Mostra(titolo, testo, voci);
            pannello.PortaDavanti(giocatore.Testa);
        }

        void Avviso(string titolo, string testo) => Davanti(titolo, testo, ("Ho capito", pannello.Nascondi));

        // --- Codice di 6 cifre ---

        void ChiediCodice(string messaggio)
        {
            _codice = "";
            var tasti = Enumerable.Range(1, 9).Select(n => (n.ToString(), (Action)(() => Cifra(n))))
                .Append(("Cancella", Cancella)).Append(("0", () => Cifra(0))).Append(("Conferma", Conferma)).ToArray();
            schermo.Mostra("Inserisci il codice", "", tasti);
            MostraCodice(messaggio);
        }

        void Cifra(int n)
        {
            if (_codice.Length < 6) _codice += n;
            MostraCodice("");
        }

        void Cancella()
        {
            if (_codice.Length > 0) _codice = _codice.Substring(0, _codice.Length - 1);
            MostraCodice("");
        }

        void MostraCodice(string messaggio) =>
            schermo.Testo = $"<size=150%>{_codice.PadRight(6, '-')}</size>\n{messaggio}";

        async void Conferma()
        {
            if (DiProva && _codice == "")
            {
                _registro = new RegistroDiProva();
                if (await CaricaScenario(PrimoScenario())) ProvaComandi();
                return;
            }
            schermo.Mostra("Un momento", "Controllo il codice...");
            EsitoAbbinamento esito;
            try
            {
                esito = await ClientQuestZero.Istanza.AbbinaAsync(_codice);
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
                case EsitoAbbinamento.FormatoErrato: ChiediCodice("Inserisci 6 cifre"); break;
                case EsitoAbbinamento.CodiceNonValido:
                    ChiediCodice("Codice non valido, chiedi un nuovo codice al formatore"); break;
                case EsitoAbbinamento.TroppiTentativi: ChiediCodice("Riprova tra qualche minuto"); break;
                default: ChiediCodice("Connessione assente, riprova tra qualche secondo"); break;
            }
        }

        /// <summary>Nell'editor e nelle build di sviluppo, "Conferma" senza cifre prova la scena senza backend.</summary>
        static bool DiProva => Application.isEditor || Debug.isDebugBuild;

        // --- Informativa e prova dei comandi ---

        async void SessionePronta()
        {
            var client = ClientQuestZero.Istanza;
            if (!await CaricaScenario(client.Sessione.ScenarioId)) return;
            var eventi = client.CreaRegistratore(_gestore.Scenario.Versione);
            _registro = eventi;
            if (!client.Sessione.PrivacyRichiesta)
            {
                ProvaComandi();
                return;
            }
            schermo.Mostra("Informativa sulla privacy", informativa.text,
                ("Accetto", () =>
                {
                    eventi.InformativaAccettata();
                    ProvaComandi();
                }),
                ("Non accetto", () => ChiediCodice("Senza accettare non si può iniziare. Parlane con il formatore.")));
        }

        async void ProvaComandi()
        {
            traguardo.gameObject.SetActive(true);
            schermo.Mostra("Prova i comandi: 1 di 2",
                "Levetta sinistra: cammini.\nLevetta destra: ti giri, oppure in avanti per il teletrasporto.\n\n" +
                "Raggiungi il cerchio verde sul pavimento.");
            while (Vector3.ProjectOnPlane(giocatore.Testa.position - traguardo.position, Vector3.up).magnitude > RaggioTraguardo)
            {
                await Awaitable.NextFrameAsync();
                if (this == null) return;
            }
            traguardo.gameObject.SetActive(false);
            oggettoDiProva.gameObject.SetActive(true);
            schermo.Mostra("Prova i comandi: 2 di 2",
                "Per usare un oggetto puntalo e premi il pulsante laterale. Per i pannelli usa il grilletto.\n" +
                "Pulsante menu a sinistra: interrompi lo scenario in ogni momento.\n\nOra usa la sfera verde.");
        }

        void ComandiProvati()
        {
            oggettoDiProva.gameObject.SetActive(false);
            schermo.Mostra(_gestore.Scenario.Nome, "Obiettivo: " + _gestore.Scenario.Apprendimento, ("Inizia", Inizia));
        }

        // --- Scenario ---

        /// <summary>Per provare senza backend: la prima scena dopo la stanza d'attesa nell'elenco della build.</summary>
        static string PrimoScenario() => Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(1));

        /// <summary>Carica la scena dello scenario, spenta, mentre il partecipante è ancora nella stanza.</summary>
        async Awaitable<bool> CaricaScenario(string scenarioId)
        {
            if (_gestore != null && _gestore.Scenario.Id == scenarioId) return true;
            schermo.Mostra("Un momento", "Preparo lo scenario...");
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
                ChiediCodice("Questa sessione usa uno scenario che non è su questo visore");
                return false;
            }
            _gestore.SceltaFatta += (_, opzione) =>
                Avviso(opzione.Corretta ? "Scelta giusta" : "Scelta sbagliata", opzione.Conseguenza);
            _gestore.ZonaViolata += zona => Avviso(zona.Etichetta, zona.Conseguenza);
            _gestore.TroppoLontano += () => Avviso("Troppo lontano", "Avvicinati all'oggetto per usarlo.");
            _gestore.Finito += MostraRisultato;
            progressi.Collega(_gestore);
            return true;
        }

        async void Inizia()
        {
            pannello.Nascondi();
            schermo.Nascondi();
            await Passa(nelloScenario: true);
            if (this == null) return;
            // Il tempo parte quando si ricomincia a vedere; da qui vale anche il pulsante di interruzione.
            _gestore.Inizia(_registro);
            await sipario.Apri();
        }

        async void TornaInStanza()
        {
            pannello.Nascondi();
            await Passa(nelloScenario: false);
            if (this == null) return;
            ChiediCodice("");
            await sipario.Apri();
        }

        /// <summary>Chiude il sipario e cambia luogo al buio. Il sipario resta chiuso.</summary>
        async Awaitable Passa(bool nelloScenario)
        {
            await sipario.Chiudi();
            stanza.SetActive(!nelloScenario);
            _gestore.MostraAmbiente(nelloScenario);
            // La scena attiva decide la luce d'ambiente.
            SceneManager.SetActiveScene(nelloScenario ? _gestore.gameObject.scene : gameObject.scene);
            giocatore.Sposta(nelloScenario ? _gestore.Partenza : partenza);
            await Awaitable.NextFrameAsync(); // gli oggetti appena accesi partono al fotogramma dopo
        }

        void MostraRisultato(Risultato r)
        {
            var i = r.Indicatori;
            var titolo = r.Interrotto ? "Scenario interrotto" : r.Superato ? "Superato" : "Non superato";
            var testo = $"Errori: {i.Errori}\nTempo: {i.TempoMs / 60000}:{i.TempoMs / 1000 % 60:00}\n" +
                        $"Sequenza di sicurezza: {(i.SequenzaRispettata ? "rispettata" : "non rispettata")}\n" +
                        $"Punti: {r.Punti}   Livello: {r.Livello}";
            if (ClientQuestZero.Istanza.ServeNuovoCodice)
                testo += "\n\nPer inviare i risultati serve un nuovo codice dal formatore.";
            Davanti(titolo, testo, ("Ripeti", Inizia), ("Nuovo codice", TornaInStanza));
        }
    }
}
