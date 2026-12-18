using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using QuestZero.Tracciamento.Unity;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.XR.OpenXR.Features.Interactions;
using Object = UnityEngine.Object;

namespace QuestZero.Vr.Tests
{
    /// <summary>Controller Touch finti: provano che i pulsanti e il raggio arrivino davvero allo scenario (RNF-7).</summary>
    public class ControllerTests
    {
        GestoreScenario _gestore;
        OculusTouchControllerProfile.OculusTouchController _controller;
        InputSettings.BackgroundBehavior _sfondo;
        InputSettings.EditorInputBehaviorInPlayMode _editor;

        [UnitySetUp]
        public IEnumerator Apri()
        {
            LogAssert.ignoreFailingMessages = true; // OpenXR senza visore collegato
            // Senza finestra in primo piano l'editor ignorerebbe i controller.
            _sfondo = InputSystem.settings.backgroundBehavior;
            _editor = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            ClientQuestZero.CartellaDiProva = Path.Combine(Application.temporaryCachePath, "test-" + Guid.NewGuid());
            yield return SceneManager.LoadSceneAsync("Magazzino");
            yield return null;
            // Il simulatore parte da solo nell'editor e muoverebbe gli stessi controller.
            foreach (var g in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)
                         .Where(t => t.name.StartsWith("XR Interaction Simulator") && t.parent == null).ToArray())
                Object.Destroy(g.gameObject);
            yield return new WaitForSeconds(1.2f);
            _gestore = Object.FindFirstObjectByType<GestoreScenario>();
            _gestore.Inizia(new RegistroDiProva());
            Object.FindFirstObjectByType<Pannello>()?.Nascondi();
        }

        [UnityTearDown]
        public IEnumerator Chiudi()
        {
            if (_controller != null) InputSystem.RemoveDevice(_controller);
            _controller = null;
            Object.Destroy(ClientQuestZero.Istanza.gameObject);
            ClientQuestZero.CartellaDiProva = null;
            InputSystem.settings.backgroundBehavior = _sfondo;
            InputSystem.settings.editorInputBehaviorInPlayMode = _editor;
            yield return null;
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
            Collega(CommonUsages.LeftHand);
            yield return null;
            var prima = Time.realtimeSinceStartup;
            Invia(e => _controller.menu.WriteValueIntoEvent(1f, e));
            yield return null;
            yield return null;
            Assert.IsTrue(_gestore.Motore.Esito != null && _gestore.Motore.Esito.Interrotto);
            Assert.Less(Time.realtimeSinceStartup - prima, 1);
        }

        [UnityTest]
        public IEnumerator RNF7_RaggioEPulsanteLateraleAzionanoLAllarme()
        {
            Collega(CommonUsages.RightHand);
            var giocatore = Object.FindFirstObjectByType<XROrigin>();
            var pulsante = GameObject.Find("Pulsante allarme").transform.position;
            giocatore.MoveCameraToWorldLocation(new Vector3(4.2f, 1.6f, pulsante.z));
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
                if (i == 25) Assert.IsFalse(_gestore.Motore.Completato("dare-allarme"), "Puntare non basta");
            }
            Assert.IsTrue(_gestore.Motore.Completato("dare-allarme"));
            Assert.AreEqual(0, _gestore.Motore.Errori);
        }
    }
}
