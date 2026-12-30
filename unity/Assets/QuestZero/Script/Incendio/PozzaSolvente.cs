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
        [Tooltip("Pozza del modello 3D; senza, una macchia piatta")]
        [SerializeField] Transform modello;
        [SerializeField] float raggio = 0.9f;
        [Tooltip("Metri in più, al massimo")]
        [SerializeField] float allargamento = 1.6f;
        [SerializeField] float metriAlSecondo = 0.35f;

        FuocoVr _fuoco;
        Transform _lastra;
        Vector3 _misura;
        float _inPiu;

        void Awake()
        {
            _fuoco = GetComponent<FuocoVr>();
            if (modello == null)
            {
                var lastra = Particelle.Lastra(transform, "Pozza", liquido);
                lastra.sortingOrder = -9; // sopra il bruciato, sotto le fiamme
                _lastra = lastra.transform;
                _misura = new Vector3(2.5f, 2.5f, 0); // la macchia nella texture è più piccola del quadrato
            }
            else
            {
                _lastra = modello;
                _misura = new Vector3(1.05f, 0, 1.05f); // il modello ha raggio 1 m
            }
            Disegna();
        }

        protected override void Ripristina()
        {
            _inPiu = 0;
            Disegna();
            _lastra.gameObject.SetActive(false);
        }

        void Update()
        {
            // Prima dell'incendio la tanica è ancora in piedi.
            if (!_lastra.gameObject.activeSelf && Incendio.Gestore != null && Incendio.Gestore.FuocoAcceso) _lastra.gameObject.SetActive(true);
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
            var lato = (raggio + _inPiu) * _misura;
            _lastra.localPosition = Vector3.up * (modello == null ? 0.008f : 0.018f);
            _lastra.localScale = new Vector3(lato.x, modello == null ? lato.y : 1, modello == null ? 1 : lato.z);
        }
    }
}
