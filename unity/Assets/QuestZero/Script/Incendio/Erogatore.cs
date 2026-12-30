using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace QuestZero.Vr
{
    /// <summary>
    /// Il getto di un mezzo, uguale per estintori e naspo. Mentre è aperto dice al motore, a ogni fotogramma, con
    /// che cosa si spruzza, che cosa si colpisce e da quanto lontano; il motore decide l'effetto sul fuoco. Nessuna
    /// posizione esce da qui (RNF-13).
    /// </summary>
    public sealed class Erogatore : MonoBehaviour
    {
        [Tooltip("ID della regia: polvere, co2, schiuma, naspo")]
        [SerializeField] string agente = "polvere";
        [Tooltip("Bocca di uscita: la freccia blu (+Z) segue il getto")]
        [SerializeField] Transform ugello;
        [SerializeField] GettoVisivo getto;
        [SerializeField] AudioClip suono;
        [Tooltip("Metri, solo se la regia non dà una portata")]
        [SerializeField] float portataPredefinita = 4;
        [Tooltip("Che cosa può fermare il getto")]
        [SerializeField] LayerMask ostacoli = Physics.DefaultRaycastLayers;

        AudioSource _suono;
        bool _eroga, _fermato;
        float _prossimoSbuffo;
        Collider _ultimo;
        PersonaColpibile _persona;

        public string Agente => agente;
        public Transform Ugello => ugello;
        /// <summary>Leva premuta e niente che blocchi: spina tolta, valvola aperta.</summary>
        public bool Aperto { get; set; }
        public bool StaErogando => _eroga;
        /// <summary>Questo estintore è finito, anche se nel motore ne risulta uno nuovo.</summary>
        public bool Scarico { get; set; }
        /// <summary>Carica rimasta nell'ultimo getto, da 0 a 1.</summary>
        public float Carica { get; private set; } = 1;

        /// <summary>Chi sta erogando adesso; null se nessuno.</summary>
        public static Erogatore Attivo { get; private set; }
        /// <summary>Che cosa colpisce il getto: base, fiamme, fumo o null.</summary>
        public string Bersaglio { get; private set; }
        public float Distanza { get; private set; }
        public Vector3 PuntoColpito { get; private set; }

        public event Action Iniziato;
        /// <summary>Leva premuta a vuoto: esce solo uno sbuffo.</summary>
        public static event Action<Vector3> Sbuffo;

        void Awake() => _suono = Particelle.Suono(ugello, suono, true);

        void OnDisable()
        {
            Aperto = false;
            if (_eroga) Ferma();
        }

        public void Ripristina()
        {
            Aperto = Scarico = false;
            Carica = 1;
            if (_eroga || _fermato) Ferma();
            getto.Pulisci();
        }

        void Update()
        {
            if (!Aperto)
            {
                if (_eroga || _fermato) Ferma();
                return;
            }
            var logica = Incendio.Logica;
            // Con la guida il getto pericoloso non esce, finché non si rilascia la leva (RF-48).
            if (_fermato || Incendio.Gestore != null && Incendio.Gestore.Motore?.GettoFermato(agente) != null)
            {
                if (_eroga) Chiudi();
                if (!_fermato) logica.Eroga(agente, null, 0, Time.deltaTime);
                _fermato = true;
                return;
            }
            if (!Scarico && logica != null)
            {
                Carica = logica.Carica(agente);
                Scarico = Carica <= 0;
            }
            var dt = Time.deltaTime;
            if (Scarico)
            {
                if (_eroga) Ferma();
                if (Time.time < _prossimoSbuffo) return;
                _prossimoSbuffo = Time.time + Random.Range(0.6f, 1.1f);
                getto.Spruzza(ugello.position, ugello.forward, 0.4f, 0.1f, 0.5f);
                Sbuffo?.Invoke(ugello.position);
                return;
            }

            if (!_eroga)
            {
                _eroga = true;
                Attivo = this;
                _suono.Play();
                Iniziato?.Invoke();
            }

            Vector3 da = ugello.position, verso = ugello.forward;
            var portata = logica != null ? logica.PortataMassima(agente) : 0;
            if (portata <= 0) portata = portataPredefinita;
            var metri = portata * 1.15f;
            var fuoco = FuocoVr.Attuale;
            Bersaglio = null;
            if (fuoco != null && fuoco.Visibile)
            {
                Bersaglio = Mira.Valuta(da, verso, fuoco.transform.position, fuoco.Raggio, fuoco.Altezza, out var distanza);
                Distanza = distanza;
            }
            PuntoColpito = da + verso * metri;
            // Fuoco troppo esteso: il getto si perde tra le fiamme, senza vapore né niente che resti a terra.
            var inutile = Bersaglio != null && logica != null && logica.Generalizzato;

            if (Physics.Raycast(da, verso, out var urto, metri, ostacoli, QueryTriggerInteraction.Ignore))
            {
                PuntoColpito = urto.point;
                metri = urto.distance;
                Persona(urto.collider);
                if (Bersaglio != null && DavantiAlFuoco(urto, da, fuoco)) Bersaglio = null;
                if (metri > 0.3f && !inutile) getto.Deposita(urto.point, urto.normal, dt);
            }
            else Persona(null);

            if (inutile) metri = Mathf.Min(metri, FinoAlleFiamme(da, verso, fuoco));
            getto.Spruzza(da, verso, metri, dt);
            if (agente == "polvere") NuvolaPolvere.Alza(da + verso * metri, getto.Materiale, dt);
            if (!inutile && Bersaglio == Mira.Base && Distanza <= portata) getto.Vapore(PuntoColpito, dt);
            logica?.Eroga(agente, Bersaglio, Distanza, dt);
        }

        /// <summary>Metri di getto prima di sparire dentro le fiamme.</summary>
        static float FinoAlleFiamme(Vector3 da, Vector3 verso, FuocoVr fuoco)
        {
            var c = fuoco.transform.position;
            var aTerra = new Vector2(c.x - da.x, c.z - da.z).magnitude - fuoco.Raggio * 0.5f;
            var inclinato = Mathf.Max(0.3f, new Vector2(verso.x, verso.z).magnitude);
            return Mathf.Max(0.4f, aTerra / inclinato);
        }

        /// <summary>Vero se il getto si è fermato contro qualcosa prima di arrivare al fuoco.</summary>
        internal static bool DavantiAlFuoco(RaycastHit colpo, Vector3 da, FuocoVr fuoco)
        {
            var urto = colpo.point;
            var c = fuoco.transform.position;
            // Ciò che brucia non fa da riparo al suo fuoco: il banco e il cartone restano larghi mentre le fiamme si abbassano.
            var oggetto = colpo.collider.GetComponentInParent<OggettoBruciabile>();
            var margine = fuoco.Raggio + (oggetto != null && oggetto.Innesco ? 1.1f : 0.9f);
            var urtoLontano = new Vector2(urto.x - c.x, urto.z - c.z).magnitude;
            var fatto = new Vector2(urto.x - da.x, urto.z - da.z).magnitude;
            var tutto = new Vector2(c.x - da.x, c.z - da.z).magnitude;
            return urtoLontano > margine && fatto < tutto;
        }

        void Persona(Collider colpito)
        {
            if (colpito != _ultimo)
            {
                _ultimo = colpito;
                _persona = colpito == null ? null : colpito.GetComponentInParent<PersonaColpibile>();
            }
            if (_persona != null) _persona.Colpisci();
        }

        void Ferma()
        {
            Chiudi();
            _fermato = false;
            Incendio.Logica?.FineErogazione();
        }

        void Chiudi()
        {
            _eroga = false;
            Bersaglio = null;
            _ultimo = null;
            _persona = null;
            if (Attivo == this) Attivo = null;
            _suono.Stop();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Azzera() => Attivo = null;
    }
}
