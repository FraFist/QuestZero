using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace QuestZero.Vr
{
    /// <summary>Cosa che si prende con la mano e si sposta: una spina, un cuneo, una scatola, un foglio.</summary>
    [RequireComponent(typeof(PresaVicina), typeof(Rigidbody))]
    public sealed class PezzoMobile : MonoBehaviour
    {
        PresaVicina _presa;
        Transform _padre;
        Vector3 _posto;
        Quaternion _giro;

        public bool InMano => Presa.isSelected;
        /// <summary>Metri dal suo posto.</summary>
        public float Spostato => Presa == null ? 0 : Vector3.Distance(transform.position, _padre.TransformPoint(_posto));

        /// <summary>Il suo centro, anche tra un passo della fisica e l'altro.</summary>
        public Vector3 Centro => transform.TransformPoint(GetComponent<BoxCollider>().center);

        PresaVicina Presa
        {
            get
            {
                if (_presa != null) return _presa;
                _presa = GetComponent<PresaVicina>();
                _padre = transform.parent;
                _posto = transform.localPosition;
                _giro = transform.localRotation;
                return _presa;
            }
        }

        void Awake()
        {
            Presa.selectExited.AddListener(_ => GetComponent<Rigidbody>().isKinematic = false); // cade a terra
        }

        /// <summary>Di nuovo al suo posto, fermo, da prendere.</summary>
        public void Rimetti()
        {
            Fissa(Presa == null ? null : _padre, _posto, _giro, true);
            Prese.NonSpinge(_presa, false); // al suo posto ingombra di nuovo
        }

        /// <summary>Lo prende qualcun altro: esce di mano e resta lì.</summary>
        public void Consegna(Transform a, Quaternion giro) => Fissa(a, Vector3.zero, giro, false);

        void Fissa(Transform padre, Vector3 posto, Quaternion giro, bool prendibile)
        {
            Presa.enabled = false; // se è in mano, la mano la lascia
            GetComponent<Rigidbody>().isKinematic = true;
            transform.SetParent(padre, false);
            transform.localPosition = posto;
            transform.localRotation = giro;
            Presa.enabled = prendibile;
        }
    }
}
