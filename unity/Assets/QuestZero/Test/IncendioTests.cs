#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using Object = UnityEngine.Object;

namespace QuestZero.Vr.Tests
{
    /// <summary>
    /// Estintori, naspo e fuoco dai prefab veri, senza scenario: la logica qui è finta (RF-2). Le foto finiscono in
    /// Temp/incendio, da guardare a occhio. Prima va lanciato QuestZero/Incendio/Crea materiali e prefab.
    /// </summary>
    public class IncendioTests
    {
        /// <summary>Fuoco semplice: il getto alla base lo abbassa, la CO2 lascia le braci.</summary>
        sealed class LogicaFinta : MonoBehaviour, ILogicaFuoco
        {
            public float Intensita { get; set; }
            public bool FuocoAcceso => Intensita > 0;
            public bool Braci { get; private set; }
            public bool Generalizzato => Intensita >= 1;
            public string Agente, Mira;
            public float Resta = 1;
            public int Fermate;

            public float Carica(string agente) => Resta;
            public float PortataMassima(string agente) => agente == "co2" ? 2 : agente == "naspo" ? 5 : 4;

            public void Eroga(string agente, string mira, float distanza, float secondi)
            {
                Agente = agente;
                Mira = mira;
                Resta -= secondi * 0.05f;
                if (mira != "base" || distanza > PortataMassima(agente)) return;
                var minimo = agente == "co2" ? 0.1f : 0;
                Intensita = Mathf.Max(minimo, Intensita - secondi * 0.3f);
                Braci = agente == "co2" && Intensita <= minimo;
            }

            public void FineErogazione() => Fermate++;
            public void NuovoEstintore(string agente) => Resta = 1;
            public event Action<string, bool> StatoCambiato { add { } remove { } }
        }

        GameObject _mondo;
        LogicaFinta _logica;
        XRInteractionManager _regista;
        Camera _camera;

        [SetUp]
        public void Prepara()
        {
            LogAssert.ignoreFailingMessages = true; // OpenXR senza visore
            // Le prove della partita lasciano aperte le loro scene, con un altro fuoco e altre mani.
            for (var i = 0; i < SceneManager.sceneCount; i++)
                foreach (var radice in SceneManager.GetSceneAt(i).GetRootGameObjects())
                    if (radice.GetComponent("PlaymodeTestsController") == null) Object.DestroyImmediate(radice);
            _mondo = new GameObject("Mondo");
            _logica = _mondo.AddComponent<LogicaFinta>();
            _regista = _mondo.AddComponent<XRInteractionManager>();
            var luce = new GameObject("Luce").AddComponent<Light>();
            luce.type = LightType.Directional;
            luce.transform.SetParent(_mondo.transform);
            luce.transform.rotation = Quaternion.Euler(50, 30, 0);
            var terra = GameObject.CreatePrimitive(PrimitiveType.Plane);
            terra.transform.SetParent(_mondo.transform);
            terra.transform.localScale = Vector3.one * 3;
            _camera = new GameObject("Camera", typeof(AudioListener)).AddComponent<Camera>();
            _camera.transform.SetParent(_mondo.transform);
            _camera.transform.position = new Vector3(2.2f, 1.7f, -0.8f);
            _camera.transform.LookAt(new Vector3(0, 0.7f, 2));
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(0.25f, 0.27f, 0.3f);
        }

        [TearDown]
        public void Pulisci()
        {
            // Ciò che è in mano sta fuori dalla gerarchia: senza questo resterebbe acceso nella prova dopo.
            foreach (var p in Object.FindObjectsByType<PresaVicina>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Object.DestroyImmediate(p.gameObject);
            foreach (var n in Object.FindObjectsByType<NuvolaPolvere>(FindObjectsSortMode.None))
                Object.DestroyImmediate(n.gameObject);
            Object.DestroyImmediate(_mondo);
        }

        GameObject Metti(string nome, Vector3 dove)
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/QuestZero/Incendio/Prefab/{nome}.prefab");
            Assert.IsNotNull(p, "Lanciare prima QuestZero/Incendio/Crea materiali e prefab");
            var o = Object.Instantiate(p, dove, Quaternion.identity, _mondo.transform);
            // Dopo altre prove può esserci un secondo regista: contano solo le mani di questa.
            foreach (var i in o.GetComponentsInChildren<XRBaseInteractable>(true)) i.interactionManager = _regista;
            return o;
        }

