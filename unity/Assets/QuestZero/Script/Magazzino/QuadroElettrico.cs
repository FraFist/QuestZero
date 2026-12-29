using UnityEngine;

namespace QuestZero.Vr
{
    /// <summary>
    /// Quadro con interruttore generale e spia. Toglie tensione all'incendio solo il quadro generale (QG) o quello
    /// indicato dalla variante; la spia verde accesa dice che la tensione c'è ancora.
    /// </summary>
    public sealed class QuadroElettrico : ParteIncendio
    {
        [SerializeField] string sigla;
        [SerializeField] Azionabile sensore;
        [SerializeField] Transform leva;
        [SerializeField] Renderer spia;
        [SerializeField] Material accesa, spenta;

        Quaternion _su;

        public string Sigla => sigla;
        public bool SpiaAccesa => spia.sharedMaterial == accesa;

        bool Giusto
        {
            get
            {
                var v = Incendio.Gestore.Motore?.Variante;
                return sigla == "QG" || v != null && v.Punti.TryGetValue("quadro", out var q) && q == sigla;
            }
        }

        void Awake()
        {
            _su = leva.localRotation;
            sensore.Usato += () =>
            {
                if (Giusto) Incendio.Completa("togliere-tensione");
            };
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            Incendio.Gestore.StatoCambiato += SuStato;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (Incendio.Gestore != null) Incendio.Gestore.StatoCambiato -= SuStato;
        }

        void SuStato(string stato, bool acceso)
        {
            if (stato == "tensione" && Giusto) Mostra(acceso);
        }

        void Mostra(bool tensione)
        {
            leva.localRotation = tensione ? _su : _su * Quaternion.Euler(0, 0, 90);
            spia.sharedMaterial = tensione ? accesa : spenta;
        }

        protected override void Ripristina() => Mostra(true);
    }
}
