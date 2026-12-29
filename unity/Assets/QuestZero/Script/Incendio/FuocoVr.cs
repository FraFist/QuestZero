using UnityEngine;

namespace QuestZero.Vr
{
    /// <summary>
    /// Il fuoco che si vede e si sente. L'intensità la decide il motore: qui si disegnano fiamme, fumo, braci,
    /// bruciato, scintille e luce. L'origine va a terra (o sul bordo basso di ciò che brucia), al centro.
    /// Al massimo 36 fiamme, 36 sbuffi di fumo, 40 braci e 40 scintille. La luce ondeggia piano, sotto il 10%
    /// e sotto un'onda al secondo: non è un lampeggio (RNF-17).
    /// </summary>
    public sealed class FuocoVr : ParteIncendio
    {
        const int MassimoFocolai = 12;

        [Header("Forma")]
        [Tooltip("Metri: raggio della base con fuoco piccolo e con fuoco generalizzato")]
        [SerializeField] Vector2 raggio = new Vector2(0.25f, 0.9f);
        [Tooltip("Metri: altezza delle fiamme con fuoco piccolo e con fuoco generalizzato")]
        [SerializeField] Vector2 altezza = new Vector2(0.45f, 2.2f);
        [Tooltip("Dove si allarga il fuoco: il primo punto si accende a intensità 0,4, l'ultimo a 0,95")]
        [SerializeField] Transform[] propagazione = new Transform[0];
        [Tooltip("Segno nero a terra. Da spegnere per un fuoco appeso al muro")]
        [SerializeField] bool lasciaBruciato = true;

        [Header("Impianto elettrico")]
        [Tooltip("Da dove escono le scintille finché c'è tensione; vuoto se non c'è un impianto")]
        [SerializeField] Transform puntoElettrico;

        [Header("Aspetto")]
        [SerializeField] Material fiamme;
        [SerializeField] Material fumo;
        [SerializeField] Material punti;
        [SerializeField] Material bruciato;
        [SerializeField] Color coloreFumo = new Color(0.16f, 0.15f, 0.15f, 0.55f);
        [SerializeField] AudioClip suonoFuoco;
        [SerializeField] AudioClip suonoScarica;
        [SerializeField] float luce = 2.2f;

        ParticleSystem _fiamme, _fumo, _braci, _scintille;
        MeshRenderer _segno;
        MaterialPropertyBlock _colore;
        AudioSource _suono, _scarica;
        Light _luce;
        readonly Vector3[] _posti = new Vector3[MassimoFocolai];
        readonly float[] _soglie = new float[MassimoFocolai];
        int _focolai;
        float _visibile, _massimo, _spinta, _riaccensione, _restoFiamme, _restoFumo, _restoBraci;
        float _spentoDa, _prossimaScintilla, _scaricaFino;
        bool _eraAcceso;

        /// <summary>Il fuoco della partita in corso.</summary>
        public static FuocoVr Attuale { get; private set; }

        /// <summary>C'è tensione: lo dice il motore, le scintille vanno avanti anche a fiamme spente.</summary>
        public bool SottoTensione { get; set; }
        /// <summary>Spento ma non ancora controllato: qualche brace resta rossa finché non si verifica.</summary>
        public bool BraciDaControllare { get; set; }
        /// <summary>Finché arde si può colpire, anche quando le ultime fiamme sono quasi invisibili.</summary>
        public bool Visibile => _visibile > 0.01f || _eraAcceso;
        public float Intensita => _visibile;
        public float Raggio => Mathf.Lerp(raggio.x, raggio.y, _visibile) + RaggioInPiu;
        public float Altezza => Mathf.Lerp(altezza.x, altezza.y, _visibile);
        /// <summary>Metri aggiunti alla base, per esempio dalla pozza che si allarga.</summary>
        public float RaggioInPiu { get; set; }
        public Vector3 PuntoElettrico => puntoElettrico != null ? puntoElettrico.position : transform.position;

        void Awake()
        {
            var t = transform;
            _fumo = Particelle.Crea(t, "Fumo", fumo, 36);
            Particelle.Sfuma(_fumo, 0.2f, 0.45f);
            Particelle.Cresci(_fumo, 0.45f, 1);
            var giro = _fumo.rotationOverLifetime;
            giro.enabled = true;
            giro.z = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);

