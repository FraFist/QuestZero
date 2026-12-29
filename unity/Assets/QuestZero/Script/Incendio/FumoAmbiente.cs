using System.Collections.Generic;
using UnityEngine;

namespace QuestZero.Vr
{
    /// <summary>
    /// Fumo che riempie una zona dal soffitto e scende. Sotto lo strato si vede ancora, dentro no: chi si abbassa
    /// vede meglio. Il BoxCollider (trigger) è la zona: il suo lato alto è il soffitto. La vista si riduce con la
    /// nebbia di Unity, che non aggiunge disegni; lo strato è una lastra sola.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class FumoAmbiente : ParteIncendio
    {
        [Tooltip("Metri da terra: dove si ferma il fumo con il fuoco generalizzato. 1,2 lascia aria a chi si abbassa")]
        [SerializeField] float quotaMinima = 1.2f;
        [Tooltip("Secondi per riempire la zona con il fuoco al massimo")]
        [SerializeField] float secondiPerRiempire = 45;
        [Tooltip("Uscita invasa dal fumo: si riempie appena il fuoco si accende, qualunque sia l'intensità")]
        [SerializeField] bool invasa;
        [Tooltip("Zona da cui arriva il fumo attraverso una porta; vuoto se il fuoco è qui")]
        [SerializeField] FumoAmbiente da;
        [Tooltip("La porta verso quella zona è aperta. Si chiude da sola con il passo 'chiudere-porte'")]
        [SerializeField] bool passaggioAperto = true;
        [Tooltip("Zona di pericolo da accendere quando il fumo arriva ad altezza d'uomo")]
        [SerializeField] ZonaPericolo zona;
        [Tooltip("Quanto è fitto dentro lo strato: 0,35 fa vedere circa 5 metri, 0,8 circa 2")]
        [SerializeField] float densita = 0.45f;
        [SerializeField] Color colore = new Color(0.11f, 0.105f, 0.1f);
        [SerializeField] Material strato;

        static readonly List<FumoAmbiente> Zone = new List<FumoAmbiente>();
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int BaseMap = Shader.PropertyToID("_BaseMap_ST");
        static bool _accesa;
        static bool _prima;
        static float _densitaPrima;
        static Color _colorePrima;
        static FogMode _modoPrima;

        BoxCollider _area;
        MeshRenderer _lastra;
        MaterialPropertyBlock _aspetto;
        bool _aperto;
        float _spinta;

        /// <summary>0 = aria pulita, 1 = fumo fino alla quota minima.</summary>
        public float Quantita { get; private set; }
        /// <summary>Quanto è fitto il fumo davanti agli occhi, senza la polvere: oltre 0,2 si tossisce.</summary>
        public static float AgliOcchi { get; private set; }
        /// <summary>Da quale zona arriva il fumo; null se il fuoco è qui.</summary>
        public void ArrivaDa(FumoAmbiente altra) => da = altra;

        public bool PassaggioAperto { get => _aperto; set => _aperto = value; }

        float Terra => transform.TransformPoint(_area.center).y - _area.size.y / 2 * transform.lossyScale.y;
        float Soffitto => Terra + _area.size.y * transform.lossyScale.y;
        public float Quota => Mira.QuotaFumo(Soffitto, Terra + quotaMinima, Quantita);

        void Awake()
        {
            _area = GetComponent<BoxCollider>();
            _area.isTrigger = true;
            _aspetto = new MaterialPropertyBlock();
            _lastra = Particelle.Lastra(transform, "Strato", strato, vistaDaSotto: true);
            _lastra.transform.localScale = new Vector3(_area.size.x, _area.size.z, 1);
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            Zone.Add(this);
            if (Incendio.Gestore != null) Incendio.Gestore.ObiettivoCompletato += SuObiettivo;
            Ripristina();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (Incendio.Gestore != null) Incendio.Gestore.ObiettivoCompletato -= SuObiettivo;
            Zone.Remove(this);
            if (Zone.Count > 0) return;
            AgliOcchi = 0;
            Nebbia(0, colore);
        }

        protected override void Ripristina()
        {
            Quantita = _spinta = 0;
            _aperto = passaggioAperto;
            if (zona != null) zona.Attiva = false;
            Disegna();
        }

        void SuObiettivo(string obiettivo)
        {
            if (obiettivo == "chiudere-porte") _aperto = false;
        }

        /// <summary>Il fumo scende di colpo di un pezzo: fuoco troppo esteso affrontato, scelta sbagliata.</summary>
        public void Abbassa(float quanto) => _spinta = Mathf.Max(_spinta, quanto);

        void Update()
        {
            var logica = Incendio.Logica;
            var fuoco = logica != null && logica.FuocoAcceso ? logica.Intensita : 0;
            var dt = Time.deltaTime;
            float arrivo;
            if (da != null) arrivo = _aperto ? da.Quantita * 0.9f : Quantita; // porta chiusa: quello che c'è resta
            else if (invasa) arrivo = fuoco > 0 ? 1 : 0;
            else arrivo = Mathf.Clamp01(fuoco * 1.15f);
            if (_spinta > 0 && fuoco > 0)
            {
                arrivo = Mathf.Min(1, arrivo + _spinta);
                _spinta = Mathf.MoveTowards(_spinta, 0, dt * 0.02f);
            }
            var velocita = invasa ? 1f / 8 : _spinta > 0 ? 0.25f : 1 / secondiPerRiempire;
            // Dopo lo spegnimento si dirada piano: il fumo non sparisce con le fiamme.
            Quantita = Mathf.MoveTowards(Quantita, arrivo, dt * (arrivo > Quantita ? velocita : 1f / 90));
            if (zona != null)
            {
                // Chi si abbassa sotto lo strato respira ancora: conta dove sono gli occhi. Il margine evita di contare
                // più ingressi per un piccolo movimento della testa. Un'uscita invasa è sbagliata comunque.
                var occhi = Giocatore.Attuale != null ? Giocatore.Attuale.Testa.position.y : Terra + 1.7f;
                zona.Attiva = Quantita > 0.05f && (invasa ? Quantita > 0.3f : occhi > Quota + (zona.Attiva ? -0.25f : 0.05f));
            }
            Disegna();
        }

        void LateUpdate()
        {
            if (Zone.Count == 0 || Zone[0] != this) return; // una sola zona decide la nebbia per tutte
            var occhi = Giocatore.Attuale != null ? Giocatore.Attuale.Testa
                : Camera.main != null ? Camera.main.transform : null;
            if (occhi == null) return;
            float forte = 0, fumo = 0;
            var tinta = colore;
            foreach (var z in Zone)
            {
                var qui = z.Dentro(occhi.position);
                if (qui <= 0) continue;
                var occhiDentro = Mira.FumoAgliOcchi(occhi.position.y, z.Quota);
                fumo = Mathf.Max(fumo, qui * z.Quantita * occhiDentro);
                // Sotto lo strato resta una foschia leggera.
                var d = qui * Mathf.Lerp(0.05f * z.Quantita, z.densita, occhiDentro);
                if (d <= forte) continue;
                forte = d;
                tinta = z.colore;
            }
            AgliOcchi = fumo;
            var polvere = NuvolaPolvere.AgliOcchi(occhi.position);
            if (polvere > 0)
            {
                tinta = Color.Lerp(tinta, NuvolaPolvere.Colore, polvere / (polvere + forte));
                forte = Mira.SommaNebbia(forte, polvere);
            }
            Nebbia(forte, tinta);
        }

        /// <summary>1 dentro la zona, 0 oltre un metro dal bordo.</summary>
        float Dentro(Vector3 punto)
        {
            var p = transform.InverseTransformPoint(punto) - _area.center;
            var fuori = Mathf.Max(Mathf.Abs(p.x) - _area.size.x / 2, Mathf.Abs(p.z) - _area.size.z / 2);
            return Quantita <= 0.001f || Mathf.Abs(p.y) > _area.size.y / 2 + 0.5f ? 0 : Mathf.Clamp01(1 - fuori);
        }

        static void Nebbia(float quanta, Color tinta)
        {
            if (quanta < 0.001f)
            {
                if (!_accesa) return;
                _accesa = false;
                RenderSettings.fog = _prima;
                RenderSettings.fogDensity = _densitaPrima;
                RenderSettings.fogColor = _colorePrima;
                RenderSettings.fogMode = _modoPrima;
                return;
            }
            if (!_accesa)
            {
                _accesa = true;
                _prima = RenderSettings.fog;
                _densitaPrima = RenderSettings.fogDensity;
                _colorePrima = RenderSettings.fogColor;
                _modoPrima = RenderSettings.fogMode;
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogDensity = 0;
            }
            RenderSettings.fogColor = tinta;
            RenderSettings.fogDensity = Mathf.Lerp(RenderSettings.fogDensity, quanta, 1 - Mathf.Exp(-4 * Time.deltaTime));
        }

        void Disegna()
        {
            _lastra.enabled = Quantita > 0.01f;
            if (!_lastra.enabled) return;
            var c = _area.center;
            var alto = transform.InverseTransformPoint(new Vector3(0, Quota, 0)).y;
            _lastra.transform.localPosition = new Vector3(c.x, alto, c.z);
            _aspetto.SetColor(BaseColor, new Color(colore.r, colore.g, colore.b, Mathf.Clamp01(Quantita * 5) * 0.85f));
            var scorre = Time.time * 0.012f;
            _aspetto.SetVector(BaseMap, new Vector4(_area.size.x / 7, _area.size.z / 7, scorre, scorre * 0.6f));
            _lastra.SetPropertyBlock(_aspetto);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Azzera()
        {
            Zone.Clear();
            _accesa = false;
            AgliOcchi = 0;
        }
    }
}
