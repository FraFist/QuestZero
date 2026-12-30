using System.Collections.Generic;
using System.Linq;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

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
        [SerializeField] GameObject movimento;

        XROrigin _origine;

        public static Giocatore Attuale { get; private set; }

        public Transform Testa => _origine.Camera.transform;
        public Transform ManoDestra => manoDestra;

        Transform[] _mani;
        /// <summary>Le due mani, per i gesti che si fanno toccando.</summary>
        public IReadOnlyList<Transform> Mani => _mani ??= GetComponentsInChildren<XRBaseInteractor>(true)
            .Where(i => i.handedness != InteractorHandedness.None).GroupBy(i => i.handedness).Select(g => g.First().transform).ToArray();
        /// <summary>Mani in più, per provare i gesti senza visore.</summary>
        public static List<Transform> ManiDiProva { get; } = new List<Transform>();

        /// <summary>Camminata, rotazione, teletrasporto e gravità.</summary>
        public bool PuoMuoversi
        {
            get => movimento.activeSelf;
            set => movimento.SetActive(value);
        }

        void Awake()
        {
            Attuale = this;
            _origine = GetComponent<XROrigin>();
        }

        void OnDestroy()
        {
            if (Attuale == this) Attuale = null;
        }

        /// <summary>L'app l'ha portato altrove, girato verso il nuovo posto.</summary>
        public event System.Action Spostato;

        public void Sposta(Transform arrivo)
        {
            _origine.MatchOriginUpCameraForward(Vector3.up, arrivo.forward);
            _origine.MoveCameraToWorldLocation(arrivo.position + Vector3.up * _origine.CameraInOriginSpaceHeight);
            Spostato?.Invoke();
        }
    }
}
