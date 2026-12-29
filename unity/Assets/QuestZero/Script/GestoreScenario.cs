using System;
using QuestZero.Scenario;
using QuestZero.Tracciamento;
using UnityEngine;

namespace QuestZero.Vr
{
    /// <summary>
    /// Collega gli oggetti della scena al motore dello scenario e avvisa chi mostra gli effetti.
    /// Vale per qualunque scenario: cambiano solo i due file JSON (RNF-14).
    /// </summary>
    public sealed class GestoreScenario : MonoBehaviour, ILogicaFuoco
    {
        [SerializeField] TextAsset catalogo;
        [SerializeField] TextAsset regia;
        [Tooltip("Tutto ciò che si vede e si sente: resta spento finché il partecipante non entra.")]
        [SerializeField] GameObject ambiente;
        [SerializeField] Transform partenza;

        readonly System.Random _caso = new System.Random();

        public DefinizioneScenario Scenario { get; private set; }
        /// <summary>Cosa brucia in questa sessione (RF-37). Si cambia con ScegliSituazione, prima di iniziare.</summary>
        public Situazione Situazione { get; private set; }
        /// <summary>Tentativo in corso o appena finito; null prima del primo.</summary>
        public MotoreScenario Motore { get; private set; }
        public bool InCorso => Motore != null && Motore.InCorso;

        /// <summary>Tentativo iniziato: la scena legge Motore.Situazione e Motore.Variante e si prepara.</summary>
        public event Action Iniziato;
        /// <summary>Dopo ogni azione: obiettivi, punti o errori possono essere cambiati.</summary>
        public event Action Cambiato;
        public event Action<string> ObiettivoCompletato;
        /// <summary>Come ObiettivoCompletato, con i testi del passo (Conseguenza può essere null).</summary>
        public event Action<Obiettivo> PassoFatto;
        public event Action<string, Opzione> SceltaFatta;
        public event Action<Zona> ZonaViolata;
        /// <summary>Ogni errore, anche quelli nati da una scelta o da una zona.</summary>
        public event Action<ErroreAvvenuto> ErroreCommesso;
        public event Action<string, bool> StatoCambiato;
        /// <summary>"controllo", "incendio" o "evacuazione".</summary>
        public event Action<string> FaseCambiata;
        /// <summary>"controllo", "intervento" o "evacuazione".</summary>
        public event Action<string> PercorsoCambiato;
        public event Action<string> Messaggio;
        public event Action<Risultato> Finito;
        /// <summary>Oggetto usato da troppo lontano: non conta come scelta né come errore.</summary>
        public event Action TroppoLontano;

        public Transform Partenza => partenza;

        /// <summary>Solo per prove e foto: gioca questa variante invece di estrarla.</summary>
        public static string VarianteDiProva;

        readonly System.Collections.Generic.HashSet<string> _commessi = new System.Collections.Generic.HashSet<string>();

        /// <summary>L'errore è già successo in questo tentativo.</summary>
        public bool HaCommesso(string codice) => _commessi.Contains(codice);

        /// <summary>Un avviso della scena: non è né un errore né una scelta.</summary>
        public void Avvisa(string testo) => Messaggio?.Invoke(testo);

        void Awake()
        {
            Scenario = DefinizioneScenario.Leggi(catalogo.text, regia.text);
            Situazione = Scenario.TrovaSituazione(null);
            MostraAmbiente(false);
        }

        void Update()
        {
            if (InCorso) Motore.Avanza(Time.deltaTime);
        }

        public void MostraAmbiente(bool visibile) => ambiente.SetActive(visibile);

        /// <param name="id">Ricevuta con l'abbinamento; null vale la prima.</param>
        /// <returns>False se questo visore non la conosce: serve un nuovo codice.</returns>
        public bool ScegliSituazione(string id)
        {
            var trovata = Scenario.TrovaSituazione(id);
            if (trovata != null) Situazione = trovata;
            return trovata != null;
        }

