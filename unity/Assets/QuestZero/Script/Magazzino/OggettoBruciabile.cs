using UnityEngine;

namespace QuestZero.Vr
{
    /// <summary>Ciò che può bruciare in un posto: ciabatta, cartone, scaffale, taniche, quadro. Se l'incendio parte da qui, sotto le
    /// fiamme diventa un resto bruciato (RF-2).</summary>
    public sealed class OggettoBruciabile : ParteIncendio
    {
        const float Dopo = 8; // secondi: quando le fiamme coprono già tutto

        [SerializeField] string sigla;
        [SerializeField] GameObject intero, bruciato;
        [Tooltip("Come sta quando prende fuoco, se cambia: la tanica che si rovescia. Può mancare")]
        [SerializeField] GameObject versato;
        [Tooltip("Quadri: i pezzi restano al loro posto e cambiano forma e materiale")]
        [SerializeField] MeshFilter[] pezzi = new MeshFilter[0];
        [SerializeField] Mesh[] formeBruciate = new Mesh[0];
        [SerializeField] Material[] materialiBruciati = new Material[0];

        [Tooltip("Spia della ciabatta, se ce l'ha: accesa finché c'è tensione")]
        [SerializeField] Renderer spia;
        [SerializeField] Material accesa, spenta;

        float _brucia;
        Mesh[] _forme;
        Material[] _materiali;

        public string Sigla => sigla;
        public bool Bruciato { get; private set; }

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

        /// <summary>L'incendio di questa partita parte da qui.</summary>
        public bool Innesco => Incendio.Gestore.Motore?.Variante != null &&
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
            if (versato != null && !versato.activeSelf && g.FuocoAcceso && Innesco)
            {
                versato.SetActive(true);
                intero.SetActive(false);
            }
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
            Bruciato = resti;
            if (intero != null) intero.SetActive(!resti);
            if (bruciato != null) bruciato.SetActive(resti);
            if (versato != null) versato.SetActive(false);
            if (_forme == null)
            {
                _forme = System.Array.ConvertAll(pezzi, p => p.sharedMesh);
                _materiali = System.Array.ConvertAll(pezzi, p => p.GetComponent<Renderer>().sharedMaterial);
            }
            for (var i = 0; i < pezzi.Length; i++)
            {
                pezzi[i].sharedMesh = resti ? formeBruciate[i] : _forme[i];
                pezzi[i].GetComponent<Renderer>().sharedMaterial = resti ? materialiBruciati[i] : _materiali[i];
            }
        }
    }
}