            _fiamme = Particelle.Crea(t, "Fiamme", fiamme, 36);
            Particelle.Sfuma(_fiamme, 0.2f, 0.6f);
            Particelle.Cresci(_fiamme, 0.6f, 1.05f);
            var foglio = _fiamme.textureSheetAnimation;
            foglio.enabled = true;
            foglio.numTilesX = 4;
            foglio.numTilesY = 4;
            foglio.startFrame = new ParticleSystem.MinMaxCurve(0, 0.99f);
            var forma = _fiamme.GetComponent<ParticleSystemRenderer>();
            forma.renderMode = ParticleSystemRenderMode.VerticalBillboard; // dritte anche inclinando la testa
            forma.pivot = new Vector3(0, 0.45f, 0);

            _braci = Particelle.Crea(t, "Braci", punti, 40);
            Particelle.Sfuma(_braci, 0.4f, 0.6f);
            _scintille = Particelle.Crea(t, "Scintille", punti, 40, 0.8f);
            Particelle.Sfuma(_scintille, 0.02f, 0.7f);
            var scia = _scintille.GetComponent<ParticleSystemRenderer>();
            scia.renderMode = ParticleSystemRenderMode.Stretch;
            scia.velocityScale = 0.03f;
            scia.lengthScale = 1.5f;

            _colore = new MaterialPropertyBlock();
            if (lasciaBruciato && bruciato != null)
            {
                _segno = Particelle.Lastra(t, "Bruciato", bruciato);
                _segno.sortingOrder = -10; // sempre sotto le fiamme: la coda del materiale Unity la riporta a 3000
                _segno.transform.localPosition = Vector3.up * 0.015f;
            }

            var l = new GameObject("Luce");
            l.transform.SetParent(t, false);
            _luce = l.AddComponent<Light>();
            _luce.type = LightType.Point;
            _luce.color = new Color(1, 0.55f, 0.2f);
            _luce.shadows = LightShadows.None;

            _suono = Particelle.Suono(t, suonoFuoco, true);
            _scarica = Particelle.Suono(t, suonoScarica, false);
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            Attuale = this;
            Ripristina();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (Attuale == this) Attuale = null;
        }

        protected override void Ripristina()
        {
            _visibile = _massimo = _spinta = _riaccensione = RaggioInPiu = 0;
            _spentoDa = 1000;
            _eraAcceso = BraciDaControllare = false;
            _scaricaFino = 0;
            _fiamme.Clear();
            _fumo.Clear();
            _braci.Clear();
            _scintille.Clear();
            _luce.enabled = false;
            _suono.Stop();
            _focolai = Mathf.Min(propagazione.Length, MassimoFocolai);
            for (var i = 0; i < _focolai; i++)
            {
                _posti[i] = propagazione[i].position;
                _soglie[i] = Mathf.Lerp(0.4f, 0.95f, _focolai < 2 ? 0 : i / (_focolai - 1f));
            }
            Segno();
        }

        // --- Conseguenze ---

        /// <summary>Nuovo focolaio in un punto (schizzi, via di fuga). Resta finché il fuoco non è spento.</summary>
        public void AggiungiFocolaio(Vector3 punto)
        {
            if (_focolai >= MassimoFocolai) return;
            _posti[_focolai] = punto;
            _soglie[_focolai++] = 0;
        }

        /// <summary>Le fiamme salgono per qualche secondo.</summary>
        public void Vampata()
        {
            if (_spinta <= 0) Divampa?.Invoke(transform.position);
            _spinta = 0.35f;
        }

        public static event System.Action<Vector3> Divampa;

        /// <summary>Il fuoco riparte dalle braci lasciate senza controllo: solo da vedere, la partita non cambia.</summary>
        public void RiparteDaSolo()
        {
            Divampa?.Invoke(transform.position);
            _riaccensione = 0.5f;
        }

        /// <summary>Scintille forti per qualche secondo: acqua o schiuma sotto tensione.</summary>
        public void Scarica(float secondi = 1.5f)
        {
            if (Time.time >= _scaricaFino) _prossimaScintilla = Mathf.Min(_prossimaScintilla, Time.time);
            _scaricaFino = Time.time + secondi;
        }

