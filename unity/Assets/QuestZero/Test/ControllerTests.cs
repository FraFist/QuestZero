using System;
using System.Collections;
using NUnit.Framework;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.TestTools;
using UnityEngine.XR.OpenXR.Features.Interactions;
using Object = UnityEngine.Object;

namespace QuestZero.Vr.Tests
{
    /// <summary>Controller Touch finti: provano che i pulsanti e il raggio arrivino davvero allo scenario (RNF-7).</summary>
    public class ControllerTests : ProvaInScena
    {
        OculusTouchControllerProfile.OculusTouchController _controller;
        InputSettings.BackgroundBehavior _sfondo;
        InputSettings.EditorInputBehaviorInPlayMode _editor;

        [SetUp]
        public void AccettaController()
        {
            // Senza finestra in primo piano l'editor ignorerebbe i controller.
            _sfondo = InputSystem.settings.backgroundBehavior;
            _editor = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        }

        [TearDown]
        public void Scollega()
        {
            if (_controller != null) InputSystem.RemoveDevice(_controller);
            _controller = null;
            InputSystem.settings.backgroundBehavior = _sfondo;
            InputSystem.settings.editorInputBehaviorInPlayMode = _editor;
        }

        void Collega(InternedString mano)
        {
            _controller = InputSystem.AddDevice<OculusTouchControllerProfile.OculusTouchController>();
            InputSystem.SetDeviceUsage(_controller, mano);
        }

        void Invia(Action<InputEventPtr> scrivi)
        {
            using (StateEvent.From(_controller, out var evento))
            {
                scrivi(evento);
                InputSystem.QueueEvent(evento);
            }
        }

        [UnityTest]
        public IEnumerator RNF16_IlPulsanteMenuInterrompeEntroUnSecondo()
        {
            yield return Comincia();
            Collega(CommonUsages.LeftHand);
            yield return null;
            var prima = Time.realtimeSinceStartup;
            Invia(e => _controller.menu.WriteValueIntoEvent(1f, e));
            yield return null;
            yield return null;
            Assert.IsTrue(Gestore.Motore.Esito != null && Gestore.Motore.Esito.Interrotto);
            Assert.Less(Time.realtimeSinceStartup - prima, 1);
        }

        [UnityTest]
        public IEnumerator RNF7_RaggioEPulsanteLateraleAzionanoLAllarme()
        {
            yield return Comincia();
            Collega(CommonUsages.RightHand);
            var giocatore = Object.FindFirstObjectByType<XROrigin>();
            var pulsante = GameObject.Find("Pulsante allarme").transform.position;
            Vai(4.2f, pulsante.z, Vector3.forward);
            var mano = new Vector3(4.6f, 1.2f, pulsante.z);
            var spazio = giocatore.CameraFloorOffsetObject.transform;
            var posizione = spazio.InverseTransformPoint(mano);
            var rotazione = Quaternion.Inverse(spazio.rotation) * Quaternion.LookRotation(pulsante - mano);
            for (var i = 0; i < 40; i++)
            {
                Invia(e =>
                {
                    _controller.isTracked.WriteValueIntoEvent(1f, e);
                    _controller.trackingState.WriteValueIntoEvent(3, e);
                    _controller.devicePosition.WriteValueIntoEvent(posizione, e);
                    _controller.deviceRotation.WriteValueIntoEvent(rotazione, e);
                    _controller.pointerPosition.WriteValueIntoEvent(posizione, e);
                    _controller.pointerRotation.WriteValueIntoEvent(rotazione, e);
                    var premuto = i > 25 ? 1f : 0f;
                    _controller.grip.WriteValueIntoEvent(premuto, e);
                    _controller.gripPressed.WriteValueIntoEvent(premuto, e);
                });
                yield return null;
                if (i == 25) Assert.IsFalse(Gestore.Motore.Completato("dare-allarme"), "Puntare non basta");
            }
            Assert.IsTrue(Gestore.Motore.Completato("dare-allarme"));
            Assert.AreEqual(0, Gestore.Motore.Errori);
        }
    }
}
