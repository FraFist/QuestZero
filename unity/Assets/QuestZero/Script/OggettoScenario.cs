using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace QuestZero.Vr
{
    /// <summary>
    /// Oggetto da selezionare con il controller (RNF-7). Completa un obiettivo oppure fa una scelta:
    /// si compila "obiettivo", oppure "scelta" e "opzione", con gli ID del catalogo.
    /// </summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public sealed class OggettoScenario : MonoBehaviour
    {
        [SerializeField] GestoreScenario gestore;
        [SerializeField] string obiettivo;
        [SerializeField] string scelta;
        [SerializeField] string opzione;

        [Tooltip("Metri tra controller e oggetto: il raggio arriva più lontano, ma bisogna avvicinarsi.")]
        [SerializeField] float distanzaMassima = 2;

        void Awake() => GetComponent<XRSimpleInteractable>().selectEntered.AddListener(
            e => Usa(e.interactorObject.transform.position));

        public void Usa(Vector3 mano)
        {
            if (Vector3.Distance(mano, GetComponent<Collider>().ClosestPoint(mano)) > distanzaMassima) gestore.SegnalaLontano();
            else if (!string.IsNullOrEmpty(obiettivo)) gestore.Completa(obiettivo);
            else gestore.Scegli(scelta, opzione);
        }
    }
}