        /// <summary>Gocce accese che schizzano dalla pozza e accendono piccoli fuochi intorno.</summary>
        public void Schizza(int focolai)
        {
            var e = new ParticleSystem.EmitParams();
            for (var i = 0; i < 24; i++)
            {
                var c = Random.insideUnitCircle.normalized;
                e.position = transform.position + new Vector3(c.x, 0.1f, c.y) * (Raggio * 0.6f);
                e.velocity = new Vector3(c.x * Random.Range(0.8f, 2.2f), Random.Range(1.5f, 3), c.y * Random.Range(0.8f, 2.2f));
                e.startSize = Random.Range(0.03f, 0.07f);
                e.startLifetime = 0.8f;
                e.startColor = new Color(1, 0.55f, 0.12f);
                _scintille.Emit(e, 1);
                if (i >= focolai) continue;
                AggiungiFocolaio(transform.position + new Vector3(c.x, 0, c.y) * (Raggio + Random.Range(0.3f, 0.9f)));
            }
        }

        // --- Disegno ---

        void Update()
        {
            var logica = Incendio.Logica;
            var acceso = logica != null && logica.FuocoAcceso;
            var braci = logica != null && logica.Braci;
            var dt = Time.deltaTime;

            var arrivo = Mathf.Max(acceso ? Mathf.Clamp01(logica.Intensita) : 0, _riaccensione);
            if (arrivo > 0) arrivo = Mathf.Min(1, arrivo + _spinta);
            _spinta = Mathf.MoveTowards(_spinta, 0, dt * 0.08f);
            _visibile = Mathf.Abs(arrivo - _visibile) < 0.002f ? arrivo : Mathf.Lerp(_visibile, arrivo, 1 - Mathf.Exp(-3 * dt));
            _massimo = Mathf.Max(_massimo, _visibile);
            _spentoDa = arrivo > 0 ? 0 : _spentoDa + dt;

            if (arrivo > 0 && !_eraAcceso) _suono.Play();
            _eraAcceso = arrivo > 0;

            if (_visibile > 0.01f) Fiamme(dt, braci);
            Fumo(dt);
            // Braci: quando il motore dice che restano, con fuoco basso e per qualche secondo dopo lo spegnimento.
            if (_massimo > 0 && (braci || _visibile > 0.01f && _visibile < 0.35f || BraciDaControllare)) Braci(dt);
            if (puntoElettrico != null) Scintille();
            LuceESuono();
            Segno();
        }

        /// <summary>Posto a caso nella base o in un focolaio già acceso.</summary>
        Vector3 Posto(out float quanto)
        {
            var accesi = 0;
            for (var i = 0; i < _focolai; i++)
                if (_visibile >= _soglie[i]) accesi++;
            quanto = 1;
            // Metà delle fiamme sta sempre sulla base: è lì che bisogna mirare.
            if (accesi > 0 && Random.value > 0.5f)
            {
                var scelto = Random.Range(0, accesi);
                for (var i = 0; i < _focolai; i++)
                {
                    if (_visibile < _soglie[i] || scelto-- > 0) continue;
                    var qui = Random.insideUnitCircle * 0.3f;
                    quanto = 0.75f;
                    return _posti[i] + new Vector3(qui.x, 0, qui.y);
                }
            }
            var c = Random.insideUnitCircle * (Raggio * 0.85f);
            return transform.position + new Vector3(c.x, 0, c.y);
        }

        void Fiamme(float dt, bool braci)
        {
            var e = new ParticleSystem.EmitParams();
            for (var n = Particelle.Quante(ref _restoFiamme, Mathf.Lerp(8, 34, _visibile), dt); n > 0; n--)
            {
                e.position = Posto(out var quanto);
                e.velocity = new Vector3(Random.Range(-0.08f, 0.08f), Random.Range(0.1f, 0.35f), Random.Range(-0.08f, 0.08f));
                e.startSize = Altezza * quanto * Random.Range(0.65f, 1.1f);
                e.startLifetime = Random.Range(0.8f, 1.15f);
                e.startColor = new Color(1, 1, 1, braci ? 0.5f : 0.8f);
                _fiamme.Emit(e, 1);
            }
        }

