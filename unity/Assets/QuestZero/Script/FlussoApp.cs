using System;
using System.Linq;
using QuestZero.Scenario;
using QuestZero.Tracciamento;
using QuestZero.Tracciamento.Unity;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace QuestZero.Vr
{
    /// <summary>
    /// Percorso del partecipante: codice (RF-11), informativa (RNF-18), prova dei comandi (RF-10),
    /// scenario, risultato, ripetizione (RF-3).
    /// </summary>
    public sealed class FlussoApp : MonoBehaviour
    {
        [SerializeField] GestoreScenario gestore;
        [SerializeField] Pannello pannello;
        [SerializeField] TextAsset informativa;
        [SerializeField] XROrigin giocatore;
        [SerializeField] Transform partenza;
        [SerializeField] XRSimpleInteractable oggettoDiProva;

        InputAction _interrompi;
        IRegistroEventi _registro;
        string _codice = "";

        Transform Testa => giocatore.Camera.transform;

        void Awake()
        {
            // Pulsante menu del controller sinistro: interruzione sempre disponibile (RNF-16).
            _interrompi = new InputAction(type: InputActionType.Button);
            _interrompi.AddBinding("<XRController>{LeftHand}/{MenuButton}");
            _interrompi.AddBinding("<XRController>{LeftHand}/menu");
            _interrompi.performed += _ => gestore.Interrompi();
            _interrompi.Enable();

            gestore.SceltaFatta += (_, opzione) => Avviso(opzione.Corretta ? "Scelta giusta" : "Scelta sbagliata", opzione.Conseguenza);
            gestore.ZonaViolata += zona => Avviso(zona.Etichetta, zona.Conseguenza);
            gestore.TroppoLontano += () => Avviso("Troppo lontano", "Avvicinati all'oggetto per usarlo.");
            gestore.Finito += MostraRisultato;
            oggettoDiProva.selectEntered.AddListener(_ => ComandiProvati());
            oggettoDiProva.gameObject.SetActive(false);
        }

        // Aspetta che il visore dia la posizione della testa, per mettere il pannello davanti agli occhi.
        async void Start()
        {
            await Awaitable.WaitForSecondsAsync(1);
            if (this == null) return;
            if (ClientQuestZero.Istanza.Sessione == null) ChiediCodice("");
            else
                Davanti("Bentornato", "Su questo visore c'è già una sessione. Continua solo se è la tua.",
                    ("Continua", SessionePronta), ("Nuovo codice", () => ChiediCodice("")));
        }

        void OnDestroy() => _interrompi.Dispose();

        void Davanti(string titolo, string testo, params (string, Action)[] voci)
        {
            pannello.Mostra(titolo, testo, voci);
            pannello.PortaDavanti(Testa);
        }

        void Avviso(string titolo, string testo) => Davanti(titolo, testo, ("Ho capito", pannello.Nascondi));

        // --- Codice di 6 cifre ---

        void ChiediCodice(string messaggio)
        {
            _codice = "";
            var tasti = Enumerable.Range(1, 9).Select(n => (n.ToString(), (Action)(() => Cifra(n))))
                .Append(("Cancella", Cancella)).Append(("0", () => Cifra(0))).Append(("Conferma", Conferma)).ToArray();
            Davanti("Inserisci il codice", "", tasti);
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
            pannello.Testo = $"<size=150%>{_codice.PadRight(6, '-')}</size>\n{messaggio}";

        async void Conferma()
        {
            if (DiProva && _codice == "")
            {
                _registro = new RegistroDiProva();
                ProvaComandi();
                return;
            }
            pannello.Mostra("Un momento", "Controllo il codice...");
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

        void SessionePronta()
        {
            var client = ClientQuestZero.Istanza;
            if (client.Sessione.ScenarioId != gestore.Scenario.Id)
            {
                ChiediCodice("Questa sessione usa uno scenario che non è su questo visore");
                return;
            }
            var eventi = client.CreaRegistratore(gestore.Scenario.Versione);
            _registro = eventi;
            if (!client.Sessione.PrivacyRichiesta)
            {
                ProvaComandi();
                return;
            }
            Davanti("Informativa sulla privacy", informativa.text,
                ("Accetto", () =>
                {
                    eventi.InformativaAccettata();
                    ProvaComandi();
                }),
                ("Non accetto", () => ChiediCodice("Senza accettare non si può iniziare. Parlane con il formatore.")));
        }

        void ProvaComandi()
        {
            oggettoDiProva.gameObject.SetActive(true);
            Davanti("Prova i comandi",
                "Levetta sinistra: cammini. Levetta destra: ti giri, oppure in avanti per il teletrasporto.\n" +
                "Per usare un oggetto puntalo e premi il pulsante laterale. Per i pannelli usa il grilletto.\n" +
                "Pulsante menu a sinistra: interrompi in ogni momento.\n\nOra usa la sfera verde.",
                ("Sposta il pannello", () => pannello.PortaDavanti(Testa)));
        }

        void ComandiProvati()
        {
            oggettoDiProva.gameObject.SetActive(false);
            Davanti(gestore.Scenario.Nome, "Obiettivo: " + gestore.Scenario.Apprendimento, ("Inizia", Inizia));
        }

        // --- Scenario ---

        void Inizia()
        {
            pannello.Nascondi();
            giocatore.MatchOriginUpCameraForward(Vector3.up, partenza.forward);
            giocatore.MoveCameraToWorldLocation(partenza.position + Vector3.up * giocatore.CameraInOriginSpaceHeight);
            gestore.Inizia(_registro);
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
            Davanti(titolo, testo, ("Ripeti", Inizia), ("Nuovo codice", () => ChiediCodice("")));
        }
    }
}
