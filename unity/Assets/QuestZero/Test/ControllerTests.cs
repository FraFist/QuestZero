using System;
using System.Collections;
using NUnit.Framework;
using TMPro;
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

        /// <summary>Tiene il controller fermo, puntato su un bersaglio, per qualche fotogramma.</summary>
        IEnumerator Punta(Vector3 mano, Vector3 bersaglio, float laterale, float grilletto)
        {
            var spazio = Object.FindFirstObjectByType<XROrigin>().CameraFloorOffsetObject.transform;
            var posizione = spazio.InverseTransformPoint(mano);
            var rotazione = Quaternion.Inverse(spazio.rotation) * Quaternion.LookRotation(bersaglio - mano);
            for (var i = 0; i < 25; i++)
            {
                Invia(e =>
                {
                    _controller.isTracked.WriteValueIntoEvent(1f, e);
                    _controller.trackingState.WriteValueIntoEvent(3, e);
                    _controller.devicePosition.WriteValueIntoEvent(posizione, e);
                    _controller.deviceRotation.WriteValueIntoEvent(rotazione, e);
                    _controller.pointerPosition.WriteValueIntoEvent(posizione, e);
                    _controller.pointerRotation.WriteValueIntoEvent(rotazione, e);
                    _controller.grip.WriteValueIntoEvent(laterale, e);
                    _controller.gripPressed.WriteValueIntoEvent(laterale, e);
                    _controller.trigger.WriteValueIntoEvent(grilletto, e);
                    _controller.triggerPressed.WriteValueIntoEvent(grilletto, e);
                });
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator RNF7_RaggioEGrillettoScrivonoUnaCifra()
        {
            Premi("Entra in una sessione");
            yield return new WaitForSeconds(0.7f);
            Collega(CommonUsages.RightHand);
            var tasto = GameObject.Find("Tasto 5").transform;
            var mano = Giocatore.Attuale.Testa.position + new Vector3(0.2f, -0.4f, 0.3f);
            yield return Punta(mano, tasto.position, 0, 0);
            Assert.IsNotNull(tasto.Find("Cornice"));
            Assert.IsTrue(tasto.Find("Cornice").gameObject.activeSelf, "Il tasto puntato si vede");
            Assert.Greater(tasto.localScale.x, 1.03f);
            Foto("7-puntato");
            yield return Punta(mano, tasto.position, 0, 1);
            Assert.Less(tasto.localScale.x, 0.97f, "Premuto si schiaccia");
            yield return Punta(mano, tasto.position, 0, 0);
            Assert.AreEqual("5", GameObject.Find("Casella 1").GetComponentInChildren<TMP_Text>().text);
            Assert.AreEqual("", GameObject.Find("Casella 2").GetComponentInChildren<TMP_Text>().text);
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
        public IEnumerator RNF7_IlTastoBRimetteIlPannelloDavantiAgliOcchi()
        {
            var pannello = GameObject.Find("Pannello d'ingresso").transform;
            Collega(CommonUsages.RightHand);
            Vai(2, -1, Vector3.right);
            yield return null;
            var testa = Giocatore.Attuale.Testa.position;
            Assert.Greater(Vector3.Distance(pannello.position, testa), 1.5f, "Non segue la testa da solo");
            Invia(e => _controller.secondaryButton.WriteValueIntoEvent(1f, e));
            yield return null;
            yield return null;
            var verso = pannello.position - Giocatore.Attuale.Testa.position;
            Assert.AreEqual(1.2f, new Vector2(verso.x, verso.z).magnitude, 0.01f);
            Assert.Greater(verso.x, 1.1f, "Davanti agli occhi");
            Assert.AreEqual(-0.15f, verso.y, 0.01f, "Un po' sotto gli occhi");
        }

        [UnityTest]
        public IEnumerator RNF7_RaggioEPulsanteLateraleAzionanoLAllarme()
        {
            yield return new Partita(this, "banco-1").Giro();
            Collega(CommonUsages.RightHand);
            var pulsante = GameObject.Find("Pulsante allarme AL1").transform.position;
            Vai(pulsante.x, pulsante.z - 1.65f, Vector3.right);
            var mano = new Vector3(pulsante.x, 1.2f, pulsante.z - 1.25f);
            yield return Punta(mano, pulsante, 0, 0);
            Assert.IsFalse(Gestore.Motore.Completato("dare-allarme"), "Puntare non basta");
            yield return Punta(mano, pulsante, 1, 0);
            Assert.IsTrue(Gestore.Motore.Completato("dare-allarme"));
            Assert.AreEqual(0, Gestore.Motore.Errori);
        }
    }
}
