using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;
using Object = UnityEngine.Object;

namespace QuestZero.Vr.EditorTools
{
    /// <summary>Costruisce nella scena ciò che si vede solo nella partita guidata (RF-48).</summary>
    public static class GuidaEditor
    {
        const string Cartella = "Assets/QuestZero/Generati/Guida";
        static readonly Color Azzurro = new Color(0.2f, 0.8f, 1);

        /// <summary>Rifà solo la guida nella scena già pronta: niente luci da ricalcolare.</summary>
        [MenuItem("QuestZero/Magazzino/Rifai solo la guida")]
        public static void Rifai()
        {
            var scena = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/QuestZero/Scene/incendio-magazzino.unity");
            var vecchia = Object.FindFirstObjectByType<GuidaScena>(FindObjectsInactive.Include);
            var gioco = vecchia.transform.parent;
            Object.DestroyImmediate(vecchia.gameObject);
            Crea(gioco, Object.FindFirstObjectByType<RegiaMagazzino>(FindObjectsInactive.Include), gioco.GetComponentInChildren<PercorsiFuga>(true),
                gioco.GetComponentInChildren<Collega>(true), gioco.GetComponentsInChildren<PericoloGiro>(true));
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scena);
            AssetDatabase.SaveAssets();
            Debug.Log("Guida rifatta");
        }

        public static void Crea(Transform gioco, RegiaMagazzino regia, PercorsiFuga percorsi, Collega collega, PericoloGiro[] pericoli)
        {
            Directory.CreateDirectory(Cartella);
            var o = MontaggioQuest.Figlio(gioco, "Guida");
            var g = o.gameObject.AddComponent<GuidaScena>();
            IncendioEditor.Imposta(g, "regia", regia);
            IncendioEditor.Imposta(g, "percorsi", percorsi);
            IncendioEditor.Imposta(g, "esodo", gioco.GetComponentInChildren<FrecceEsodo>(true));
            IncendioEditor.Imposta(g, "collega", collega);
            IncendioEditor.Imposta(g, "telefono", gioco.GetComponentInChildren<Telefono>(true));
            IncendioEditor.Imposta(g, "raccolta", gioco.GetComponentInChildren<PuntoRaccolta>(true));
            IncendioEditor.Imposta(g, "tabellone", gioco.GetComponentInChildren<Tabellone>(true));
            IncendioEditor.Imposta(g, "pericoli", pericoli);
            IncendioEditor.Imposta(g, "contorno", Contorno());

            // Cartello: testo grande, il perché sotto, in fondo dov'è.
            var tela = Tela(o, "Cartello", new Vector2(720, 400));
            var sfondo = tela.gameObject.AddComponent<Image>();
            sfondo.raycastTarget = false;
            var bordo = MontaggioQuest.Riquadro(tela, "Bordo", new Rect(0, 0, 720, 10)).gameObject.AddComponent<Image>();
            bordo.color = Azzurro;
            bordo.raycastTarget = false;
            var testo = MontaggioQuest.Etichetta(tela, "Testo", new Rect(30, 28, 660, 150), 50);
            testo.fontStyle = FontStyles.Bold;
            var perche = MontaggioQuest.Etichetta(tela, "Perché", new Rect(30, 186, 660, 130), 36);
            var comando = MontaggioQuest.Etichetta(tela, "Dove", new Rect(30, 326, 660, 60), 30);
            comando.color = Azzurro;
            IncendioEditor.Imposta(g, "cartello", tela);
            IncendioEditor.Imposta(g, "sfondo", sfondo);
            IncendioEditor.Imposta(g, "testo", testo);
            IncendioEditor.Imposta(g, "perche", perche);
            IncendioEditor.Imposta(g, "comando", comando);

            var polso = Tela(o, "Pulsante sul polso", new Vector2(300, 84));
            polso.localScale = Vector3.one * 0.0006f;
            polso.gameObject.AddComponent<TrackedDeviceGraphicRaycaster>();
            IncendioEditor.Imposta(g, "polso", polso);
            IncendioEditor.Imposta(g, "pulsante", MontaggioQuest.Tasto(polso, "Fallo per me", new Rect(0, 0, 300, 84), new Color(0.05f, 0.42f, 0.62f), 38));

            var accesa = MontaggioQuest.Materiale("Guida accesa", Azzurro, 1.6f);
            var frecce = new Transform[24];
            var padre = MontaggioQuest.Figlio(o, "Frecce della guida");
            for (var i = 0; i < frecce.Length; i++)
            {
                frecce[i] = MontaggioQuest.Figlio(padre, "Freccia");
                foreach (var lato in new[] { -1, 1 })
                    MontaggioQuest.Forma(frecce[i], PrimitiveType.Cube, new Vector3(lato * 0.11f, 0, 0), new Vector3(0.09f, 0.008f, 0.36f), "Guida accesa", Azzurro, 1.6f)
                        .localRotation = Quaternion.Euler(0, -lato * 45, 0);
                frecce[i].gameObject.SetActive(false);
            }
            IncendioEditor.Imposta(g, "frecce", frecce);

            var cerchio = MontaggioQuest.Figlio(o, "Cerchio della guida");
            cerchio.gameObject.AddComponent<MeshFilter>().sharedMesh = Anello(0.47f, 0.55f);
            cerchio.gameObject.AddComponent<MeshRenderer>().sharedMaterial = accesa;
            IncendioEditor.Imposta(g, "cerchio", cerchio);

            var mano = Mano(collega);
            foreach (var lato in new[] { "manoD", "manoS" })
            {
                var m = MontaggioQuest.Figlio(o, lato == "manoD" ? "Mano destra della guida" : "Mano sinistra della guida");
                m.gameObject.AddComponent<MeshFilter>().sharedMesh = mano;
                m.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Trasparente();
                if (lato == "manoS") m.localScale = new Vector3(-1, 1, 1);
                m.gameObject.SetActive(false);
                IncendioEditor.Imposta(g, lato, m);
            }
            foreach (var x in new[] { tela, polso, cerchio }) x.gameObject.SetActive(false);
        }

