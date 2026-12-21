// QuestZero - Rev07, fase 2: attrezzature industriali e arredo operativo.
// Modelli originali semplificati, senza asset esterni e senza meccaniche di scenario.
// Gli ingombri dei nuovi ostacoli restano all'interno dei blocchi della planimetria.
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class MagazzinoRev07AttrezzatureEditor
{
    const string ScenePath = "Assets/QuestZero/Scene/Magazzino_Rev06_Blockout.unity";
    const string Original = "Assets/QuestZero/Materiali/MagazzinoRev06_Blockout/";
    const string Refined = "Assets/QuestZero/Materiali/MagazzinoRev06_Rifinitura/";
    const string GroupName = "06_Attrezzature_Industriali";
    const string UndoName = "Attrezzature industriali Rev07";
    static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();
    static int parts, colliders;
    static Transform root;

    [MenuItem("QuestZero/Magazzino/Modella attrezzature Rev07 - fase 2")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("QuestZero: interrompere Play.");
            return;
        }
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            EditorUtility.DisplayDialog("QuestZero", "Apri prima Magazzino_Rev06_Blockout.", "OK");
            return;
        }
        root = null;
        foreach (GameObject g in scene.GetRootGameObjects())
            if (g.name == "Magazzino_Rev06") root = g.transform;
        if (root == null || root.Find("05_Punti_scenario_Rev07") == null)
        {
            Debug.LogError("QuestZero: applica prima l'aggiornamento planimetrico Rev07.");
            return;
        }
        if (root.Find(GroupName) != null)
        {
            EditorUtility.DisplayDialog("QuestZero","Fase 2 gia' applicata. Nessun duplicato creato.","OK");
            return;
        }

        Transform ops = root.Find("00_Piano_terra/Aree_operative_segnaposto");
        Transform office = root.Find("01_Soppalco/Ufficio_e_minuteria");
        if (ops == null || office == null)
        {
            Debug.LogError("QuestZero: struttura dei locali non riconosciuta.");
            return;
        }
        string[] vehicles = {"RC1_sagoma","RC2_sagoma","RC3_sagoma"};
        string[] pallets = {"MT1_pallet_in_attesa","MT2_pallet_in_attesa"};
        string[] desks = {"BI1","BI2","BI3","OP"};
        string[] computers = {"Scrivania PC1","Scrivania PC2","Controllo ordini"};
        foreach (string id in vehicles)
            if (!HasVolume(ops,id)) return;
        foreach (string id in pallets)
            if (!HasVolume(ops,id)) return;
        foreach (string id in desks)
            if (!HasDesk(ops,id)) return;
        foreach (string id in computers)
            if (!HasDesk(office,id)) return;

        Mats.Clear();
        if (!Load("Telaio","Acciaio","Acciaio") ||
            !Load("Gomma","Codice","Blu") ||
            !Load("Arancio","TraveArancione","Giallo") ||
            !Load("Blu","MontanteScaffale","Blu") ||
            !Load("Grigio","Cemento","Cemento") ||
            !Load("Bianco","Etichetta","Bianco") ||
            !Load("Verde","Verde","Verde") ||
            !Load("Giallo","Giallo","Giallo") ||
            !Load("Rosso","Rosso","Rosso") ||
            !Load("Legno","PalletLegno","Legno") ||
            !Load("Cartone","CartoneA","Imballi") ||
            !Load("Cartone2","CartoneB","Imballi") ||
            !Load("Nastro","Nastro","Legno")) return;

        if (!EditorUtility.DisplayDialog("QuestZero - Fase 2",
            "Aggiungo tre carrelli elettrici compatti con ricarica, attrezzature dei banchi " +
            "e pallet in attesa. I carrelli avranno collider fissi sulle parti principali, " +
            "al posto del vecchio blocco RC. I carichi MT conservano i collider originali. " +
            "Nascondo le etichette tecniche Rev07 dalla vista di gioco (i nomi restano in Hierarchy). " +
            "Nessun movimento o interazione viene implementato. Salva dopo il controllo.",
            "Modella","Annulla")) return;
        if (scene.isDirty && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        Undo.IncrementCurrentGroup();
        int undo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(UndoName);
        parts = colliders = 0;
        try
        {
            Transform work = Group(root,GroupName);
            Undo.RegisterCreatedObjectUndo(work.gameObject,UndoName);
            Transform charging = Group(work,"01_Carrelli_e_ricarica");
            Transform packing = Group(work,"02_Banchi_imballaggio");
            Transform transit = Group(work,"03_Merce_in_transito");
            Transform offices = Group(work,"04_Uffici");

            for (int i=0;i<vehicles.Length;i++)
            {
                Transform old = ops.Find(vehicles[i]);
                Transform g = AtBottom(charging,old,"RC" + (i+1) + "_Carrello_elettrico");
                Vehicle(g,i);
                // I nuovi collider fisici sono tutti contenuti nel precedente ingombro RC.
                Undo.RecordObject(old.GetComponent<MeshRenderer>(),UndoName);
                old.GetComponent<MeshRenderer>().enabled = false;
                Undo.RecordObject(old.GetComponent<BoxCollider>(),UndoName);
                old.GetComponent<BoxCollider>().enabled = false;
            }

            for(int i=0;i<pallets.Length;i++)
            {
                Transform old = ops.Find(pallets[i]);
                Transform g = AtBottom(transit,old,"MT"+(i+1)+"_Pallet");
                BuildTransitPallets(g);
                Undo.RecordObject(old.GetComponent<MeshRenderer>(),UndoName);
                old.GetComponent<MeshRenderer>().enabled = false;
                // Mantiene il blocco logico e la collisione conservativa del carico in attesa.
            }

            foreach(string id in desks)
            {
                Transform table = ops.Find(id).Find("Piano");
                Transform g = AtTop(packing,table,id+"_Attrezzatura");
                if(id=="OP") Computer(g,true);
                else Packing(g,id=="BI2");
            }
            foreach(string id in computers)
            {
                Transform table = office.Find(id).Find("Piano");
                Transform g = AtTop(offices,table,id+"_Computer");
                Computer(g,true);
            }

            int hidden=0;
            foreach(TextMesh label in root.Find("05_Punti_scenario_Rev07").GetComponentsInChildren<TextMesh>(true))
            {
                Renderer r=label.GetComponent<Renderer>();
                if(r==null || !r.enabled) continue;
                Undo.RecordObject(r,UndoName);
                r.enabled=false;
                hidden++;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            Undo.CollapseUndoOperations(undo);
            Selection.activeGameObject=work.gameObject;
            Debug.Log("QuestZero: fase 2 pronta. " + parts + " parti, " + colliders +
                " collider visibili, " + hidden + " etichette di debug nascoste. Controllare e salvare.");
        }
        catch(Exception ex)
        {
            Undo.RevertAllDownToGroup(undo);
            Debug.LogError("QuestZero: fase 2 annullata. "+ex);
        }
        finally
        {
            Mats.Clear();
            root=null;
        }
    }

    static bool HasVolume(Transform parent,string name)
    {
        Transform t=parent.Find(name);
        if(t!=null && t.GetComponent<MeshRenderer>()!=null && t.GetComponent<BoxCollider>()!=null) return true;
        Debug.LogError("QuestZero: volume previsto non trovato: "+name);
        return false;
    }

    static bool HasDesk(Transform parent,string name)
    {
        Transform t=parent.Find(name);
        if(t!=null && t.Find("Piano")!=null) return true;
        Debug.LogError("QuestZero: piano del banco non trovato: "+name);
        return false;
    }

    static bool Load(string key,string refined,string original)
    {
        Material m=AssetDatabase.LoadAssetAtPath<Material>(Refined+refined+".mat");
        if(m==null) m=AssetDatabase.LoadAssetAtPath<Material>(Original+original+".mat");
        if(m==null) {Debug.LogError("QuestZero: materiale mancante "+key);return false;}
        Mats.Add(key,m);
        return true;
    }

    static Transform Group(Transform parent,string name)
    {
        GameObject g=new GameObject(name);
        g.transform.SetParent(parent,false);
        return g.transform;
    }

    // I cubi del blockout hanno pivot al centro; questi gruppi lo riportano al pavimento o al piano del banco.
    static Transform AtBottom(Transform parent,Transform source,string name)
    {
        Transform g=Group(parent,name);
        g.position=source.TransformPoint(new Vector3(0,-.5f,0));
        g.rotation=source.rotation;
        return g;
    }

    static Transform AtTop(Transform parent,Transform source,string name)
    {
        Transform g=Group(parent,name);
        g.position=source.TransformPoint(new Vector3(0,.5f,0));
        g.rotation=source.rotation;
        return g;
    }

    static GameObject Part(Transform p,string name,PrimitiveType type,Vector3 position,Vector3 scale,
        string mat,bool collide=false,Quaternion? rotation=null)
    {
        GameObject g=GameObject.CreatePrimitive(type);
        g.name=name;
        g.transform.SetParent(p,false);
        g.transform.localPosition=position;
        g.transform.localRotation=rotation??Quaternion.identity;
        g.transform.localScale=scale;
        g.GetComponent<MeshRenderer>().sharedMaterial=Mats[mat];
        Collider c=g.GetComponent<Collider>();
        if(!collide && c!=null) Object.DestroyImmediate(c);
        if(collide && c!=null) colliders++;
        parts++;
        return g;
    }

    static GameObject Box(Transform p,string name,float x,float y,float z,float w,float h,float d,string mat,
        bool collide=false,Quaternion? rot=null)
    {
        return Part(p,name,PrimitiveType.Cube,new Vector3(x,y,z),new Vector3(w,h,d),mat,collide,rot);
    }

    static void Wheel(Transform p,float x,float y,float z,float diameter,float width)
    {
        // Il cilindro Unity ha altezza intrinseca 2 e diametro 1; asse orizzontale X.
        Part(p,"Ruota",PrimitiveType.Cylinder,new Vector3(x,y,z),
            new Vector3(diameter,width*.5f,diameter),"Gomma",false,Quaternion.Euler(0,0,90));
        Part(p,"Mozzo",PrimitiveType.Cylinder,new Vector3(x,y,z),
            new Vector3(diameter*.42f,width*.56f,diameter*.42f),"Telaio",false,Quaternion.Euler(0,0,90));
    }

    static void Rod(Transform p,string name,Vector3 a,Vector3 b,float width,string mat)
    {
        Vector3 v=b-a;
        Box(p,name,(a.x+b.x)*.5f,(a.y+b.y)*.5f,(a.z+b.z)*.5f,width,v.magnitude,width,mat,false,
            Quaternion.FromToRotation(Vector3.up,v.normalized));
    }

    static void Vehicle(Transform p,int index)
    {
        // Stallo 1.80 x 2.10 m; veicolo compatto entro 0.90 x 1.80 m.
        // Il gruppo rimane modificabile/toggleabile per le future varianti.
        Transform vehicle=Group(p,"Carrello_compatto");
        Box(vehicle,"Chassis",0,.23f,-.41f,.84f,.22f,.84f,"Gomma",true);
        Box(vehicle,"Cofano batteria",0,.52f,-.43f,.76f,.40f,.72f,"Arancio",true);
        Box(vehicle,"Coperchio",0,.75f,-.43f,.74f,.06f,.70f,"Gomma");
        Box(vehicle,"Pannello frontale",0,.47f,-.795f,.44f,.14f,.02f,"Blu");
        Box(vehicle,"Maniglia frontale",0,.65f,-.80f,.19f,.03f,.035f,"Telaio");
        foreach(float x in new[]{-.29f,.29f})
        {
            Box(vehicle,"Montante mast",x,.94f,.035f,.09f,1.76f,.13f,"Gomma",true);
            Box(vehicle,"Guida mast",x,.94f,.115f,.035f,1.70f,.035f,"Telaio");
        }
        Box(vehicle,"Traversa superiore",0,1.78f,.035f,.66f,.11f,.13f,"Gomma",true);
        Box(vehicle,"Traversa portaforche",0,.28f,.135f,.65f,.14f,.14f,"Telaio",true);
        foreach(float x in new[]{-.23f,.23f})
        {
            Box(vehicle,"Supporto forca",x,.27f,.20f,.105f,.28f,.085f,"Telaio",true);
            Box(vehicle,"Forca",x,.11f,.53f,.105f,.065f,.68f,"Telaio",true);
        }
        foreach(float x in new[]{-.37f,.37f})
        {
            Box(vehicle,"Braccio stabilizzatore",x,.14f,.46f,.105f,.13f,.77f,"Arancio",true);
            Wheel(vehicle,x,.095f,.78f,.17f,.07f);
            Wheel(vehicle,x,.14f,-.63f,.25f,.095f);
        }
        Rod(vehicle,"Timone",new Vector3(0,.73f,-.58f),new Vector3(0,1.22f,-.73f),.055f,"Gomma");
        Box(vehicle,"Impugnatura",0,1.23f,-.73f,.32f,.065f,.09f,"Gomma");
        Box(vehicle,"Pannello comando",0,1.27f,-.73f,.12f,.025f,.075f,"Blu");
        Box(vehicle,"Indicatore",0,1.288f,-.73f,.045f,.012f,.04f,"Verde");

        // Delimitazione dello stallo, pittura non collidente.
        foreach (float x in new[]{-.85f,.85f})
            Box(p,"Linea stallo",x,.018f,0,.07f,.006f,2.0f,"Giallo");
        foreach (float z in new[]{-.99f,.99f})
            Box(p,"Linea stallo",0,.018f,z,1.76f,.006f,.07f,"Giallo");

        // Colonnina compatta all'interno dello stallo, non nel passaggio.
        Transform charger=Group(p,"Colonnina_ricarica");
        charger.localPosition=new Vector3(.67f,0,.76f);
        Box(charger,"Base",0,.07f,0,.25f,.14f,.32f,"Telaio",true);
        Box(charger,"Armadio",0,.58f,0,.24f,.90f,.24f,"Blu",true);
        Box(charger,"Pannello",0,.83f,-.13f,.19f,.23f,.018f,"Bianco");
        Box(charger,"Display",0,.87f,-.143f,.125f,.07f,.012f,"Gomma");
        Box(charger,"Spia",0,.78f,-.143f,.045f,.035f,.012f,"Verde");
    }

    static void Packing(Transform p,bool printerSide)
    {
        // Piano originale 2.10 x 1.00 m; tutti gli accessori appoggiano sopra.
        float side = printerSide ? -1f : 1f;
        Computer(p,false,side*.57f,-.13f);
        Box(p,"Bilancia base",-side*.12f,.05f,.04f,.39f,.10f,.40f,"Telaio");
        Box(p,"Piano bilancia",-side*.12f,.115f,.04f,.36f,.035f,.35f,"Bianco");
        Box(p,"Display bilancia",-side*.12f,.13f,-.195f,.19f,.065f,.065f,"Gomma");
        Carton(p,-side*.65f,.16f,.12f,.44f,.32f,.35f,"Cartone");
        Box(p,"Stampante etichette",side*.73f,.105f,.28f,.25f,.21f,.23f,"Blu");
        Box(p,"Fessura stampante",side*.73f,.11f,.154f,.145f,.018f,.012f,"Gomma");
        Box(p,"Etichetta in uscita",side*.73f,.089f,.10f,.105f,.007f,.11f,"Bianco");
    }

    static void Computer(Transform p,bool accessories,float x=0f,float z=0f)
    {
        Box(p,"Base monitor",x,.025f,z+.13f,.28f,.05f,.22f,"Gomma");
        Box(p,"Supporto monitor",x,.15f,z+.13f,.055f,.24f,.065f,"Telaio");
        Box(p,"Monitor",x,.36f,z+.13f,.53f,.32f,.055f,"Gomma");
        Box(p,"Schermo",x,.36f,z+.098f,.49f,.28f,.009f,"Blu");
        Box(p,"Barra schermata",x,.46f,z+.092f,.45f,.025f,.006f,"Bianco");
        Box(p,"Tastiera",x,.023f,z-.13f,.42f,.035f,.15f,"Gomma");
        Box(p,"Mouse",x+.30f,.022f,z-.13f,.075f,.038f,.11f,"Gomma");
        if(accessories)
        {
            Box(p,"Cartellina",x-.62f,.023f,z-.11f,.30f,.038f,.22f,"Blu");
            Box(p,"Fogli",x-.62f,.046f,z-.11f,.27f,.008f,.19f,"Bianco");
        }
    }

    static void Carton(Transform p,float x,float y,float z,float w,float h,float d,string mat)
    {
        Box(p,"Collo",x,y,z,w,h,d,mat);
        Box(p,"Nastro",x,y+h*.5f+.003f,z,.045f,.006f,d*.99f,"Nastro");
        Box(p,"Etichetta",x+w*.24f,y+h*.12f,z-d*.5f-.003f,w*.24f,h*.19f,.006f,"Bianco");
    }

    static void BuildTransitPallets(Transform p)
    {
        // Ogni area MT ha ingombro 2.80 x 3.30 m e altezza del carico originale 1.10 m.
        foreach(float cx in new[]{-.70f,.70f})
        foreach(float cz in new[]{-.825f,.825f})
        {
            Transform pallet=Group(p,"Pallet_in_attesa");
            pallet.localPosition=new Vector3(cx,0,cz);
            foreach(float x in new[]{-.45f,0,.45f})
                Box(pallet,"Longherone",x,.045f,0,.12f,.09f,1.57f,"Legno");
            for(int i=0;i<5;i++)
                Box(pallet,"Tavola",0,.12f,-.64f+i*.32f,1.34f,.06f,.25f,"Legno");
            for(int row=0;row<2;row++)
            for(int col=0;col<2;col++)
            {
                float x=row==0?-.335f:.335f;
                float z=col==0?-.39f:.39f;
                Carton(pallet,x,.385f,z,.65f,.47f,.75f,row==0?"Cartone":"Cartone2");
                Carton(pallet,x,.855f,z,.65f,.46f,.75f,col==0?"Cartone2":"Cartone");
            }
        }
    }
}
