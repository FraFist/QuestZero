using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace QuestZero.Vr
{
    /// <summary>Oggetto da impugnare: solo da vicino e senza che l'altra mano lo rubi.</summary>
    public sealed class PresaVicina : XRGrabInteractable
    {
        [Tooltip("Metri tra controller e oggetto")]
        [SerializeField] float distanzaMassima = 1.2f;

        public override bool IsSelectableBy(IXRSelectInteractor mano) =>
            base.IsSelectableBy(mano) && Prese.Libera(this, mano) && Prese.Vicina(this, mano, distanzaMassima);

        Transform _padre;

        protected override void Awake()
        {
            base.Awake();
            _padre = transform.parent;
        }

        /// <summary>
        /// In mano l'oggetto si stacca dal suo posto e la libreria non ce lo rimette se nel frattempo il posto si è spento
        /// (il telefono, a fine chiamata): nella partita dopo non si trovava più.
        /// </summary>
        void LateUpdate()
        {
            if (_padre != null && transform.parent != _padre && !isSelected) transform.SetParent(_padre, true);
        }

        /// <summary>
        /// Prima della libreria: ciò che trova già tolto dagli urti non lo rimette. Se no uno scatolone posato vicino
        /// torna solido appena ci si scosta e può chiudere il passaggio.
        /// </summary>
        protected override void OnSelectEntering(SelectEnterEventArgs a)
        {
            Prese.NonSpinge(this);
            base.OnSelectEntering(a);
        }
    }

    static class Prese
    {
        /// <summary>Senza questo controllo la seconda mano toglierebbe l'oggetto alla prima.</summary>
        public static bool Libera(XRBaseInteractable oggetto, IXRSelectInteractor mano) =>
            !oggetto.isSelected || oggetto.interactorsSelecting.Contains(mano);

        public static bool Vicina(XRBaseInteractable oggetto, IXRSelectInteractor mano, float metri)
        {
            if (oggetto.isSelected) return true; // già in mano
            var p = mano.transform.position;
            foreach (var c in oggetto.colliders)
                if (c != null && Vector3.Distance(p, c.ClosestPoint(p)) <= metri) return true;
            return false;
        }

        /// <summary>Ciò che si ha in mano non deve bloccare la camminata di chi lo porta.</summary>
        public static void NonSpinge(XRBaseInteractable oggetto, bool ignora = true)
        {
            var corpo = Giocatore.Attuale == null ? null : Giocatore.Attuale.GetComponentInChildren<CharacterController>();
            if (corpo == null) return;
            // Tutti i pezzi, non solo quello che si afferra: anche la spina e la lancia di un estintore.
            foreach (var c in oggetto.GetComponentsInChildren<Collider>())
                if (c.enabled && c.gameObject.activeInHierarchy) Physics.IgnoreCollision(corpo, c, ignora);
        }

        public static void Vibra(IXRSelectInteractor mano, float forza, float secondi)
        {
            if (mano is XRBaseInputInteractor m) m.SendHapticImpulse(forza, secondi);
        }
    }
}
