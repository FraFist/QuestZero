using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace QuestZero.Vr
{
    /// <summary>Oggetto del magazzino da toccare o puntare da vicino (RNF-7). Che cosa succede lo decide chi ascolta Usato.</summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public sealed class Azionabile : MonoBehaviour
    {
        [Tooltip("Metri tra controller e oggetto")]
        [SerializeField] float distanzaMassima = 2;

        public event Action Usato;

        void Awake() => GetComponent<XRSimpleInteractable>().selectEntered.AddListener(e => Usa(e.interactorObject.transform.position));

        public void Usa(Vector3 mano)
        {
            var g = Incendio.Gestore;
            if (g == null || !g.InCorso) return;
            if (Vector3.Distance(mano, GetComponent<Collider>().ClosestPoint(mano)) > distanzaMassima) g.SegnalaLontano();
            else Usato?.Invoke();
        }
    }
}
