using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using QuestZero.Tracciamento.Unity;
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
    /// Prova la scena vera, senza visore e con un server finto sul PC; "Conferma" senza cifre salta il server. I pulsanti si premono
    /// da codice: puntamento, controller e comfort vanno provati sul Quest.
    /// </summary>
    public class ScenaMagazzinoTests
    {
        GestoreScenario _gestore;
        ServerFinto _server;

        [UnitySetUp]
        public IEnumerator Apri()
        {
            // Senza visore collegato OpenXR scrive errori nel log: non riguardano questi test.
            LogAssert.ignoreFailingMessages = true;
            _server = new ServerFinto();
            ClientQuestZero.IndirizzoDiProva = _server.Indirizzo;
            ClientQuestZero.CartellaDiProva = Path.Combine(Application.temporaryCachePath, "test-" + System.Guid.NewGuid());
            yield return CaricaScena();
        }

        IEnumerator CaricaScena()
        {
            yield return SceneManager.LoadSceneAsync("Magazzino");
            _gestore = Object.FindFirstObjectByType<GestoreScenario>();
            yield return Attendi(() => Testi().Contains("Inserisci il codice") || Testi().Contains("Bentornato"));
        }

        [UnityTearDown]
        public IEnumerator Chiudi()
        {
            Object.Destroy(ClientQuestZero.Istanza.gameObject);
            yield return null;
            _server.Dispose();
            var cartella = ClientQuestZero.CartellaDiProva;
            ClientQuestZero.IndirizzoDiProva = ClientQuestZero.CartellaDiProva = null;
            if (Directory.Exists(cartella)) Directory.Delete(cartella, true);
        }

        static IEnumerator Attendi(System.Func<bool> condizione, float secondi = 10)
        {
            var limite = Time.realtimeSinceStartup + secondi;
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
            yield return ProvaEInizia();
        }

        IEnumerator ProvaEInizia()
        {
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
        public IEnumerator RF2_LaConseguenzaSiVedeAncheDavantiAlMuro()
        {
            yield return Comincia();
            var giocatore = Object.FindFirstObjectByType<XROrigin>();
            giocatore.MatchOriginUpCameraForward(Vector3.up, Vector3.left);
            giocatore.MoveCameraToWorldLocation(new Vector3(-4.7f, 1.6f, 0.5f)); // muro a 1,2 m
            yield return new WaitForFixedUpdate();
            Usa("Estintore acqua");
            yield return null;
            Foto("muro");
            var pannello = GameObject.Find("Pannello principale").transform.position;
            Assert.Greater(pannello.x, -5.5f, "Il pannello è finito dentro gli estintori o il muro");
            Assert.Less(pannello.x, -4.9f);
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

        static void Digita(string codice)
        {
            foreach (var cifra in codice) Premi(cifra.ToString());
            Premi("Conferma");
        }

        [UnityTest]
        public IEnumerator P3_RF11_RF12_RNF9_RNF18_DalCodiceAgliEventiSulServer()
        {
            Digita("123");
            yield return Attendi(() => Testi().Contains("Inserisci 6 cifre"));
            Digita("000000");
            yield return Attendi(() => Testi().Contains("Codice non valido"));
            Assert.AreEqual(1, _server.Abbinamenti, "Un codice incompleto non va inviato");
            Digita(ServerFinto.Codice);
            yield return Attendi(() => Testi().Contains("Informativa sulla privacy"));
            Premi("Accetto");
            yield return ProvaEInizia();

            _server.Guasto = true; // rete assente durante lo scenario
            Usa("Pulsante allarme");
            Usa("Estintore acqua");
            Usa("Estintore co2");
            yield return null;
            Premi("Alla base delle fiamme");
            Usa("Porta");
            StringAssert.Contains("Superato", Testi());
            yield return Attendi(() => _server.Respinte > 0);
            _server.Guasto = false;

            yield return Attendi(() => _server.Eventi.Any(e => (string)e["type"] == "scenario.ended"), 60);
            CollectionAssert.AreEqual(Enumerable.Range(1, 11), _server.Eventi.Select(e => (int)e["seq"]));
            CollectionAssert.AreEqual(new[]
            {
                "privacy.accepted", "scenario.started", "objective.completed", "choice.made", "error.committed",
                "choice.made", "objective.completed", "choice.made", "objective.completed", "objective.completed",
                "scenario.ended",
            }, _server.Eventi.Select(e => (string)e["type"]));

            // Dopo un riavvio la sessione è ancora lì e non serve un nuovo codice.
            Object.Destroy(ClientQuestZero.Istanza.gameObject);
            yield return null;
            yield return CaricaScena();
            StringAssert.Contains("Bentornato", Testi());
            Premi("Continua");
            StringAssert.Contains("Prova i comandi", Testi());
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
