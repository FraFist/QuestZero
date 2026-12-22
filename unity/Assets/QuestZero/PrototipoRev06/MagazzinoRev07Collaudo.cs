// QuestZero - Rev07, seconda revisione dopo il collaudo di Paola.
// Geometria persistente; comandi E e trasporto cabina esclusivamente nel collaudo desktop.
// La logica di valutazione e il client XR originali restano separati.
using System;
using UnityEngine;
#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;
#endif

public sealed class MagazzinoRev07Collaudo : MonoBehaviour
{
    [Serializable] public sealed class Anta
    {
        public Transform parte;
        public Vector3 chiusa, aperta;
    }
    [Serializable] public sealed class Piano
    {
        public Collider chiamata;
        public BoxCollider barriera;
        public Anta[] ante;
        public Renderer indicatore;
    }
    [Serializable] public sealed class Sedia
    {
        public Collider[] sensori;
        public Transform sedile;
        public Transform orientamento;
    }
    public Camera vista;
    public Behaviour camminata;
    public Transform cabina;
    public Transform vano;
    public Piano[] piani;
    public Anta[] anteCabina;
    public BoxCollider barrieraCabina;
    public Collider[] pulsantiInterni;
    public Renderer indicatoreCabina;
    public Material numero0,numero1;
    public Sedia[] sedie;
    public float quotaSuperiore=4.08f;
#if UNITY_EDITOR
    enum Stato { Chiuso,Apertura,Aperto,Chiusura,Viaggio }
    Stato stato;
    int piano,destinazione;
    float apertura,viaggio,inizioViaggio;
    bool passeggero,seduto;
    Vector3 posizionePasseggero,primaSeduta,offsetCamera;
    Quaternion orientamentoPrimaSeduta;
    CharacterController cc;
    string suggerimento;
    float pitch;

    void Start()
    {
        cc=GetComponent<CharacterController>();
        piano=destinazione=0;
        stato=Stato.Chiuso;
        apertura=0;
        cabina.localPosition=Vector3.zero;
        AggiornaPorte();
        Indicatori();
    }
    bool DentroCabina()
    {
        Vector3 p=vano.InverseTransformPoint(transform.position);
        return p.x>-.32f&&p.x<.49f&&Mathf.Abs(p.z)<.60f&&Mathf.Abs(p.y-cabina.localPosition.y)<.22f;
    }
    bool SullaSoglia()
    {
        Vector3 p=vano.InverseTransformPoint(transform.position);
        return p.x> -1.03f&&p.x<-.30f&&Mathf.Abs(p.z)<.94f&&Mathf.Abs(p.y-cabina.localPosition.y)<.45f;
    }
    void Richiedi(int n)
    {
        if(stato==Stato.Viaggio||seduto)return;
        destinazione=n;
        if(piano==n){stato=Stato.Apertura;return;}
        if(SullaSoglia()){destinazione=piano;stato=Stato.Apertura;return;}
        stato=Stato.Chiusura;
    }
    void AvviaViaggio()
    {
        passeggero=DentroCabina();
        posizionePasseggero=vano.InverseTransformPoint(transform.position)-cabina.localPosition;
        inizioViaggio=cabina.localPosition.y;
        viaggio=0;stato=Stato.Viaggio;
    }
    void AggiornaPorte()
    {
        for(int i=0;i<piani.Length;i++)
        {
            float a=(i==piano&&stato!=Stato.Viaggio)?apertura:0;
            Posa(piani[i].ante,a);
            piani[i].barriera.enabled=a<.98f;
        }
        Posa(anteCabina,stato==Stato.Viaggio?0:apertura);
        barrieraCabina.enabled=stato==Stato.Viaggio||apertura<.98f;
    }
    static void Posa(Anta[] ante,float valore)
    {
        float t=Mathf.SmoothStep(0,1,valore);
        foreach(var a in ante)a.parte.localPosition=Vector3.Lerp(a.chiusa,a.aperta,t);
    }
    void Indicatori()
    {
        var m=piano==0?numero0:numero1;
        foreach(var p in piani)if(p.indicatore!=null)p.indicatore.sharedMaterial=m;
        if(indicatoreCabina!=null)indicatoreCabina.sharedMaterial=m;
    }
    void LateUpdate()
    {
        if(cc==null||vista==null||Keyboard.current==null)return;
        var k=Keyboard.current;
        suggerimento=null;
        if(seduto)
        {
            if(k.eKey.wasPressedThisFrame||k.rKey.wasPressedThisFrame){Alzati();return;}
            if(k.escapeKey.wasPressedThisFrame){Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
            if(Mouse.current!=null&&Mouse.current.leftButton.wasPressedThisFrame){Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;}
            if(Cursor.lockState==CursorLockMode.Locked&&Mouse.current!=null)
            {
                var look=Mouse.current.delta.ReadValue()*.12f;
                transform.Rotate(0,look.x,0,Space.Self);
                pitch=Mathf.Clamp(pitch-look.y,-70,70);
                vista.transform.localRotation=Quaternion.Euler(pitch,0,0);
            }
            suggerimento="Alzati dalla sedia";
            return;
        }
        if(k.rKey.wasPressedThisFrame)passeggero=false;
        float dt=Time.deltaTime;
        switch(stato)
        {
            case Stato.Apertura:
                apertura=Mathf.MoveTowards(apertura,1,dt/1.1f);
                if(apertura>=1)stato=Stato.Aperto;
                break;
            case Stato.Chiusura:
                if(SullaSoglia()){destinazione=piano;stato=Stato.Apertura;break;}
                apertura=Mathf.MoveTowards(apertura,0,dt/1.1f);
                if(apertura<=0)
                {
                    if(destinazione==piano)stato=Stato.Chiuso;
                    else AvviaViaggio();
                }
                break;
            case Stato.Viaggio:
                viaggio=Mathf.MoveTowards(viaggio,1,dt/3.5f);
                float y=Mathf.Lerp(inizioViaggio,destinazione==0?0:quotaSuperiore,Mathf.SmoothStep(0,1,viaggio));
                cabina.localPosition=new Vector3(0,y,0);
                if(passeggero)
                {
                    // Il controller accompagna il pavimento per tutto il viaggio; niente salto tra piani.
                    cc.enabled=false;
                    transform.position=vano.TransformPoint(cabina.localPosition+posizionePasseggero);
                    cc.enabled=true;
                }
                if(viaggio>=1){piano=destinazione;stato=Stato.Apertura;passeggero=false;Indicatori();}
                break;
        }
        AggiornaPorte();
        if(Cursor.lockState!=CursorLockMode.Locked)return;
        var hits=Physics.RaycastAll(vista.ViewportPointToRay(new Vector3(.5f,.5f,0)),2.5f,~0,QueryTriggerInteraction.Collide);
        Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));
        foreach(var hit in hits)
        {
            for(int i=0;i<piani.Length;i++)if(hit.collider==piani[i].chiamata)
            {
                suggerimento="Chiama montacarichi";
                if(k.eKey.wasPressedThisFrame)Richiedi(i);
                return;
            }
            for(int i=0;i<pulsantiInterni.Length;i++)if(hit.collider==pulsantiInterni[i]&&DentroCabina())
            {
                suggerimento=i==0?"Vai al piano terra":"Vai al soppalco";
                if(k.eKey.wasPressedThisFrame)Richiedi(i);
                return;
            }
            foreach(var s in sedie)if(Array.IndexOf(s.sensori,hit.collider)>=0)
            {
                suggerimento="Siediti";
                if(k.eKey.wasPressedThisFrame&&stato!=Stato.Viaggio)Siediti(s);
                return;
            }
            if(!hit.collider.isTrigger)break;
        }
    }
    void Siediti(Sedia s)
    {
        // Torna nel punto di accesso precedente quando si alza: niente compenetrazione.
        primaSeduta=transform.position;orientamentoPrimaSeduta=transform.rotation;
        offsetCamera=vista.transform.localPosition;
        if(camminata!=null)camminata.enabled=false;
        cc.enabled=false;
        transform.SetPositionAndRotation(s.sedile.TransformPoint(new Vector3(0,.5f,0)),s.orientamento.rotation);
        vista.transform.localPosition=new Vector3(0,.79f,0);
        vista.transform.localRotation=Quaternion.identity;
        pitch=0;seduto=true;
        Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;
    }
    void Alzati()
    {
        transform.SetPositionAndRotation(primaSeduta,orientamentoPrimaSeduta);
        vista.transform.localPosition=offsetCamera;vista.transform.localRotation=Quaternion.identity;
        cc.enabled=true;if(camminata!=null)camminata.enabled=true;
        seduto=false;Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;
    }
    void OnGUI()
    {
        if(!string.IsNullOrEmpty(suggerimento)&&Cursor.lockState==CursorLockMode.Locked)
            GUI.Box(new Rect(Screen.width*.5f-190,Screen.height*.82f,380,34),"E  -  "+suggerimento);
        if(stato==Stato.Viaggio&&passeggero)
            GUI.Box(new Rect(Screen.width*.5f-120,Screen.height*.69f,240,30),"Montacarichi in movimento");
    }
#endif
}

#if UNITY_EDITOR
internal static class MagazzinoRev07CollaudoEditor
{
    const string ScenePath="Assets/QuestZero/Scene/Magazzino_Rev06_Blockout.unity";
    const string GroupName="09_Collaudo_e_correzioni";
    const string Folder="Assets/QuestZero/Materiali/MagazzinoRev07_Collaudo";
    const string PrevFolder="Assets/QuestZero/Materiali/MagazzinoRev07_Correzioni";
    const string UndoName="QuestZero collaudo Rev07";
    const float Upper=4.08f;
    static Transform root;
    static Dictionary<string,Material> mat=new Dictionary<string,Material>();
    static Mesh bevel;
    static List<MagazzinoRev07Correzioni.Interazione> targets=new List<MagazzinoRev07Correzioni.Interazione>();
    static List<MagazzinoRev07Collaudo.Sedia> sedie=new List<MagazzinoRev07Collaudo.Sedia>();

