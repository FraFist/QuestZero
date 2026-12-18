using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using QuestZero.Tracciamento.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Object = UnityEngine.Object;

namespace QuestZero.Vr.Tests
{
    /// <summary>Base dei test sulle scene vere: server finto, cartella a parte e passi comuni del partecipante.</summary>
    public abstract class ProvaInScena
    {
        private protected ServerFinto Server;
        private protected GestoreScenario Gestore;

        [UnitySetUp]
        public IEnumerator Apri()
        {
            // Senza visore collegato OpenXR scrive errori nel log: non riguardano questi test.
            LogAssert.ignoreFailingMessages = true;
            Server = new ServerFinto();
            ClientQuestZero.IndirizzoDiProva = Server.Indirizzo;
            ClientQuestZero.CartellaDiProva = Path.Combine(Application.temporaryCachePath, "test-" + Guid.NewGuid());
            yield return AvviaApp();
        }

        private protected static IEnumerator AvviaApp()
        {
            yield return SceneManager.LoadSceneAsync("Attesa");
            yield return null;
            // Il simulatore parte da solo nell'editor e muoverebbe gli stessi controller.
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)
                         .Where(t => t.name.StartsWith("XR Interaction Simulator") && t.parent == null).ToArray())
                Object.Destroy(t.gameObject);
            yield return Attendi(() => Testi().Contains("Inserisci il codice") || Testi().Contains("Bentornato"));
        }

        [UnityTearDown]
        public IEnumerator Chiudi()
        {
            Object.Destroy(ClientQuestZero.Istanza.gameObject);
            yield return null;
            Server.Dispose();
            var cartella = ClientQuestZero.CartellaDiProva;
            ClientQuestZero.IndirizzoDiProva = ClientQuestZero.CartellaDiProva = null;
            if (Directory.Exists(cartella)) Directory.Delete(cartella, true);
        }

        private protected static IEnumerator Attendi(Func<bool> condizione, float secondi = 10)
        {
            var limite = Time.realtimeSinceStartup + secondi;
            while (!condizione() && Time.realtimeSinceStartup < limite) yield return null;
            Assert.IsTrue(condizione(), "Attesa scaduta. Testi: " + Testi());
        }

        private protected static string Testi() =>
            string.Join(" | ", Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).Select(t => t.text));

        private protected static void Premi(string etichetta)
        {
            var b = Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
                .FirstOrDefault(x => x.GetComponentInChildren<TMP_Text>().text == etichetta);
            Assert.IsNotNull(b, "Manca il pulsante " + etichetta + ". Testi: " + Testi());
            b.onClick.Invoke();
        }

        private protected static void Usa(string nome, float distanza = 0.5f)
        {
            var o = GameObject.Find(nome).GetComponent<OggettoScenario>();
            o.Usa(Vector3.MoveTowards(o.transform.position, new Vector3(0, 1, o.transform.position.z), distanza));
        }

        /// <summary>Porta la testa in un punto, guardando verso una direzione.</summary>
        private protected static void Vai(float x, float z, Vector3 verso)
        {
            var g = new GameObject("arrivo").transform;
            g.SetPositionAndRotation(new Vector3(x, 0, z), Quaternion.LookRotation(verso));
            Giocatore.Attuale.Sposta(g);
            Object.Destroy(g.gameObject);
        }

        /// <summary>Dal codice saltato fino allo scenario in corso.</summary>
        private protected IEnumerator Comincia()
        {
            Premi("Conferma");
            yield return ProvaEInizia();
        }

        private protected IEnumerator ProvaEInizia()
        {
            yield return Attendi(() => Testi().Contains("1 di 2"));
            Assert.IsNull(GameObject.Find("Sfera di prova"), "La sfera compare dopo il movimento");
            Vai(-1.3f, 1.1f, Vector3.forward);
            yield return Attendi(() => Testi().Contains("2 di 2"));
            GameObject.Find("Sfera di prova").GetComponent<XRSimpleInteractable>().selectEntered.Invoke(new SelectEnterEventArgs());
            Gestore = Object.FindFirstObjectByType<GestoreScenario>();
            StringAssert.Contains(Gestore.Scenario.Apprendimento, Testi());
            Assert.IsNull(GameObject.Find("Pulsante allarme"), "Il magazzino non si vede dalla stanza");
            Premi("Inizia");
            yield return AttendiInizio();
        }

        private protected IEnumerator AttendiInizio()
        {
            yield return Attendi(() => Gestore.InCorso);
            yield return Attendi(() => !GameObject.Find("Sipario").GetComponent<MeshRenderer>().enabled);
        }

        // Con la variabile d'ambiente QZ_FOTO salva quello che vede il partecipante, per controllarlo a occhio.
        private protected static void Foto(string nome)
        {
            var cartella = Environment.GetEnvironmentVariable("QZ_FOTO");
            if (string.IsNullOrEmpty(cartella)) return;
            var camera = Giocatore.Attuale.Testa.GetComponent<Camera>();
            var rt = new RenderTexture(1280, 800, 24);
            var prima = camera.targetTexture;
            camera.targetTexture = rt;
            camera.Render();
            camera.Render(); // al primo giro i materiali nuovi non hanno ancora i colori
            camera.targetTexture = prima;
            RenderTexture.active = rt;
            var t = new Texture2D(1280, 800);
            t.ReadPixels(new Rect(0, 0, 1280, 800), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(cartella, nome + ".png"), t.EncodeToPNG());
        }
    }
}