        public void Inizia(IRegistroEventi registro)
        {
            // Ricordata sul visore: anche dopo un riavvio non brucia due volte di fila lo stesso oggetto (RF-37).
            var ricordo = $"variante/{Scenario.Id}/{Situazione.Id}";
            var variante = Situazione.Estrai(_caso, PlayerPrefs.GetString(ricordo, null));
            foreach (var v in Situazione.Varianti)
                if (v.Id == VarianteDiProva) variante = v;
            _commessi.Clear();
            if (variante != null)
            {
                PlayerPrefs.SetString(ricordo, variante.Id);
                PlayerPrefs.Save();
            }
            var m = new MotoreScenario(Scenario, registro, () => (long)(Time.realtimeSinceStartupAsDouble * 1000),
                Situazione, variante);
            Motore = m;
            m.ObiettivoCompletato += o => { ObiettivoCompletato?.Invoke(o.Id); PassoFatto?.Invoke(o); Cambiato?.Invoke(); };
            m.SceltaFatta += (s, o) => { SceltaFatta?.Invoke(s.Id, o); Cambiato?.Invoke(); };
            m.ErroreCommesso += e => { _commessi.Add(e.Codice); ErroreCommesso?.Invoke(e); Cambiato?.Invoke(); };
            m.StatoCambiato += (s, acceso) => { StatoCambiato?.Invoke(s, acceso); Cambiato?.Invoke(); };
            m.PercorsoCambiato += p => { PercorsoCambiato?.Invoke(p); Cambiato?.Invoke(); };
            m.FaseCambiata += f => { FaseCambiata?.Invoke(f); Cambiato?.Invoke(); };
            m.Messaggio += t => Messaggio?.Invoke(t);
            m.Finito += r => { Cambiato?.Invoke(); Finito?.Invoke(r); };
            m.Inizia();
            Iniziato?.Invoke();
            Cambiato?.Invoke();
        }

        // --- Azioni del partecipante ---

        public void Completa(string obiettivo)
        {
            if (InCorso) Motore.CompletaObiettivo(obiettivo);
        }

        public void Scegli(string scelta, string opzione)
        {
            if (InCorso) Motore.Scegli(scelta, opzione);
        }

        /// <summary>Chiude una scelta multipla, come la chiamata ai soccorsi.</summary>
        public void Conferma(string scelta)
        {
            if (InCorso) Motore.Conferma(scelta);
        }

        public void EntraInZona(string zona)
        {
            var violata = InCorso ? Motore.EntraInZona(zona) : null;
            if (violata != null) ZonaViolata?.Invoke(violata);
        }

        /// <summary>Errore che vede la scena: "montacarichi-usato", "rientro-prima-cessato-allarme"…</summary>
        public void SegnalaErrore(string codice)
        {
            if (InCorso) Motore.SegnalaErrore(codice);
        }

        public void SegnalaLontano()
        {
            if (InCorso) TroppoLontano?.Invoke();
        }

        /// <summary>Comando di interruzione del partecipante: ha effetto subito (RNF-16).</summary>
        public void Interrompi()
        {
            if (InCorso) Motore.Interrompi();
        }

        // --- Fuoco ed estintori ---

        public float Intensita => Motore == null ? 0 : (float)Motore.Fuoco;
        public bool FuocoAcceso => Stato(MotoreScenario.FuocoAcceso);
        public bool Braci => Stato(MotoreScenario.FuocoBraci);
        public bool Generalizzato => Stato(MotoreScenario.FuocoGeneralizzato);
        public bool Stato(string stato) => Motore != null && Motore.Stato(stato);

        public float Carica(string agente) => Motore == null ? 1 : (float)Motore.Carica(agente);
        public float PortataMassima(string agente) => (float)Situazione.Fuoco.Agenti[agente].DistanzaMassima;

        public void Eroga(string agente, string mira, float distanza, float secondi)
        {
            if (InCorso) Motore.Getto(agente, mira, secondi, distanza);
        }

        public void FineErogazione() => Motore?.FermaGetto();
        public void NuovoEstintore(string agente) => Motore?.NuovoEstintore(agente);
    }
}
