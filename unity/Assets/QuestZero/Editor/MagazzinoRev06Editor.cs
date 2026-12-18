// QuestZero - Blockout Rev.06 (Editor only). No existing scene or runtime logic is modified.
// Metric convention: x east, d south, y elevation. Unity position (x, y, -d).
using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class MagazzinoRev06Editor
{
    const string ScenePath = "Assets/QuestZero/Scene/Magazzino_Rev06_Blockout.unity";
    const string MaterialFolder = "Assets/QuestZero/Materiali/MagazzinoRev06_Blockout";
    const float UpperY = 4.08f;
    const float Height = 8.50f;
    static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();
    static int boxes;

    [MenuItem("QuestZero/Magazzino/Genera blockout Rev06")]
    public static void Generate()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("QuestZero: interrompere Play prima della generazione.");
            return;
        }
        if (File.Exists(ScenePath) || AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
        {
            EditorUtility.DisplayDialog("QuestZero", "La scena di lavoro esiste già. Aprila dal Project; nessun file è stato sovrascritto.", "OK");
            return;
        }
        if (!AssetDatabase.IsValidFolder("Assets/QuestZero/Scene") ||
            !AssetDatabase.IsValidFolder("Assets/QuestZero/Materiali"))
        {
            Debug.LogError("QuestZero: struttura del progetto non riconosciuta.");
            return;
        }
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        if (shader == null) { Debug.LogError("Nessuno shader compatibile trovato."); return; }
        if (!EditorUtility.DisplayDialog("QuestZero - Blockout", "Creare una scena separata di lavoro? La scena incendio-magazzino e gli script esistenti non vengono modificati. La nuova scena non viene inserita nella build.", "Genera", "Annulla")) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Materials.Clear();
        boxes = 0;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        if (!AssetDatabase.IsValidFolder(MaterialFolder))
            AssetDatabase.CreateFolder("Assets/QuestZero/Materiali", "MagazzinoRev06_Blockout");
        Palette(shader);
        var root = Group("Magazzino_Rev06", null);
        Ground(root);
        Upper(root);
        Yard(root);
        Lighting(root);
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene, ScenePath))
        {
            Debug.LogError("QuestZero: il salvataggio della scena non è riuscito.");
            return;
        }
        Selection.activeGameObject = root.gameObject;
        var view = SceneView.lastActiveSceneView;
        if (view != null) view.FrameSelected();
        Debug.Log("QuestZero: blockout Rev06 creato (" + boxes + " volumi). Scena di lavoro separata, non registrata per Play. Controllare dimensioni, collisioni e passaggi.");
    }

    static void Palette(Shader shader)
    {
        MakeMaterial(shader, "Cemento", new Color(.48f, .49f, .50f));
        MakeMaterial(shader, "Facciata", new Color(.78f, .81f, .82f));
        MakeMaterial(shader, "Interni", new Color(.88f, .88f, .84f));
        MakeMaterial(shader, "Acciaio", new Color(.32f, .37f, .40f));
        MakeMaterial(shader, "Verde", new Color(.17f, .47f, .31f));
        MakeMaterial(shader, "Giallo", new Color(.95f, .70f, .08f));
        MakeMaterial(shader, "Rosso", new Color(.70f, .14f, .10f));
        MakeMaterial(shader, "Blu", new Color(.12f, .28f, .49f));
        MakeMaterial(shader, "Imballi", new Color(.68f, .47f, .25f));
        MakeMaterial(shader, "Asfalto", new Color(.24f, .25f, .27f));
        MakeMaterial(shader, "Legno", new Color(.71f, .61f, .46f));
        MakeMaterial(shader, "Bianco", new Color(.95f, .95f, .93f));
    }

    static void MakeMaterial(Shader shader, string key, Color color)
    {
        string path = MaterialFolder + "/" + key + ".mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) { Materials.Add(key, existing); return; }
        var mat = new Material(shader);
        mat.color = color;
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", .20f);
        AssetDatabase.CreateAsset(mat, path);
        Materials.Add(key, mat);
    }

    static Transform Group(string name, Transform parent)
    {
        var g = new GameObject(name);
        if (parent != null) g.transform.SetParent(parent, false);
        return g.transform;
    }

    // x,d = north-west corner, y = bottom, all sizes in metres.
    static GameObject Box(Transform parent, string name, float x, float d, float w, float depth, float y, float h, string mat, bool collider = true)
    {
        if (w <= 0f || depth <= 0f || h <= 0f) throw new ArgumentException("Dimensione non positiva: " + name);
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.localPosition = new Vector3(x + w * .5f, y + h * .5f, -(d + depth * .5f));
        g.transform.localScale = new Vector3(w, h, depth);
        g.GetComponent<MeshRenderer>().sharedMaterial = Materials[mat];
        if (!collider) UnityEngine.Object.DestroyImmediate(g.GetComponent<BoxCollider>());
        boxes++;
        return g;
    }

    static void Slab(Transform p, string name, float x, float d, float w, float depth, float top, float thickness, string mat = "Cemento")
    {
        Box(p, name, x, d, w, depth, top-thickness, thickness, mat);
    }

    static void Mark(Transform p, string name, float x, float d, float w, float depth, string mat, float y = .008f)
    {
        Box(p, name, x, d, w, depth, y, .006f, mat, false);
    }

    static void Wall(Transform p, string name, float x, float d, float w, float depth, float y, float h, string mat = "Facciata")
    {
        Box(p, name, x, d, w, depth, y, h, mat);
    }

    static void Ground(Transform root)
    {
        var ground = Group("00_Piano_terra", root);
        Slab(ground, "Pavimento_34.80x34.80", 0, 0, 34.8f, 34.8f, 0, .20f);
        var walls = Group("Perimetro_e_varchi", ground);
        int k = 0;
        Wall(walls, "Parete_" + (++k), -0.06f, 0f, 0.12f, 13f, 0f, 8.5f);
        Wall(walls, "Parete_" + (++k), -0.06f, 14.8f, 0.12f, 20f, 0f, 8.5f);
        Wall(walls, "Architrave_" + (++k), -0.06f, 13f, 0.12f, 1.8f, 2.4f, 6.1f);
        Wall(walls, "Parete_" + (++k), 34.74f, 0f, 0.12f, 13f, 0f, 8.5f);
        Wall(walls, "Parete_" + (++k), 34.74f, 14.8f, 0.12f, 20f, 0f, 8.5f);
        Wall(walls, "Architrave_" + (++k), 34.74f, 13f, 0.12f, 1.8f, 2.4f, 6.1f);
        Wall(walls, "Parete_" + (++k), 0f, 0f, 10f, 0.12f, 0f, 8.5f);
        Wall(walls, "Parete_" + (++k), 11.6f, 0f, 6.45f, 0.12f, 0f, 8.5f);
        Wall(walls, "Parete_" + (++k), 19.65f, 0f, 7.35f, 0.12f, 0f, 8.5f);
        Wall(walls, "Parete_" + (++k), 28.6f, 0f, 6.2f, 0.12f, 0f, 8.5f);
        Wall(walls, "Parete_" + (++k), 0f, 34.7f, 3f, 0.12f, 0f, 8.5f);
        Wall(walls, "Parete_" + (++k), 4.7f, 34.7f, 16.8f, 0.12f, 0f, 8.5f);
        Wall(walls, "Parete_" + (++k), 26f, 34.7f, 4.5f, 0.12f, 0f, 8.5f);
        Wall(walls, "Parete_" + (++k), 32.2f, 34.7f, 2.6f, 0.12f, 0f, 8.5f);
        Wall(walls, "Architrave_" + (++k), 10f, 0f, 1.6f, 0.12f, 2.4f, 6.1f);
        Wall(walls, "Architrave_" + (++k), 18.05f, 0f, 1.6f, 0.12f, 2.4f, 6.1f);
        Wall(walls, "Architrave_" + (++k), 27f, 0f, 1.6f, 0.12f, 2.4f, 6.1f);
        Wall(walls, "Architrave_" + (++k), 3f, 34.7f, 1.7f, 0.12f, 2.4f, 6.1f);
        Wall(walls, "Architrave_" + (++k), 21.5f, 34.7f, 4.5f, 0.12f, 3.8f, 4.7f);
        Wall(walls, "Architrave_" + (++k), 30.5f, 34.7f, 1.7f, 0.12f, 2.4f, 6.1f);
        walls = Group("Divisori", ground);
        Wall(walls, "Parete_" + (++k), 4f, 0f, 0.12f, 9f, 0f, 3.43f);
        Wall(walls, "Parete_" + (++k), 6f, 0f, 0.12f, 9f, 0f, 3.43f);
        Wall(walls, "Parete_" + (++k), 17.5f, 0f, 0.12f, 9f, 0f, 3.43f);
        Wall(walls, "Parete_" + (++k), 0f, 9f, 1.2f, 0.12f, 0f, 3.43f);
        Wall(walls, "Parete_" + (++k), 2.8f, 9f, 1.2f, 0.12f, 0f, 3.43f);
        Wall(walls, "Parete_" + (++k), 6f, 9f, 4f, 0.12f, 0f, 3.43f);
        Wall(walls, "Parete_" + (++k), 11.6f, 9f, 6f, 0.12f, 0f, 3.43f);
        Wall(walls, "Parete_" + (++k), 29.5f, 0f, 0.12f, 7f, 0f, 3.43f);
        Wall(walls, "Parete_" + (++k), 17.5f, 7f, 4f, 0.12f, 0f, 3.43f);
        Wall(walls, "Parete_" + (++k), 26f, 7f, 3.6f, 0.12f, 0f, 3.43f);
        var posts = Group("Appoggi_ipotetici", ground);
        Box(posts, "P01", 0.2f, 12f, 0.4f, 0.4f, 0f, 3.83f, "Acciaio");
        Box(posts, "P02", 6.1f, 12f, 0.4f, 0.4f, 0f, 3.83f, "Acciaio");
        Box(posts, "P03", 11.95f, 12f, 0.4f, 0.4f, 0f, 3.83f, "Acciaio");
        Box(posts, "P04", 17.65f, 12f, 0.4f, 0.4f, 0f, 3.83f, "Acciaio");
        Box(posts, "P05", 20.9f, 12f, 0.4f, 0.4f, 0f, 3.83f, "Acciaio");
        Box(posts, "P06", 26.2f, 12f, 0.4f, 0.4f, 0f, 3.83f, "Acciaio");
        Box(posts, "P07", 29.7f, 12f, 0.4f, 0.4f, 0f, 3.83f, "Acciaio");
        Box(posts, "P08", 34.2f, 12f, 0.4f, 0.4f, 0f, 3.83f, "Acciaio");
        Box(posts, "P09", 17.7f, 7.8f, 0.4f, 0.4f, 0f, 3.83f, "Acciaio");
        Box(posts, "P10", 21f, 7.8f, 0.4f, 0.4f, 0f, 3.83f, "Acciaio");
        Box(posts, "P11", 26.2f, 7.8f, 0.4f, 0.4f, 0f, 3.83f, "Acciaio");
        Box(posts, "P12", 29.7f, 7.8f, 0.4f, 0.4f, 0f, 3.83f, "Acciaio");
        Box(posts, "P13", 6.2f, 6.3f, 0.4f, 0.4f, 0f, 3.83f, "Acciaio");
        Box(posts, "P14", 12.1f, 6.3f, 0.4f, 0.4f, 0f, 3.83f, "Acciaio");
        var doors = Group("Ante_aperte_non_interattive", ground);
        Box(doors, "U1", -1.8f, 13f, 1.8f, 0.08f, 0f, 2.35f, "Verde");
        Box(doors, "U2", 34.8f, 13f, 1.8f, 0.08f, 0f, 2.35f, "Verde");
        Box(doors, "U3", 3f, 34.8f, 0.08f, 1.7f, 0f, 2.35f, "Verde");
        Box(doors, "U4", 30.5f, 34.8f, 0.08f, 1.7f, 0f, 2.35f, "Verde");
        Box(doors, "U5", 10f, -1.6f, 0.08f, 1.6f, 0f, 2.35f, "Verde");
        Box(doors, "U6", 27f, -1.6f, 0.08f, 1.6f, 0f, 2.35f, "Verde");
        Box(doors, "U7", 18.05f, -1.6f, 0.08f, 1.6f, 0f, 2.35f, "Verde");
        Box(doors, "Interna_1", 1.2f, 9f, 0.08f, 1.6f, 0f, 2.1f, "Blu");
        Box(doors, "Interna_2", 10f, 9f, 0.08f, 1.6f, 0f, 2.1f, "Blu");
        var lines = Group("Viabilita", ground);
        Mark(lines, "Asse_carrelli", 21.5f, 7, 4.5f, 27.8f, "Giallo");
        Mark(lines, "Pedoni_1", 0f, 13f, 34.8f, 1.8f, "Verde", .016f);
        Mark(lines, "Pedoni_2", 3f, 10.2f, 1.7f, 24.6f, "Verde", .016f);
        Mark(lines, "Pedoni_3", 30.5f, 10.2f, 1.7f, 24.6f, "Verde", .016f);
        Mark(lines, "Pedoni_4", 3f, 10.5f, 2.8f, 1.4f, "Verde", .016f);
        Mark(lines, "Pedoni_5", 4.3f, 10.2f, 1.5f, 1.1f, "Verde", .016f);
        Mark(lines, "Pedoni_6", 10f, 9f, 1.6f, 4f, "Verde", .016f);
        Mark(lines, "Pedoni_7", 3f, 31.4f, 13.4f, 1.6f, "Verde", .016f);
        Mark(lines, "Pedoni_8", 15.85f, 13f, 1.55f, 20f, "Verde", .016f);
        Mark(lines, "Attraversamento_1", 21.5f, 13f, 0.25f, 1.8f, "Bianco", .024f);
        Mark(lines, "Attraversamento_2", 22.0f, 13f, 0.25f, 1.8f, "Bianco", .024f);
        Mark(lines, "Attraversamento_3", 22.5f, 13f, 0.25f, 1.8f, "Bianco", .024f);
        Mark(lines, "Attraversamento_4", 23.0f, 13f, 0.25f, 1.8f, "Bianco", .024f);
        Mark(lines, "Attraversamento_5", 23.5f, 13f, 0.25f, 1.8f, "Bianco", .024f);
        Mark(lines, "Attraversamento_6", 24.0f, 13f, 0.25f, 1.8f, "Bianco", .024f);
        Mark(lines, "Attraversamento_7", 24.5f, 13f, 0.25f, 1.8f, "Bianco", .024f);
        Mark(lines, "Attraversamento_8", 25.0f, 13f, 0.25f, 1.8f, "Bianco", .024f);
        Mark(lines, "Attraversamento_9", 25.5f, 13f, 0.25f, 1.8f, "Bianco", .024f);
        Mark(lines, "Arresto", 21.55f, 12.6f, 4.4f, 0.15f, "Rosso", .024f);
        Mark(lines, "Arresto", 21.55f, 15.05f, 4.4f, 0.15f, "Rosso", .024f);
        var barriers = Group("Barriere", ground);
        Guard(barriers, "Barriera", 21.35f, 11.85f, 0.1f, 1.15f, 0f, "Giallo");
        Guard(barriers, "Barriera", 21.35f, 14.8f, 0.1f, 1.6f, 0f, "Giallo");
        Guard(barriers, "Barriera", 21.35f, 17f, 0.1f, 13f, 0f, "Giallo");
        Guard(barriers, "Barriera", 26.05f, 11.85f, 0.1f, 1.15f, 0f, "Giallo");
        Guard(barriers, "Barriera", 26.05f, 14.8f, 0.1f, 1.6f, 0f, "Giallo");
        Guard(barriers, "Barriera", 26.05f, 17f, 0.1f, 13f, 0f, "Giallo");
        var racks = Group("Scaffali_SA", ground);
        Rack(racks, "SA1", 0.5f, 17f, 1.3f, 9f);
        Rack(racks, "SA2", 6.7f, 17f, 2.5f, 13f);
        Rack(racks, "SA3", 13.8f, 17f, 1.5f, 13f);
        Rack(racks, "SA4", 18.8f, 17f, 1.5f, 13f);
        Rack(racks, "SA5", 27f, 17f, 2.5f, 13f);
        Rack(racks, "SA6", 33f, 17f, 1.3f, 9f);
        var ops = Group("Aree_operative_segnaposto", ground);
        Desk(ops, "BI1", 6.7f, 4f, 2.1f, 1f, 0f);
        Desk(ops, "BI2", 12f, 4f, 2.1f, 1f, 0f);
        Desk(ops, "BI3", 14.8f, 4f, 2.1f, 1f, 0f);
        Box(ops, "RC1_sagoma", 20f, 1.8f, 1.8f, 2.1f, 0f, 0.8f, "Acciaio");
        Box(ops, "RC2_sagoma", 22.5f, 1.8f, 1.8f, 2.1f, 0f, 0.8f, "Acciaio");
        Box(ops, "RC3_sagoma", 25f, 1.8f, 1.8f, 2.1f, 0f, 0.8f, "Acciaio");
        Box(ops, "MT1_pallet_in_attesa", 18.1f, 8.4f, 2.8f, 3.3f, 0f, 1.1f, "Imballi");
        Box(ops, "MT2_pallet_in_attesa", 26.5f, 8.4f, 2.8f, 3.3f, 0f, 1.1f, "Imballi");
        Desk(ops, "OP", 6.5f, 10.4f, 2.6f, 1, 0);
        Box(ops, "Rifiuti", 9, 33.35f, 4.5f, 1, 0, 1.1f, "Acciaio");
    }

    static void Desk(Transform parent, string name, float x, float d, float w, float depth, float top)
    {
        var g = Group(name, parent);
        Box(g, "Piano", x,d,w,depth,top+.84f,.07f,"Legno");
        foreach(float u in new[]{x+.05f,x+w-.12f})
            foreach(float v in new[]{d+.05f,d+depth-.12f})
                Box(g,"Gamba",u,v,.07f,.07f,top,.84f,"Acciaio");
    }

    static void Guard(Transform p,string name,float x,float d,float w,float dep,float y,string mat)
    {
        var g = Group(name,p);
        Box(g,"Corrente superiore",x,d,w,dep,y+1.05f,.05f,mat);
        Box(g,"Corrente intermedio",x,d,w,dep,y+.55f,.05f,mat);
        Box(g,"Fermapiede",x,d,w,dep,y,.12f,mat);
        bool alongD = dep > w;
        float length = alongD ? dep : w;
        int n = Math.Max(1, Mathf.CeilToInt(length/1.5f));
        for(int i=0;i<=n;i++)
        {
            float t = (length-.06f)*i/n;
            Box(g,"Montante",x+(alongD?0:t),d+(alongD?t:0),
                alongD?w:.06f,alongD?.06f:dep,y,1.1f,mat);
        }
    }

    static void Rack(Transform p,string name,float x,float d,float w,float dep)
    {
        var g = Group(name,p);
        int n = Mathf.Max(1,Mathf.RoundToInt(dep/2.5f));
        float bay = dep/n;
        for(int i=0;i<=n;i++)
        {
            float v = d+Mathf.Min(i*bay,dep-.08f);
            Box(g,"Montante",x,v,.08f,.08f,0,4.5f,"Blu");
            Box(g,"Montante",x+w-.08f,v,.08f,.08f,0,4.5f,"Blu");
        }
        foreach(float y in new[]{.22f,1.65f,3.10f})
        {
            Box(g,"Ripiano",x,d,w,dep,y,.12f,"Giallo");
            for(int i=0;i<n;i++)
            {
                if ((i+(int)(y*10))%4==0) continue;
                Box(g,"Carico",x+.10f,d+i*bay+.16f,w-.20f,bay-.32f,y+.12f,.85f,"Imballi");
            }
        }
        Box(g,"Protezione testata",x-.10f,d-.12f,w+.2f,.10f,0,.4f,"Giallo");
        Box(g,"Protezione testata",x-.10f,d+dep+.02f,w+.2f,.10f,0,.4f,"Giallo");
    }

    static void Upper(Transform root)
    {
        var g = Group("01_Soppalco", root);
        // Rectangular slab pieces, with the two stair wells left completely open.
        // West: x 0..17.5, east: x 29.6..34.8. Both d 0..12.5.
        SlabWithHole(g,"Ovest",0,17.5f,4.3f);
        SlabWithHole(g,"Est",29.6f,34.8f,30.5f);
        Slab(g,"Ponte",17.5f,8,12.1f,4.5f,UpperY,.25f);
        var rails = Group("Parapetti_alti",g);
        Guard(rails,"Bordo sud",0,12.4f,34.8f,.1f,UpperY,"Verde");
        Guard(rails,"Vuoto ricarica O",17.4f,0,.1f,8.0f,UpperY,"Verde");
        Guard(rails,"Vuoto ricarica S",17.5f,8,12.1f,.1f,UpperY,"Verde");
        Guard(rails,"Vuoto ricarica E",29.6f,0,.1f,8.0f,UpperY,"Verde");
        foreach(float x in new[]{4.3f,30.5f})
        {
            Guard(rails,"Foro lato O",x-.07f,2,.07f,8.2f,UpperY,"Verde");
            Guard(rails,"Foro lato E",x+1.5f,2,.07f,8.2f,UpperY,"Verde");
            Guard(rails,"Foro lato S",x,10.2f,1.5f,.07f,UpperY,"Verde");
            // Northern edge deliberately open: this is the upper stair landing.
        }
        var stairs = Group("Scale",root);
        Stair(stairs,"SC1",4.3f);
        Stair(stairs,"SC2",30.5f);
        var office = Group("Ufficio_e_minuteria",g);
        Wall(office,"Ufficio O",7,0,.10f,6,UpperY,2.7f,"Interni");
        Wall(office,"Ufficio E",15.7f,0,.10f,6,UpperY,2.7f,"Interni");
        Wall(office,"Ufficio S1",7,6,3,.10f,UpperY,2.7f,"Interni");
        Wall(office,"Ufficio S2",11.6f,6,4.2f,.10f,UpperY,2.7f,"Interni");
        Box(office,"Anta ufficio aperta",10,6,.08f,1.6f,UpperY,2.1f,"Blu");
        Desk(office,"Scrivania PC1",7.6f,2,2.2f,1,UpperY);
        Desk(office,"Scrivania PC2",12.8f,2,2.2f,1,UpperY);
        Box(office,"Archivio",.6f,3,1.4f,4,UpperY,1.8f,"Acciaio");
        foreach(float x in new[]{7.5f,11f,14.5f})
            Box(office,"Scaffale minuteria",x,8.2f,2,.9f,UpperY,1.5f,"Acciaio");
        Desk(office,"Controllo ordini",20,8.6f,5.5f,1.1f,UpperY);
        Mark(g,"Passaggio soppalco",.25f,10.45f,34.2f,1.7f,"Verde",UpperY+.008f);
    }

    static void SlabWithHole(Transform p,string name,float a,float b,float x)
    {
        Slab(p,name+" O",a,0,x-a,12.5f,UpperY,.25f);
        Slab(p,name+" E",x+1.5f,0,b-x-1.5f,12.5f,UpperY,.25f);
        Slab(p,name+" N",x,0,1.5f,2,UpperY,.25f);
        Slab(p,name+" S",x,10.2f,1.5f,2.3f,UpperY,.25f);
    }

    static void Stair(Transform p,string name,float x)
    {
        var g = Group(name,p);
        var steps = Group("Gradini e pianerottolo",g);
        for(int j=0;j<11;j++)
        {
            float bottom = .17f*(j+1);
            // South to north: positive rise and decreasing d.
            Slab(steps,"Rampa1_" + (j+1),x,10.2f-.30f*(j+1),1.5f,.30f,bottom,bottom,"Acciaio");
            float top = 2.04f+.17f*(j+1);
            Slab(steps,"Rampa2_" + (j+1),x,5.3f-.30f*(j+1),1.5f,.30f,top,.14f,"Acciaio");
        }
        Slab(steps,"Ripiano +2.04",x,5.3f,1.5f,1.6f,2.04f,.20f,"Acciaio");
        // Rails outside the 1.50 m clear width. Rail collision is modelled with simple boxes.
        foreach(float side in new[]{x-.045f,x+1.545f})
        {
            RailSegment(g,"Corrimano rampa 1",side,10.2f,.17f,6.9f,2.04f);
            RailSegment(g,"Corrimano ripiano",side,6.9f,2.04f,5.3f,2.04f);
            RailSegment(g,"Corrimano rampa 2",side,5.3f,2.21f,2,UpperY);
        }
    }

    static void RailSegment(Transform p,string name,float x,float d1,float y1,float d2,float y2)
    {
        Vector3 bottom1=new Vector3(x,y1,-d1);
        Vector3 bottom2=new Vector3(x,y2,-d2);
        foreach(float elevation in new[]{.55f,1.05f})
        {
            var a=bottom1+Vector3.up*elevation;
            var b=bottom2+Vector3.up*elevation;
            var g=Box(p,name,0,0,.06f,.06f,0,.06f,"Giallo");
            var v=b-a;
            g.transform.localPosition=(a+b)*.5f;
            g.transform.localRotation=Quaternion.FromToRotation(Vector3.forward,v.normalized);
            g.transform.localScale=new Vector3(.06f,.06f,v.magnitude);
        }
        int n=Math.Max(1,Mathf.CeilToInt(Vector3.Distance(bottom1,bottom2)/1.2f));
        for(int i=0;i<=n;i++)
        {
            Vector3 a=Vector3.Lerp(bottom1,bottom2,(float)i/n);
            Box(p,"Montante scala",a.x-.03f,-a.z-.03f,.06f,.06f,a.y,1.10f,"Giallo");
        }
    }

    static void Yard(Transform root)
    {
        var g=Group("02_Piazzale",root);
        Slab(g,"Piazzale", -12,-10,54.8f,53,-.01f,.20f,"Asfalto");
        Mark(g,"Manovra merci",19,34.8f,10,8.2f,"Giallo",.008f);
        float[,] areas={
            {-4,-4,42.8f,2},{-4,-4,2,42.8f},{36.8f,-4,2,42.8f},
            {-4,36.8f,9,2},{30.3f,36.8f,8.5f,2},{-8,-7,6,4},
            {-3,12.8f,3,2.2f},{34.8f,12.8f,3,2.2f},
            {2.8f,34.8f,2.1f,3},{30.3f,34.8f,2.1f,3},
            {9.8f,-3,2,3},{17.85f,-3,2,3},{26.8f,-3,2,3}};
        for(int i=0;i<areas.GetLength(0);i++)
            Mark(g,"Percorso_" + (i+1),areas[i,0],areas[i,1],areas[i,2],areas[i,3],"Verde",.016f);
        Mark(g,"PR_Punto_raccolta", -11,-9,6,6,"Verde",.024f);
    }

    static void Lighting(Transform root)
    {
        Transform g=Group("03_Copertura_e_luce",root);
        var roof=Box(g,"Copertura (nascosta per ispezione)",0,0,34.8f,34.8f,Height,.25f,"Facciata");
        roof.SetActive(false);
        var sun=new GameObject("Luce direzionale");
        sun.transform.SetParent(g,false);
        sun.transform.localRotation=Quaternion.Euler(48,-35,0);
        Light l=sun.AddComponent<Light>();
        l.type=LightType.Directional;
        l.intensity=1.3f;
        l.shadows=LightShadows.Soft;
    }
}
