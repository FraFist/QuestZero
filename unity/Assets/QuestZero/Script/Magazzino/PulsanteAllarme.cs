using UnityEngine;

namespace QuestZero.Vr
{
    /// <summary>Pulsante d'allarme. Basta premerne uno: la spia si accende su tutti, e resta accesa senza lampeggiare (RNF-17).</summary>
    public sealed class PulsanteAllarme : ParteIncendio
    {
        [SerializeField] Azionabile sensore;
        [SerializeField] Transform vetrino;
        [SerializeField] Renderer spia;
        [SerializeField] Material accesa, spenta;

        Vector3 _posto;

        void Awake()
        {
            _posto = vetrino.localPosition;
            sensore.Usato += () =>
            {
                if (Incendio.Gestore.Motore.Percorso == Scenario.MotoreScenario.Controllo) return;
                vetrino.localPosition = _posto + Vector3.forward * 0.006f;
                Incendio.Completa("dare-allarme");
            };
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            Incendio.Gestore.ObiettivoCompletato += SuObiettivo;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (Incendio.Gestore != null) Incendio.Gestore.ObiettivoCompletato -= SuObiettivo;
        }

        void SuObiettivo(string obiettivo)
        {
            if (obiettivo == "dare-allarme") spia.sharedMaterial = accesa;
        }

        protected override void Ripristina()
        {
            vetrino.localPosition = _posto;
            spia.sharedMaterial = spenta;
        }
    }
}