        static RectTransform Tela(Transform padre, string nome, Vector2 misure)
        {
            var t = new GameObject(nome, typeof(RectTransform)).AddComponent<Canvas>();
            t.renderMode = RenderMode.WorldSpace;
            var r = (RectTransform)t.transform;
            r.SetParent(padre, false);
            r.sizeDelta = misure;
            r.localScale = Vector3.one * 0.00085f;
            return r;
        }

        static T Salva<T>(T cosa, string nome) where T : Object
        {
            var file = $"{Cartella}/{nome}";
            AssetDatabase.DeleteAsset(file);
            AssetDatabase.CreateAsset(cosa, file);
            return cosa;
        }

        static Material Contorno() => Salva(new Material(AssetDatabase.LoadAssetAtPath<Shader>("Assets/QuestZero/Shader/Contorno.shader")), "Contorno.mat");

        static Material Trasparente()
        {
            var file = Cartella + "/Mano.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(file);
            if (m != null) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetFloat("_Surface", 1);
            m.SetFloat("_Cull", 0);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 1); // una mano sola, senza vedere le dita attraverso il palmo
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            m.SetColor("_BaseColor", new Color(0.55f, 0.9f, 1, 0.55f));
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", Azzurro * 0.35f);
            return Salva(m, "Mano.mat");
        }

        static Mesh Anello(float dentro, float fuori)
        {
            const int n = 48;
            var v = new List<Vector3>();
            var t = new List<int>();
            for (var i = 0; i < n; i++)
            {
                var a = i * Mathf.PI * 2 / n;
                var d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                v.Add(d * dentro);
                v.Add(d * fuori);
                int x = i * 2, y = (i + 1) % n * 2;
                t.AddRange(new[] { x, x + 1, y, y, x + 1, y + 1 });
            }
            var m = new Mesh { name = "Cerchio" };
            m.SetVertices(v);
            m.SetNormals(v.Select(_ => Vector3.up).ToList());
            m.SetTriangles(t, 0);
            return Salva(m, "Cerchio.asset");
        }

        /// <summary>La mano destra del collega, staccata dal polso: dita lungo +Z, palmo in giù.</summary>
        static Mesh Mano(Collega collega)
        {
            var a = collega.GetComponentInChildren<Animator>();
            var polso = a.GetBoneTransform(HumanBodyBones.RightHand);
            var pelle = collega.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name.EndsWith("LOD0"));
            var ossa = pelle.bones.Select(b => b == polso || b.IsChildOf(polso)).ToArray();
            var pesi = pelle.sharedMesh.boneWeights;
            var figura = new Mesh();
            pelle.BakeMesh(figura, true);
            Vector3 Dito(HumanBodyBones b) => a.GetBoneTransform(b) != null ? a.GetBoneTransform(b).position : polso.position;
            var avanti = (Dito(HumanBodyBones.RightMiddleProximal) - polso.position).normalized;
            if (avanti == Vector3.zero) avanti = (polso.position - a.GetBoneTransform(HumanBodyBones.RightLowerArm).position).normalized;
            // Mano destra con il palmo in giù: il pollice sta a sinistra.
            var pollice = Vector3.ProjectOnPlane(Dito(HumanBodyBones.RightThumbIntermediate) - polso.position, avanti).normalized;
            if (pollice == Vector3.zero) pollice = Vector3.left;
            var giro = Quaternion.Inverse(Quaternion.LookRotation(avanti, Vector3.Cross(pollice, avanti)));
            var v = figura.vertices.Select(p => giro * (pelle.transform.TransformPoint(p) - polso.position)).ToArray();
            var n = figura.normals.Select(p => giro * pelle.transform.TransformDirection(p)).ToArray();
            var nuovi = new Dictionary<int, int>();
            var vv = new List<Vector3>();
            var nn = new List<Vector3>();
            var tt = new List<int>();
            var tri = figura.triangles;
            for (var i = 0; i < tri.Length; i += 3)
            {
                if (!Enumerable.Range(0, 3).All(k => ossa[pesi[tri[i + k]].boneIndex0])) continue;
                for (var k = 0; k < 3; k++)
                {
                    if (!nuovi.TryGetValue(tri[i + k], out var x))
                    {
                        nuovi[tri[i + k]] = x = vv.Count;
                        vv.Add(v[tri[i + k]]);
                        nn.Add(n[tri[i + k]]);
                    }
                    tt.Add(x);
                }
            }
            var m = new Mesh { name = "Mano" };
            m.SetVertices(vv);
            m.SetNormals(nn);
            m.SetTriangles(tt, 0);
            Debug.Log($"Mano della guida: {tt.Count / 3} triangoli, {m.bounds.size}");
            return Salva(m, "Mano.asset");
        }
    }
}
