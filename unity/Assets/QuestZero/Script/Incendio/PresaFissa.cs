using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace QuestZero.Vr
{
    /// <summary>Parte da toccare o tenere con l'altra mano, da vicino: spina, lancia dell'estintore, valvola.</summary>
    public sealed class PresaFissa : XRSimpleInteractable
    {
        [Tooltip("Metri tra controller e oggetto")]
        [SerializeField] float distanzaMassima = 0.5f;

        public override bool IsSelectableBy(IXRSelectInteractor mano) =>
            base.IsSelectableBy(mano) && Prese.Libera(this, mano) && Prese.Vicina(this, mano, distanzaMassima);
    }
}
