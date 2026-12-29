#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Unity.Profiling;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace QuestZero.Vr.Tests
{
    /// <summary>
    /// Foto e costo di disegno dagli stessi punti, nella scena di Paola e in quella alleggerita, con la qualità del Quest.
    /// Si attiva con la variabile d'ambiente QZ_FOTO (cartella dove salvare).
    /// </summary>
    public class MisureTests
    {
        // Nome, dove sta la testa, dove guarda. Coordinate della pianta: x, quota, -d.
        static readonly (string, Vector3, Vector3)[] Viste =
        {
            ("partenza", new Vector3(11, 1.65f, -24), new Vector3(11, 1.5f, -14)),
            ("corsia-verso-sud", new Vector3(3.9f, 1.65f, -13.9f), new Vector3(3.9f, 1.3f, -34)),
            ("passaggio-pedonale", new Vector3(1.5f, 1.65f, -13.9f), new Vector3(33, 1.3f, -13.9f)),
            ("imballaggi", new Vector3(10.8f, 1.65f, -8.2f), new Vector3(9, 1f, -2)),
            ("ricarica", new Vector3(23.7f, 1.65f, -13f), new Vector3(23.7f, 1.2f, -2)),
            ("diagonale", new Vector3(33.8f, 1.65f, -14.2f), new Vector3(2, 1, -33)),
            ("montacarichi", new Vector3(32.2f, 1.65f, -8.5f), new Vector3(34, 1.2f, -5.5f)),
            ("ufficio", new Vector3(9, 5.73f, -4.8f), new Vector3(13, 5.1f, -1.5f)),
            ("soppalco", new Vector3(17, 5.73f, -11.2f), new Vector3(17, 1, -30)),
            ("piazzale", new Vector3(-7, 1.65f, 5), new Vector3(8, 2, -8)),
        };

        static readonly string Cartella = Environment.GetEnvironmentVariable("QZ_FOTO");

        [UnityTest]
        public IEnumerator PrimaEDopoLAlleggerimento()
        {
            if (string.IsNullOrEmpty(Cartella)) Assert.Ignore("Serve QZ_FOTO");
            LogAssert.ignoreFailingMessages = true;
            var qualita = QualitySettings.GetQualityLevel();
            QualitySettings.SetQualityLevel(Array.IndexOf(QualitySettings.names, "Mobile"), true);
            var s = new StringBuilder("scena;vista;disegni;cambi di materiale;triangoli\n");
            yield return Misura("prima", "Magazzino_Rev07_VR_Prova", s);
            yield return Misura("dopo", "incendio-magazzino", s);
            QualitySettings.SetQualityLevel(qualita, true);
            File.WriteAllText(Path.Combine(Cartella, "misure.csv"), s.ToString());
            TestContext.WriteLine(s);
        }

        static IEnumerator Misura(string nome, string scena, StringBuilder s)
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode($"Assets/QuestZero/Scene/{scena}.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            foreach (var o in SceneManager.GetActiveScene().GetRootGameObjects().Where(o => o.name == "Magazzino_Rev06" || o.name == "Ambiente"))
                o.SetActive(true);
            // Da sola la scena di Paola usa la luce della stanza d'ingresso: nel gioco la cambia il suo script.
            foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.enabled = false;
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) c.enabled = false;
            var camera = new GameObject("Misura").AddComponent<Camera>();
            camera.enabled = false;
            camera.fieldOfView = 90;
            camera.nearClipPlane = 0.05f;
            camera.clearFlags = CameraClearFlags.Skybox;
            var rt = new RenderTexture(1280, 960, 24);
            camera.targetTexture = rt;
            using var disegni = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            using var passi = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            using var triangoli = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            foreach (var (vista, da, a) in Viste)
            {
                camera.transform.SetPositionAndRotation(da, Quaternion.LookRotation(a - da));
                camera.Render();
                yield return null;
                camera.Render();
                yield return null;
                s.AppendLine($"{nome};{vista};{disegni.LastValue};{passi.LastValue};{triangoli.LastValue}");
                RenderTexture.active = rt;
                var t = new Texture2D(rt.width, rt.height);
                t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(Cartella, $"{vista}-{nome}.png"), t.EncodeToPNG());
                Object.Destroy(t);
            }
            camera.targetTexture = null;
        }
    }
}
#endif
