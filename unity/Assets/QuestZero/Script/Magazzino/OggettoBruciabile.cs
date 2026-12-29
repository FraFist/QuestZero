using UnityEngine;

namespace QuestZero.Vr
{
    /// <summary>Ciabatta e scatole di un posto. Se l'incendio parte da qui, sotto le fiamme diventano resti bruciati (RF-2).</summary>
    public sealed class OggettoBruciabile : ParteIncendio
    {
        const float Dopo = 8; // secondi: quando le fiamme coprono già tutto

        [SerializeField] string sigla;
        [SerializeField] GameObject intero, bruciato;

        [Tooltip("Spia della ciabatta, se ce l'ha: accesa finché c'è tensione")]
        [SerializeField] Renderer spia;
        [SerializeField] Material accesa, spenta;

        float _brucia;

        public bool Bruciato => bruciato.activeSelf;

        protected override void OnEnable()
        {
            base.OnEnable();
            QuadroElettrico.Abbassato += SuQuadro;
            Incendio.Gestore.StatoCambiato += SuStato;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            QuadroElettrico.Abbassato -= SuQuadro;
            if (Incendio.Gestore != null) Incendio.Gestore.StatoCambiato -= SuStato;
        }

        bool Innesco => Incendio.Gestore.Motore?.Variante != null &&
                        Incendio.Gestore.Motore.Variante.Punti.TryGetValue("innesco", out var dove) && dove == sigla;

        void SuStato(string stato, bool acceso)
        {
            if (stato == "tensione" && !acceso && Innesco) Spegni();
        }

        void SuQuadro(string quadro)
        {
            if (quadro == "QG" || quadro == LuciSicurezza.QuadroDi(transform.position)) Spegni();
        }

        void Spegni()
        {
            if (spia != null) spia.sharedMaterial = spenta;
        }

        protected override void Ripristina()
        {
            if (spia != null) spia.sharedMaterial = accesa;
            _brucia = 0;
            Mostra(false);
        }

        void Update()
        {
            var g = Incendio.Gestore;
            if (Bruciato || !g.InCorso) return;
            if (!g.FuocoAcceso)
            {
                if (_brucia > 0) Mostra(true); // spento in fretta: il segno resta comunque
                return;
            }
            if (!Innesco) return;
            _brucia += Time.deltaTime;
            if (_brucia >= Dopo) Mostra(true);
        }

        void Mostra(bool resti)
        {
            intero.SetActive(!resti);
            bruciato.SetActive(resti);
        }
    }
}
