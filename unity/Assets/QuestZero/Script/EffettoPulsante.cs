using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace QuestZero.Vr
{
    /// <summary>Ingrandisce e contorna il pulsante quando il raggio ci passa sopra, e lo schiaccia al clic. Il colore lo cambia Button.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class EffettoPulsante : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        const float Sopra = 1.07f, Premuto = 0.93f, Velocita = 2.5f;

        [SerializeField] GameObject cornice;

        Button _pulsante;
        bool _sopra, _premuto;

        void Awake() => _pulsante = GetComponent<Button>();

        void OnDisable()
        {
            _sopra = _premuto = false;
            transform.localScale = Vector3.one;
            cornice.SetActive(false);
        }

        void Update()
        {
            var attivo = _pulsante.IsInteractable();
            cornice.SetActive(attivo && _sopra);
            var arrivo = !attivo ? 1 : _premuto ? Premuto : _sopra ? Sopra : 1;
            transform.localScale =
                Vector3.one * Mathf.MoveTowards(transform.localScale.x, arrivo, Velocita * Time.unscaledDeltaTime);
        }

        public void OnPointerEnter(PointerEventData e) => _sopra = true;
        public void OnPointerExit(PointerEventData e) => _sopra = _premuto = false;
        public void OnPointerDown(PointerEventData e) => _premuto = true;
        public void OnPointerUp(PointerEventData e) => _premuto = false;
    }
}
