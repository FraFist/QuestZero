using UnityEngine;

namespace QuestZero.Vr
{
    /// <summary>
    /// Velo scuro davanti agli occhi per un attimo (scossa, fumo in faccia). La vista non si muove. Il velo entra
    /// ed esce piano e non si ripete prima di 2 secondi, quindi non lampeggia (RNF-17).
    /// </summary>
    public sealed class VeloVista : ParteIncendio
    {
        const float Pausa = 2;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] Material velo;

        MeshRenderer _lastra;
        MaterialPropertyBlock _colore;
        float _alfa, _arrivo, _fino, _prossimo;

        public static VeloVista Attuale { get; private set; }
        /// <summary>Quanto è scura la vista adesso, da 0 a 1.</summary>
        public float Quanto => _alfa;

        protected override void OnEnable()
        {
            base.OnEnable();
            Attuale = this;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (Attuale == this) Attuale = null;
            if (_lastra != null) Destroy(_lastra.gameObject); // sta sotto la testa, fuori da questa scena
        }

        protected override void Ripristina() => _fino = _arrivo = 0;
        protected override void Fine() => Ripristina();

        public void Scurisci(float quanto, float secondi)
        {
            if (Time.time < _prossimo) return;
            _arrivo = Mathf.Clamp01(quanto);
            _fino = Time.time + secondi;
            _prossimo = _fino + Pausa;
        }

        /// <summary>Vista scura finché chi chiama continua a chiederlo, a ogni fotogramma.</summary>
        public void Tieni(float quanto)
        {
            _arrivo = Mathf.Clamp01(quanto);
            _fino = Time.time + 0.1f;
        }

        void Update()
        {
            if (Time.time > _fino) _arrivo = 0;
            _alfa = Mathf.MoveTowards(_alfa, _arrivo, Time.deltaTime * 3);
            if (_alfa <= 0)
            {
                if (_lastra != null) _lastra.enabled = false;
                return;
            }
            if (_lastra == null)
            {
                if (Giocatore.Attuale == null) return;
                _lastra = Particelle.Lastra(Giocatore.Attuale.Testa, "Velo", velo);
                _lastra.transform.localPosition = new Vector3(0, 0, 0.25f);
                _lastra.transform.localRotation = Quaternion.identity;
                _lastra.transform.localScale = new Vector3(1.6f, 1.6f, 1);
                _lastra.sortingOrder = 100;
                _colore = new MaterialPropertyBlock();
            }
            _lastra.enabled = true;
            _colore.SetColor(BaseColor, new Color(0.02f, 0.02f, 0.03f, _alfa));
            _lastra.SetPropertyBlock(_colore);
        }
    }
}
