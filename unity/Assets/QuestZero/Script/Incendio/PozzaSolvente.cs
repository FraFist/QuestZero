using UnityEngine;

namespace QuestZero.Vr
{
    /// <summary>
    /// Liquido versato sotto un fuoco. L'acqua del naspo lo sparge: la pozza in fiamme si allarga verso chi gioca e
    /// resta larga. Va sullo stesso oggetto del fuoco.
    /// </summary>
    [RequireComponent(typeof(FuocoVr))]
    public sealed class PozzaSolvente : ParteIncendio
    {
        [SerializeField] Material liquido;
        [SerializeField] float raggio = 0.9f;
        [Tooltip("Metri in più, al massimo")]
        [SerializeField] float allargamento = 1.6f;
        [SerializeField] float metriAlSecondo = 0.35f;

        FuocoVr _fuoco;
        MeshRenderer _lastra;
        float _inPiu;

        void Awake()
        {
            _fuoco = GetComponent<FuocoVr>();
            _lastra = Particelle.Lastra(transform, "Pozza", liquido);
            _lastra.sortingOrder = -9; // sopra il bruciato, sotto le fiamme
            Disegna();
        }

        protected override void Ripristina()
        {
            _inPiu = 0;
            Disegna();
        }

        void Update()
        {
            var getto = Erogatore.Attivo;
            if (getto == null || getto.Agente != "naspo" || getto.Bersaglio == null || !_fuoco.Visibile) return;
            if (_inPiu >= allargamento) return;
            var prima = (int)(_inPiu / 0.4f);
            _inPiu = Mathf.Min(allargamento, _inPiu + metriAlSecondo * Time.deltaTime);
            _fuoco.RaggioInPiu = _inPiu;
            if ((int)(_inPiu / 0.4f) > prima) // ogni 40 cm un fuoco nuovo dalla parte di chi spruzza
            {
                var verso = getto.Ugello.position - transform.position;
                verso.y = 0;
                _fuoco.AggiungiFocolaio(transform.position + verso.normalized * Mathf.Min(raggio + _inPiu, verso.magnitude - 0.8f));
            }
            Disegna();
        }

        void Disegna()
        {
            var lato = (raggio + _inPiu) * 2.5f; // la macchia nella texture è più piccola del quadrato
            _lastra.transform.localPosition = Vector3.up * 0.008f;
            _lastra.transform.localScale = new Vector3(lato, lato, 1);
        }
    }
}