        XRDirectInteractor Mano(Vector3 dove)
        {
            var o = new GameObject("Mano");
            o.transform.SetParent(_mondo.transform);
            o.transform.position = dove;
            o.AddComponent<SphereCollider>().isTrigger = true;
            var mano = o.AddComponent<XRDirectInteractor>();
            mano.interactionManager = _regista;
            return mano;
        }

        void Prendi(XRBaseInputInteractor mano, XRBaseInteractable oggetto) =>
            _regista.SelectEnter((IXRSelectInteractor)mano, (IXRSelectInteractable)oggetto);

        static void Grilletto(XRGrabInteractable oggetto, bool premuto)
        {
            if (premuto) oggetto.activated.Invoke(new ActivateEventArgs());
            else oggetto.deactivated.Invoke(new DeactivateEventArgs());
        }

        IEnumerator Foto(string nome)
        {
            yield return null; // in batch WaitForEndOfFrame non arriva mai
            var t = new RenderTexture(1280, 720, 24);
            _camera.targetTexture = t;
            _camera.Render();
            RenderTexture.active = t;
            var foto = new Texture2D(t.width, t.height, TextureFormat.RGB24, false);
            foto.ReadPixels(new Rect(0, 0, t.width, t.height), 0, 0);
            RenderTexture.active = null;
            _camera.targetTexture = null;
            // Temp viene svuotata alla chiusura di Unity: QZ_FOTO la sostituisce.
            var cartella = Environment.GetEnvironmentVariable("QZ_FOTO") ?? "Temp/incendio";
            Directory.CreateDirectory(cartella);
            File.WriteAllBytes($"{cartella}/{nome}.png", foto.EncodeToPNG());
            Object.Destroy(foto);
            t.Release();
        }

        [UnityTest]
        public IEnumerator IlFuocoCresceESiSpegne()
        {
            var fuoco = Metti("Fuoco_Ciabatta", new Vector3(0, 0, 2)).GetComponent<FuocoVr>();
            foreach (var quanto in new[] { 0.2f, 0.6f, 1 })
            {
                _logica.Intensita = quanto;
                yield return new WaitForSeconds(3);
                Assert.AreEqual(quanto, fuoco.Intensita, 0.05f);
                yield return Foto("fuoco-" + quanto.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture));
            }
            _logica.Intensita = 0;
            yield return new WaitForSeconds(3);
            Assert.IsFalse(fuoco.Visibile);
        }

        [UnityTest]
        public IEnumerator SenzaTogliereLaSpinaNonEsceNiente([Values("Polvere", "CO2", "Schiuma")] string tipo)
        {
            _logica.Intensita = 0.5f;
            Metti("Fuoco_Ciabatta", new Vector3(0, 0, 2));
            var o = Metti("Estintore_" + tipo, Vector3.zero);
            var destra = Mano(new Vector3(0, 0.95f, tipo == "CO2" ? 0.6f : -0.5f));
            destra.transform.LookAt(new Vector3(0, 0.15f, 2));
            var presa = o.GetComponent<PresaVicina>();
            var estintore = o.GetComponent<EstintoreVr>();
            yield return null;
            Prendi(destra, presa);
            yield return null;
            Assert.IsTrue(estintore.InMano);
            Grilletto(presa, true);
            yield return new WaitForSeconds(0.3f);
            Assert.IsNull(_logica.Agente, "ha erogato con la spina inserita");
            Grilletto(presa, false);

            var sinistra = Mano(destra.transform.position);
            foreach (var p in o.GetComponentsInChildren<PresaFissa>())
                if (p.name == "Spina") Prendi(sinistra, p);
            yield return null;
            Assert.IsTrue(estintore.SpinaTolta);
            Grilletto(presa, true);
            yield return new WaitForSeconds(0.8f);
            yield return Foto("getto-" + tipo.ToLowerInvariant());
            Assert.AreEqual(tipo.ToLowerInvariant(), _logica.Agente);
            Assert.IsNotNull(_logica.Mira, "il getto non arriva al fuoco");
            _logica.Resta = 0;
            yield return null;
            yield return null;
            Assert.IsFalse(o.GetComponent<Erogatore>().StaErogando, "scarico ma eroga ancora");
            Assert.AreEqual(1, _logica.Fermate);
        }

