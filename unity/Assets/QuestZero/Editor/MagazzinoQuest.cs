using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Object = UnityEngine.Object;

namespace QuestZero.Vr.EditorTools
{
    /// <summary>
    /// Porta il magazzino di Paola in incendio-magazzino.unity in versione leggera per il Quest: oggetti fermi uniti per
    /// zona e materiale, tinte unite in un solo materiale, luci precalcolate. Le scene di Paola si leggono e non si
    /// salvano mai. Si può rilanciare: rifà solo l'oggetto "Magazzino di Paola" e la cartella Generati.
    /// </summary>
    public static class MagazzinoQuest
    {
        const string Sorgente = "Assets/QuestZero/Scene/Magazzino_Rev07_VR_Prova.unity";
        const string Scena = "Assets/QuestZero/Scene/incendio-magazzino.unity";
        const string Cartella = "Assets/QuestZero/Generati/Magazzino";
        const string Nome = "Magazzino di Paola";
        const float Cella = 11.6f, Soppalco = 3.9f;

        static readonly Dictionary<Material, int> Tinte = new Dictionary<Material, int>();
        static Material _tinte, _scritte;
        static Mesh _cuboSmussato;

        [MenuItem("QuestZero/Magazzino/Aggiorna la versione per il Quest")]
        public static void Genera()
        {
            AssetDatabase.DeleteAsset(Cartella);
            Directory.CreateDirectory(Cartella);
            AssetDatabase.Refresh();
            Tinte.Clear();

            var scena = EditorSceneManager.OpenScene(Scena);
            var gestore = scena.GetRootGameObjects().Select(o => o.GetComponent<GestoreScenario>()).First(g => g != null);
            var ambiente = scena.GetRootGameObjects().First(o => o.name == "Ambiente").transform;
            var vecchio = ambiente.Find(Nome);
            if (vecchio != null) Object.DestroyImmediate(vecchio.gameObject);

            var sorgente = EditorSceneManager.OpenScene(Sorgente, OpenSceneMode.Additive);
            var prova = sorgente.GetRootGameObjects().Select(o => o.GetComponentInChildren<MagazzinoRev07VR>(true)).First(v => v != null);
            var magazzino = prova.ambiente;
            // Si sposta invece di copiare, così i riferimenti restano validi. La scena di Paola si chiude senza salvarla.
            SceneManager.MoveGameObjectToScene(magazzino, scena);
            magazzino.name = Nome;
            magazzino.transform.SetParent(ambiente, true);
            magazzino.SetActive(true);

            var vivo = Comportamento(magazzino, prova, gestore);
            SceneManager.SetActiveScene(scena);
            RenderSettings.skybox = prova.cieloMagazzino;
            RenderSettings.ambientMode = prova.modoAmbienteMagazzino;
            RenderSettings.ambientSkyColor = prova.cieloAmbienteMagazzino;
            RenderSettings.ambientEquatorColor = prova.equatoreMagazzino;
            RenderSettings.ambientGroundColor = prova.suoloMagazzino;
            RenderSettings.ambientIntensity = prova.intensitaMagazzino;
            EditorSceneManager.CloseScene(sorgente, true);

            _scritte = new Material(Shader.Find("QuestZero/Scritta 3D")) { mainTexture = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf").material.mainTexture };
            AssetDatabase.CreateAsset(_scritte, Cartella + "/Scritte.mat");
            Pulisci(magazzino.transform);
            Unisci(magazzino.transform, vivo);
            Luci(magazzino.transform);
            if (ambiente.Find("Magazzino/Muro nord") != null) SpostaGiocoProvvisorio(scena, ambiente);

            EditorSceneManager.MarkSceneDirty(scena);
            EditorSceneManager.SaveScene(scena);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Da riga di comando: genera e poi precalcola le luci.</summary>
        public static void GeneraEIllumina()
        {
            Genera();
            Illumina();
        }

        [MenuItem("QuestZero/Magazzino/Precalcola le luci")]
        public static void Illumina()
        {
            var scena = SceneManager.GetActiveScene();
            if (scena.path != Scena) scena = EditorSceneManager.OpenScene(Scena);
            var file = Cartella + "/Luci.lighting";
            var s = AssetDatabase.LoadAssetAtPath<LightingSettings>(file);
            if (s == null)
            {
                s = new LightingSettings();
                AssetDatabase.CreateAsset(s, file);
            }
            s.bakedGI = true;
            s.realtimeGI = false;
            s.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU;
            s.directionalityMode = LightmapsMode.NonDirectional;
            s.lightmapResolution = 9;
            s.lightmapPadding = 2;
            s.lightmapMaxSize = 2048;
            s.directSampleCount = 32;
            s.indirectSampleCount = 1024;
            s.environmentSampleCount = 256;
            s.maxBounces = 4;
            s.filteringMode = LightingSettings.FilterMode.Advanced;
            s.denoiserTypeDirect = s.denoiserTypeIndirect = s.denoiserTypeAO = LightingSettings.DenoiserType.OpenImage;
            s.ao = true;
            s.aoMaxDistance = 0.6f;
            EditorUtility.SetDirty(s);
            Lightmapping.lightingSettings = s;
            var inizio = DateTime.Now;
            var ok = Lightmapping.Bake();
            var mappe = LightmapSettings.lightmaps;
            Debug.Log($"Luci precalcolate: {ok}, {mappe.Length} mappe ({string.Join(", ", mappe.Select(m => m.lightmapColor.width))}), " +
                      $"{(DateTime.Now - inizio).TotalSeconds:0} s");
            EditorSceneManager.SaveScene(scena);
            AssetDatabase.SaveAssets();
            if (!ok && Application.isBatchMode) EditorApplication.Exit(1);
        }

        // --- Porte, schermi e montacarichi ---

        static AmbienteMagazzino Comportamento(GameObject magazzino, MagazzinoRev07VR v, GestoreScenario gestore)
        {
            var a = magazzino.AddComponent<AmbienteMagazzino>();
            var so = new SerializedObject(a);
            so.FindProperty("gestore").objectReferenceValue = gestore;
            so.ApplyModifiedPropertiesWithoutUndo();
            a.oggetti = v.oggetti.Select(o => new AmbienteMagazzino.Oggetto
            {
                nome = o.nome, sensori = o.sensori.Where(c => c != null).ToArray(), schermo = o.schermo, acceso = o.acceso, spento = o.spento,
                iniziale = o.iniziale, secondi = o.secondi,
                movimenti = (o.movimenti ?? Array.Empty<MagazzinoRev07Correzioni.Movimento>()).Where(m => m != null && m.parte != null)
                    .Select(m => new AmbienteMagazzino.Movimento
                    {
                        parte = m.parte, posizione = m.posizione, rotazione = m.rotazione, scala = m.scala,
                        chiusa = m.chiusa, aperta = m.aperta, rotChiusa = m.rotChiusa, rotAperta = m.rotAperta,
                        scalaChiusa = m.scalaChiusa, scalaAperta = m.scalaAperta,
                        lamella = m.lamella ? m.renderLamella : null, quotaCassonetto = m.quotaCassonetto, ingombro = m.controlloGiocatore,
                    }).ToArray(),
            }).ToArray();
            a.vano = v.vano;
            a.cabina = v.cabina;
            a.anteCabina = Ante(v.anteCabina);
            a.barrieraCabina = v.barrieraCabina;
            a.indicatoreCabina = v.indicatoreCabina;
            a.piani = v.piani.Select((p, i) => new AmbienteMagazzino.Piano
            {
                chiamata = p.chiamata, barriera = p.barriera, ante = Ante(p.ante), indicatore = p.indicatore,
                pulsanteInterno = v.pulsantiInterni[i], numero = i == 0 ? v.numero0 : v.numero1, quota = i == 0 ? 0 : v.quotaSuperiore,
            }).ToArray();
            // Le sedie non servono al percorso antincendio: i loro sensori sparirebbero nel nulla.
            foreach (var c in v.sedie.SelectMany(s => s.sensori).Where(c => c != null))
            {
                var x = c.GetComponent<XRSimpleInteractable>();
                if (x != null) Object.DestroyImmediate(x);
                if (c.isTrigger) Object.DestroyImmediate(c);
            }
            Debug.Log("Oggetti del magazzino: " + string.Join(", ", a.oggetti.Select(o => o.nome)));
            return a;
        }

        static AmbienteMagazzino.Anta[] Ante(MagazzinoRev07Collaudo.Anta[] a) =>
            a.Select(x => new AmbienteMagazzino.Anta { parte = x.parte, chiusa = x.chiusa, aperta = x.aperta }).ToArray();

        // --- Alleggerimento ---

        /// <summary>Toglie ciò che non si vede e le sigle della pianta, che servivano solo a costruire.</summary>
        static void Pulisci(Transform radice)
        {
            foreach (var r in radice.GetComponentsInChildren<MeshRenderer>(true).Where(r => !r.gameObject.activeInHierarchy).ToArray())
                if (r != null && r.GetComponent<TextMesh>() == null)
                {
                    Object.DestroyImmediate(r);
                }
            foreach (var t in radice.GetComponentsInChildren<TextMesh>(true))
            {
                var sigla = t.text.Trim() != "NASPO" && Regex.IsMatch(t.text.Trim(), @"^(\d{1,2}|[A-Z]{1,5}\.?\s?\d?)$") || !t.gameObject.activeInHierarchy;
                Debug.Log($"Testo {(sigla ? "tolto" : "tenuto")}: «{t.text}» in {AnalisiScena.Percorso(t.transform)}");
                var r = t.GetComponent<MeshRenderer>();
                if (!sigla)
                {
                    r.sharedMaterial = _scritte; // il materiale di base si vede attraverso i muri
                    continue;
                }
                Object.DestroyImmediate(t);
                Object.DestroyImmediate(r);
            }
        }

        sealed class Gruppo
        {
            public readonly List<Vector3> Vertici = new List<Vector3>(), Normali = new List<Vector3>();
            public readonly List<Vector2> Uv = new List<Vector2>();
            public readonly List<int> Indici = new List<int>();
        }

        static void Unisci(Transform radice, AmbienteMagazzino vivo)
        {
            var mobili = new HashSet<Transform>(vivo.oggetti.SelectMany(o => o.movimenti).Select(m => m.parte)
                .Concat(vivo.anteCabina.Select(x => x.parte)).Concat(vivo.piani.SelectMany(p => p.ante).Select(x => x.parte)).Append(vivo.cabina));
            // Questi cambiano materiale o si accendono da soli mentre si gioca: restano com'erano.
            var singoli = new HashSet<Renderer>(vivo.oggetti.Select(o => o.schermo).Concat(vivo.piani.Select(p => p.indicatore)).Append(vivo.indicatoreCabina)
                .Concat(vivo.oggetti.SelectMany(o => o.movimenti).Select(m => m.lamella)).Where(r => r != null));
            var disegni = radice.GetComponentsInChildren<MeshRenderer>(true)
                .Where(r => !singoli.Contains(r) && r.GetComponent<TextMesh>() == null && r.GetComponent<MeshFilter>()?.sharedMesh != null).ToArray();
            CreaTinte(disegni.SelectMany(r => r.sharedMaterials).Concat(singoli.SelectMany(r => r.sharedMaterials)));
            _cuboSmussato = CuboSmussato();

            var gruppi = new Dictionary<(Transform, Material, int), Gruppo>();
            foreach (var r in disegni)
            {
                if (!r.enabled) continue;
                var padre = r.transform;
                while (padre != null && padre != radice && !mobili.Contains(padre)) padre = padre.parent;
                var fermo = padre == null || padre == radice;
                Aggiungi(gruppi, r, fermo ? null : padre);
            }

            var statici = new GameObject("Uniti").transform;
            statici.SetParent(radice, false);
            var n = 0;
            foreach (var g in gruppi.OrderBy(g => g.Key.Item3))
            {
                var (padre, materiale, cella) = g.Key;
                var mesh = new Mesh { name = $"{(padre == null ? "Zona " + cella : padre.name)} {materiale.name}" };
                if (g.Value.Vertici.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(g.Value.Vertici);
                mesh.SetNormals(g.Value.Normali);
                mesh.SetUVs(0, g.Value.Uv);
                mesh.SetTriangles(g.Value.Indici, 0);
                mesh.RecalculateBounds();
                if (padre == null)
                {
                    UnwrapParam.SetDefaults(out var p);
                    p.packMargin = 0.006f;
                    if (!Unwrapping.GenerateSecondaryUVSet(mesh, p)) Debug.LogWarning("Senza coordinate per le luci: " + mesh.name);
                }
                mesh.Optimize();
                AssetDatabase.CreateAsset(mesh, $"{Cartella}/{n++:000}.asset");
                var o = new GameObject(mesh.name);
                o.transform.SetParent(padre == null ? statici : padre, false);
                o.AddComponent<MeshFilter>().sharedMesh = mesh;
                var d = o.AddComponent<MeshRenderer>();
                d.sharedMaterial = materiale;
                d.shadowCastingMode = padre == null ? ShadowCastingMode.On : ShadowCastingMode.Off;
                if (padre == null)
                    GameObjectUtility.SetStaticEditorFlags(o, StaticEditorFlags.ContributeGI | StaticEditorFlags.ReflectionProbeStatic);
            }
            foreach (var r in singoli.Where(r => r != null))
            {
                r.sharedMaterials = r.sharedMaterials.Select(m => m).ToArray();
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            foreach (var r in disegni)
            {
                var f = r.GetComponent<MeshFilter>();
                Object.DestroyImmediate(r);
                Object.DestroyImmediate(f);
            }
            Debug.Log($"Uniti {disegni.Length} oggetti in {gruppi.Count}, {gruppi.Sum(g => g.Value.Indici.Count / 3)} triangoli, {gruppi.Sum(g => g.Value.Vertici.Count)} vertici");
        }

        static void Aggiungi(Dictionary<(Transform, Material, int), Gruppo> gruppi, MeshRenderer r, Transform padre)
        {
            var mesh = r.GetComponent<MeshFilter>().sharedMesh;
            if (mesh.name == "Mesh_smusso" || mesh.name == "Cubo smussato") mesh = _cuboSmussato;
            var v = mesh.vertices;
            var nn = mesh.normals;
            var uv = mesh.uv;
            var m = (padre == null ? Matrix4x4.identity : padre.worldToLocalMatrix) * r.transform.localToWorldMatrix;
            var mn = m.inverse.transpose;
            var giro = m.determinant < 0;
            for (var s = 0; s < mesh.subMeshCount; s++)
            {
                var materiale = r.sharedMaterials[Mathf.Min(s, r.sharedMaterials.Length - 1)];
                if (materiale == null) continue;
                Vector2? tinta = null;
                if (Tinte.TryGetValue(materiale, out var indice))
                {
                    tinta = new Vector2((indice % 8 + 0.5f) / 8, (indice / 8 + 0.5f) / 8);
                    materiale = _tinte;
                }
                var t = mesh.GetTriangles(s);
                var mappa = new Dictionary<(int, int), int>();
                for (var i = 0; i < t.Length; i += 3)
                {
                    int a = t[i], b = giro ? t[i + 2] : t[i + 1], c = giro ? t[i + 1] : t[i + 2];
                    var cella = padre == null ? CellaDi((m.MultiplyPoint3x4(v[a]) + m.MultiplyPoint3x4(v[b]) + m.MultiplyPoint3x4(v[c])) / 3) : padre.GetInstanceID();
                    if (!gruppi.TryGetValue((padre, materiale, cella), out var g)) gruppi[(padre, materiale, cella)] = g = new Gruppo();
                    foreach (var k in new[] { a, b, c })
                    {
                        if (!mappa.TryGetValue((cella, k), out var nuovo))
                        {
                            mappa[(cella, k)] = nuovo = g.Vertici.Count;
                            g.Vertici.Add(m.MultiplyPoint3x4(v[k]));
                            g.Normali.Add(mn.MultiplyVector(nn[k]).normalized);
                            g.Uv.Add(tinta ?? (uv.Length > k ? Vector2.Scale(uv[k], r.sharedMaterials[0].mainTextureScale) + r.sharedMaterials[0].mainTextureOffset : Vector2.zero));
                        }
                        g.Indici.Add(nuovo);
                    }
                }
            }
        }

        static int CellaDi(Vector3 p)
        {
            var x = p.x < 0 ? 0 : p.x > 34.8f ? 4 : 1 + Mathf.Min(2, (int)(p.x / Cella));
            var z = p.z > 0 ? 0 : p.z < -34.8f ? 4 : 1 + Mathf.Min(2, (int)(-p.z / Cella));
            return (p.y > Soppalco ? 100 : 0) + z * 10 + x;
        }

        /// <summary>Le tinte senza immagine diventano quadratini di una sola tavolozza: un materiale invece di trenta.</summary>
        static void CreaTinte(IEnumerable<Material> materiali)
        {
            foreach (var m in materiali.Where(m => m != null).Distinct())
                if (m.shader.name == "Universal Render Pipeline/Lit" && m.mainTexture == null && !m.IsKeywordEnabled("_EMISSION") && Tinte.Count < 64)
                    Tinte[m] = Tinte.Count;
            const int lato = 64;
            var colore = new Color[lato * lato];
            var metallo = new Color[lato * lato];
            foreach (var t in Tinte)
                for (var y = 0; y < 8; y++)
                    for (var x = 0; x < 8; x++)
                    {
                        var i = (t.Value / 8 * 8 + y) * lato + t.Value % 8 * 8 + x;
                        colore[i] = t.Key.GetColor("_BaseColor");
                        var me = t.Key.GetFloat("_Metallic");
                        metallo[i] = new Color(me, me, me, t.Key.GetFloat("_Smoothness"));
                    }
            _tinte = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Tinte" };
            _tinte.SetTexture("_BaseMap", Immagine("Tinte", colore, lato, true));
            _tinte.SetTexture("_MetallicGlossMap", Immagine("Tinte metallo", metallo, lato, false));
            _tinte.EnableKeyword("_METALLICSPECGLOSSMAP");
            _tinte.SetFloat("_Smoothness", 1);
            AssetDatabase.CreateAsset(_tinte, Cartella + "/Tinte.mat");
        }

        static Texture2D Immagine(string nome, Color[] punti, int lato, bool colore)
        {
            var t = new Texture2D(lato, lato, TextureFormat.RGBA32, false);
            t.SetPixels(punti);
            var file = $"{Cartella}/{nome}.png";
            File.WriteAllBytes(file, t.EncodeToPNG());
            AssetDatabase.ImportAsset(file);
            var i = (TextureImporter)AssetImporter.GetAtPath(file);
            i.sRGBTexture = colore;
            i.mipmapEnabled = false;
            i.filterMode = FilterMode.Point;
            i.textureCompression = TextureImporterCompression.Uncompressed;
            i.wrapMode = TextureWrapMode.Clamp;
            i.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(file);
        }

        /// <summary>Stesso ingombro del cubo smussato di Paola, 44 triangoli invece di 588: lo smusso lo fanno le normali.</summary>
        static Mesh CuboSmussato()
        {
            const float l = 0.5f, d = 0.43f;
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var t = new List<int>();
            var facce = new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            // Un vertice per faccia e per angolo.
            int Indice(int faccia, Vector3 angolo)
            {
                var asse = faccia / 2;
                var j = 0;
                for (var k = 0; k < 3; k++)
                    if (k != asse) j = j * 2 + (angolo[k] > 0 ? 1 : 0);
                return faccia * 4 + j;
            }
            for (var f = 0; f < 6; f++)
                for (var j = 0; j < 4; j++)
                {
                    int asse = f / 2, a = asse == 0 ? 1 : 0, b = asse == 2 ? 1 : 2;
                    var p = facce[f] * l;
                    p[a] = (j & 2) != 0 ? d : -d;
                    p[b] = (j & 1) != 0 ? d : -d;
                    v.Add(p);
                    n.Add(facce[f]);
                }
            void Triangolo(int a, int b, int c)
            {
                var fuori = Vector3.Dot(Vector3.Cross(v[b] - v[a], v[c] - v[a]), v[a] + v[b] + v[c]) > 0;
                t.AddRange(fuori ? new[] { a, b, c } : new[] { a, c, b });
            }
            void Quadro(int a, int b, int c, int e) { Triangolo(a, b, c); Triangolo(a, c, e); }
            for (var f = 0; f < 6; f++) Quadro(f * 4, f * 4 + 1, f * 4 + 3, f * 4 + 2);
            for (var f = 0; f < 6; f++)
                for (var g = (f / 2 + 1) * 2; g < 6; g++)
                {
                    var asse = 3 - f / 2 - g / 2;
                    var a1 = facce[f] + facce[g];
                    var a2 = a1;
                    a1[asse] = 1;
                    a2[asse] = -1;
                    Quadro(Indice(f, a1), Indice(f, a2), Indice(g, a2), Indice(g, a1));
                }
            foreach (var x in new[] { 1, -1 })
                foreach (var y in new[] { 1, -1 })
                    foreach (var z in new[] { 1, -1 })
                    {
                        var a = new Vector3(x, y, z);
                        Triangolo(Indice(x > 0 ? 0 : 1, a), Indice(y > 0 ? 2 : 3, a), Indice(z > 0 ? 4 : 5, a));
                    }
            var m = new Mesh { name = "Cubo smussato leggero" };
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetTriangles(t, 0);
            return m;
        }

        // --- Luci ---

        static void Luci(Transform radice)
        {
            foreach (var l in radice.GetComponentsInChildren<Light>(true))
            {
                l.lightmapBakeType = LightmapBakeType.Baked;
                l.shadows = LightShadows.Soft;
                if (l.type == LightType.Directional) continue;
                // Le luci di Paola contano su un chiarore uniforme che dentro un edificio chiuso non esiste:
                // qui il chiarore nasce dai rimbalzi, quindi le lampade devono essere forti come quelle vere.
                var cabina = l.range < 4;
                l.intensity *= l.type == LightType.Spot ? 14 : cabina ? 1 : 3;
                l.range *= cabina ? 1 : 2;
                if (l.type == LightType.Spot)
                {
                    l.spotAngle = 140;
                    l.innerSpotAngle = 70;
                }
                l.shadowRadius = 0.4f;
            }
            // Punti di luce per ciò che si muove: porte, mani, estintori.
            var punti = new List<Vector3>();
            for (var x = 1.2f; x < 34.8f; x += 2.7f)
                for (var z = 1.2f; z < 34.8f; z += 2.7f)
                    foreach (var y in new[] { 0.4f, 1.8f, 4.6f, 6.2f }) punti.Add(new Vector3(x, y, -z));
            foreach (var x in new[] { -9f, -3f, 6f, 17f, 28f, 38f })
                foreach (var z in new[] { 7f, 2f, -10f, -20f, -30f, -38f })
                    if (x < 0 || x > 35 || z > 0 || z < -35)
                        foreach (var y in new[] { 0.5f, 3f }) punti.Add(new Vector3(x, y, z));
            var g = new GameObject("Punti di luce").AddComponent<LightProbeGroup>();
            g.transform.SetParent(radice, false);
            g.probePositions = punti.ToArray();
            var o = new GameObject("Riflessi");
            o.transform.SetParent(radice, false);
            o.transform.position = new Vector3(17.4f, 3, -14);
            var r = o.AddComponent<ReflectionProbe>();
            r.mode = ReflectionProbeMode.Baked;
            r.size = new Vector3(36, 18, 45);
            r.center = new Vector3(0, 0, -3);
            r.resolution = 128;
        }

        // --- Gioco provvisorio ---

        /// <summary>
        /// Finché non arrivano gli scenari nuovi, il percorso del quadro elettrico si gioca nel magazzino vero:
        /// quadro in QZ1, estintori in PE1, pulsante vicino a N1, uscita U3.
        /// </summary>
        static void SpostaGiocoProvvisorio(Scene scena, Transform ambiente)
        {
            var stanza = ambiente.Find("Magazzino");
            stanza.name = "Gioco";
            foreach (Transform t in stanza.Cast<Transform>().ToArray())
                if (t.name.StartsWith("Muro") || t.name == "Pavimento" || t.name == "Soffitto" || t.name == "Scaffale") Object.DestroyImmediate(t.gameObject);
            Object.DestroyImmediate(ambiente.Find("Luce").gameObject);
            foreach (var t in stanza.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);

            void Porta(Transform t, Vector3 vecchio, Vector3 nuovo, float gradi)
            {
                var giro = Quaternion.Euler(0, gradi, 0);
                t.SetPositionAndRotation(nuovo + giro * (t.position - vecchio), giro * t.rotation);
            }
            foreach (Transform t in stanza)
                if (t.name == "Quadro elettrico" || t.name == "Zona fumo denso" || t.name == "Linea gialla")
                    Porta(t, new Vector3(0, 0, 8), new Vector3(0.12f, 0, -28), -90);
                else if (t.name.StartsWith("Estintore") || t.name.StartsWith("Cartello"))
                    Porta(t, new Vector3(-6, 0, 1.6f), new Vector3(0.12f, 0, -10), 0);
                else if (t.name == "Allarme") Porta(t, new Vector3(6, 0, 0.5f), new Vector3(0.12f, 0, -16.5f), 180);
                else if (t.name == "Uscita") Porta(t, new Vector3(6, 0, -5), new Vector3(3.85f, 0, -34.6f), 90);
            Porta(ambiente.Find("Scelta getto"), new Vector3(0, 0, 8), new Vector3(0.12f, 0, -28), -90);
            stanza.GetComponentInChildren<ZonaPericolo>(true).gameObject.layer = 2; // non deve fermare i raggi delle mani
            var partenza = scena.GetRootGameObjects().First(o => o.name == "Partenza").transform;
            partenza.SetPositionAndRotation(new Vector3(3.85f, 0.03f, -21), Quaternion.Euler(0, 180, 0));
        }
    }
}
