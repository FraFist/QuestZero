using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace QuestZero.Vr.Tests
{
    /// <summary>
    /// Prova la scena vera, senza visore e senza backend ("Conferma" senza cifre). I pulsanti si premono
    /// da codice: puntamento, controller e comfort vanno provati sul Quest.
    /// </summary>
    public class ScenaMagazzinoTests
    {
        GestoreScenario _gestore;

        [UnitySetUp]
        public IEnumerator Apri()
        {
            // Senza visore collegato OpenXR scrive errori nel log: non riguardano questi test.
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync("Magazzino");
            _gestore = Object.FindFirstObjectByType<GestoreScenario>();
            yield return Attendi(() => Testi().Contains("Inserisci il codice") || Testi().Contains("Bentornato"));
            if (Testi().Contains("Bentornato")) Premi("Nuovo codice");
        }

        static IEnumerator Attendi(System.Func<bool> condizione)
        {
            var limite = Time.realtimeSinceStartup + 10;
            while (!condizione() && Time.realtimeSinceStartup < limite) yield return null;
            Assert.IsTrue(condizione(), "Attesa scaduta. Testi: " + Testi());
        }

        static string Testi() => string.Join(" | ", Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).Select(t => t.text));

        static void Premi(string etichetta)
        {
            var b = Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
                .FirstOrDefault(x => x.GetComponentInChildren<TMP_Text>().text == etichetta);
            Assert.IsNotNull(b, "Manca il pulsante " + etichetta + ". Testi: " + Testi());
            b.onClick.Invoke();
        }

        static void Usa(string nome, float distanza = 0.5f)
        {
            var o = GameObject.Find(nome).GetComponent<OggettoScenario>();
            o.Usa(Vector3.MoveTowards(o.transform.position, new Vector3(0, 1, o.transform.position.z), distanza));
        }

        IEnumerator Comincia()
        {
            Premi("Conferma");
            StringAssert.Contains("Prova i comandi", Testi());
            GameObject.Find("Sfera di prova").GetComponent<XRSimpleInteractable>().selectEntered.Invoke(new SelectEnterEventArgs());
            StringAssert.Contains(_gestore.Scenario.Apprendimento, Testi());
            Premi("Inizia");
            yield return null;
            Assert.IsTrue(_gestore.InCorso);
        }

        [UnityTest]
        public IEnumerator RF1_RF2_RF3_RF10_PercorsoCompletoERipetizione()
        {
            yield return Comincia();
            Foto("inizio");
            Usa("Pulsante allarme");
            Usa("Estintore acqua");
            StringAssert.Contains("conduce la corrente", Testi());
            Premi("Ho capito");
            Usa("Estintore co2");
            Premi("Ho capito");
            yield return null;
            Premi("Alla base delle fiamme");
            StringAssert.Contains("Scelta giusta", Testi());
            Usa("Porta");
            yield return null;
            StringAssert.Contains("Superato", Testi());
            StringAssert.Contains("Errori: 1", Testi());
            StringAssert.Contains("Punti: 85", Testi());
            Foto("fine");

            Premi("Ripeti");
            yield return null;
            Assert.IsTrue(_gestore.InCorso);
            Assert.AreEqual(0, _gestore.Motore.Punti);
            Assert.IsNull(GameObject.Find("Estintore in mano"));
        }

        [UnityTest]
        public IEnumerator RF13_LaZonaDiFumoContaUnaVoltaPerIngresso()
        {
            yield return Comincia();
            var giocatore = Object.FindFirstObjectByType<XROrigin>();
            for (var volta = 1; volta <= 2; volta++)
            {
                giocatore.MoveCameraToWorldLocation(new Vector3(0, 1.6f, 6));
                for (var i = 0; i < 5; i++) yield return null;
                Assert.AreEqual(volta, _gestore.Motore.Errori);
                StringAssert.Contains("fumo denso", Testi());
                giocatore.MoveCameraToWorldLocation(new Vector3(0, 1.6f, 0));
                for (var i = 0; i < 5; i++) yield return null;
            }
        }

        [UnityTest]
        public IEnumerator RF13_DaLontanoUnOggettoNonSiUsa()
        {
            yield return Comincia();
            Usa("Porta", 4);
            Assert.IsTrue(_gestore.InCorso);
            Assert.AreEqual(0, _gestore.Motore.Errori);
            StringAssert.Contains("Avvicinati", Testi());
        }

        [UnityTest]
        public IEnumerator RNF16_LInterruzioneESubitoVisibile()
        {
            yield return Comincia();
            Usa("Pulsante allarme");
            var prima = Time.realtimeSinceStartup;
            _gestore.Interrompi();
            StringAssert.Contains("Scenario interrotto", Testi());
            Assert.Less(Time.realtimeSinceStartup - prima, 1);
            yield return null;
        }

        // Con la variabile d'ambiente QZ_FOTO salva quello che vede il giocatore, per controllarlo a occhio.
        static void Foto(string nome)
        {
            var cartella = System.Environment.GetEnvironmentVariable("QZ_FOTO");
            if (string.IsNullOrEmpty(cartella)) return;
            var camera = Object.FindFirstObjectByType<XROrigin>().Camera;
            var rt = new RenderTexture(1280, 800, 24);
            var prima = camera.targetTexture;
            camera.targetTexture = rt;
            camera.Render();
            camera.targetTexture = prima;
            RenderTexture.active = rt;
            var t = new Texture2D(1280, 800);
            t.ReadPixels(new Rect(0, 0, 1280, 800), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(cartella, nome + ".png"), t.EncodeToPNG());
        }
    }
}