        void Fumo(float dt)
        {
            // Scuro mentre brucia, chiaro e sempre meno per 20 secondi dopo lo spegnimento.
            var spento = _visibile <= 0.01f;
            if (_massimo <= 0 || spento && _spentoDa > 20) return;
            var alSecondo = spento ? Mathf.Lerp(4, 0, _spentoDa / 20) : Mathf.Lerp(3.5f, 8, _visibile);
            var e = new ParticleSystem.EmitParams();
            for (var n = Particelle.Quante(ref _restoFumo, alSecondo, dt); n > 0; n--)
            {
                e.position = Posto(out _) + Vector3.up * (spento ? 0.05f : Altezza * 0.6f);
                e.velocity = new Vector3(Random.Range(-0.15f, 0.15f), Random.Range(0.8f, 1.2f), Random.Range(-0.15f, 0.15f));
                e.startSize = spento ? 0.8f : Mathf.Lerp(1.1f, 3.2f, _visibile);
                e.startLifetime = spento ? 2.5f : 4.2f;
                e.rotation = Random.Range(0, 360f);
                e.startColor = spento ? new Color(0.75f, 0.75f, 0.75f, 0.25f) : coloreFumo;
                _fumo.Emit(e, 1);
            }
        }

        void Braci(float dt)
        {
            var e = new ParticleSystem.EmitParams();
            for (var n = Particelle.Quante(ref _restoBraci, 14, dt); n > 0; n--)
            {
                var c = Random.insideUnitCircle * Mathf.Max(0.2f, Raggio * 0.9f);
                e.position = transform.position + new Vector3(c.x, Random.Range(0.02f, 0.12f), c.y);
                e.startSize = Random.Range(0.02f, 0.07f);
                e.startLifetime = Random.Range(1.8f, 3);
                e.startColor = new Color(1, Random.Range(0.12f, 0.35f), 0.03f, 1);
                _braci.Emit(e, 1);
            }
        }

        void Scintille()
        {
            // Mai più di 2 volte al secondo (RNF-17: massimo 3).
            var forte = Time.time < _scaricaFino;
            if (!SottoTensione && !forte || _massimo <= 0 || Time.time < _prossimaScintilla) return;
            _prossimaScintilla = Time.time + (forte ? Random.Range(0.5f, 0.7f) : Random.Range(1.2f, 3));
            var e = new ParticleSystem.EmitParams();
            for (var n = forte ? 16 : 7; n > 0; n--)
            {
                e.position = PuntoElettrico;
                e.velocity = new Vector3(Random.Range(-1.6f, 1.6f), Random.Range(0.5f, 2.6f), Random.Range(-1.6f, 1.6f));
                e.startSize = Random.Range(0.012f, 0.03f);
                e.startLifetime = Random.Range(0.35f, 0.8f);
                e.startColor = forte ? new Color(0.65f, 0.85f, 1) : new Color(1, 0.8f, 0.4f);
                _scintille.Emit(e, 1);
            }
            if (suonoScarica != null) _scarica.PlayOneShot(suonoScarica, forte ? 0.8f : 0.25f);
        }

        void LuceESuono()
        {
            var acceso = _visibile > 0.01f;
            _luce.enabled = acceso;
            _suono.volume = Mathf.Clamp01(_visibile * 1.1f);
            if (!acceso)
            {
                if (_suono.isPlaying && _spentoDa > 1) _suono.Stop();
                return;
            }
            // Un'onda lenta e bassa: 8% in più o in meno, meno di una volta al secondo.
            var onda = 1 + 0.08f * Mathf.Sin(Time.time * 4.1f) * Mathf.Sin(Time.time * 1.3f);
            _luce.intensity = luce * Mathf.Sqrt(_visibile) * onda;
            _luce.range = 3 + 7 * _visibile;
            _luce.transform.localPosition = Vector3.up * (Altezza * 0.6f);
        }

        void Segno()
        {
            if (_segno == null) return;
            _segno.enabled = _massimo > 0.02f;
            var lato = Mathf.Lerp(raggio.x, raggio.y, _massimo) * 2.8f;
            _segno.transform.localScale = new Vector3(lato, lato, 1);
            _colore.SetColor(BaseColor, new Color(1, 1, 1, Mathf.Clamp01(_massimo * 3) * 0.85f));
            _segno.SetPropertyBlock(_colore);
        }

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    }
}
