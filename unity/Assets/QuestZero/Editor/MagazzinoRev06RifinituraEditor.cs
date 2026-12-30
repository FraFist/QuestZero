// QuestZero - Fase 1: rifinitura visiva del blockout Rev06, solo Editor.
// Nessun collider, varco, misura di progetto o flusso di gioco viene modificato.
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class MagazzinoRev06RifinituraEditor
{
    const string ScenePath = "Assets/QuestZero/Scene/Magazzino_Rev06_Blockout.unity";
    const string Original = "Assets/QuestZero/Materiali/MagazzinoRev06_Blockout/";
    const string AssetParent = "Assets/QuestZero/Materiali";
    const string FolderName = "MagazzinoRev06_Rifinitura";
    const string Folder = AssetParent + "/" + FolderName;
    const string GroupName = "04_Dettagli_visivi_Fase1";
    const string UndoName = "Rifinitura visiva magazzino Rev06";

    static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();
    static readonly Dictionary<string, List<CombineInstance>> Batches = new Dictionary<string, List<CombineInstance>>();
    static Mesh cube;
    static Transform root;
    static int detailCount;

    [MenuItem("QuestZero/Magazzino/Rifinisci visivamente Rev06 - fase 1")]
    public static void Refine()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("QuestZero: interrompere Play prima della rifinitura.");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            EditorUtility.DisplayDialog("QuestZero", "Apri prima Magazzino_Rev06_Blockout dalla cartella Scene.", "OK");
            return;
        }

        GameObject warehouse = null;
        foreach (GameObject candidate in scene.GetRootGameObjects())
            if (candidate.name == "Magazzino_Rev06") warehouse = candidate;

        if (warehouse == null)
        {
            Debug.LogError("QuestZero: radice Magazzino_Rev06 non trovata.");
            return;
        }
        root = warehouse.transform;
        if (root.Find(GroupName) != null)
        {
            EditorUtility.DisplayDialog("QuestZero", "La fase 1 e' gia' presente. Nessun dettaglio duplicato.", "OK");
            return;
        }

        var racks = root.Find("00_Piano_terra/Scaffali_SA");
        if (racks == null)
        {
            Debug.LogError("QuestZero: struttura Rev06 non riconosciuta.");
            return;
        }
        MeshRenderer[] renderers = root.GetComponentsInChildren<MeshRenderer>(true);
        int cargoCount = 0;
        foreach (var renderer in renderers)
            if (renderer.transform.IsChildOf(racks) && renderer.name == "Carico") cargoCount++;

        if (cargoCount == 0)
        {
            Debug.LogError("QuestZero: carichi del blockout non trovati.");
            return;
        }
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null || !AssetDatabase.IsValidFolder(AssetParent))
        {
            Debug.LogError("QuestZero: shader URP Lit o cartella materiali non disponibile.");
            return;
        }
        if (!EditorUtility.DisplayDialog("QuestZero - Rifinitura fase 1",
            "Aggiungo cemento e asfalto con texture leggere, palette industriale, pallet, scatole, etichette e travi. " +
            "Il blockout e i suoi collider restano nella scena; i materiali originali non vengono sovrascritti. " +
            "Controlla il risultato e salva con Ctrl+S. Gli asset generati resteranno nel progetto anche dopo Undo.",
            "Rifinisci", "Annulla")) return;

        if (scene.isDirty && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder(AssetParent, FolderName);

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(UndoName);
        GameObject details = null;
        int changed = 0;
        int cargo = 0;
        int shelves = 0;
        try
        {
            EditorUtility.DisplayProgressBar("QuestZero", "Preparazione dei materiali", .15f);
            Mats.Clear();
            Batches.Clear();
            detailCount = 0;
            Palette(shader);
            var temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube = temp.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(temp);
            if (cube == null) throw new InvalidOperationException("Mesh cubo non disponibile.");

            details = new GameObject(GroupName);
            details.transform.SetParent(root, false);
            Undo.RegisterCreatedObjectUndo(details, UndoName);

            EditorUtility.DisplayProgressBar("QuestZero", "Rifinitura scaffali e carichi", .45f);
            foreach (MeshRenderer renderer in renderers)
            {
                if (renderer == null || renderer.sharedMaterial == null) continue;
                string path = AssetDatabase.GetAssetPath(renderer.sharedMaterial);
                if (!path.StartsWith(Original, StringComparison.Ordinal)) continue;
                string key = System.IO.Path.GetFileNameWithoutExtension(path);
                bool isRack = renderer.transform.IsChildOf(racks);
                Matrix4x4 toRoot = root.worldToLocalMatrix * renderer.transform.localToWorldMatrix;

                if (isRack && renderer.name == "Carico")
                {
                    if (!renderer.enabled) continue;
                    BuildCargo(toRoot, cargo);
                    Undo.RecordObject(renderer, UndoName);
                    renderer.enabled = false;  // solo rendering: il BoxCollider originale continua a funzionare
                    cargo++;
                    continue;
                }

                if (isRack && renderer.name == "Ripiano")
                {
                    key = "PianoScaffale";
                    BuildShelf(toRoot);
                    shelves++;
                }
                else if (renderer.name.StartsWith("Pavimento_", StringComparison.Ordinal))
                {
                    key = "Pavimento";
                }
                else if (isRack && renderer.name == "Montante")
                {
                    key = "MontanteScaffale";
                }
                // Tutti gli altri oggetti mantengono la loro distinzione cromatica.
                if (Mats.TryGetValue(key, out Material replacement))
                {
                    Undo.RecordObject(renderer, UndoName);
                    renderer.sharedMaterial = replacement;
                    changed++;
                }
            }

            EditorUtility.DisplayProgressBar("QuestZero", "Raggruppamento delle mesh per materiale", .80f);
            foreach (var batch in Batches)
            {
                if (batch.Value.Count == 0) continue;
                var mesh = new Mesh { name = "Dettagli_" + batch.Key, indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(batch.Value.ToArray(), true, true, false);
                mesh.RecalculateBounds();
                Mesh saved = SaveAsset(mesh, "Mesh_" + batch.Key + ".asset");
                var visual = new GameObject(batch.Key, typeof(MeshFilter), typeof(MeshRenderer));
                visual.transform.SetParent(details.transform, false);
                visual.GetComponent<MeshFilter>().sharedMesh = saved;
                visual.GetComponent<MeshRenderer>().sharedMaterial = Mats[batch.Key];
                // I dettagli sono esclusivamente visivi: niente nuovi collider.
            }
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            Undo.CollapseUndoOperations(undoGroup);
            Selection.activeGameObject = details;
            Debug.Log("QuestZero: rifinitura fase 1 pronta. " + changed + " renderizzatori aggiornati, " +
                cargo + " carichi, " + shelves + " ripiani, " + detailCount + " volumi visivi raggruppati in " +
                Batches.Count + " mesh. Collider originali invariati. Salva la scena dopo il controllo.");
        }
        catch (Exception ex)
        {
            Undo.RevertAllDownToGroup(undoGroup);
            Debug.LogError("QuestZero: rifinitura interrotta. Modifiche della scena annullate; " +
                "eventuali asset generati rimangono in " + Folder + ". " + ex);
        }
        finally
        {
            EditorUtility.ClearProgressBar();
            Batches.Clear();
            Mats.Clear();
            cube = null;
            root = null;
        }
    }

    static T SaveAsset<T>(T value, string filename) where T : Object
    {
        string path = Folder + "/" + filename;
        T existing = AssetDatabase.LoadAssetAtPath<T>(path);
        if (existing != null)
        {
            // Riutilizzo esclusivamente degli asset di questa rifinitura, con GUID stabile.
            EditorUtility.CopySerialized(value, existing);
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(value);
            return existing;
        }
        AssetDatabase.CreateAsset(value, path);
        return value;
    }

    static Color RGB(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);

    static Material Mat(Shader shader, string key, Color baseColor, float metal = 0f,
        float smooth = .18f, Texture2D texture = null, float tiling = 1f)
    {
        Material m = new Material(shader) { name = key };
        m.SetColor("_BaseColor", baseColor);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        if (texture != null)
        {
            m.SetTexture("_BaseMap", texture);
            m.SetTextureScale("_BaseMap", new Vector2(tiling, tiling));
        }
        Material saved = SaveAsset(m, key + ".mat");
        Mats[key] = saved;
        return saved;
    }

    static void Palette(Shader shader)
    {
        Texture2D concrete = Texture("Cemento_fine", 512, 0);
        Texture2D asphalt = Texture("Asfalto_fine", 256, 1);
        Texture2D wood = Texture("Legno_grana", 256, 2);
        Texture2D paper = Texture("Cartone_fibre", 256, 3);

        Mat(shader, "Pavimento", RGB(160,161,159), 0,.22f, concrete,9);
        Mat(shader, "Cemento", RGB(169,171,168), 0,.16f);
        Mat(shader, "Asfalto", RGB(104,108,111), 0,.12f, asphalt,13);
        Mat(shader, "Facciata", RGB(185,190,192), 0,.18f);
        Mat(shader, "Interni", RGB(221,220,211), 0,.17f);
        Mat(shader, "Acciaio", RGB(103,117,129), .24f,.28f);
        Mat(shader, "Verde", RGB(36,116,76), 0,.18f);
        Mat(shader, "Giallo", RGB(239,185,26), 0,.22f);
        Mat(shader, "Rosso", RGB(184,40,36), 0,.23f);
        Mat(shader, "Blu", RGB(43,76,108), .13f,.24f);
        Mat(shader, "Bianco", RGB(231,233,226), 0,.15f);
        Mat(shader, "Imballi", RGB(173,125,78), 0,.11f,paper);
        Mat(shader, "Legno", RGB(162,122,78), 0,.18f,wood);
        Mat(shader, "MontanteScaffale", RGB(40,79,119), .17f,.25f);
        Mat(shader, "PianoScaffale", RGB(114,125,131), .18f,.24f);
        Mat(shader, "TraveArancione", RGB(208,100,30), .10f,.25f);
        Mat(shader, "PalletLegno", RGB(148,105,63), 0,.17f,wood);
        Mat(shader, "CartoneA", RGB(185,140,93), 0,.11f,paper);
        Mat(shader, "CartoneB", RGB(165,120,75), 0,.11f,paper);
        Mat(shader, "CartoneC", RGB(203,158,108), 0,.11f,paper);
        Mat(shader, "Nastro", RGB(126,91,55), 0,.29f);
        Mat(shader, "Etichetta", RGB(235,231,211), 0,.12f);
        Mat(shader, "Codice", RGB(48,49,45), 0,.10f);
    }

    // Albedo tileable deterministica: variazioni a basso contrasto, niente pixel bianchi isolati.
    // Nessuna risorsa esterna o download. Mipmap incluse per ridurre aliasing in VR.
    static Texture2D Texture(string name, int size, int kind)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, true, false)
        {
            name = name, wrapMode = TextureWrapMode.Repeat,
            filterMode = FilterMode.Trilinear, anisoLevel = 4
        };
        var pixels = new Color32[size * size];
        float offset = kind * 12.73f + 3.17f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float u = (float)x / size, v = (float)y / size;
            float broad = TileNoise(u,v,kind == 2 ? 3f : 5f, kind == 2 ? 36f : 5f,offset);
            float fine = TileNoise(u,v,kind == 2 ? 5f : 49f,kind == 2 ? 72f : 49f,offset + 8.19f);
            float value = .92f + (broad - .5f) * .11f + (fine - .5f) * .045f;
            if (kind == 1) value = .90f + (broad-.5f)*.10f + (fine-.5f)*.075f;
            if (kind == 2) value = .91f + (broad-.5f)*.17f + (fine-.5f)*.07f;
            if (kind == 3) value = .96f + (broad-.5f)*.06f + (fine-.5f)*.035f;
            if (kind == 0)
            {
                float edge = Mathf.Min(Mathf.Min(u,1-u),Mathf.Min(v,1-v));
                value -= .075f * (1f - Mathf.SmoothStep(0f,1f,edge/.004f));
            }
            byte c = (byte)Mathf.RoundToInt(Mathf.Clamp01(value)*255f);
            pixels[y*size+x] = new Color32(c,c,c,255);
        }
        tex.SetPixels32(pixels);
        tex.Apply(true,false);
        return SaveAsset(tex,"Texture_" + name + ".asset");
    }

    static float TileNoise(float u, float v, float sx, float sy, float f)
    {
        float a = Mathf.PerlinNoise(f + u*sx, f + v*sy);
        float b = Mathf.PerlinNoise(f + (u-1)*sx, f + v*sy);
        float c = Mathf.PerlinNoise(f + u*sx, f + (v-1)*sy);
        float d = Mathf.PerlinNoise(f + (u-1)*sx, f + (v-1)*sy);
        return Mathf.Lerp(Mathf.Lerp(a,b,u), Mathf.Lerp(c,d,u),v);
    }

    // Aggiunge un parallelepipedo in coordinate normalizzate del volume originale.
    // Le mesh risultanti sono raggruppate sotto la radice del magazzino.
    static void Box(string key, Matrix4x4 parent, Vector3 center, Vector3 size)
    {
        if (!Batches.TryGetValue(key, out var list))
        {
            list = new List<CombineInstance>();
            Batches.Add(key,list);
        }
        list.Add(new CombineInstance
        {
            mesh = cube, subMeshIndex = 0,
            transform = parent * Matrix4x4.TRS(center, Quaternion.identity, size)
        });
        detailCount++;
    }

    static void BuildShelf(Matrix4x4 m)
    {
        // Le due travi longitudinali rendono finalmente distinguibili scaffali e segnaletica.
        foreach (float sign in new[] {-1f,1f})
        {
            Box("TraveArancione",m,new Vector3(sign*.502f,0f,0f),new Vector3(.012f,.99f,.999f));
        }
    }

    static void BuildCargo(Matrix4x4 m, int index)
    {
        // Pallet sotto quattro colli separati, tutto entro l'ingombro del vecchio carico.
        foreach (float x in new[] {-.37f,0f,.37f})
            Box("PalletLegno",m,new Vector3(x,-.455f,0),new Vector3(.13f,.09f,.985f));
        for (int i=0;i<5;i++)
            Box("PalletLegno",m,new Vector3(0,-.375f,-.4f+i*.2f),new Vector3(.99f,.07f,.16f));

        string[] carton = { "CartoneA","CartoneB","CartoneC" };
        for (int ix=0;ix<2;ix++)
        for (int iz=0;iz<2;iz++)
        {
            float x = ix == 0 ? -.252f : .252f;
            float z = iz == 0 ? -.252f : .252f;
            float sx = .488f, sz = .488f;
            Box(carton[(index+ix+iz*2)%carton.Length],m,new Vector3(x,.08f,z),new Vector3(sx,.84f,sz));
            Box("Nastro",m,new Vector3(x,.503f,z),new Vector3(.038f,.005f,sz*.97f));

            // Etichette sulle facce a vista verso le corsie, con un piccolo motivo a barre.
            float side = ix == 0 ? -1f : 1f;
            float labelX = x + side*(sx*.5f+.0015f);
            float labelZ = z+.09f;
            Box("Etichetta",m,new Vector3(labelX,.15f,labelZ),new Vector3(.0025f,.14f,.105f));
            for (int bar=0;bar<5;bar++)
            {
                float p = labelZ-.035f+bar*.015f;
                Box("Codice",m,new Vector3(labelX+side*.002f,.136f,p),
                    new Vector3(.0015f,.066f,bar%2==0?.006f:.003f));
            }
        }
    }
}
