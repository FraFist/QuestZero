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
        [Tooltip("Cartelli della modalità guidata; vuoto = questo scenario non la offre")]
        [SerializeField] TextAsset guida;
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
        /// <summary>Comincia la pratica: gli oggetti tornano al loro posto, il tentativo non c'è ancora.</summary>
        public event Action Preparazione;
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
        /// <summary>Cartello, grado di aiuto o pratica cambiati: vedi Cartello, Guida e Pratica.</summary>
        public event Action GuidaCambiata;
        /// <summary>«Fallo per me» su questo cartello: il motore ha già finito, la scena mette a posto oggetti e persone.</summary>
        public event Action<Cartello> FattoPerMe;
        /// <summary>Interrotto durante la pratica, cioè prima che il tentativo cominciasse.</summary>
        public event Action PraticaInterrotta;
        /// <summary>Oggetto usato da troppo lontano: non conta come scelta né come errore.</summary>
        public event Action TroppoLontano;

        public Transform Partenza => partenza;

        /// <summary>Solo per prove e foto: gioca questa variante invece di estrarla.</summary>
        public static string VarianteDiProva;

        // --- Modalità guidata (docs/scenari/guida.md) ---

        /// <summary>Null se lo scenario non la offre.</summary>
        public DefinizioneGuida TestiGuida { get; private set; }
        /// <summary>Guida del tentativo in corso o appena finito; null nella partita normale.</summary>
        public Guida Guida { get; private set; }
        /// <summary>Prova dei comandi prima del tentativo; null quando non è in corso.</summary>
        public Pratica Pratica { get; private set; }
        /// <summary>L'unico cartello da mostrare adesso, pratica compresa; null = nessuno.</summary>
        public Cartello Cartello => Pratica != null ? Pratica.Cartello : InCorso ? Guida?.Cartello : null;
        /// <summary>La scena dice se si sta già facendo la cosa giusta: intanto gli aiuti non crescono.</summary>
        public Func<bool> StaProcedendo { get; set; }

        IRegistroEventi _registroGuidata;

        readonly System.Collections.Generic.HashSet<string> _commessi = new System.Collections.Generic.HashSet<string>();

        /// <summary>L'errore è già successo in questo tentativo.</summary>
        public bool HaCommesso(string codice) => _commessi.Contains(codice);

        void Awake()
        {
            Scenario = DefinizioneScenario.Leggi(catalogo.text, regia.text);
            if (guida != null) TestiGuida = DefinizioneGuida.Leggi(guida.text, Scenario);
            Situazione = Scenario.TrovaSituazione(null);
            MostraAmbiente(false);
        }

        void Update()
        {
            if (!InCorso) return;
            Motore.Avanza(Time.deltaTime);
            Guida?.Avanza(Time.deltaTime, StaProcedendo != null && StaProcedendo());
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
            Pratica = null;
            Avvia(registro, null);
        }

        /// <summary>La pratica dei comandi prima della partita guidata: spenta, i testi restano nel file della guida.</summary>
        public static bool ConPratica;

        /// <summary>Partita con la guida: prima la pratica, se è accesa, poi il tentativo.</summary>
        public void IniziaGuidata(IRegistroEventi registro)
        {
            if (TestiGuida == null) throw new InvalidOperationException("Questo scenario non ha la guida");
            _registroGuidata = registro;
            Guida = null;
            Motore = null;
            _commessi.Clear();
            Pratica = new Pratica(TestiGuida);
            if (!ConPratica) Pratica.Salta(); // chi gioca conosce già i comandi: la guida accompagna nella procedura
            Preparazione?.Invoke();
            GuidaCambiata?.Invoke();
            DopoLaPratica();
        }

        /// <summary>Il gesto di un cartello è riuscito; il passo può non essere ancora finito (es. "tocca-spalla").</summary>
        public void CartelloFatto(string id)
        {
            if (Pratica == null)
            {
                if (InCorso) Guida?.Fatto(id);
                return;
            }
            if (!Pratica.Fatto(id)) return;
            GuidaCambiata?.Invoke();
            DopoLaPratica();
        }

        /// <summary>Pulsante «Salta» della pratica.</summary>
        public void SaltaPratica()
        {
            Pratica?.Salta();
            DopoLaPratica();
        }

        void DopoLaPratica()
        {
            if (Pratica == null || !Pratica.Finita) return;
            Pratica = null;
            Avvia(_registroGuidata, TestiGuida);
        }

        void Avvia(IRegistroEventi registro, DefinizioneGuida testi)
        {
            if (VarianteDiProva != null)
                foreach (var s in Scenario.Situazioni)
                    foreach (var v in s.Varianti)
                        if (v.Id == VarianteDiProva) Situazione = s;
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
                Situazione, variante, testi);
            Motore = m;
            Guida = null;
            m.ObiettivoCompletato += o => { ObiettivoCompletato?.Invoke(o.Id); PassoFatto?.Invoke(o); Cambiato?.Invoke(); };
            m.SceltaFatta += (s, o) => { SceltaFatta?.Invoke(s.Id, o); Cambiato?.Invoke(); };
            m.ErroreCommesso += e => { _commessi.Add(e.Codice); ErroreCommesso?.Invoke(e); Cambiato?.Invoke(); };
            m.StatoCambiato += (s, acceso) => { StatoCambiato?.Invoke(s, acceso); Cambiato?.Invoke(); };
            m.PercorsoCambiato += p => { PercorsoCambiato?.Invoke(p); Cambiato?.Invoke(); };
            m.FaseCambiata += f => { FaseCambiata?.Invoke(f); Cambiato?.Invoke(); };
            m.Messaggio += t => Messaggio?.Invoke(t);
            m.Finito += r => { Cambiato?.Invoke(); Finito?.Invoke(r); };
            if (testi != null)
            {
                Guida = new Guida(testi, m);
                Guida.Cambiato += () => GuidaCambiata?.Invoke();
                Guida.FattoPerMe += c => FattoPerMe?.Invoke(c);
            }
            m.Inizia();
            Iniziato?.Invoke();
            Guida?.Aggiorna();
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
            if (Pratica == null) return;
            Pratica = null;
            GuidaCambiata?.Invoke();
            PraticaInterrotta?.Invoke();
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
