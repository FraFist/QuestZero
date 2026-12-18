using Unity.XR.CoreUtils;
using UnityEngine;

namespace QuestZero.Vr
{
    /// <summary>
    /// Il partecipante, uno solo per tutta l'app. Le scene degli scenari lo raggiungono da qui, perché
    /// vengono caricate dopo e non possono avere un collegamento diretto.
    /// </summary>
    [RequireComponent(typeof(XROrigin))]
    public sealed class Giocatore : MonoBehaviour
    {
        [SerializeField] Transform manoDestra;

        XROrigin _origine;

        public static Giocatore Attuale { get; private set; }

        public Transform Testa => _origine.Camera.transform;
        public Transform ManoDestra => manoDestra;

        void Awake()
        {
            Attuale = this;
            _origine = GetComponent<XROrigin>();
        }

        void OnDestroy()
        {
            if (Attuale == this) Attuale = null;
        }

        public void Sposta(Transform arrivo)
        {
            _origine.MatchOriginUpCameraForward(Vector3.up, arrivo.forward);
            _origine.MoveCameraToWorldLocation(arrivo.position + Vector3.up * _origine.CameraInOriginSpaceHeight);
        }
    }
}