        [UnityTest]
        public IEnumerator SoloLaPolvereAlzaUnaNuvolaCheSiDirada([Values("Polvere", "CO2", "Schiuma")] string tipo)
        {
            _logica.Intensita = 0.2f;
            Metti("Fuoco_Ciabatta", new Vector3(0, 0, 2));
            Metti("Fumo_Zona", Vector3.zero);
            _camera.tag = "MainCamera"; // senza giocatore la nebbia segue la camera
            _camera.transform.position = new Vector3(0.4f, 1.6f, -1);
            _camera.transform.LookAt(new Vector3(0, 0.6f, 2));
            var o = Metti("Estintore_" + tipo, Vector3.zero);
            var destra = Mano(new Vector3(0, 0.95f, tipo == "CO2" ? 0.6f : -0.5f));
            destra.transform.LookAt(new Vector3(0, 0.15f, 2));
            var presa = o.GetComponent<PresaVicina>();
            yield return null;
            Prendi(destra, presa);
            yield return new WaitForSeconds(0.3f); // arriva in mano: solo allora la spina è vicina
            foreach (var p in o.GetComponentsInChildren<PresaFissa>())
                if (p.name == "Spina") Prendi(Mano(destra.transform.position), p);
            yield return null;
            Grilletto(presa, true);
            yield return new WaitForSeconds(1.2f);
            if (tipo != "Polvere")
            {
                Assert.AreEqual(0, NuvolaPolvere.Quantita);
                yield break;
            }
            yield return Foto("nuvola-1-getto");
            Assert.Greater(NuvolaPolvere.Quantita, 0.9f);
            Assert.Greater(RenderSettings.fogDensity, 0.1f, "la vista non si riduce");
            Grilletto(presa, false);
            yield return new WaitForSeconds(3);
            yield return Foto("nuvola-2-dopo-3-s");
            yield return new WaitForSeconds(4);
            yield return Foto("nuvola-3-dopo-7-s");
            Assert.AreEqual(0, NuvolaPolvere.Quantita);
            Assert.Less(RenderSettings.fogDensity, 0.06f, "la polvere non si è diradata");
        }

        [UnityTest]
        public IEnumerator IlNaspoVuoleLaValvolaESiSrotola()
        {
            _logica.Intensita = 0.5f;
            Metti("Fuoco_Cartone", new Vector3(0, 0, 4));
            var o = Metti("Naspo", new Vector3(0, 1.2f, -3));
            o.transform.rotation = Quaternion.Euler(0, 180, 0);
            var naspo = o.GetComponent<NaspoVr>();
            var presa = o.GetComponentInChildren<PresaVicina>();
            var mano = Mano(presa.transform.position);
            yield return null;
            Prendi(mano, presa);
            for (var i = 0; i < 60; i++)
            {
                mano.transform.position = Vector3.MoveTowards(mano.transform.position, new Vector3(0.3f, 1.1f, 0), 0.08f);
                yield return null;
            }
            mano.transform.LookAt(new Vector3(0, 0.1f, 4));
            Assert.Greater(naspo.Srotolato, 2);
            Grilletto(presa, true);
            yield return new WaitForSeconds(0.2f);
            Assert.IsNull(_logica.Agente, "esce acqua con la valvola chiusa");
            foreach (var p in o.GetComponentsInChildren<PresaFissa>())
                if (p.name == "Valvola") Prendi(Mano(p.transform.position), p);
            yield return new WaitForSeconds(0.8f);
            _camera.transform.position = new Vector3(3.5f, 2, -2.5f);
            _camera.transform.LookAt(new Vector3(0, 0.7f, 1));
            yield return Foto("naspo");
            Assert.AreEqual("naspo", _logica.Agente);
        }
    }
}
#endif