    [MenuItem("QuestZero/Magazzino/Completa collaudo Rev07 - fase 5")]
    public static void Apply()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        var scene=SceneManager.GetActiveScene();
        root=null;GameObject player=null;
        foreach(var g in scene.GetRootGameObjects())
        {
            if(g.name=="Magazzino_Rev06")root=g.transform;
            if(g.name=="Prova geometrica - Giocatore")player=g;
        }
        var previous=player==null?null:player.GetComponent<MagazzinoRev07Correzioni>();
        var phase=root==null?null:root.Find("08_Correzioni_Rev07");
        if(scene.path!=ScenePath||phase==null||previous==null||previous.vista==null)
        {EditorUtility.DisplayDialog("QuestZero","Apri Magazzino_Rev06_Blockout con le correzioni della fase 4 già applicate.","OK");return;}
        if(root.Find(GroupName)!=null)
        {EditorUtility.DisplayDialog("QuestZero","Fase 5 già applicata.","OK");return;}
        if(scene.isDirty&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        if(!EditorUtility.DisplayDialog("QuestZero","Riparo gradini, etichette, contenitori, sedie e portone merci. Rendo percorribile il montacarichi nella sola prova desktop, conservando i riferimenti di scenario. Il client VR originale non viene modificato.","Applica","Annulla"))return;
        Undo.IncrementCurrentGroup();
        int undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName(UndoName);
        try
        {
            targets.Clear();sedie.Clear();mat.Clear();Prepare();
            var work=Group(root,GroupName);Undo.RegisterCreatedObjectUndo(work.gameObject,UndoName);
            foreach(var t in previous.interazioni)if(t!=null&&t.gruppoEsclusivo==0)targets.Add(t);
            EditorUtility.DisplayProgressBar("QuestZero","Scale, targhe e sedute",.20f);
            Stairs();
            // Questi testi della fase 4 usavano lo shader TextMesh non occludente.
            foreach(var t in phase.GetComponentsInChildren<TextMesh>(true))
            {var r=t.GetComponent<Renderer>();Undo.RecordObject(r,UndoName);r.enabled=false;}
            Chairs();
            Bins(Group(work,"01_Cassonetti"),Required(phase,"05_Contenitori_rifiuti"));
            Hoses(Group(work,"02_Targhe_naspi"),Required(phase,"06_Naspi_ancorati"));
            EditorUtility.DisplayProgressBar("QuestZero","Portone merci e locali",.43f);
            Portone(Group(work,"03_Portone_merci"));
            Rooms(Group(work,"04_Locali_e_impianti"));
            EditorUtility.DisplayProgressBar("QuestZero","Vano, cabina e porte interbloccate",.68f);
            var controller=Undo.AddComponent<MagazzinoRev07Collaudo>(player);
            controller.vista=previous.vista;
            controller.camminata=player.GetComponent<MagazzinoRev06Camminata>();
            controller.sedie=sedie.ToArray();
            Elevator(Group(work,"05_Montacarichi_funzionante"),phase,controller);
            Undo.RecordObject(previous,UndoName);previous.interazioni=targets.ToArray();
            EditorUtility.SetDirty(previous);EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);
            Undo.CollapseUndoOperations(undo);Selection.activeGameObject=work.gameObject;
            Debug.Log("QuestZero: fase 5 pronta. Verifica camminata, sedie, cassonetti, portone, cabina e ritorno al piano terra.");
        }
        catch(Exception ex){Undo.RevertAllDownToGroup(undo);Debug.LogError("QuestZero: fase 5 annullata: "+ex);}
        finally{EditorUtility.ClearProgressBar();targets.Clear();sedie.Clear();mat.Clear();root=null;}
    }
    static Transform Required(Transform parent,string path)
    {
        var t=parent==null?null:parent.Find(path);
        if(t==null)throw new InvalidOperationException("Oggetto mancante: "+path);
        return t;
    }
    static Transform Group(Transform parent,string name)
    {var g=new GameObject(name);g.transform.SetParent(parent,false);return g.transform;}
    static Transform At(Transform parent,string name,Vector3 position,Quaternion rotation)
    {var t=Group(parent,name);t.SetPositionAndRotation(position,rotation);return t;}
    static void Hide(Transform t,bool colliders=false)
    {
        foreach(var r in t.GetComponentsInChildren<Renderer>(true)){Undo.RecordObject(r,UndoName);r.enabled=false;}
        if(colliders)foreach(var c in t.GetComponentsInChildren<Collider>(true)){Undo.RecordObject(c,UndoName);c.enabled=false;}
    }
    static Material Load(string name)
    {
        var m=AssetDatabase.LoadAssetAtPath<Material>(PrevFolder+"/"+name+".mat");
        if(m==null)throw new InvalidOperationException("Materiale fase 4 assente: "+name);
        return m;
    }
    static Material Original(string key)
    {
        var m=AssetDatabase.LoadAssetAtPath<Material>("Assets/QuestZero/Materiali/MagazzinoRev06_Rifinitura/"+key+".mat");
        if(m==null)m=AssetDatabase.LoadAssetAtPath<Material>("Assets/QuestZero/Materiali/MagazzinoRev06_Blockout/"+key+".mat");
        if(m==null)throw new InvalidOperationException("Materiale mancante "+key);
        return m;
    }
    static void Prepare()
    {
        if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/QuestZero/Materiali","MagazzinoRev07_Collaudo");
        mat["steel"]=Load("Acciaio_satinato");mat["dark"]=Load("Acciaio_verniciato");
        mat["black"]=Load("Gomma_antracite");mat["bin"]=Load("Polietilene_grigio");
        mat["white"]=Load("Bianco_pannello");mat["green"]=Original("Verde");mat["wall"]=Original("Facciata");
        mat["blue"]=Original("Blu");mat["red"]=Original("Rosso");mat["cement"]=Original("Cemento");
        bevel=AssetDatabase.LoadAssetAtPath<Mesh>(PrevFolder+"/Mesh_smusso.asset");
        foreach(var kv in Labels)mat[kv.Key]=TextureMaterial(kv.Key,kv.Value);
    }
    static Material TextureMaterial(string name,string encoded)
    {
        string texPath=Folder+"/Tex_"+name+".asset";
        var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        if(texture==null)
        {
            texture=new Texture2D(2,2,TextureFormat.RGBA32,true);
            if(!texture.LoadImage(Convert.FromBase64String(encoded)))throw new InvalidOperationException("Texture "+name);
            texture.wrapMode=TextureWrapMode.Clamp;texture.filterMode=FilterMode.Bilinear;
            AssetDatabase.CreateAsset(texture,texPath);
        }
        string path=Folder+"/Targa_"+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m==null)
        {
            var shader=Shader.Find("Universal Render Pipeline/Unlit");
            if(shader==null)throw new InvalidOperationException("URP Unlit mancante.");
            m=new Material(shader);
            m.SetTexture("_BaseMap",texture);
            m.SetFloat("_Surface",0);m.SetFloat("_Cull",2);m.SetFloat("_ZWrite",1);m.renderQueue=2000;
            AssetDatabase.CreateAsset(m,path);
        }
        return m;
    }
    static GameObject B(Transform p,string name,float x,float y,float z,float w,float h,float d,string material,bool solid=false,bool rounded=false)
    {
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(p,false);
        g.transform.localPosition=new Vector3(x,y,z);g.transform.localScale=new Vector3(w,h,d);
        g.GetComponent<MeshRenderer>().sharedMaterial=mat[material];
        if(rounded&&bevel!=null)g.GetComponent<MeshFilter>().sharedMesh=bevel;
        if(!solid)Object.DestroyImmediate(g.GetComponent<BoxCollider>());
        return g;
    }
    static Renderer Targa(Transform p,string name,string key,Vector3 pos,float yaw,float w,float h)
    {
        var g=GameObject.CreatePrimitive(PrimitiveType.Quad);g.name=name;g.transform.SetParent(p,false);
        g.transform.localPosition=pos;g.transform.localRotation=Quaternion.Euler(0,yaw,0);
        g.transform.localScale=new Vector3(w,h,1);
        Object.DestroyImmediate(g.GetComponent<Collider>());
        var r=g.GetComponent<MeshRenderer>();r.sharedMaterial=mat[key];
        r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        return r;
    }
    static BoxCollider Sensor(GameObject obj)
    {
        var c=obj.GetComponent<BoxCollider>();if(c==null)c=obj.AddComponent<BoxCollider>();
        c.isTrigger=true;return c;
    }
    static BoxCollider Invisible(Transform p,string name,Vector3 pos,Vector3 size)
    {
        var t=Group(p,name);t.localPosition=pos;
        var c=t.gameObject.AddComponent<BoxCollider>();c.size=size;return c;
    }
    static void Stairs()
    {
        foreach(string name in new[]{"SC1","SC2"})
        {
            var steps=Required(root,"Scale/"+name+"/Gradini e pianerottolo");
            foreach(Transform t in steps)
            {
                if(!t.name.StartsWith("Rampa2_"))continue;
                Undo.RecordObject(t,UndoName);
                float top=t.localPosition.y+t.localScale.y*.5f;
                var s=t.localScale;s.y=.181f;s.z+=.002f;t.localScale=s;
                var p=t.localPosition;p.y=top-s.y*.5f;t.localPosition=p;
            }
        }
    }
    static void Chairs()
    {
        var office=Required(root,"07_Dettaglio_uffici_copertura/02_Ufficio_e_minuteria");
        foreach(string id in new[]{"Scrivania PC1","Scrivania PC2","Controllo ordini"})
        {
            var chair=Required(office,id+"_Seduta");var seat=Required(chair,"Sedile");
            var back=Required(chair,"Schienale");
            var a=seat.GetComponent<BoxCollider>();if(a==null)a=Undo.AddComponent<BoxCollider>(seat.gameObject);
            var b=back.GetComponent<BoxCollider>();if(b==null)b=Undo.AddComponent<BoxCollider>(back.gameObject);
            // Base solida, non un volume pieno fino allo schienale.
            var baseCollider=Undo.AddComponent<BoxCollider>(chair.gameObject);
            baseCollider.center=new Vector3(0,.085f,-.19f);baseCollider.size=new Vector3(.47f,.17f,.47f);
            sedie.Add(new MagazzinoRev07Collaudo.Sedia{sensori=new Collider[]{a,b,baseCollider},sedile=seat,orientamento=chair});
        }
    }
    static Transform AtX(Transform group,string name,float x)
    {
        Transform best=null;float diff=.001f;
        foreach(Transform t in group)
            if(t.name==name&&Mathf.Abs(t.localPosition.x-x)<diff){best=t;diff=Mathf.Abs(t.localPosition.x-x);}
        if(best==null)throw new InvalidOperationException(name+" non trovato in "+group.name);
        return best;
    }
    static void Bins(Transform work,Transform groups)
    {
        foreach(Transform group in groups)
        {
            bool invert=group.name.StartsWith("Aree_operative");
            float sign=invert?1:-1; // RF1 affaccia verso il magazzino, non verso la parete sud.
            var bodies=new List<Transform>();
            foreach(Transform t in group)if(t.name=="Vasca sagomata")bodies.Add(t);
            foreach(var body in bodies)
            {
                float x=body.localPosition.x,w=body.localScale.x,d=body.localScale.z;
                var oldLid=AtX(group,"Coperchio",x);var handle=AtX(group,"Maniglia",x);
                var plaque=AtX(group,"Etichetta",x);
                Hide(body);Hide(plaque);Hide(oldLid);Hide(handle);Hide(AtX(group,"Bordo vasca",x));
                var g=At(work,group.name+"_Vasca",group.TransformPoint(new Vector3(x,0,0)),group.rotation);
                // Vero recipiente cavo con bordo, pareti e fondo; il collider planimetrico resta.
                B(g,"Fondo",0,.14f,0,w,.14f,d,"bin",false,true);
                foreach(float side in new[]{-1f,1f})
                {
                    B(g,"Fianco",side*(w*.5f-.028f),.56f,0,.056f,.86f,d,"bin",false,true);
                    B(g,"Parete",0,.56f,side*(d*.5f-.028f),w-.10f,.86f,.056f,"bin",false,true);
                    B(g,"Bordo laterale",side*(w*.5f-.018f),.99f,0,.07f,.095f,d+.025f,"dark",false,true);
                    B(g,"Bordo frontale",0,.99f,side*(d*.5f-.018f),w-.06f,.095f,.07f,"dark",false,true);
                }
                Targa(g,"Etichetta rifiuti","waste",new Vector3(0,.74f,sign*(d*.5f+.003f)),invert?180:0,.35f,.13f);
                var pivot=Group(g,"Cerniera coperchio");
                pivot.localPosition=new Vector3(0,1.055f,-sign*d*.48f);
                var lid=B(pivot,"Coperchio mobile",0,0,sign*d*.48f,w+.02f,.075f,d+.04f,
                    oldLid.GetComponent<Renderer>().sharedMaterial==Original("Verde")?"green":"blue",false,true);
                B(pivot,"Impugnatura",0,.047f,sign*d*.79f,.25f,.045f,.07f,"dark",false,true);
                var sensor=Sensor(lid);
                var front=Invisible(g,"Sensore apertura",new Vector3(0,.87f,sign*(d*.5f+.035f)),new Vector3(w*.82f,.20f,.045f));front.isTrigger=true;
                targets.Add(new MagazzinoRev07Correzioni.Interazione{nome="Apri / chiudi cassonetto",
                    sensori=new Collider[]{sensor,front},secondi=.75f,
                    movimenti=new[]{new MagazzinoRev07Correzioni.Movimento{parte=pivot,rotazione=true,rotAperta=new Vector3(-sign*98,0,0)}}});
            }
        }
    }
    static void Hoses(Transform work,Transform groups)
    {
        foreach(Transform group in groups)
        {
            var old=Required(group,"Targa naspo");Hide(old);
            var g=At(work,group.name+"_Targa",group.position,group.rotation);
            Targa(g,"Naspo","hose",new Vector3(0,1.43f,-.16f),0,.35f,.075f);
        }
    }
    static void Portone(Transform g)
    {
        g.localPosition=new Vector3(23.75f,0,-34.76f);
        // Il vano originale è 4,50 m x 3,80 m. La serranda non altera le uscite pedonali.
        B(g,"Cassonetto avvolgibile",0,3.98f,0,4.52f,.34f,.32f,"dark",false,true);
        foreach(float x in new[]{-2.22f,2.22f})B(g,"Guida laterale",x,1.90f,0,.06f,3.80f,.17f,"steel",true);
        Targa(g,"Portone merci interno","gate",new Vector3(0,4.25f,.09f),180,1.45f,.24f);
        Targa(g,"Portone merci esterno","gate",new Vector3(0,4.25f,-.09f),0,1.45f,.24f);
        var screen=B(g,"Collider serranda",0,3.76f,0,4.36f,.08f,.07f,"steel",true);
        screen.GetComponent<Renderer>().enabled=false;
        var moves=new List<MagazzinoRev07Correzioni.Movimento>{
            new MagazzinoRev07Correzioni.Movimento{parte=screen.transform,posizione=true,scala=true,
            chiusa=new Vector3(0,1.90f,0),aperta=new Vector3(0,3.76f,0),
            scalaChiusa=new Vector3(4.36f,3.80f,.07f),scalaAperta=new Vector3(4.36f,.08f,.07f),
            controlloGiocatore=screen.GetComponent<BoxCollider>()}};
        for(int i=0;i<25;i++)
        {
            float y=.076f+i*.152f;
            var slat=B(g,"Lamella "+i,0,y,0,4.36f,.151f,.08f,"steel",false,true);
            moves.Add(new MagazzinoRev07Correzioni.Movimento{parte=slat.transform,posizione=true,
                chiusa=slat.transform.localPosition,aperta=slat.transform.localPosition+Vector3.up*3.84f,
                lamella=true,quotaCassonetto=3.82f,renderLamella=slat.GetComponent<Renderer>()});
            slat.transform.localPosition+=Vector3.up*3.84f;slat.GetComponent<Renderer>().enabled=false;
        }
        var sensors=new List<Collider>{screen.GetComponent<BoxCollider>()};
        foreach(float z in new[]{-.16f,.16f})
        {
            var panel=B(g,"Comando portone",2.43f,1.30f,z,.18f,.24f,.085f,"dark",false,true);
            var button=B(g,"Pulsante",2.43f,1.27f,z+Mathf.Sign(z)*.052f,.10f,.085f,.035f,"green",false,true);
            sensors.Add(Sensor(button));
            Targa(g,"Targa comando","openclose",new Vector3(2.43f,1.37f,z+Mathf.Sign(z)*.05f),z>0?180:0,.15f,.065f);
        }
        targets.Add(new MagazzinoRev07Correzioni.Interazione{nome="Apri / chiudi portone merci",sensori=sensors.ToArray(),
            iniziale=true,secondi=2.8f,movimenti=moves.ToArray()});
    }
    static void Rooms(Transform group)
    {
        // Funzioni riprese dalla Rev07. Non inventare stanze o allargare gli ingombri.
        Targa(group,"Servizi","services",new Vector3(2f,2.35f,-9.13f),0,.85f,.20f);
        Targa(group,"Imballaggio","packing",new Vector3(10.8f,2.35f,-9.13f),0,.92f,.20f);
        Targa(group,"Ufficio logistica","office",new Vector3(10.8f,Upper+2.35f,-6.11f),0,.92f,.20f);
        // Arredo di servizio addossato alla parete nord: non occupa il varco né l'accesso a QG.
        var cabinet=Group(group,"Armadio manutenzione");cabinet.localPosition=new Vector3(.85f,0,-.52f);
        B(cabinet,"Armadio metallico",0,.98f,0,.95f,1.96f,.72f,"dark",true,true);
        foreach(float x in new[]{-.23f,.23f})
        {
            B(cabinet,"Anta",x,.99f,-.367f,.445f,1.85f,.036f,"steel",false,true);
            B(cabinet,"Maniglia",x+(x<0?.16f:-.16f),.99f,-.404f,.04f,.16f,.04f,"black",false,true);
        }
        // VENT e LAV rappresentati come attrezzature sulla parete della ricarica.
        var vent=Group(group,"Ventilazione");vent.localPosition=new Vector3(29.42f,2.7f,-3.6f);
        B(vent,"Griglia",0,0,0,.10f,.48f,.64f,"steel",false,true);
        for(int i=0;i<8;i++)B(vent,"Alette",-.064f,-.18f+i*.05f,0,.025f,.022f,.57f,"dark");
        Targa(vent,"Ventilazione","vent",new Vector3(-.072f,.36f,0),90,.58f,.13f);
        var lav=Group(group,"Lavaocchi");lav.localPosition=new Vector3(29.24f,0,-5);
        B(lav,"Supporto",0,.91f,0,.12f,1.82f,.12f,"steel",false,true);
        B(lav,"Vasca",-.13f,1.05f,0,.33f,.10f,.48f,"green",false,true);
        B(lav,"Getto sinistro",-.16f,1.13f,-.095f,.07f,.12f,.07f,"steel",false,true);
        B(lav,"Getto destro",-.16f,1.13f,.095f,.07f,.12f,.07f,"steel",false,true);
        Targa(lav,"Lavaocchi","wash",new Vector3(-.075f,1.60f,0),90,.44f,.14f);
    }
    static void Elevator(Transform work,Transform phase,MagazzinoRev07Collaudo controller)
    {
        var old=Required(phase,"03_Montacarichi");Undo.RecordObject(old.gameObject,UndoName);old.gameObject.SetActive(false);
        var anchor=Required(root,"05_Punti_scenario_Rev07/MC_Vano_montacarichi");Hide(anchor,true);
        var upper=Required(root,"01_Soppalco");
        var slab=Required(upper,"Est E");
        // Il foro è interamente contenuto nella soletta Est E (x 32..34.8, d 0..12.5).
        // Conserva l'ingombro della cabina da planimetria, ricostruendo solo il solaio attorno.
        if(Mathf.Abs(slab.localScale.x-2.8f)>.05f||Mathf.Abs(slab.localScale.z-12.5f)>.05f)
            throw new InvalidOperationException("Geometria Est E non prevista, annullo per non aprire un foro errato.");
        Hide(slab,true);
        Slab(work,32,0,2.8f,4.5f);
        Slab(work,32,6.5f,2.8f,6f);
        Slab(work,32,4.5f,1.3f,2f);
        Slab(work,34.7f,4.5f,.10f,2f);
        var lift=At(work,"Vano",anchor.position,anchor.rotation);
        controller.vano=lift;
        B(lift,"Parete posteriore",.65f,3.4f,0,.10f,6.8f,2.0f,"wall",true);
        foreach(float z in new[]{-.91f,.91f})B(lift,"Parete laterale",0,3.4f,z,1.4f,6.8f,.18f,"wall",true);
        // Facciata in continuità con traverso delle porte e indicatori, senza fessure.
        B(lift,"Fascia tra i piani",-.65f,3.16f,0,.10f,1.85f,1.66f,"wall",true);
        B(lift,"Fascia superiore",-.65f,6.63f,0,.10f,.34f,1.66f,"wall",true);
        controller.piani=new MagazzinoRev07Collaudo.Piano[2];
        controller.numero0=mat["zero"];controller.numero1=mat["one"];
        for(int i=0;i<2;i++)
        {
            var f=Group(lift,i==0?"Terra":"Soppalco");f.localPosition=new Vector3(0,i*Upper,0);
            B(f,"Architrave senza gap",-.695f,2.29f,0,.13f,.24f,1.76f,"dark",true);
            foreach(float sign in new[]{-1f,1f})B(f,"Stipite",-.695f,1.10f,sign*.79f,.12f,2.20f,.10f,"dark",true);
            var p=new MagazzinoRev07Collaudo.Piano();
            p.ante=Duplex(f,-.68f);
            p.barriera=Invisible(f,"Protezione accesso senza cabina",new Vector3(-.68f,1.10f,0),new Vector3(.10f,2.20f,1.48f));
            B(f,"Cornice indicatore",-.758f,2.47f,0,.045f,.23f,.55f,"dark",false,true);
            p.indicatore=Targa(f,"Indicatore piano","zero",new Vector3(-.783f,2.47f,0),90,.45f,.17f);
            B(f,"Pulsantiera",-.745f,1.19f,.89f,.07f,.27f,.15f,"steel",false,true);
            var call=B(f,"Chiamata",-.80f,1.19f,.89f,.045f,.085f,.085f,"green",false,true);
            p.chiamata=Sensor(call);
            Targa(f,"Chiamata","call",new Vector3(-.785f,1.29f,.89f),90,.12f,.06f);
            controller.piani[i]=p;
        }
        Transform cabin=Group(lift,"Cabina_mobile");controller.cabina=cabin;
        B(cabin,"Pavimento",-.005f,-.015f,0,1.23f,.11f,1.60f,"steel",true);
        B(cabin,"Parete posteriore",.56f,1.15f,0,.08f,2.22f,1.60f,"steel",true);
        foreach(float z in new[]{-.78f,.78f})B(cabin,"Parete cabina",-.015f,1.15f,z,1.22f,2.22f,.07f,"steel",true);
        B(cabin,"Soffitto",0,2.28f,0,1.23f,.10f,1.60f,"dark",true);
        B(cabin,"Lampada",0,2.215f,0,.65f,.03f,.32f,"white",false,true);
        var light=Group(cabin,"Luce cabina");light.localPosition=new Vector3(0,2.12f,0);
        var l=light.gameObject.AddComponent<Light>();l.type=LightType.Point;l.intensity=1.6f;l.range=3f;l.shadows=LightShadows.None;
        B(cabin,"Pannello comandi interno",.502f,1.39f,0,.05f,.52f,.39f,"dark",false,true);
        controller.pulsantiInterni=new Collider[2];
        for(int i=0;i<2;i++)
        {
            float z=i==0?-.095f:.095f;
            var button=B(cabin,"Pulsante piano "+i,.46f,1.30f,z,.06f,.11f,.12f,"green",false,true);
            controller.pulsantiInterni[i]=Sensor(button);
            Targa(cabin,"Numero pulsante",i==0?"zero":"one",new Vector3(.425f,1.30f,z),90,.082f,.08f);
        }
        controller.indicatoreCabina=Targa(cabin,"Piano corrente","zero",new Vector3(.47f,1.55f,0),90,.26f,.12f);
        controller.anteCabina=Duplex(cabin,-.55f);
        controller.barrieraCabina=Invisible(cabin,"Porta interna chiusa",new Vector3(-.55f,1.10f,0),new Vector3(.07f,2.20f,1.48f));
    }
    static void Slab(Transform group,float x,float d,float w,float dep)
    {B(group,"Solaio intorno al vano",x+w*.5f,Upper-.125f,-d-dep*.5f,w,.25f,dep,"cement",true);}
    static MagazzinoRev07Collaudo.Anta[] Duplex(Transform p,float x)
    {
        var list=new List<MagazzinoRev07Collaudo.Anta>();
        foreach(float sign in new[]{-1f,1f})
        for(int i=0;i<3;i++)
        {
            float depth=x+i*.027f;
            var t=B(p,"Anta telescopica",depth,1.10f,sign*(.125f+i*.25f),.025f,2.16f,.26f,"steel",false,true).transform;
            list.Add(new MagazzinoRev07Collaudo.Anta{parte=t,chiusa=t.localPosition,aperta=new Vector3(depth,1.10f,sign*.635f)});
        }
        return list.ToArray();
    }
    static readonly Dictionary<string,string> Labels=new Dictionary<string,string>{
        {"waste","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"},
        {"hose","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"},
        {"gate","iVBORw0KGgoAAAANSUhEUgAAAgAAAACACAIAAADyNUZcAAAUQ0lEQVR42u3deVzM+R8H8JmmmqFL90GEHF1yViiKRI5cFUnIUawWa1nsWsdvHYus+2hRdlNUNlEU5ci57k2pVEQl6dSlSVP9/ujx87PN9DEzzUzznV7Pv/jOd6bv9z3z+by/38/3c9ANzWxoAADQ/sghBAAASAAAAIAEAAAASAAAAIAEAAAASAAAAIAEAAAASAAAAIAEAAAASAAAAIAEAAAASAAAAIAEAAAASAAAAIAEAAAASAAAAIAEAAAASAAAAIAEAAAASAAAAIAEAAAASAAAAIAEAAAASAAAAEgAAACABAAAAEgAAACABAAAAEgAAACABAAAAEgAAACABAAAAEgAAACABAAAAEgAAACABAAAAEgAAACABAAAAEgAAACABAAAAEgAAACABAAAAEgAAADAP3lZOhmjrl2sBvYzN+ttZNjZQF9XTVWlA4tJp9PZtZ8qq6rfFRTmvn2XkprxJOn58/TMxsZGfP2IMIBo0el0077G/S1MzU16GXY20NfTVlVRZjGZdDqtqvpjZVV1SWlZxsvXLzKzk5+nJ6dmtG0xoRua2Qj3TksLk7DAfQK95dOnusqqqsqq6tKy8tT0zJS0zMf/pOS+fdfKc1BTVXGfOn7KhDE9u3fl8y2FRSUXr9wICT+fl18g1rNm19Z+/MiuYbNLSj+8ys55+Trn2fP0R0+S6xsaCO8KDvAfMrCfBL7+qZ5L0jJeUivCxSWlY6bOq6lhf/WjViyZt3j+LJ4vPXzyzMt3lah+2GTj3Ra8ep0rwg/k8wi3+B8+FRYl0Ccf3LXJ0X4YeZ+aGvaAES4irBaEi55kSqJAjHt083Cd5ORgq62lwedbiktKr9+6fyH26sMnz4QLadCpszv2/U6NOwBFRQVNDXVNDXWjrl0GWpo1bXzwOCk8KjY2PrG+vl7QD2SxmAu93BfOcWexmAK9UUdb09tz+lyPaZHRl/ccDiopLRPTKbOYTBaTSaOpddbX7WfWp2lj2Yfy+Bt3AgJPv333XsovZ6QwwlqaGnM9ph0NDMXFJtks10kh4ef5v8DU19NxGGEjq9EQa0ns1dPoe78F9rbWQvyY3aY4u01xTn2RdexkWGxCooTD0vbPAKwGWfr/sjY8aH+vnkYCvdHcpPeF0AA/Hy9B66b/n7wc3XXyuNiIE2McbCV5yuqd1NynjI89G7jMdy6dTpfaMiO1EV7g5aamqoIqnqyHkeHQIQP4399j+kSGXPt6KNj6kigvL79iybyo0KNC1P5fMu1jvGzxXMlHQFq+bzOTXpHBhyeMdeBzf2fHkadP7O1qaND6P62qqnxg5wY/Hy8Jn7KiosI3Cz13bP5BOkudNEdYRVnJZ95MVPFf5enuwv+v0W2Kc/uMktAlUb2TWnCA/+L5s6ibOKXouBUU5Hdu/mHUiKFf3XPyeMfdW39UUBBl+5XfIq/VyxZJ/qxdnEf7eEtdXSb9EfZ0d9HR1kQVT2ZvZ6Ovp8PPnhOcHNQ7qbXnWAlaEnW0NcMC9w3oZ0rps5auxMVgMHZvWaerrUXYx3qw5dafV8rJib7lZIGXm6ebi+TP2tfbg89SKhmUiDCLyfRb5EUDcoGSk/OYPlG09woyjP+SqKqifOLAdpHcH7ctqesG2qED67ul3ms37eL5aic1Vf9f1snLf+Ww795/EnP5+rOU9MLikjoOR0dLs3dPI2cne8eRwxQVFQhvXPvd4sf/pKRnvpLkKbOYzKkTxxw+HiIN8adQhKe7jD0RHPEm9y1qLgK3Kc4HjwV/+lRH2MfSwsTcpDdixX9J3L5xFT/PLFPTs67dunfvwdOC90UlpR8YDDlNDXUN9U6W5n2HWQ8cMsCiY8cOspkAuDsnsZhMHR1N60GWXjOm9DbuTm5/2Hs4qKCwmEf1scKX3MXq3fui9Vt+u/P34y83vsl9+yb3bfyNO8bdu23buOpzHwBuCgry2zaumu61VLjOuc3OukMHlq62Vv9+Jp5uLhamfUi36rY2X/7sWuqh+KUeRoaXIk609GpUTPzazbuEOAUpj3Cz+8XlS+at/HGrJAtMK3vdSZ56J7XxY+yjLsYT9vFynyxj0RNVSWwpp44e+ZXOstlv8nbsC7hx636z7dUfa3Ly8v9JTv3jdCSLxZw0btSiOTPa8E5Cck1A7NranNz8iKjYaV5L/7pwmbAnnU4fMdyKe3ufXj1cxjuS6yaP+cub1U1fysp+4+Xz/cOnyYQPMe1jPJHvZ9FkNTXs1zl5UTHxM7yXXYi9StjTrK+xNHQHolyEnR1HmPTuiUtXslnEZjdNDfWxo0fIdgREWBJVlJW++2Y++c8l3nkw1XMJd+3fvEpk10ZExTq7Lfhl16HKqmoZTwCfcTicDVv3kBsB7IYN4d64wMuN0DBdV8dZtOxHnvcNX6r99OmblRvyid1+F85xF+0pNzQ0bvU/zGbXEi5mpaFfI+UiTKfTV/rNRxVP1s+sD+Gyd8a08aJ92i/NWl8SPd0na6iTnpbfuH1/6apN7NpaPg+pvr4+JPz8pBmL7j/6p10kABqNVt/QEBJ+nrCDYWf9ZltUVZXHEa9T/jxzLuvVG37+emVV9a79x8kXwv0tRPxwv7yi8p/kNMIOndRU27ZsUDTCdkOHDBlggVr+s6LiUh7VVgs3AQwGY8a0CXx+iGxoTUlkMBjkXgwlpWXrNvtzOBxBj6qgsHjTr/vbSwKg0WhJKemk21L1Ts22ONjaEJ4usmtrBRoaGpuQSL4FGTtK9EPDCt4XkS+c27ZgUDfCK/0WoN7/LOzcRe6Nzk4jefbydHKw5dnpLizyogyHSOiSaD3YkvyEbNtvR8s+lFMoFG2WACorqwivqqgoNdvC86nAZ4m3HwjaiBZNbAq0Gz5E5KdMb7l1pbGxsc1/N5SI8I3bPNpVB/QzdbCT2TkMBPXX+Tju9gemoiLPcV6evB7/JiWnpaRnyHCIhC6JjvbDCR/7vqg4LuEmtULRZglAldjQVlHRPD1Ymvcl7H/5qsBxv3z1FuHVnkZdlZU6ivaUDVruYpz9Jo/QLikZlIjw/qN/8Jwz6rtvvMUxcIGSTRyVVTFx17m3z5w2oVmI+vTqMXiAOfeep4jNszJA6JI4uL854WPPno8TYkKzdpoA+luYEF4tKfvwrxsCZaUuBnqE/VPSMwU9gLz8gvKKyhavEeh00XYvUe+k1q/lGvb234/a9ndAlQi/zn3LswtZb+PuE8eOQu3fhOcDNgN9XQe7fw2zn83r8r+ktCzu6k0ZDo7QJZHFYvbs0Y3wyfcfJVEuGm3z9J/BYMwmdj1uNocwuW6qqWHn5gkzp3RGVjZh1uXOnfXI3RkFOF85ufWrlzIVFXm+2tDQGH7uUtv+DigU4UPHTk2e4MgdzGWL516KTxTi+ZtAvGe7es925X//STN9Ml++lvC3mZbx8knS888T7n7m6eZyNfHu/27BlSeN45Eyw8/F1tVxZDV6rSmJXQz0CHP+1Dc0JKe+oFwCaIM7AHl5+a3rV5LH0d26+/DL/+rqkiaHeFvwXrhRReSlCPR0tFt5piwWs5th5ykTx4SfPDDByb6l3SKiLvHZu0Z8KBTh90XFPK9wuxjozZg6Hpf/hJuAoVYDunfr0vRvVxdn7kle6+vrz/wVI3vREElJNCDOEvGuoJCfNSra7x0AU1FRV1fLepDlXI9pxsQ7qcbGxpt3HvyrgUJJibB/ddVH4Q6purqG8KoQLdSCXuDQaLSk5LTtvx1t898BVSLcJCDojNuU8SrKzY95yYJZkTFXqFgORe7ytdtri0ubdVmh0+mzXF227j4sJ0f3cOUxR1DCjbvvi4pl4PTFURLJjy3LyyupGCh56fkCPjt/KaHZaCPyfPTVH2uE+0NV1aR6jcVUFHf0rybeXbNxJ/9jRsR6iUShCJdXVAaeili+eF6z7VqaGnNmTg0IOo0EwOFwws5d5J4vb+okpz1HgqwG9eMeakNrB49/W1MSyT/XiqoqKp641E1jzWbX7jkUJJm/RW7WEOvcDDl5+d+v3+63ejO5iqQ68UX4ZGgkz1XGFs5xx1oxTcIiL3I/EVFW6ujiPNrLfQr3/hlZ2YSFCWWVqEoiRVfAlq4EUN/QsPrnX7lvQsldJJWEnVGPuw3hSzXi6ZfZ2NgYEnFhgvvCi5evS8+PhnIRrqlhHwk8zfMvLpo7A7U/jUYrKi69fO0293Zfb49h1gNx+S9oSWTXkoZqqqlQ8rJDihIAh8NZt2lX/I07grYkKCkL2ZSspNRB6OYLodHpdE83l9izgQIt1yduVIxwWGQMz6VcZ8+YjLVimvB8FKyvq81971VRWUWeJU32CFoSyWNXVVWVqRgEaZkEKi3j5Y+b/dMyXvJ89T1xAjIDXR06nS7E1TS572NBYZH4zreLgd7xg9t/+mV3VEy8NMSfihGuq+McCPjz102rm21nMZlLF87euH2fOAJFremgnyQ9T32RZdrH+Kt7RkZfkcBQRCmMHv8lMb+gkFRG9HRYLGabD+ek3h3Ao6cpazbudJ3j11LtT+MaFtBMx44deD7R+irysgRv89+L9cQZcnJb16+UkvsAikb4QmwCz357rpPHycBqTSIRGnGBn8aQ0LMX2m2I+CyJefkFDQ0tXgMxGAzySgNIALS6Ok5pWXlObv7TZ6khERfWbfZ3mjpvts/K85cSyEOoKyqr3hKnFzbr20vQg+msr0uY9q+xsTG95YREuMDpO8Sp7xAnM+txw8fO8Fn+E3k6BAaDsfM/a6ThoSVVItxMQ0Pj3iNBPAO7Yok3an8ajRYTd50wHrvJrXuPcnLzZemsxVESa2rYL7NJ43WsB1tSLlCSWxGslZJS0jvr67b06tjRdrEJiQJ9IHkRjFevc1uzREN9Q0NJadnNuw9v3n3o7DjSf8taBoPBc09tLY3v/RZs2La3zX8K1IrwZwk37ialpHNPZOTsOCLx36NJ2id2be1fF+Lmz3Yj7BMiu49/RVsSHz1NJoxgdZ3sfOR4SH1DA+4ARO8msTDb21oLOqpokjNp6pib/x6K3BqxCYk79pJyoetkZ/LIOESY7LdDPJbGpNPp9rbWSAA0Gi00IprQdpGTly/C70Katb4kJvxvIg2e9HS0xo62QxOQWFy/9TdhYWsWi+kzbyb/n+Y0yo48E9mVa7dEePDBYVGPnqa0+B3I0aWhvYK6Eb7/KOnu/Seo6FuSl19AyO6nz0ZTtA+75Evi/UdJ5KVy1q1c0uYrO8lmAiivqLxMrDLmzZrew8iQn49SVur4w/JFhB0ysrKfPksV4cE3Njbu2BtA2MHRfphpX2NEWGi7D51oP7WYEE5F8G7kYbNryQt0y5hWlkQOh3P6r2jC27W1NLZt+L6lViYCXW2tjWu+RQIgCQyOIBRyRUWF4/u3fbUDuKKiwuHdm8ndE08ER4j84JNTXyTcIN0/fuszBxEW2vO0zCu8Bj1Bkzt/P36dk8e9/ULc1YrKqnYVilaWxFNh58lrN40aMfTgro0tTTjKjSEnN8t1Ukz4MZu26BBIpQSQlvGSPFbFQF/3zIm9w6wGtrRDDyPD4KP+VoMsyX8lOk4sI2IO/v4noXp1sLMxN+mNCAtt75Egaj1/k/CVbwiv/qAh4e2x92drSmJFZdWew1+Zq8bBziby1OGRxCX2aDQaU1Fx6kSnixHHN6z5ljxmXnzkqfXN/bonwNZmkKaGOqGGCjz0652/H8dcvp6UklZYVMKpr9fR0uxtbOTsOHKMgy1h2dumW7yf/rOb8MSsNdIzXyUk3h3T8qpy3/rO8V2xHhEWTvabvHPRV1wnjxNrfISY5fD2vUcLl/3Y5mUn+ExU8Jmotj0GKYleK0ti+LlLo+yG2tuRuhj07N41YO+W52mZ127eu/fwaUFhcWnpBzmGnEYnNU1NdQvTPsOsBlgNshT5soMyngDKPpSv/nnHsf1bya1sw20GDbcZJMTn79j3e+qLLHFeegQ7jhzW0iRoI4dbWZr3TUpJR4SFc+hY8CTnUfzffUO71cqSuGbTztDje3p270r+K2YmvcxMen3rO0dq4yBHuW/u7oMnP2/dK44nfn+cjhT3JdKLzFfx10lN1dLwJIC6EX73vig0Ihq1G4i7JJZXVC7wW0te74gS5Kh40JHRl1dv2CHaxf8Cgk5LZmGWg8dOEepW26GDB/QzRYSF9vvJM0KvXgDt6yagdSWxoLB45vzlbXu/3k4TAI1Gi4m75rlopUgycGVV9Yp1W776YEdUMrKyyaPSpeSGkaIRLvtQHnTqLGo3kEBJLCn9MNtn5fE/w8X01BAJgCQpJd3Fw/fIiVChV9RqaGiMiokf77YgLuGmZC89ggm/mGFWAwcPMEeEhRYYcra0rBwVHEigJNbVcfwPHJ82e8mte60aTZ36IutAwB9IAIKpqWHvO3rSfoLnb4cCs9/k8f/GouLSk6GR46Z7r928izy0TxyyXr2Ju0qqEJf5zkWEhfbxYw1WhQRJlsT0zFeLlv00edbi02ejeS5U15LiktKz5+O8fFdNm/3NpfhEyUeAbmhmIzNfZ/duXawGWZqb9Dbq1sVAT0dNVaUDi0mj02vZtZXV1QUFRTlv3z1Py3iS9Dw5NQMDRxFhANFXqXS6hWnv/hampn2Nu3Yx0NfVVlFRblpPuPpjTWVVdUlJWcbL1y+ysp+lpLV5MZGpBAAAAPyTQwgAAJAAAAAACQAAAJAAAAAACQAAAJAAAAAACQAAAJAAAAAACQAAAJAAAAAACQAAAJAAAAAACQAAAJAAAAAACQAAAJAAAAAACQAAAJAAAAAACQAAAJAAAAAACQAAAJAAAAAACQAAAJAAAACQAAAAAAkAAACQAAAAAAkAAACQAAAAAAkAAACQAAAAAAkAAACQAAAAAAkAAACQAAAAAAkAAACQAAAAAAkAAACQAAAAAAkAAACQAAAAAAkAAACQAAAAgH//BSfYyaY9q/OWAAAAAElFTkSuQmCC"},
        {"openclose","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"},
        {"services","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"},
        {"packing","iVBORw0KGgoAAAANSUhEUgAAAgAAAACACAIAAADyNUZcAAAWJUlEQVR42u3dZ1gU1/4H8C3KLgiLIlW6iIqg2FBBEKRZAAWsqLHFlvhXo7k30ZSbRE28mjzGgimisWDXiAU0oiIKFlBEsBsUQaRXkbILu9wX/K/xxt05szvLMgvfz5M3kTOzvzks8ztz5hSutfMwDgAAtD88VAEAABIAAAAgAQAAABIAAAAgAQAAABIAAAAgAQAAABIAAAAgAQAAABIAAAAgAQAAABIAAAAgAQAAABIAAAAgAQAAABIAAAAgAQAAABIAAAAgAQAAABIAAAAgAQAAABIAAAAgAQAAABIAAAASAAAAIAEAAAASAAAAIAEAAAASAAAAIAEAAAASAAAAIAEAAAASAAAAIAEAAAASAAAAIAEAAAASAAAAIAEAAAASAAAAIAEAAIAadUAVALRD+p30XPr07NPLsaeDnYW5qZlpV0ORgVAg0BHoNDY21tbW1dbV19bWlZZX5OS+zHnxMjs370nW8/yConYYFUMWZiaufZ369ullb2tlbmZiamykq6srFOg0NTXV1Ytr6+qKissKCouzsnPuPniccfdRRWWVxmLjWjsPY36WqROCv165lLrMEN/wV9WvmZzhja/WbT58PE61UH/dtNZ7+BCahd0DJlH/MpQK+w2pVNrQ2FhfL35V/bqioqqgqCQ3L//J0+d3Mh/k5Re20G96+uTxX/5zMZ2SMbHxq775odW/Euz/RBZWO1FXoy7jxvr5eg0b6OrM5/OVPTy/oCg1LfNG2p2rN9JKSsu1OqqW/sJYmJlMGDfaf+Tw3o7d6R8lkzWlZ96PT0iOiYt/9arFv6ta+QQwc2rYkZgzTU1Nyh5oZ2M1wsOt1ePn8/l8Pl8oEHQ2FNlYdXPt6/TmR3n5hecuJh2JOZPz4qV6PzQ8OJBmyVG+Xqs3RNbV1aOZ3Jaqvbdj9w/en+7n7d6hg+p/9d0szEKDA0KDA6Qy2bWUtBOx5y8kXhNLJG0sKobsba2WLZod4OvJ5yndx87jcQf1dxnU32X5h3OOx8Zvi9pXVl6BBPA/HOxthg8blHz9ltKZIyKMy+Wy+dKsupm//96kOdMnxsVfWr9pe2mZehpZPbrbOjs50iysp6c7ys/rROx53L7bRrWbGButXL5obIC3Gr/8fB7Py93Ny92tsLjUJ2ham4mKIaFAsHzxnBmTx6vwHPP3UwkF0yaGjB/rHxkVvXv/7yq0d2nlGy3905oVEabsISID/bCgAK24Oh6PGzLa9+SBn99+OGBiQsioFmq3AsurPWS0b9zhHUGBPi3U9Omkp9tmomKa7+1tj0VHzooIZ373f/tCPl224Ldt/+5q1AUJ4C+ewwZ3t7NW6pDJYWN1dYVadI1djbrs3LrO0cGOebMoZIyvUoe4DexnaWGGO7hWVzufx1u5fNH3a1aKRPqsqhYWRsWc24C+B3b+2MPetiVO7u424NBvm2ysuyEB/D8ulztzqhIPAXw+f/rk8Vp3mfqd9DZ++5kKPYlv8/JwM+5qpGz1hmrJ0xJrtW6183m8jd99PntaONuSIgujYm7wAJcdketEBi2Y0qwtLQ5EbVR7s0yL5wGEBgXQb0SM8vW0MDPRxst0dLAbN9afyRnCVOpYCA0OYPn7EpZrxWrncrnrv/lklJ8X2xptLIyKOQd7m59+WC3Q0WnpDzLuarRj6zr1Pjlp8TwAoVAwJSwoas9hOoVnTZugvVc6cfzomNh41Y4VifRHeqky0tfa0mJwf5eb6XdxK9e6al8we2rwaCV6n/LyC1NuZdy4mZ6dk1dZ9aqiskrS0CAyMOhsaCAy0O9uZ+3i1LOvc6+eDvY6Oh3bWFQM6eh0/PG7z2nelItLys5dTEq4cv1lYVFJaXkHPt/E2MjGulvgSE9/7+F0TmJva7Xms+XLVq5BAuBwOJxpk8b9tu+YVCqlLuba18nVpXdrBfnuUGIej2ugr9+ju+0Y/xFTwoM7diT8Fvr366PfSe91Ta0Knx4yylflP4+wkEAkANW0YrUP6u+ydNEsmoVvZ9yPjIq+lnL73R+VlVc0D0BMz3zw+6lzHA5HoKPjPmSAv8/wUX5eBvqd2kBUzC1bNLtnD3tiMYmk4aed+6P2HP7bzar6dc2z5y8Sk1LW6v308eK50yaNIz7/jfLzChnte/qPhPbeBcThcCzMTEb5ehKLsa3PUSZrqnpVnXbn3toffpqx8GPi0G8+j+fQ3Vblu4nKcY72G6Fdr81Z1P/TStXO5/O/WbWMzkujurr65au+nTZvudz7rFxiiSQxOeWLtRs9R0359KsNDx5naXVUzFlbWtB5E/nq1espc5b+8tsBiqZqbW3dmu+3LVr+ZUNDI/GEHy+ZJxQIkAA4HA5nVkQ4MUkEjvRkbfwZdx/ujD5KJ9WpcPIe9rYuTj0pCrx4WUDxUz09XTZXHWu1YrVPnRDcg0ZboaCwOOL9j85euKzap4glkpNnLoTP+PD9Javu3H2gpVExt2ThTOLje329eOHyLx4+eUrnhJevpn7yr/UyGWHIv7mpccSkkPaVACSSBtW6d2ZMCVU0LFfROTXs4uVrxDK6QlWahMR26FfrNtfW1lGdARMCtKfa+Tze3BkTicXqxeIFH33x6M9nzK/06o20+Us/18aomOtq1GWMvzex2OZf96RnKpGNzl64fPTEGWKxGZPH83hqGKOhNQngTHyiorlwMxU/BOjqCieNHyP3R89z8+4/+pMNl1ZWUUn+86gXq3A7GDfGj6rBVVRyPTU94cp1ijJDB7t2w4QALal2P5/hdIYJrtkQ+efT5xqrEHZGxVx4SCCx+f88Ny/60Allz7zp593EBYgsLcw8hg5qRwngWc6L5Bvy134Y7edlZmIs/5cUHKjo3fregzEtNLtaWUadDYllSsrKlD2tp/tgE2MjYk6Njb9EUYbL5YYG+XNAG6o9eJQPscztjPvN7041hp1RMefvM5xY5tddhxobG5U9c0Vl1aHfY4nFAmgE0HYSAIfD2XMwRn6bi8+fPnmc3L+i96aGyj3kVfXrmDi2rHUzcgRhvKBUJnv4+KmypyV2I8Sdu8ThcJKvp1EvOogZYVpR7UKBYIQHeZnbXfuOabI22BmVGhptXQz7OfeiLiOWSM5fSlbt/KfOXiSW8fYc2r4SQPL1W1nZOXJ/NCU86N3X4t6eQ+xsrOSWP3riLEtWu3Rx6jlv5hTqMldvpNVQdhm/SyTS9x3hTlEgOyevebxEY2NjPOXX1Maq2+ABLrizs7zaXfo4CoWEkSH5BUUXr1zT6NeblVEx5+riRByveeXaTdWGbnM4nKxnOcQOMXNTY3NT43aUAJr7beT+u6HIYPw7j8yKBghJpdJ9R0624lXweFyRSH+gq/OqFYsO7PiRuHDVzugjyn5EUOBI6nHocW91QZyJT6Q+W2gQXgWzvdr79+1DLHMtNZ04wkS92BmVOhJbT2KZjLsPmXzEHRqH0wmDmpZNBDt15uKKxXM7G4re/dF7U0Pf3iXG0cHO3W2A3JPEX0ouKCzWWMypCceZHB4TG59yK6OFOiKapdy6U1ZeQbHc4JgA77U/bFPhRXR704rVTmecZdqdexquEHZGxZy9LXklSoYjmh5nZRPLKOrhaLNPAPVi8ZEY+WOketjberoPfvO/sxWv/bDnQIy2XO/lq6lfr9ui7FEO9jbUHZQPHmdl5+T99Ugkk/1x4QpF+U6YEMD6arfsZk5uk957qOE6YWdUzHUzJ8/LeULjDs7wcAtz0/b1BMDhcPYdOTl3xkS5+wfNighr3iXGqIth8OiRCr5tjzQzSYShhobGX3cd/Jly9qBa2qH/7ZpIpF4tNSwkkM6LKTT/W6va6XQH09ku0cdr6C8blV5qZv/RU2s2RGpLVMyZGHcllmG4tS+dw01NujK8EO2bCVxcUqao3fRmk4CICSGKFufbe/A4+6+xoKhk8uwlkVHRKtz9iePQm5qazpz/+2TL9MwH1N1iQwf1Z97caMNavdr1dAlvkqQymcrvJFXGzqiYI07MlEga6CzqQIFOtegJma7UopVLQew+IP8m3rxJQMeOHSImBsstUFhc+sfFJPZfoIWZybG9kRtWf6rCChDDhw2ibhfIvenIvT39zxeFxx0/FhMC2FvtuqTBNtXVrzU/8YWdUTEnFOgwv31Tq6FxBgHjFYG0MgHce/jkdsZ9uT8KDQqYNnGcoo049h85qUKbunValHz+uDF+Z47uDFCy8z1U+Y6I/3ZHXCJ1cWBCgBZXOzvvs9p499cMmUxGLMN8ww5tXQxuj4KeHKFQ8MlHC+T+qL5efDgmTsueNHWFW9Z/Sd238DaRgb6ftzv1E/cfF+V3oD14lPU8N4/iWFtry4GuzvjLZGe114slxCA1XzPsjEoD16XfSY/hR9BZ2pr5wDxtTQAXLl3NLyiS33ZWsOrsibjz1HMv2YnL5X775cd9evegU3hsoA/1zkQpN++UlVcqbKWSRqZjbTjWVnttXR3xmVLzW6WzMyo1JIB6wjRSHZ2Ocgeq0NeJRgqprWc6m1VbE4BUJotWZjJXU1PT3kOtM/pziG94b7fAv/3X3yvEJ2ja/KWfHzh2upY0y7djxw5ffbqUzk6BxDtF7DmqDgfi1KQxAd7qWoi8LWFDtRcVlxLjVHaPYubYGRVzdEYudeksYvIRXegsEUYjjLaZADgczrETZ2tpL5CQdP3Ws+cv2NSCEBcWlyZdv7l6/dagyfOIu1i4uvRWNK/tDXtbK+qVsSWShguJVykKPM3OfUw5e0W/k17AyOEcYF+1v1TwQPy3b5GGK4edUTGXX0SeSUpnpzCGhzOf0KrFCaD6dQ39nXL3sHj0Z0FRyYJlXxCHDYwnLQ9JbIcmXb9JXGYWvUBqb/5rptrprKU8oB95YYbEpJR3H1gXrfhStcphZ1TMZT/PI5bp7didyUf0ciQngOc5eQwvRLv3BN5zKCZi4jjixghZz3Ku3khj84WUlpWfjDtPPSfIbUBfqkzO4xIzhJ+3x6Ob8QxDHeY2wNzUuJDGo317wJ5qp7N0jPuQARquH3ZGxdy9h0+IZfrTSGxUh7s4qSWMNvsEwOFwcl/kX76aQiymaAk5VrlN2jaom4UZxZAJj6GDFG2K0AK3PIwHZV21373/uF5MGBNiZ2M1fNggTdYPO6NiLuPeQ+IA1hEebiqPBephb0vsAioqKS0oKmnXCYBDo2+nsuqVVqxhUF1NHqHUWfFrJU32zGBCAAurvV4sTrp+i3gS4h7a6sXOqJgrK6+8+4DQ+hbo6ASouoJWyBhfYpnLyalqaFho+1/gjZt3qFfdO/R7LLENwgaGIgNimU4KJtYb6Hfy9/HQWKh2NlYDmD3etg1sq/Yz5xKJJxnh4ebn7aHJWmJnVMxRv9hvtmD2VBUGg3bpbBgxIUQtAbT9BMCh7OFpbGw8cOy0VlzFoP7k3T8UZTLiOHStbvmyFtuqPf5SMp13M9/962PmG4nQx86omDt+Op643aO9rZWiTQkpfPTBbEUb2b6RX1CkaIvcdpcAYs8lKJplc/bCleKSMvZfgqlJVzrTfUvLKlToHGgJYwK8NXzvYyG2VbtUKt29n7y3oqHIIGrLdyosM6UadkbFXGlZOfVq3s2WLZxFZ1ecv37F/t6TQscSi+0/ekotu+i0hQQgkTQc/F1+M3/PAS1Y+9PC3DRq87d6pPmQxSVl1a9r5PYMKPUNU1vvR/ueEMDOat9/9BT1whLNHB3sDu/a0rdPL82Ezc6omNuyfS/xIUAoFGzftNappwOdE3oPH7Jh9afEYY1FJaX7j55SyyV0aBt/jZHboyO3R2tRwEKBoLOhQc8e9iO9hoUGBejqkpd1TU2Tvy9YeEjr9MaEBwfGnbvE5AxM9kqbOPP/VBgDp8ZPZGe1NzQ0rl4fuTNyHXHeuKlJ18O7tpyJv7R1e3TOi5ctGjM7o2Iu90V+9KETc2ZMpC4mEukf3rVl2459O/YeUbQYpZ6e7ooP50yfPJ7OhP+Nkb+pa3u+NpIA2IzhlpBvyF1OgMfjjiMtF/zjT7t+3XVQ2Y8bMsh17y/fUxRwHzLQzMS4qKQ9Tghgc7VfS729Y++R+bOm0LmK4NG+YwNH3nv45FpKWurtzOLisoqqqsqqaj1doaHIoLOhyNbGcmC/Psyf9tgZFXObft7t5eFG3PlSR6fj8g/nTJsUcu5i0qUrN14WFBWXlnXg802MjWytLQNGegb4DCf2+zc7n3j15JkL6oofCUA7PP7z2ZVrqXJvB8RXZ6q102/eziwsLqU4efMcqO27D7XDXwfLq33Tz7sdu9v5eA2lmcz6Offq59xr0dxpLX2vZGFUDIklko9WrT24cxOdxTvNTIxnTg2bOTWMyTPHl2t/VGdTBvdW9pPKZF//e4vcdz5hpDlZ6ZkP8vILVfjQpqams1gWQtGFs7vapVLpspVrUm5lsOtrzMqomMt6lrP4H19LJA0t/UFl5ZXzln5WWfUKCaB9Wb1+a7q8ecL6nfSIT8GnGUyCO30ugbqAva2Va1+n9vbr0IpqF0sk85d9RlxiSPPtZRZGxVxqWsb8ZZ+16N6WLwuKps9fkZuXr97TIgGwWr1Y/Mm/1h8+Ln8fm7EBPtSrBEul0rM0Rqop8uBRFnEJ1fD29xCgLdUukTT844t132+J0kDjlEN7Yy92RsVcyq2MafOWt9CSwzdvZ06du4zOSCokgLYjMTllXMRCinUswkgDUZJvpFVUVjGJgdiR3Q4nBGhRtTc1Ne2MPjph5uJb6fdarmW6YXPU5l/2KHNbZmNUzD3Jyg5/78P9R05KaezmSFNdXf0PW3fM+uCfzJf+lwsvgVmnrLziXELysRNnqTcJsLW2JK7HEPtHAsNgTp9LWLJwJkUBkYG+v49H23uob0vV/ufT5zMWrPDxGrpoToS65i5Uv65JuHL9ZNyFG7fSVZuRxM6omD6y14vXfL/t4LHYZR/M8vX2ULQ7Ic2n/5NxFyKjolvo1o8E0MqkUmlDQ+PrmprKquqCouLcvILHT55l3H/0JCubzk7ZxGmo9fXiC5evMQwy90V+5v3H/Zx7UUYS2H4SgPZWe2JSSmJSSi/H7qFBAb4jhtlaWyr9jZXJHj7OupmWmXTjVmpaJnEOlPZGxVBWds6ST1ZbmJtOHD86cKSno4Md/WNlsqaMew/jE5KOn46velXd0qFyrZ2H4V4M0N5YW1r0c+7Vp7ejnY2lhZmpqYmRrq6uQKcjl8utqamrqa2tqa17XVNTWFT69Hnus+zcp9m52Tl5YomkHUbFUDcLswF9nVycetrbWpubm5h0NdIVCgRCAaepqa5eXFtbV1xaVlBYnPUs997DJ+mZ98srqjQWGxIAAEA7hZfAAABIAAAAgAQAAABIAAAAgAQAAABIAAAAgAQAAABIAAAAgAQAAABIAAAAgAQAAABIAAAAgAQAAABIAAAAgAQAAABIAAAAgAQAAABIAAAAgAQAAABIAAAAgAQAAABIAAAAgAQAAABIAAAASAAAAIAEAAAASAAAAIAEAAAASAAAAIAEAAAASAAAAIAEAAAASAAAAIAEAAAASAAAAIAEAAAASAAAAIAEAAAASAAAAIAEAAAA6vQf1Eh385epA90AAAAASUVORK5CYII="},
        {"office","iVBORw0KGgoAAAANSUhEUgAAAgAAAACACAIAAADyNUZcAAAUeElEQVR42u3dZ1gUV6MH8C3s0hdEaSodpEmxY0MBFRBUyLW3aGyJUWISojcao4nRWOJrYk2MPUDsiIIIIqKCDQWpgiAIqCBl6Z3dvR+4jw+vzCwLDLuD+/99Y2Z3OGdmz/ynnDnDNLB1YgAAgPxhYRUAACAAAAAAAQAAAAgAAABAAAAAAAIAAAAQAAAAgAAAAAAEAAAAIAAAAAABAAAACAAAAEAAAAAAAgAAABAAAACAAAAAAAQAAAAgAAAAAAEAAAAIAAAAQAAAAAACAAAAEAAAAIAAAABAAAAAAAIAAAAQAAAAgAAAAAAEAAAAIAAAAAABAAAACAAAAEAAAAAAAgAAABAAAACAAAAAAAQAAAAgAAAAAAEAAAAIAAAAQAAAAAACAAAAEAAAAIAAAAAABAAAACAAAADgPQWsgl6EyWTa2QwaOczB1trCcEB/Pd1+qioqHC6nvr6hpraupLTsRfar5y9exj18kpv3WjpF0tfTGT96uL2tlbmpoZ6ujoa6mqKiYktLS119fXFJWf7rwtTnLx4/TXqWki4Uinr7+pdJZY0NB44eOcTG0tzMxFBXp5+mBk+RyxGJGHX19bW1dWXlFa/y3+TmFaRnZj9JSKmprevplWBqbDBxnJOttYWluYkGT11dTZXDUWhobGpoaCjjVxQVlxYWFWfn5mW9fJWZlVteUYl2R+uqGdg6dX8piXevKisrtZ++5rutUTH3xXxx8/o1C2ZNbz/91p37X/pv7dT/ktz6H3ddDb9FhyV3uH7e09Huu2DW9E+muWv305Lk86/yX18Ljw66eI2sBXazSCwW08PNedFc3yH2NpKUp7SMfz44POD8FX55j+wRur+G6VZZnrraLB/PmTM8TYwGSvgVgVCYmpYZER0bcv1mGb+C8nXlNMLRb9WnQx1sJa9Fbt7rJ4kpp4IuvczNbzv93Mn9DoOtKP8ZJKVmzFnqR+d2R/gvYkKDWCwm2QemfLIkv+AtLgHJKS6Xs+6LJZHBp1YtnSfhr7D1sHHtqsUxYYFeUyZSXiQ7G8uLZw79Z8cmCXeIDAajX1+t1csXRAafXjL/EyaT2YvWv/Qry2azly+eHRVy5ju/FZLv/RkMBpvFcrCzXv/VijthQX6rPqVwJbBZrC0b1p48tKtTe38Gg2FiNHCWj6etlQXaHZkZUyeJ2fszGAyfqZN7rpoIAFozNhx4OeDw55/NV1JU7MLXFblcQ4P+1BZp4Ryff4/vs7E078J31VRV/vfrz4/t36GmqtIr1r/0KztAX/f8yf3+a5fz1NW6XGwFBQVLCxMKL4Ds2OI/b+a03pXcvaXdzfCaJP4DPl6Tem7NIwDoy2Gw1fmT+81NjOhTpDUrF/3gv1pBoVu3jsY6Dfvn6N7u7OA+1sraWJlfOH3Q1ppex8uzfafOmDoJ7a6Hzi87/Ef99XVHDLVHAMgXc1Ojv//YwePRaC8522fqmhWLKFmU9SCzQ79tZbPo+/OTfmVNjQ1OHNyp1UeDVutBSUmR2qtJaHf/dXTvLdHlHV/vnroKhF5AdKSionxg9xYxv0KBQHDj1r27cY+TUjP45RX1DQ2aGjytPpp2NoOGO9q5ODtp8NSpLZKZieGm71aTzRWJROFRd8MibqdnZpfxy9VUVQbo67k6j57t69lXqw/hV0YMtf9i+YKDR/+h4fqXfmWVlZUO7tmqqcETU6pnKem37z2KT0guLCour6wSCUWaGjxNTZ6luYm9reXwofZWFqaUr4rxTsP7amm2n97S0nL5WmRUTFxWTl55eWVzc7OKirKamurA/npmJoZWFqbDh9qZGRv2rqtGUm53HI6ChLcK3F3H/7z7YH19AwKA/ISdiv4eUl4ymbUrF4u5+3f/UcJPuw7kFbxpO7GklF9Sys/MyrkYckORy/WcMmHZwlkWZsZUFWmT/2pFLpdwVnFJ2brvf0lISns/hd9UyS+vTEnPPBl0cdvGr93dxhN+ceWnc6+E3nz9tohuvyXpV9Zv5WJTYwOy8mRm5Wzfe+Tx06QPpr8rKX1XUpqZldPa98zEaKC3h+vMGR662v2oWhXjRg9vP1EoFC332/gw/lnbidU1tdU1tYVFxfEJya1TtPpouDqPdncb39zc8sES2vbVaW+Avu6tq8Rh2aNdYqTc7iaOcxIf+W2TaYrLuJDrUbgE9PHrr6+7aM4MsrkXQ26s+GrTB7/CDzQ2NV0Jvekz//Ntew5VVlZ3v0gjhtiNGTmUcFZlVfXSLze03SG2VVVV883G7WTxyeVyPv9sPt3Wv/Qrq6+ns2iuD1l5omLuz122rv3ev73cvNcH/joz2efTbbsPFhYVU7I2DAbot5+YmJz2wd6fEL+88mLIjRV+m8Kj7qDdSXhhp6GhsaKyqssXixAAvd6iOT5kNx6fJKZu2fG7QCCQZDkCoTDwfEjQxWvdL9I8omc1Wu3+4+gHXbzbF2PTtr2Ev2kGg+Ht4UK3u8HSr+ziub5kWzz1+YtvNm3v1Ll/U1Nz4IWrv/x2mJK10YfonkRjYxPaXTfbnVYfDecxI9pPv3X3QcSte+2njxrmqK+ngwD4yLFYTG93F+IflkCwYcsugVAo5SIpcrku40YRzsp5VXD5WmSHS6isqj566hzhLCVFxQljR9Jn/Uu/smK2uFAo8v9hZ1NTswxXiFBA8HtztLOmvHuxvLU7b3dXwrwJvREdeiOasIQ90RcLAUAvtlaDyJ46iYiOfVP4TvpFGuJgQ/aAdMj1KJFIojEPQq5HkTWhsaOG0Wf9S7+yYrZ4ZPS9V/kyHlqgrLyi/UQVFeXAo/9ZMGt6H00NtLuuIbykU1VVE/vwyZNnqUXFpQRf8UIAfOwc7a3JZl0Nj5JJkexsLMlm3Y17LOl+hF+enpFFOGuw7SD6rH/pV1bsFr8l8xWSnJZBOF27n9bm9WviIs6HBP3588Z1M2d4WFqY0rlfL63anYWZMeHThRHR95qbW0QiUXhkTPu5xoYDHe1sqC3Jx9ML6OCerZJ87O/T5/YePE6TJRP8MkyNCaeLRKLEpHSZrFiyfhEtLS3ZuXmSL+f5i5eEu1ejgQNYLCZNhoqTfmXFbPGnz1JlvkKibseJeR6CxWJaWphaWpjO9p3KYDAaGhoTktPiE5LvxD5Oz8zuRXsPKbe7T7ynEE4Pjfj/iz/XIqKXLpzZ/gO+3pOfpVBZHpwB0Iu+njbh9HclZZVV1TIpElmfwrdFxe2794mRl0/cg4LDUdDq04cm61/6laXhFm8rIysn+u4DCT+spKQ4ZuTQrz5fcjngcNj5Ywvn+HA4Cmh3H2CzWNM8XdtPLynlv+9Bm56RTXj1z3PyBLIOyvJ+BvBxUFdTJZxeSdKxRArIhrLp7MjDYj6vpqpSWsanw/qXfmW7sMXZbHbaw/AOy/C28J3rdAoeZt68fZ+1pbm+rnanvmVmYviD/+plC2eu/3FXfGIK2t1740YP79eX4H7D9ZsxbU8NQyNutz/34qmruTqPprBbLc4A6IXLIY732rp6WRWJw+UQTu/sc4liPs8l+RfyUFkabvEPlPErFqz4JiMrp0tH1jqnjuzuiSFpe2+7I+vRH3rjtpg/O/w6AuBj0NxM3OdPRUVZZkUi6YaorNS5dyeIedeCbHs6yrayNNzihCcTs5es3f3H3124HsJms3ds8Tc3NUK7e38I3356/uu3KemZbae8yn+dnpFNeAIh+fDUCIBeprqmlnA65WP7SI7sIKizQzqL+bwU3mNF28rScIuT5daJgAvOnvP8N++8fe9hpw6NFblcv1WL0e4Y5BfxwyJiCM4JIghOAtgs1jQPN6rKQ809AAn7R3dmgZ3+yscxFtBbkif49XT68XhqVVU10m8bRcUlZGf3CgoKLS2S3ho1MhhAOL2lpYVfXk6THYH0K0u2xXW1+6mrqZLtmGSlsamp9UklNps92NpiqIPtEHsbRzsbHe2+4r/oNmGMqooyfa5ryardkY3r+b7/T1vXI29/57e8/YB6vt6TTwRcoNEZQH0D8RVPLqeDa7tk71uoq6fpD6WnZecQ9zVkMplD7W1lUiSy15xyOArmJoaSL8dqkBnh9LyCt/R5XbD0K0u2xVkspuTvIJM+gUCQlJpxMvCS34ZtzlPntQ5AlJSaQfZ5Nps9xMFWztudkcEAwo78GVk5hEOMFBWXPiHqCmxhZmxjZU5Jkag5A6iorCYcCFdNVbVrZ8qUDGHWG4np5DvN0y0m9pH0i5Sa/oJslvPYkRLeG+yr1ceW5Cf7waVP2ZJ+ZcVscS93l7v34wl3vlYj/qsjeXJcmGxvpBe8KQy8cDXwwtX5M6f9uGEt2dG0nLc7ssN/KwvTjPjIzi3KawrhHQLZnAFUVROfInU4YAjZByqr5TQAUp+/IOsQ6eE2foC+rvSLlJCURtanZcZUSV9WN93Tlc1mE866/yiBPutf+pUVs8W9pkzsbOdLmQu6eI1soFCyrpZy0u6YTCoH8/H2cOnmu+qoDACyEyjx57Bqqipkr0MjW+BHTygUhRLdDmo9id7503rpP23f2NQUE0d8BGRmYujj1XGnNB5PbeWSuZ1duExIv7JitriCgsLOrevFvzGchtIziYfBoNv9DCm3u1HDHSgczrOPpgYloyhSszche2Z9iL0t2d2w1nMrsgcFnySmMuTVP2eDyQaeHTHE7qeN6yT8LbJZrAWzps+fOY2Cw7oLpGPbbli3Usw7NFqL8cumr8lGDQu9cVsmd7ZpVVkxW3zUcIet339Fdj4hBV8uX/id34r+nTkE1tMl3s2VV1TJc7uT5OihUyh5IICaAHj0NImwIxCLxdzx47dKSgR3ek2MBpL1DMt5VUCT50Jl4k3hu4DzIWRzZ87wOPrHdvHX1rhcznRPt+DAI5vXr9HQoKAfW3xC8oP4RMJZmhq8U0d2k41RxVNX2/PL91NciV+S1dzc8ueJILqtf+lXVvwWn+0z9fiBX6XzjvL2NDTUly2adfPK6cN7f5rm4drhZRynEY5TXMYSznqRnSu37U5ZWcmd5IfRZS7jRnV/NFZqbgIXFhVH333gNmFM+1nDHAcHBxz5+/S5h0+elZbx2Wy2wQB9twmjly6YSfYmkIBzVxjybf+fpyeOG0V28jTWaVj4heM3ou7GxD5KTsvkl1fUNzRq8NT7amnaWlkMcxzs6jya8neLb99z+FLAIcIuzLra/YKO7Qu/GRMWGZOekVVWXqGqojKwv56Ls9Mc36mET723+uvUvwVvCmm4/qVfWfFb3GmE49WzR2NiH96Je5yYnF5axq+sqlFU5KqrqhoM1HMYbM1W6NlTBDaL5eo82tV5dHNzS3xicmr6i9TnWTm5+RVV1VXV1SKRSFODZ2lh6uHm7Os9mfB8Jb/gLT23tXTanbvbeDHPBnZx362g4OXu0s29JWVjAR09fY4wAFoP9nf8+K2Eyynjl1+6GiHnAVBbV++3YVvA0b1kB1xsNtvL3cWL5BUWPSE7N2/7b4d/3riO+ESSxexseeITko8c7/HDfwlHcmUwGNk5ed5zVsiqsh1ucRaL2boLlu0vk8NRGDNyKNkrM8UIDouU53bn60U8/OeWX/84dzmsw697THL+/dcfiBY7uZsBQNkdxaSU5ycDLnZzIQKhcMPWPY1NH+EL5zorMytn5VebyLpXycT54OuHjgVQsqjnL15+6b9VwnfsyUllabjFqVJSyj8ZeElu252+ns7IYfYEuzuBIDI6VpIlxMQ+IuycZmtt0c0xNqjsUvLbgWPd7DC7+/ejsQ+eYO/fKjE5fd6ydTmvCuhTpAN/ndm+93A3d9z3HyUsXuVP/z2d9CtL7RanycN19fUNa9f/3NDQKLftzseLuAPxw/hn5RWVkiyhoaHxNsmu1Zfk1QIyCACBUPjlt1sOHwvswoOdlVXVq7/dcvrfy9jvt/UyN993wRd/nz7XtbOixqam/NcUX3j95+yVuZ+t69rYkDW1dbt+/2vZ2u/p3CNQtpXt5hZvVV1Te+Zs8LI133d/DRQWFUs+AAbB19+VrFz3A7XvMOl17Y6s/08Y0Wu/yISTfHi6p1t3uqhS/D4AgVC4/6/Tt+7eXzr/f9zdnCV5HUR5ReWFK+Fnzl6R554/4n9Mew8eDzwfsmD2DF/vyWJuM7aVX/D2avitoItX+eWVlBcpJT3zk4VfeE6euGjODAnfUVfGL79wJfzM2eCeKE+Pkn5lu7bFGQxGVXVN3KOnd2IfR0Tf6+z41WROBl66dC3CzXnMpIljRgyx5/HUJPxiGb/i8rWIIyeC6urq5bndDbG3Ibyr3NzcEhUTJ3l57t6Pr62rV203Oql2P60xo4bdexBPiwBolfY8y3/zzl/3/ek03NHBztrWykK7r5a6uqq6mmqLQFBdXVtVXfO26F1SakZSSsbjp0m46N+houLSvQeP7zt8wt7WeuQwextLc0OD/no62qqqyhwFTkNDQ01tXUkpP+vlq4ysl7EPn/b0k3RCoSgs4nZYxG19PR3nMSMcBluZGRvq6+nw1NW4XK5AIKivbyguLcsreJOWkfXoSVJichp9BvzpFZUVv8UbGxtrautqauveFZe+zM3Lzs1/nvkyJS2D7GX03VFVVRMcGhkcGslkMs1NjYbY2ZiaGBoZ9DcYoK/BU1dRUVZSUmxuaq6tq6uqrs3Lf/P8xcvE5LS4Rwl0vscjtXZHdokm7uHTTl0FbWxqunXn/nRPgnFAfadN6XIAMA1snbB7BQCQQ3gfAAAAAgAAABAAAACAAAAAAAQAAAAgAAAAAAEAAAAIAAAAQAAAAAACAAAAEAAAAIAAAAAABAAAACAAAAAAAQAAAAgAAABAAAAAAAIAAAAQAAAAgAAAAAAEAAAAIAAAAAABAAAACAAAAAQAAAAgAAAAAAEAAAAIAAAAQAAAAAACAAAAEAAAAIAAAAAABAAAACAAAAAAAQAAAAgAAABAAAAAAAIAAAAQAAAAgAAAAAAEAAAAIAAAAAABAAAACAAAAEAAAAAAAgAAABAAAABy7/8A5edjV/MvvBEAAAAASUVORK5CYII="},
        {"vent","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"},
        {"wash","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"},
        {"zero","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"},
        {"one","iVBORw0KGgoAAAANSUhEUgAAAQAAAACACAIAAABr1yBdAAACB0lEQVR42u3aQSuDcQDHcRsLtXgOE7aHoqSEneQtKG/AQbl5BQ5SLi7eg5vyFpSjvADZLuTG84gLK5Fl0xwmV1Fq/ff5tPNav/2/e57Wk4lm4h7oVlkTIAAQAAgABAACAAGAAEAAIAAQAAgABAACAAGAAEAAIAAQAAgABAACAAFAZ+kzwf/JDeZKc8WJctx+RcXhv73P1en14eaRPQXQ6TLZzMh0YWLx68SPzY5me11jBRC0fCHfPu6T5TheKPXn+20igKBvbAZyxbnx70MflSKbCKCLrO6sLK8t2SEM7lARAAgABAACAAGAAEAAIAAQAITGoxD/qPnevL98SCppUk2TSrpxsD4yVTCLAILVarUeb56Si68Tf3/18NH4MIsAQvby+JpW06R61/6lrz/XbSKAkDXeGjfnt0klTSppUr2rpTWbCKCLHO+fGCEY/gVCACAAEAAIAAQAAgABgABAACAAEAAIAAQAAgABgABAACAAEAAIAAQAAgABgABAACAAEAAIAAQAAgABgABAACAAEAAIAAQAAgABgABAACAAEAAIAH6UiWZiK/zK8NjQ9tlW53/O5ntzd37P9+UKAAIAAYAAQAAgABAAAgABgABAACAAEAAIAMLlcWhcAUAAIAAQAAgABAACAAGAAEAAIAAQAAgABAACAAGAAEAAIAAQAAgABAACgM7xCb5AWbeZTO5gAAAAAElFTkSuQmCC"},
        {"call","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"},
    };
}
#endif
