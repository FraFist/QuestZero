// QuestZero - aggiornamento incrementale Rev07 della scena di lavoro del magazzino.
// Fonte: docs/magazzino/rev07/QuestZero_Verifica_Rev07.md e verifica_rev07.py (5532b09).
// Coordinate: (x, quota, -d), metri. Simboli = centro; blocchi = angolo nord-ovest.
// Questa fase non implementa esiti, AI, fuoco, audio o interazioni di gioco.
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class MagazzinoRev07AggiornamentoEditor
{
    const string ScenePath = "Assets/QuestZero/Scene/Magazzino_Rev06_Blockout.unity";
    const string BaseMat = "Assets/QuestZero/Materiali/MagazzinoRev06_Blockout/";
    const string GroupName = "05_Punti_scenario_Rev07";
    const string UndoName = "Aggiornamento magazzino Rev07";
    const float UpperY = 4.08f;
    static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();
    static Font font;
    static int anchors;

    [MenuItem("QuestZero/Magazzino/Aggiorna planimetria a Rev07")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("QuestZero: interrompere Play prima dell'aggiornamento.");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            EditorUtility.DisplayDialog("QuestZero", "Apri prima Magazzino_Rev06_Blockout dalla cartella Scene.", "OK");
            return;
        }
        Transform root = null;
        foreach (GameObject g in scene.GetRootGameObjects())
            if (g.name == "Magazzino_Rev06") root = g.transform;
        if (root == null)
        {
            Debug.LogError("QuestZero: radice Rev06 non trovata.");
            return;
        }
        if (root.Find(GroupName) != null)
        {
            EditorUtility.DisplayDialog("QuestZero", "La Rev07 e' gia' applicata. Nessun duplicato creato.", "OK");
            return;
        }

        Transform rf1 = root.Find("00_Piano_terra/Aree_operative_segnaposto/Rifiuti");
        if (rf1 == null || rf1.GetComponent<BoxCollider>() == null)
        {
            Debug.LogError("QuestZero: volume Rifiuti originale non trovato. Non viene modificata la scena.");
            return;
        }
        Mats.Clear();
        foreach (string key in new[]{"Acciaio","Blu","Cemento","Facciata","Giallo","Rosso","Verde","Bianco","Imballi"})
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(BaseMat + key + ".mat");
            if (mat == null)
            {
                Debug.LogError("QuestZero: materiale Rev06 mancante: " + key);
                return;
            }
            Mats.Add(key,mat);
        }
        if (!EditorUtility.DisplayDialog("QuestZero - Rev07",
            "Aggiungo RF2, RF3, MC ai due piani e i punti degli scenari, incluso QG nella nuova posizione. " +
            "Le pareti, scaffalature, scale, pavimenti e il giocatore rimangono invariati. " +
            "RF2, RF3 e MC sono ostacoli solidi; gli altri dispositivi sono prototipi visivi senza collider o interazioni. " +
            "La scena mantiene il nome precedente per compatibilita' con la prova di camminata. " +
            "Controlla e salva con Ctrl+S.",
            "Applica Rev07", "Annulla")) return;

        if (scene.isDirty && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(UndoName);
        anchors = 0;
        try
        {
            // Le etichette sono opzionali: se il font non e' disponibile, restano tutti i nomi in Hierarchy.
            try { font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }
            catch (Exception) { font = null; }
            Transform added = Group(root,GroupName);
            Undo.RegisterCreatedObjectUndo(added.gameObject,UndoName);
            Transform ground = Group(added,"00_Terra");
            Transform upper = Group(added,"01_Soppalco");
            Transform exterior = Group(added,"02_Esterno");

            // RF1 gia' presente: resta esattamente nella sua posizione originale.
            Undo.RecordObject(rf1.gameObject,UndoName);
            rf1.gameObject.name = "RF1_Rifiuti";
            Transform rf1Point = Point(ground,"RF1",11.25f,33.85f,0f);
            Sign(rf1Point,"RF1",new Vector3(0,1.12f,0),0f,.16f);
            Waste(ground,"RF2",32.5f,15.2f,2.1f,1.1f);
            Waste(ground,"RF3",6.6f,.35f,2.6f,1f);
            Lift(added,ground,upper);

            // Quadri elettrici: il vecchio QG era solo in planimetria, non nel blockout.
            Panel(ground,"QG",2f,7.6f,0f,0f);
            Panel(ground,"QR",20.2f,6.4f,0f,180f);
            Panel(ground,"QZ1",1.2f,28f,0f,-90f);
            Panel(ground,"QZ2",33.6f,30f,0f,90f);

            Alarm(ground,"AL1",8.7f,9.8f,0f,0f);
            Alarm(ground,"AL2",3.45f,11.9f,0f,0f);
            Alarm(ground,"AL3",33.6f,12.3f,0f,90f);
            Alarm(ground,"AL4",28.6f,33.6f,0f,180f);
            Alarm(ground,"AL7",18.5f,3f,0f,-90f);
            Alarm(upper,"AL5",3.1f,1f,UpperY,0f);
            Alarm(upper,"AL6",33.4f,1f,UpperY,90f);

            // Postazioni PE: il tipo di estintore resta deliberatamente non assegnato.
            FireStation(ground,"PE1",1.2f,12.2f,0f,-90f);
            FireStation(ground,"PE2",14f,12.2f,0f,0f);
            FireStation(ground,"PE3",1.3f,33.6f,0f,180f);
            FireStation(ground,"PE4",28f,16f,0f,180f);
            FireStation(ground,"PE5",33.6f,33.6f,0f,180f);
            FireStation(upper,"PE6",7.9f,6.6f,UpperY,0f);
            FireStation(upper,"PE7",28.1f,9f,UpperY,0f);
            HoseStation(ground,"N1",1.1f,15.6f,-90f);
            HoseStation(ground,"N2",33.6f,27.6f,90f);

            // Punti di partenza del collega: oggetti vuoti, pronti per un futuro spawn.
            Transform colleague = Group(added,"Partenze_collega_solo_Transform");
            Point(colleague,"C1",15.6f,7.3f,0f);
            Point(colleague,"C2",11.5f,29f,0f);
            Point(colleague,"C3",29.6f,32.6f,0f);
            Point(colleague,"C4",11.3f,4.5f,UpperY);

            // Riferimenti delle varianti gia' in pianta: nessuna nuova geometria o collisione.
            Transform refs = Group(added,"Riferimenti_oggetti_esistenti");
            Point(refs,"BI1",7.75f,4.5f,0f);
            Point(refs,"BI2",13.05f,4.5f,0f);
            Point(refs,"BI3",15.85f,4.5f,0f);
            Point(refs,"RC1",20.9f,2.85f,0f);
            Point(refs,"RC2",23.4f,2.85f,0f);
            Point(refs,"RC3",25.9f,2.85f,0f);
            Point(refs,"VENT",28.45f,3.6f,0f);
            Point(refs,"LAV",28.3f,5f,0f);
            Point(refs,"MT1",19.5f,10.05f,0f);
            Point(refs,"MT2",27.9f,10.05f,0f);
            Point(refs,"SA1",1.15f,23f,0f);
            Point(refs,"SA2",7.95f,23f,0f);
            Point(refs,"SA3",14.55f,23f,0f);
            Point(refs,"SA4",19.55f,23f,0f);
            Point(refs,"SA5",28.25f,23f,0f);
            Point(refs,"SA6",33.65f,23f,0f);
            Point(refs,"PT1",10.8f,9f,0f);
            Point(refs,"PT2",23.75f,7f,0f);
            // Centri delle soglie (non le etichette della tavola esterna).
            Point(refs,"U1",0f,13.9f,0f);
            Point(refs,"U2",34.8f,13.9f,0f);
            Point(refs,"U3",3.85f,34.8f,0f);
            Point(refs,"U4",31.35f,34.8f,0f);
            Point(refs,"U5",10.8f,0f,0f);
            Point(refs,"U6",27.8f,0f,0f);
            Point(refs,"U7",18.85f,0f,0f);
            Point(exterior,"PR",-8f,-6f,0f);

            EditorSceneManager.MarkSceneDirty(scene);
            Undo.CollapseUndoOperations(undoGroup);
            Selection.activeGameObject = added.gameObject;
            Debug.Log("QuestZero: Rev07 applicata. " + anchors + " riferimenti, RF1 rinominato, " +
                "RF2/RF3 e MC aggiunti. Nuovi collider limitati ai tre ingombri verificati sulla planimetria. " +
                "Controllare percorsi e salvare la scena. Interazioni non implementate.");
        }
        catch (Exception ex)
        {
            Undo.RevertAllDownToGroup(undoGroup);
            Debug.LogError("QuestZero: aggiornamento Rev07 annullato. " + ex);
        }
        finally
        {
            Mats.Clear();
            font = null;
        }
    }

    static Transform Group(Transform parent,string name)
    {
        var g = new GameObject(name);
        g.transform.SetParent(parent,false);
        return g.transform;
    }

    static Transform Point(Transform parent,string id,float x,float d,float y,float yaw=0f)
    {
        Transform t = Group(parent,id);
        t.localPosition = new Vector3(x,y,-d);
        t.localRotation = Quaternion.Euler(0,yaw,0);
        anchors++;
        return t;
    }

    static GameObject Box(Transform parent,string name,Vector3 center,Vector3 size,string mat,bool collider=false)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = name;
        g.transform.SetParent(parent,false);
        g.transform.localPosition = center;
        g.transform.localScale = size;
        g.GetComponent<MeshRenderer>().sharedMaterial = Mats[mat];
        if (!collider) Object.DestroyImmediate(g.GetComponent<BoxCollider>());
        return g;
    }

    static void Sign(Transform parent,string value,Vector3 position,float yaw,float size)
    {
        if (font == null) return;
        Transform t = Group(parent,"Etichetta_" + value);
        t.localPosition = position;
        t.localRotation = Quaternion.Euler(0,yaw,0);
        TextMesh label = t.gameObject.AddComponent<TextMesh>();
        label.font = font;
        label.text = value;
        label.anchor = TextAnchor.MiddleCenter;
        label.alignment = TextAlignment.Center;
        label.fontSize = 48;
        label.characterSize = size;
        label.color = Color.white;
        MeshRenderer renderer = t.GetComponent<MeshRenderer>();
        if (renderer != null) renderer.sharedMaterial = font.material;
    }

    static void Panel(Transform parent,string id,float x,float d,float y,float yaw)
    {
        Transform p = Point(parent,id,x,d,y,yaw);
        Box(p,"Supporto",new Vector3(0,.35f,0),new Vector3(.10f,.70f,.12f),"Acciaio");
        Box(p,"Armadio",new Vector3(0,1.10f,0),new Vector3(.62f,.80f,.24f),"Acciaio");
        Box(p,"Sportello",new Vector3(0,1.10f,-.127f),new Vector3(.56f,.74f,.015f),"Blu");
        Box(p,"Targa",new Vector3(0,1.36f,-.140f),new Vector3(.28f,.14f,.01f),"Giallo");
        Box(p,"Maniglia",new Vector3(.23f,1.08f,-.15f),new Vector3(.035f,.14f,.035f),"Acciaio");
        Sign(p,id,new Vector3(0,1.36f,-.150f),0f,.038f);
    }

    static void Alarm(Transform parent,string id,float x,float d,float y,float yaw)
    {
        Transform p = Point(parent,id,x,d,y,yaw);
        Box(p,"Supporto segnaposto",new Vector3(0,.65f,.03f),new Vector3(.07f,1.30f,.07f),"Acciaio");
        Box(p,"Pulsante allarme non interattivo",new Vector3(0,1.30f,0),new Vector3(.20f,.20f,.09f),"Rosso");
        Box(p,"Centro pulsante",new Vector3(0,1.30f,-.05f),new Vector3(.10f,.10f,.015f),"Bianco");
        Sign(p,id,new Vector3(0,1.46f,0),0f,.036f);
    }

    static void FireStation(Transform parent,string id,float x,float d,float y,float yaw)
    {
        Transform p = Point(parent,id,x,d,y,yaw);
        Box(p,"Supporto PE",new Vector3(0,.65f,.025f),new Vector3(.06f,1.30f,.06f),"Acciaio");
        Box(p,"Targa postazione estintore",new Vector3(0,1.30f,0),new Vector3(.26f,.22f,.035f),"Rosso");
        Sign(p,id,new Vector3(0,1.30f,-.022f),0f,.036f);
    }

    static void HoseStation(Transform parent,string id,float x,float d,float yaw)
    {
        Transform p = Point(parent,id,x,d,0,yaw);
        Box(p,"Armadio naspo segnaposto",new Vector3(0,1.20f,0),new Vector3(.52f,.60f,.20f),"Rosso");
        Box(p,"Pannello",new Vector3(0,1.20f,-.105f),new Vector3(.39f,.46f,.012f),"Bianco");
        Box(p,"Targa",new Vector3(0,1.38f,-.116f),new Vector3(.20f,.10f,.01f),"Rosso");
        Sign(p,id,new Vector3(0,1.38f,-.125f),0f,.035f);
    }

    static void Waste(Transform parent,string id,float x,float d,float w,float dep)
    {
        // La posizione pubblicata e' l'angolo NO. Il riferimento locale e' il centro del blocco.
        Transform p = Point(parent,id,x+w*.5f,d+dep*.5f,0f);
        Box(p,"Volume rifiuti - collider",new Vector3(0,.55f,0),new Vector3(w,1.10f,dep),"Acciaio",true);
        int n = 2;
        for(int i=0;i<n;i++)
        {
            float side = w/n;
            Box(p,"Coperchio " + (i+1),new Vector3(-w*.5f+(i+.5f)*side,1.10f,0),
                new Vector3(side-.03f,.025f,dep-.03f),i==0?"Blu":"Verde");
        }
        Sign(p,id,new Vector3(0,1.20f,0),0f,.050f);
    }

    static void Lift(Transform added,Transform ground,Transform upper)
    {
        // Ingombro in pianta: x 33.3..34.7, d 4.5..6.5, ad entrambi i piani.
        Transform p = Point(added,"MC_Vano_montacarichi",34.0f,5.5f,0f);
        // Un solo ingombro fisico, chiuso. L'apertura o l'uso del lift saranno logica di scenario separata.
        BoxCollider solid = p.gameObject.AddComponent<BoxCollider>();
        solid.center = new Vector3(0,3.40f,0);
        solid.size = new Vector3(1.40f,6.80f,2.00f);

        Box(p,"Corpo vano",new Vector3(.018f,3.40f,0),
            new Vector3(1.364f,6.8f,2f),"Facciata");
        // Faccia ovest: pannelli incassati nel volume, nessuna riduzione della corsia.
        foreach (float y in new[]{0f,UpperY})
        {
            Box(p,"Porta chiusa",new Vector3(-.682f,y+1.12f,0),
                new Vector3(.036f,2.18f,1.56f),"Acciaio");
            Box(p,"Giunzione porta",new Vector3(-.704f,y+1.12f,0),
                new Vector3(.008f,2.10f,.018f),"Blu");
            Box(p,"Targa montacarichi",new Vector3(-.704f,y+2.38f,0),
                new Vector3(.008f,.22f,.68f),"Blu");
            Sign(p,"MC",new Vector3(-.715f,y+2.38f,0),90f,.045f);
        }
        Point(ground,"MC_Terra",34f,5.5f,0f);
        Point(upper,"MC_Soppalco",34f,5.5f,UpperY);
        Point(ground,"MC_Accesso_Terra",32.7f,5.5f,0f);
        Point(upper,"MC_Accesso_Soppalco",32.7f,5.5f,UpperY);
    }
}
