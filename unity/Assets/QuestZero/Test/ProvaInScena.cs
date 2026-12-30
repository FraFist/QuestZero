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
using Object = UnityEngine.Object;

namespace QuestZero.Vr.Tests
{
    /// <summary>Base dei test sulle scene vere: server finto, cartella a parte e passi comuni del partecipante.</summary>
    public abstract partial class ProvaInScena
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
            yield return Attendi(() => Testi().Contains("Entra in una sessione"));
        }

        [UnityTearDown]
        public IEnumerator Chiudi()
        {
            Object.Destroy(ClientQuestZero.Istanza.gameObject);
            yield return null;
            Server.Dispose();
            Time.timeScale = 1;
            GestoreScenario.VarianteDiProva = null;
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
                .FirstOrDefault(x => x.GetComponentInChildren<TMP_Text>()?.text == etichetta);
            Assert.IsNotNull(b, "Manca il pulsante " + etichetta + ". Testi: " + Testi());
            Assert.IsTrue(b.IsInteractable(), etichetta + " è disabilitato");
            b.onClick.Invoke();
        }

        private protected static void Usa(Azionabile o, float distanza = 0.5f)
        {
            Assert.IsNotNull(o, "Oggetto non trovato o spento");
            Physics.SyncTransforms();
            var c = o.GetComponent<Collider>().bounds;
            o.Usa(c.center + (Giocatore.Attuale.Testa.position - c.center).normalized * (c.extents.magnitude + distanza));
        }

        private protected static Azionabile Allarme(string sigla) =>
            GameObject.Find("Pulsante allarme " + sigla).GetComponentInChildren<Azionabile>();

        /// <summary>Porta la testa in un punto, guardando verso una direzione.</summary>
        private protected static void Vai(float x, float z, Vector3 verso)
        {
            var g = new GameObject("arrivo").transform;
            g.SetPositionAndRotation(new Vector3(x, 0, z), Quaternion.LookRotation(verso));
            Giocatore.Attuale.Sposta(g);
            Object.Destroy(g.gameObject);
        }

        /// <summary>Dal codice saltato fino allo scenario in corso.</summary>
        private protected static void Digita(string codice)
        {
            foreach (var cifra in codice) Premi(cifra.ToString());
        }

        private protected IEnumerator Comincia()
        {
            Premi("Prova senza codice (sviluppo)");
            yield return Inizia();
        }

        private protected IEnumerator Inizia()
        {
            yield return Attendi(() => Testi().Contains("Sessione trovata"), 60); // prima si carica il magazzino: su un PC occupato ci vuole di più
            Gestore = Object.FindFirstObjectByType<GestoreScenario>();
            StringAssert.Contains(Gestore.Scenario.Nome, Testi());
            StringAssert.Contains("sistema quello che non va", Testi());
            StringAssert.Contains("Levetta sinistra", Testi());
            Assert.IsNull(GameObject.Find("Pulsante allarme AL1"), "Il magazzino non si vede prima di iniziare");
            Premi("Inizia");
            yield return AttendiInizio();
        }

        private protected IEnumerator AttendiInizio()
        {
            yield return Attendi(() => Gestore.InCorso);
            yield return Attendi(() => !GameObject.Find("Sipario").GetComponent<MeshRenderer>().enabled);
        }

        // Con la variabile d'ambiente QZ_FOTO salva quello che vede il partecipante, per controllarlo a occhio.
        private protected static void Foto(string nome, Vector3? guarda = null)
        {
            var cartella = Environment.GetEnvironmentVariable("QZ_FOTO");
            if (string.IsNullOrEmpty(cartella)) return;
            var camera = Giocatore.Attuale.Testa.GetComponent<Camera>();
            var giro = camera.transform.rotation;
            if (guarda != null) camera.transform.LookAt(guarda.Value);
            var rt = new RenderTexture(1280, 800, 24);
            var prima = camera.targetTexture;
            camera.targetTexture = rt;
            camera.Render();
            camera.Render(); // al primo giro i materiali nuovi non hanno ancora i colori
            camera.targetTexture = prima;
            camera.transform.rotation = giro;
            RenderTexture.active = rt;
            var t = new Texture2D(1280, 800);
            t.ReadPixels(new Rect(0, 0, 1280, 800), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(cartella, nome + ".png"), t.EncodeToPNG());
        }
    }
}
