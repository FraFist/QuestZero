// QuestZero - Rev07: correzioni geometriche e interazioni di collaudo dopo fase 3.
// Non modifica le scene di scenario, i riferimenti Rev07 o le impostazioni del progetto.
using System;
using UnityEngine;
#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine.InputSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
#endif

public sealed class MagazzinoRev07Correzioni : MonoBehaviour
{
    [Serializable] public sealed class Movimento
    {
        public Transform parte;
        public Vector3 chiusa, aperta;
        public Vector3 rotChiusa, rotAperta;
        public Vector3 scalaChiusa=Vector3.one, scalaAperta=Vector3.one;
        public bool posizione, rotazione, scala;
        public bool lamella;
        public float quotaCassonetto;
        public Renderer renderLamella;
        public BoxCollider controlloGiocatore;
    }
    [Serializable] public sealed class Interazione
    {
        public string nome;
        public Collider[] sensori;
        public Movimento[] movimenti;
        public Light[] luci;
        public Renderer schermo;
        public Material acceso, spento;
        public bool iniziale;
        public float secondi=1;
        public int gruppoEsclusivo;
        [NonSerialized] public bool aperta;
        [NonSerialized] public float progresso;
        [NonSerialized] public float attesa;
    }
    public Camera vista;
    public MagazzinoRev07InterazioniDemo demoPrecedente;
    public Interazione[] interazioni=new Interazione[0];
#if UNITY_EDITOR
    readonly List<Interazione> tutti=new List<Interazione>();
    Interazione selezione;
    CharacterController giocatore;
    void Start()
    {
        giocatore=GetComponent<CharacterController>();
        tutti.Clear();
        if(demoPrecedente!=null)
        {
            demoPrecedente.enabled=false;
            foreach(var b in demoPrecedente.bersagli)
            {
                if(b==null || b.sensore==null || (b.luci!=null&&b.luci.Length>0))continue;
                var t=new Interazione{nome=b.nome,sensori=new[]{b.sensore},schermo=b.schermo,
                   acceso=b.acceso,spento=b.spento,iniziale=b.statoIniziale,secondi=.65f};
                if(b.parteMobile!=null)t.movimenti=new[]{new Movimento{parte=b.parteMobile,posizione=true,chiusa=b.posizioneChiusa,aperta=b.posizioneAperta}};
                tutti.Add(t);
            }
        }
        tutti.AddRange(interazioni);
        foreach(var t in tutti)
        {
            t.aperta=t.iniziale; t.progresso=t.iniziale?1:0; t.attesa=0;
            Applica(t,t.progresso,false);
        }
    }
    void Update()
    {
        float dt=Time.deltaTime;
        foreach(var t in tutti)
        {
            if(t.attesa>0)t.attesa=Mathf.Max(0,t.attesa-dt);
            bool altraAperta=false;
            if(t.aperta&&t.gruppoEsclusivo!=0)
                foreach(var altra in tutti)
                    if(altra!=t&&altra.gruppoEsclusivo==t.gruppoEsclusivo&&altra.progresso>.002f)altraAperta=true;
            float target=t.aperta&&!altraAperta&&t.attesa<=0?1:0;
            float next=Mathf.MoveTowards(t.progresso,target,dt/Mathf.Max(.08f,t.secondi));
            if(!Mathf.Approximately(next,t.progresso)&&Applica(t,next,true))t.progresso=next;
        }
        selezione=null;
        if(vista==null||Keyboard.current==null||Cursor.lockState!=CursorLockMode.Locked)return;
        // I sensori mobili seguono le ante. Non si può interagire attraverso una parete.
        var hits=Physics.RaycastAll(vista.ViewportPointToRay(new Vector3(.5f,.5f,0)),2.6f,~0,QueryTriggerInteraction.Collide);
        Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));
        foreach(var hit in hits)
        {
            foreach(var t in tutti)
                if(t.sensori!=null&&Array.IndexOf(t.sensori,hit.collider)>=0){selezione=t;break;}
            if(selezione!=null)break;
            if(!hit.collider.isTrigger)break;
        }
        if(selezione==null||!Keyboard.current.eKey.wasPressedThisFrame)return;
        selezione.aperta=!selezione.aperta;
        if(selezione.aperta&&selezione.gruppoEsclusivo!=0)
        {
            selezione.attesa=.8f;
            foreach(var t in tutti)if(t!=selezione&&t.gruppoEsclusivo==selezione.gruppoEsclusivo)t.aperta=false;
        }
        // Per i monitor il cambio materiale è immediato.
        if(selezione.movimenti==null||selezione.movimenti.Length==0)
            Applica(selezione,selezione.aperta?1:0,false);
    }
    bool Applica(Interazione t,float progress,bool verifica)
    {
        float k=Mathf.SmoothStep(0,1,progress);
        if(t.movimenti!=null)
        {
            foreach(var m in t.movimenti)Posa(m,k);
            if(verifica&&giocatore!=null)
            {
                foreach(var m in t.movimenti)
                {
                    if(m.controlloGiocatore==null)continue;
                    var c=m.controlloGiocatore;
                    Vector3 size=Vector3.Scale(c.size,c.transform.lossyScale)*.5f;
                    
                    // Verifica anche il capsule controller in coordinate locali, senza aspettare sync fisica.
                    var local=c.transform.InverseTransformPoint(giocatore.bounds.center)-c.center;
                    float r=giocatore.radius+.025f;
                    Vector3 s=c.transform.lossyScale;
                    bool overlap=Mathf.Abs(local.x)*s.x<size.x+r&&Mathf.Abs(local.z)*s.z<size.z+r&&
                        Mathf.Abs(giocatore.bounds.center.y-c.transform.TransformPoint(c.center).y)<giocatore.bounds.extents.y+size.y;
                    if(overlap)
                    {
                        foreach(var rollback in t.movimenti)Posa(rollback,Mathf.SmoothStep(0,1,t.progresso));
                        return false;
                    }
                }
            }
        }
        if(t.schermo!=null)
        {
            Material m=t.aperta?t.acceso:t.spento;
            if(m!=null)t.schermo.sharedMaterial=m;
        }
        if(t.luci!=null)foreach(var l in t.luci)if(l!=null)l.enabled=progress>=.5f;
        return true;
    }
    static void Posa(Movimento m,float k)
    {
        if(m==null||m.parte==null)return;
        if(m.posizione)m.parte.localPosition=Vector3.Lerp(m.chiusa,m.aperta,k);
        if(m.lamella && m.renderLamella!=null)
            m.renderLamella.enabled=m.parte.localPosition.y<m.quotaCassonetto;
        if(m.rotazione)m.parte.localRotation=Quaternion.Slerp(Quaternion.Euler(m.rotChiusa),Quaternion.Euler(m.rotAperta),k);
        if(m.scala)m.parte.localScale=Vector3.Lerp(m.scalaChiusa,m.scalaAperta,k);
    }
    void OnGUI()
    {
        if(vista==null||Cursor.lockState!=CursorLockMode.Locked)return;
        GUI.DrawTexture(new Rect(Screen.width*.5f-2,Screen.height*.5f-2,4,4),Texture2D.whiteTexture);
        if(selezione!=null)
          GUI.Box(new Rect(Screen.width*.5f-190,Screen.height*.82f,380,34),"E  -  "+selezione.nome);
    }
#endif
}

#if UNITY_EDITOR
internal static class MagazzinoRev07CorrezioniEditor
{
    const string ScenePath="Assets/QuestZero/Scene/Magazzino_Rev06_Blockout.unity";
    const string GroupName="08_Correzioni_Rev07";
    const string UndoName="QuestZero correzioni Rev07";
    const string Folder="Assets/QuestZero/Materiali/MagazzinoRev07_Correzioni";
    const float Upper=4.08f;
    static Transform root;
    static Mesh bevel;
    static Dictionary<string,Material> mat=new Dictionary<string,Material>();
    static List<MagazzinoRev07Correzioni.Interazione> targets=new List<MagazzinoRev07Correzioni.Interazione>();

    [MenuItem("QuestZero/Magazzino/Correggi geometria e interazioni Rev07")]
    public static void Apply()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        Scene scene=SceneManager.GetActiveScene();
        root=null;
        foreach(var g in scene.GetRootGameObjects())if(g.name=="Magazzino_Rev06")root=g.transform;
        if(scene.path!=ScenePath||root==null)
        {EditorUtility.DisplayDialog("QuestZero","Apri la scena Magazzino_Rev06_Blockout prima di applicare.","OK");return;}
        if(root.Find(GroupName)!=null)
        {EditorUtility.DisplayDialog("QuestZero","Correzioni già presenti. Non duplico gli oggetti.","OK");return;}
        var ground=root.Find("00_Piano_terra");
        var upper=root.Find("01_Soppalco");
        var points=root.Find("05_Punti_scenario_Rev07");
        var details=root.Find("07_Dettaglio_uffici_copertura");
        var equipment=root.Find("06_Attrezzature_Industriali/01_Carrelli_e_ricarica");
        GameObject player=null;
        foreach(var g in scene.GetRootGameObjects())if(g.name=="Prova geometrica - Giocatore")player=g;
        var oldDemo=player==null?null:player.GetComponent<MagazzinoRev07InterazioniDemo>();
        if(ground==null||upper==null||points==null||details==null||equipment==null||oldDemo==null)
        {EditorUtility.DisplayDialog("QuestZero","La scena deve contenere Rev07 e tutte le fasi 1-3, compreso il giocatore di prova.","OK");return;}
        if(scene.isDirty&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        if(!EditorUtility.DisplayDialog("QuestZero","Correggo pareti, sedute, scale, porte, naspi, rifiuti, carrelli e interazioni nella scena di prova. Il montacarichi resta non percorribile: pulsanti e ante sono dimostrativi. Salva solo dopo il collaudo.","Applica","Annulla"))return;
        Undo.IncrementCurrentGroup();
        int id=Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(UndoName);
        try
        {
            targets.Clear();mat.Clear();
            PrepareAssets();
            var work=Group(root,GroupName);
            Undo.RegisterCreatedObjectUndo(work.gameObject,UndoName);
            EditorUtility.DisplayProgressBar("QuestZero","Pareti, scale e sedute",.15f);
            Walls(ground.Find("Divisori"));
            Chairs(details.Find("02_Ufficio_e_minuteria"),upper.Find("Ufficio_e_minuteria"));
            Rails(Group(work,"01_Correzioni_scale"),root.Find("Scale"),upper.Find("Parapetti_alti"));
            EditorUtility.DisplayProgressBar("QuestZero","Porte, pulsanti e montacarichi",.40f);
            Doors(Group(work,"02_Porte_con_cerniere"),ground,upper,points);
            Switch(details.Find("03_Impianti_e_copertura/Illuminazione_ufficio"),oldDemo);
            Lift(Group(work,"03_Montacarichi"),points.Find("MC_Vano_montacarichi"));
            EditorUtility.DisplayProgressBar("QuestZero","Carrelli, contenitori e naspi",.70f);
            Vehicles(Group(work,"04_Carrelli_dettagliati"),equipment);
            Waste(Group(work,"05_Contenitori_rifiuti"),ground,points);
            Hoses(Group(work,"06_Naspi_ancorati"),points.Find("00_Terra"));
            var demo=Undo.AddComponent<MagazzinoRev07Correzioni>(player);
            demo.vista=oldDemo.vista;
            demo.demoPrecedente=oldDemo;
            demo.interazioni=targets.ToArray();
            Undo.RecordObject(oldDemo,UndoName);oldDemo.enabled=false;
            EditorUtility.SetDirty(demo);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            Undo.CollapseUndoOperations(id);
            Selection.activeGameObject=work.gameObject;
            Debug.Log("QuestZero: correzioni applicate; "+targets.Count+" interazioni nuove. Salva e collauda.");
        }
        catch(Exception ex)
        {
            Undo.RevertAllDownToGroup(id);
            Debug.LogError("QuestZero: correzioni annullate. "+ex);
        }
        finally{EditorUtility.ClearProgressBar();targets.Clear();mat.Clear();root=null;}
    }
    static Transform Required(Transform parent,string name)
    {
        var t=parent==null?null:parent.Find(name);
        if(t==null)throw new InvalidOperationException("Oggetto mancante: "+name);
        return t;
    }
    static Transform Group(Transform p,string name)
    {
        var g=new GameObject(name);g.transform.SetParent(p,false);return g.transform;
    }
    static Transform At(Transform p,string name,Vector3 world,Quaternion rotation)
    {
        var t=Group(p,name);t.SetPositionAndRotation(world,rotation);return t;
    }
    static void Hide(Transform t,bool collision=false)
    {
        if(t==null)throw new InvalidOperationException("Oggetto da sostituire mancante.");
        foreach(var r in t.GetComponentsInChildren<Renderer>(true))
        {Undo.RecordObject(r,UndoName);r.enabled=false;}
        if(collision)foreach(var c in t.GetComponentsInChildren<Collider>(true))
        {Undo.RecordObject(c,UndoName);c.enabled=false;}
    }
    static Material Existing(string name, string fallback)
    {
        var m=AssetDatabase.LoadAssetAtPath<Material>("Assets/QuestZero/Materiali/MagazzinoRev06_Rifinitura/"+name+".mat");
        if(m==null)m=AssetDatabase.LoadAssetAtPath<Material>("Assets/QuestZero/Materiali/MagazzinoRev06_Blockout/"+fallback+".mat");
        if(m==null)throw new InvalidOperationException("Materiale mancante: "+name);
        return m;
    }
    static Material NewMat(string name,Color c,float metal,float smooth)
    {
        string path=Folder+"/"+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m!=null)return m;
        var shader=Shader.Find("Universal Render Pipeline/Lit");
        if(shader==null)throw new InvalidOperationException("Shader URP Lit mancante.");
        m=new Material(shader);m.color=c;m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",smooth);
        AssetDatabase.CreateAsset(m,path);return m;
    }
    static void PrepareAssets()
    {
        if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/QuestZero/Materiali","MagazzinoRev07_Correzioni");
        mat["wall"]=Existing("Facciata","Facciata");
        mat["yellow"]=Existing("Giallo","Giallo");
        mat["green"]=Existing("Verde","Verde");
        mat["blue"]=Existing("Blu","Blu");
        mat["red"]=Existing("Rosso","Rosso");
        mat["black"]=NewMat("Gomma_antracite",new Color(.045f,.052f,.058f),0,.22f);
        mat["steel"]=NewMat("Acciaio_satinato",new Color(.50f,.53f,.55f),.65f,.43f);
        mat["dark"]=NewMat("Acciaio_verniciato",new Color(.115f,.135f,.15f),.35f,.31f);
        mat["orange"]=NewMat("Carrozzeria_arancione",new Color(.90f,.255f,.044f),.22f,.52f);
        mat["white"]=NewMat("Bianco_pannello",new Color(.85f,.88f,.86f),0,.36f);
        mat["display"]=NewMat("Spia_verde",new Color(.12f,.85f,.36f),0,.6f);
        mat["bin"]=NewMat("Polietilene_grigio",new Color(.27f,.30f,.32f),0,.30f);
        string path=Folder+"/Mesh_smusso.asset";
        bevel=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(bevel==null)
        {
            bevel=RoundedMesh();AssetDatabase.CreateAsset(bevel,path);
        }
    }
    // Mesh condivisa con bordi smussati: 6 superfici concatenate, nessuna dipendenza esterna.
    static Mesh RoundedMesh()
    {
        var v=new List<Vector3>();var normals=new List<Vector3>();var triangles=new List<int>();
        float[] grid={-.5f,-.48f,-.44f,-.38f,.38f,.44f,.48f,.5f};
        foreach(Vector3 face in new[]{Vector3.right,Vector3.left,Vector3.up,Vector3.down,Vector3.forward,Vector3.back})
        {
            Vector3 a=Mathf.Abs(face.y)>.9f?Vector3.right:Vector3.Cross(Vector3.up,face).normalized;
            Vector3 b=Vector3.Cross(face,a);
            int start=v.Count,n=grid.Length;
            foreach(float y in grid)foreach(float x in grid)
            {
                Vector3 p=face*.5f+a*x+b*y;
                Vector3 inner=new Vector3(Mathf.Clamp(p.x,-.4f,.4f),Mathf.Clamp(p.y,-.4f,.4f),Mathf.Clamp(p.z,-.4f,.4f));
                Vector3 normal=(p-inner).normalized;v.Add(inner+normal*.1f);normals.Add(normal);
            }
            for(int y=0;y<n-1;y++)for(int x=0;x<n-1;x++)
            {int i=start+y*n+x;triangles.AddRange(new[]{i,i+1,i+n+1,i,i+n+1,i+n});}
        }
        var mesh=new Mesh{name="Cubo smussato"};mesh.SetVertices(v);mesh.SetNormals(normals);mesh.SetTriangles(triangles,0);mesh.RecalculateBounds();return mesh;
    }
    static GameObject Box(Transform p,string name,Vector3 pos,Vector3 size,string material,bool solid=false,bool rounded=false)
    {
        var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=name;o.transform.SetParent(p,false);
        o.transform.localPosition=pos;o.transform.localScale=size;
        o.GetComponent<MeshRenderer>().sharedMaterial=mat[material];
        if(rounded)o.GetComponent<MeshFilter>().sharedMesh=bevel;
        if(!solid)Object.DestroyImmediate(o.GetComponent<BoxCollider>());
        return o;
    }
    static GameObject B(Transform p,string name,float x,float y,float z,float w,float h,float d,string material,bool solid=false,bool rounded=false)
    {return Box(p,name,new Vector3(x,y,z),new Vector3(w,h,d),material,solid,rounded);}
    static GameObject Cyl(Transform p,string name,Vector3 pos,float dia,float height,string material,Quaternion rot)
    {
        var o=GameObject.CreatePrimitive(PrimitiveType.Cylinder);o.name=name;o.transform.SetParent(p,false);
        o.transform.localPosition=pos;o.transform.localRotation=rot;o.transform.localScale=new Vector3(dia,height*.5f,dia);
        o.GetComponent<MeshRenderer>().sharedMaterial=mat[material];Object.DestroyImmediate(o.GetComponent<Collider>());
        return o;
    }
    static void Rod(Transform p,string name,Vector3 a,Vector3 b,float diameter,string material)
    {var d=b-a;Cyl(p,name,(a+b)*.5f,diameter,d.magnitude,material,Quaternion.FromToRotation(Vector3.up,d.normalized));}
    static void Label(Transform p,string name,string text,Vector3 pos,Vector3 rotation,float size,Color color)
    {
        var t=Group(p,name);t.localPosition=pos;t.localRotation=Quaternion.Euler(rotation);
        var l=t.gameObject.AddComponent<TextMesh>();l.text=text;l.fontSize=64;l.characterSize=size;
        l.anchor=TextAnchor.MiddleCenter;l.alignment=TextAlignment.Center;l.color=color;
        // Il font è integrato in Unity 6 e non introduce dipendenze esterne.
        var font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if(font!=null){l.font=font;t.GetComponent<MeshRenderer>().sharedMaterial=font.material;}
    }
    static void Walls(Transform div)
    {
        if(div==null)throw new InvalidOperationException("Divisori mancanti.");
        foreach(Transform t in div)
        {
            if(!t.name.StartsWith("Parete_"))continue;
            float bottom=t.localPosition.y-t.localScale.y*.5f;
            float h=3.83f-bottom;
            Undo.RecordObject(t,UndoName);
            var s=t.localScale;s.y=h;t.localScale=s;
            var p=t.localPosition;p.y=bottom+h*.5f;t.localPosition=p;
        }
    }
    static void Chairs(Transform office,Transform desks)
    {
        foreach(string name in new[]{"Scrivania PC1","Scrivania PC2","Controllo ordini"})
        {
            var chair=Required(office,name+"_Seduta");var top=Required(Required(desks,name),"Piano");
            // Il bordo anteriore del sedile è a +.02 rispetto al suo pivot.
            Undo.RecordObject(chair,UndoName);
            chair.position=top.TransformPoint(new Vector3(0,.5f,0))-Vector3.up*.91f
                -chair.forward*(top.lossyScale.z*.5f+.09f);
        }
    }
    static void Rails(Transform work,Transform stairs,Transform green)
    {
        if(stairs==null||green==null)throw new InvalidOperationException("Scale o parapetti mancanti.");
        // Sposta solo i guardacorpo longitudinali verdi di 9 cm dal bordo:
        // elimina gli incastri col montante giallo, lascia aperto lo sbarco nord.
        foreach(Transform t in green)
        {
            if(t.name!="Foro lato O"&&t.name!="Foro lato E")continue;
            Undo.RecordObject(t,UndoName);
            t.localPosition+=Vector3.right*(t.name.EndsWith("O")?-.09f:.09f);
        }
        foreach(string id in new[]{"SC1","SC2"})
        {
            var old=Required(stairs,id);
            foreach(Transform t in old)
                if(t.name.StartsWith("Corrimano")||t.name=="Montante scala")Hide(t,true);
            float x=id=="SC1"?4.3f:30.5f;
            var g=Group(work,id+"_corrimano_ancorati");
            foreach(float side in new[]{x-.045f,x+1.545f})
            {
                float inward=side<x?1:-1;
                // Quota dei veri gradini / pianerottoli, non interpolazione sospesa nel vuoto.
                float[] d={10.06f,9.16f,8.26f,7.36f,6.78f,5.48f,4.76f,3.86f,2.96f,2.28f,2.04f};
                float[] y={.17f,.68f,1.19f,1.70f,2.04f,2.04f,2.38f,2.89f,3.40f,3.91f,3.91f};
                for(int i=0;i<d.Length;i++)
                {
                    float baseY=y[i];
                    B(g,"Montante ancorato",side,baseY+.51f,-d[i],.055f,1.10f,.055f,"yellow",true);
                    // Staffa laterale con piede della staffa dentro il bordo del gradino.
                    B(g,"Staffa laterale",side+inward*.05f,baseY-.022f,-d[i],.16f,.06f,.085f,"steel");
                    if(i==d.Length-1)continue;
                    foreach(float height in new[]{.55f,1.05f})
                    {
                        Vector3 a=new Vector3(side,baseY+height,-d[i]),b=new Vector3(side,y[i+1]+height,-d[i+1]);
                        Vector3 v=b-a;
                        var rail=Box(g,"Corrente continuo",(a+b)*.5f,new Vector3(.055f,.055f,v.magnitude+.012f),"yellow",true,true);
                        rail.transform.localRotation=Quaternion.FromToRotation(Vector3.forward,v.normalized);
                    }
                }
            }
        }
    }
    static void Doors(Transform g,Transform ground,Transform upper,Transform points)
    {
        var old=Required(ground,"Ante_aperte_non_interattive");
        var refs=Required(points,"Riferimenti_oggetti_esistenti");
        for(int i=1;i<=7;i++)
        {
            string id="U"+i;var leaf=Required(old,id);var reference=Required(refs,id);
            Vector3 closed=i<=2?Vector3.back:Vector3.right;
            Vector3 open=i==1?Vector3.left:i==2?Vector3.right:i<=4?Vector3.back:Vector3.forward;
            float w=i<=2?1.8f:i<=4?1.7f:1.6f;
            Vector3 hinge=reference.position-closed*(w*.5f);
            Door(g,id,leaf,hinge,closed,open,w,2.35f,true);
        }
        Door(g,"Servizi",Required(old,"Interna_1"),new Vector3(1.2f,0,-9.06f),Vector3.right,Vector3.back,1.6f,2.10f,false);
        Door(g,"PT1",Required(old,"Interna_2"),new Vector3(10,0,-9.06f),Vector3.right,Vector3.back,1.6f,2.10f,false);
        Door(g,"Ufficio",Required(Required(upper,"Ufficio_e_minuteria"),"Anta ufficio aperta"),new Vector3(10,Upper,-6.05f),Vector3.right,Vector3.back,1.6f,2.10f,false);
        B(g,"Architrave servizi",2,2.975f,-9.06f,1.6f,1.71f,.12f,"wall",true);
        B(g,"Architrave PT1",10.8f,2.975f,-9.06f,1.6f,1.71f,.12f,"wall",true);
        B(g,"Architrave ufficio",10.8f,Upper+2.42f,-6.05f,1.6f,.56f,.10f,"wall",true);
        // PT2: vano merci largo 4.5 m. Serranda avvolgibile dimostrativa, normalmente aperta.
        var roller=Group(g,"PT2_avvolgibile");roller.localPosition=new Vector3(23.75f,0,-7.06f);
        B(roller,"Cassonetto",0,3.64f,0,4.5f,.35f,.22f,"dark",true,true);
        foreach(float x in new[]{-2.22f,2.22f})B(roller,"Guida laterale",x,1.73f,0,.06f,3.45f,.13f,"steel",true);
        var shutter=B(roller,"Serranda",0,3.36f,0,4.38f,.13f,.07f,"steel",true);
        // Collider sottile in apertura, in chiusura segue la superficie reale delle lamelle.
        shutter.GetComponent<MeshRenderer>().enabled=false;
        var rollerMoves=new List<MagazzinoRev07Correzioni.Movimento>{
            new MagazzinoRev07Correzioni.Movimento{parte=shutter.transform,posizione=true,scala=true,
            chiusa=new Vector3(0,1.733f,0),aperta=new Vector3(0,3.36f,0),scalaChiusa=new Vector3(4.38f,3.40f,.07f),scalaAperta=new Vector3(4.38f,.13f,.07f),
            controlloGiocatore=shutter.GetComponent<BoxCollider>()}};
        for(int i=0;i<22;i++)
        {
            float y=.11f+i*.151f;
            var slat=B(roller,"Lamella "+(i+1),0,y,0,4.38f,.149f,.075f,"steel",false,true);
            rollerMoves.Add(new MagazzinoRev07Correzioni.Movimento{parte=slat.transform,posizione=true,
                chiusa=slat.transform.localPosition,aperta=slat.transform.localPosition+Vector3.up*3.48f,
                lamella=true,quotaCassonetto=3.48f,renderLamella=slat.GetComponent<MeshRenderer>()});
            slat.transform.localPosition+=Vector3.up*3.48f;
            slat.GetComponent<MeshRenderer>().enabled=false;
        }
        var button=B(roller,"Comando",2.4f,1.25f,-.09f,.12f,.20f,.065f,"dark",true,true);
        B(roller,"Tasto",2.4f,1.25f,-.137f,.07f,.07f,.04f,"display",false,true);
        targets.Add(new MagazzinoRev07Correzioni.Interazione{
            nome="Apri / chiudi serranda PT2",sensori=new Collider[]{button.GetComponent<BoxCollider>(),shutter.GetComponent<BoxCollider>()},
            iniziale=true,secondi=2.4f,movimenti=rollerMoves.ToArray()});
    }
    static void Door(Transform g,string id,Transform old,Vector3 hinge,Vector3 closed,Vector3 open,float width,float height,bool emergency)
    {
        Hide(old,true);
        // Asse X locale = verso l'estremità libera dell'anta chiusa.
        Quaternion closedRot=Quaternion.FromToRotation(Vector3.right,closed);
        var frame=At(g,id+"_Telaio",hinge,closedRot);
        foreach(float x in new[]{.025f,width-.025f})B(frame,"Stipite",x,height*.5f,0,.050f,height,.12f,"dark",true);
        B(frame,"Traverso",width*.5f,height+.02f,0,width,.06f,.12f,"dark",true);
        var pivot=Group(frame,"Cerniera");
        float angle=Vector3.SignedAngle(closed,open,Vector3.up);
        var leaf=B(pivot,"Anta",width*.5f,height*.5f,0,width-.11f,height-.04f,.055f,emergency?"green":"blue",true,true);
        foreach(float y in new[]{.26f,height*.50f,height-.26f})
            Cyl(frame,"Perno cerniera",new Vector3(.05f,y,0),.035f,.12f,"steel",Quaternion.identity);
        foreach(float z in new[]{-.055f,.055f})
        {
            B(pivot,"Placca maniglia",width-.19f,1.04f,z,.095f,.18f,.025f,"steel",false,true);
            if(emergency)
            {
                B(pivot,"Barra antipanico",width*.5f,1.05f,z,width-.28f,.055f,.055f,"dark",false,true);
                foreach(float x in new[]{.16f,width-.16f})B(pivot,"Supporto barra",x,1.05f,z,.075f,.13f,.07f,"steel",false,true);
            }
            else
            {
                Rod(pivot,"Perno maniglia",new Vector3(width-.19f,1.05f,z*.65f),new Vector3(width-.19f,1.05f,z*1.65f),.028f,"steel");
                Rod(pivot,"Leva maniglia",new Vector3(width-.19f,1.05f,z*1.65f),new Vector3(width-.33f,1.05f,z*1.65f),.032f,"steel");
            }
        }
        pivot.localRotation=Quaternion.Euler(0,angle,0);
        targets.Add(new MagazzinoRev07Correzioni.Interazione{nome="Apri / chiudi porta",iniziale=true,secondi=1.0f,
            sensori=new Collider[]{leaf.GetComponent<BoxCollider>()},movimenti=new[]{new MagazzinoRev07Correzioni.Movimento{
            parte=pivot,rotazione=true,rotChiusa=Vector3.zero,rotAperta=new Vector3(0,angle,0),controlloGiocatore=leaf.GetComponent<BoxCollider>()}}});
    }
    static void Switch(Transform office,MagazzinoRev07InterazioniDemo old)
    {
        var panel=Required(office,"Interruttore ufficio");
        var lever=Required(office,"Levetta");
        var t=Group(office,"Fulcro_interruttore");
        Undo.RegisterCreatedObjectUndo(t.gameObject,UndoName);
        t.position=lever.position;
        Undo.SetTransformParent(lever,t,UndoName);
        // L'interruttore della fase 3 riceveva solo il cambio luce, ora ha anche un movimento visibile.
        foreach(var b in old.bersagli)
        {
            if(b==null||b.sensore!=panel.GetComponent<BoxCollider>())continue;
            targets.Add(new MagazzinoRev07Correzioni.Interazione{nome=b.nome,sensori=new Collider[]{b.sensore},luci=b.luci,
                iniziale=b.statoIniziale,secondi=.20f,movimenti=new[]{new MagazzinoRev07Correzioni.Movimento{
                parte=t,rotazione=true,rotChiusa=new Vector3(17,0,0),rotAperta=new Vector3(-17,0,0)}}});
            return;
        }
        throw new InvalidOperationException("Interruttore di fase 3 non trovato.");
    }
    static void Lift(Transform g,Transform old)
    {
        if(old==null)throw new InvalidOperationException("Vano MC mancante.");
        Hide(old,false); // il collider dell'intero vano resta intenzionalmente attivo
        var lift=At(g,"Vano_con_ante_scorrimento",old.position,old.rotation);
        // Frontale sul lato ovest, porte visuali scorrono verso nord/sud, entro il vano.
        B(lift,"Retro cabina",.50f,3.4f,0,.4f,6.8f,2f,"wall");
        foreach(float z in new[]{-.89f,.89f})B(lift,"Spalle vano",0,3.4f,z,1.4f,6.8f,.22f,"wall");
        B(lift,"Fascia tra piani",-.65f,3.16f,0,.10f,1.85f,1.56f,"wall");
        B(lift,"Fascia superiore",-.65f,6.63f,0,.10f,.34f,1.56f,"wall");
        foreach(float y in new[]{0f,Upper})
        {
            var floor=Group(lift,y==0?"Terra":"Soppalco");floor.localPosition=new Vector3(0,y,0);
            B(floor,"Interno cabina",-.10f,1.10f,0,.07f,2.18f,1.56f,"dark");
            B(floor,"Pavimento cabina",-.40f,.025f,0,.55f,.05f,1.56f,"steel");
            B(floor,"Testata cabina",-.40f,2.20f,0,.55f,.075f,1.56f,"dark");
            var moves=new List<MagazzinoRev07Correzioni.Movimento>();
            // Tre pannelli telescopici per lato, sfalsati in profondità:
            // traslano e si impilano realmente, senza ridurre la loro larghezza.
            foreach(float sign in new[]{-1f,1f})
            {
                for(int j=0;j<3;j++)
                {
                    float depth=-.691f+j*.030f;
                    var door=B(floor,"Anta telescopica "+(j+1),depth,1.115f,sign*(.13f+j*.255f),.027f,2.16f,.268f,"steel",false,true);
                    moves.Add(new MagazzinoRev07Correzioni.Movimento{parte=door.transform,posizione=true,
                        chiusa=door.transform.localPosition,aperta=new Vector3(depth,1.115f,sign*.642f)});
                }
                B(floor,"Stipite metallico",-.70f,1.12f,sign*.79f,.075f,2.24f,.09f,"dark");
            }
            B(floor,"Traverso metallico",-.69f,2.24f,0,.06f,.09f,1.65f,"dark");
            B(floor,"Cornice indicatore",-.72f,2.40f,0,.045f,.22f,.65f,"dark",false,true);
            var indicator=B(floor,"Indicatore chiamata",-.75f,2.40f,0,.018f,.14f,.54f,"black");
            Label(floor,"Indicazione piano",y==0?"0":"1",new Vector3(-.765f,2.40f,0),new Vector3(0,90,0),.045f,Color.white);
            B(floor,"Pulsantiera di chiamata",-.72f,1.19f,.89f,.06f,.27f,.15f,"steel",false,true);
            var button=B(floor,"Pulsante di chiamata",-.773f,1.19f,.89f,.042f,.08f,.08f,"black",true,true);
            button.GetComponent<BoxCollider>().isTrigger=true;
            moves.Add(new MagazzinoRev07Correzioni.Movimento{parte=button.transform,posizione=true,
                chiusa=button.transform.localPosition,aperta=button.transform.localPosition+Vector3.right*.015f});
            Label(floor,"Chiamata","CALL",new Vector3(-.763f,1.30f,.89f),new Vector3(0,90,0),.013f,Color.white);
            targets.Add(new MagazzinoRev07Correzioni.Interazione{nome="Chiama / chiudi montacarichi (demo)",sensori=new[]{button.GetComponent<BoxCollider>()},
                movimenti=moves.ToArray(),gruppoEsclusivo=1,secondi=1.25f,schermo=indicator.GetComponent<Renderer>(),acceso=mat["display"],spento=mat["black"]});
        }
    }
    static void Vehicles(Transform work,Transform original)
    {
        // Mantengo i collider e lo stallo della fase 2, sostituisco soltanto le parti visive.
        for(int i=1;i<=3;i++)
        {
            var old=Required(Required(original,"RC"+i+"_Carrello_elettrico"),"Carrello_compatto");
            Hide(old);
            var g=At(work,"RC"+i+"_Stoccatore",old.position,old.rotation);
            B(g,"Telaio inferiore",0,.23f,-.41f,.84f,.22f,.84f,"dark",false,true);
            B(g,"Carter batteria",0,.52f,-.43f,.76f,.40f,.72f,"orange",false,true);
            B(g,"Coperchio ispezione",0,.745f,-.43f,.74f,.065f,.70f,"dark",false,true);
            B(g,"Pannello accesso",0,.49f,-.796f,.52f,.23f,.016f,"dark",false,true);
            B(g,"Maniglia incassata",0,.59f,-.81f,.19f,.033f,.025f,"steel",false,true);
            for(int k=0;k<6;k++)B(g,"Feritoia ventilazione",-.18f+k*.072f,.46f,-.808f,.04f,.085f,.014f,"black",false,true);
            foreach(float x in new[]{-.29f,.29f})
            {
                B(g,"Montante profilato",x,.94f,.035f,.09f,1.76f,.13f,"dark",false,true);
                B(g,"Guida acciaio",x,.94f,.115f,.035f,1.70f,.035f,"steel");
                B(g,"Guida interna",x*.78f,.94f,.065f,.038f,1.55f,.055f,"steel");
                Rod(g,"Cilindro idraulico",new Vector3(x*.63f,.28f,.04f),new Vector3(x*.63f,1.05f,.04f),.075f,"dark");
                Rod(g,"Stelo cromato",new Vector3(x*.63f,1.05f,.04f),new Vector3(x*.63f,1.64f,.04f),.035f,"steel");
                for(int j=0;j<13;j++)B(g,"Maglia catena",x*.82f,.40f+j*.094f,.13f,.035f,.06f,.024f,"dark",false,true);
            }
            B(g,"Traversa mast",0,1.78f,.035f,.66f,.11f,.13f,"dark",false,true);
            B(g,"Portaforche",0,.28f,.135f,.65f,.14f,.14f,"steel",false,true);
            foreach(float x in new[]{-.23f,.23f})
            {
                B(g,"Tallone forca",x,.27f,.20f,.105f,.28f,.085f,"steel",false,true);
                B(g,"Forca",x,.11f,.53f,.105f,.065f,.68f,"steel",false,true);
            }
            foreach(float x in new[]{-.37f,.37f})
            {
                B(g,"Longherone",x,.14f,.46f,.105f,.13f,.77f,"orange",false,true);
                Wheel(g,x,.095f,.78f,.17f,.085f);
                Wheel(g,x,.14f,-.63f,.25f,.095f);
            }
            Rod(g,"Timone",new Vector3(0,.73f,-.58f),new Vector3(0,1.20f,-.73f),.068f,"dark");
            B(g,"Testa timone",0,1.23f,-.73f,.22f,.085f,.14f,"dark",false,true);
            foreach(float x in new[]{-.15f,.15f})
                Rod(g,"Impugnatura sagomata",new Vector3(x,1.23f,-.64f),new Vector3(x,1.23f,-.82f),.052f,"black");
            B(g,"Maniglia trasversale",0,1.23f,-.82f,.31f,.05f,.045f,"black",false,true);
            B(g,"Display comandi",0,1.28f,-.73f,.10f,.015f,.065f,"black",false,true);
            B(g,"Spia",0,1.29f,-.73f,.065f,.008f,.025f,"display");
            Cyl(g,"Pulsante arresto",new Vector3(.07f,1.28f,-.69f),.046f,.025f,"red",Quaternion.identity);
            B(g,"Bordo etichetta",0,.69f,-.801f,.36f,.046f,.015f,"white");
            Label(g,"Targa","ELECTRIC STACKER",new Vector3(0,.69f,-.813f),Vector3.zero,.012f,Color.black);
        }
    }
    static void Wheel(Transform g,float x,float y,float z,float dia,float wide)
    {
        var at=new Vector3(x,y,z);var rot=Quaternion.Euler(0,0,90);
        Cyl(g,"Pneumatico",at,dia,wide,"black",rot);
        Cyl(g,"Cerchio",at,dia*.56f,wide*1.04f,"steel",rot);
        Cyl(g,"Mozzo",at,dia*.27f,wide*1.12f,"dark",rot);
    }
    static void Waste(Transform work,Transform ground,Transform points)
    {
        var g=Required(ground,"Aree_operative_segnaposto/RF1_Rifiuti");
        BinSet(work,g,4.5f,1f,3);
        foreach(string name in new[]{"RF2","RF3"})
        {
            var p=Required(points,"00_Terra/"+name);
            var volume=Required(p,"Volume rifiuti - collider");
            Hide(p,false);
            BinSet(work,volume,volume.lossyScale.x,volume.lossyScale.z,2);
        }
    }
    static void BinSet(Transform p,Transform volume,float w,float depth,int n)
    {
        Hide(volume,false);
        var g=At(p,volume.parent.name+"_Contenitori",volume.TransformPoint(new Vector3(0,-.5f,0)),volume.rotation);
        float spacing=w/n;
        for(int i=0;i<n;i++)
        {
            float x=-w*.5f+(i+.5f)*spacing;
            float width=spacing-.09f;
            B(g,"Vasca sagomata",x,.53f,0,width,.94f,depth-.08f,"bin",false,true);
            B(g,"Bordo vasca",x,.99f,0,width+.035f,.095f,depth-.025f,"dark",false,true);
            B(g,"Coperchio",x,1.057f,0,width+.02f,.075f,depth-.04f,i%2==0?"blue":"green",false,true);
            B(g,"Maniglia",x,1.10f,-depth*.27f,.25f,.045f,.07f,"dark",false,true);
            foreach(float s in new[]{-1f,1f})
            {
                B(g,"Costola di rinforzo",x+s*width*.36f,.53f,0,.055f,.79f,depth-.035f,"dark",false,true);
                Wheel(g,x+s*width*.34f,.09f,-depth*.28f,.16f,.055f);
                Wheel(g,x+s*width*.34f,.09f,depth*.28f,.16f,.055f);
            }
            B(g,"Etichetta",x,.74f,-depth*.5f+.025f,.38f,.16f,.01f,"white");
            Label(g,"Rifiuti","RIFIUTI",new Vector3(x,.74f,-depth*.5f+.017f),Vector3.zero,.024f,Color.black);
        }
    }
    static void Hoses(Transform work,Transform ground)
    {
        foreach(string id in new[]{"N1","N2"})
        {
            var old=Required(ground,id);
            Hide(old);
            // Fronte locale -Z. Il retro +Z punta alla parete per N1 e N2.
            // La parete ovest ha faccia interna x=.06; est x=34.74.
            Vector3 at=old.position;at.x=id=="N1"?.06f+.12f:34.74f-.12f;
            var g=At(work,id+"_Naspo_a_parete",at,old.rotation);
            B(g,"Armadio",0,1.2f,0,.52f,.60f,.24f,"red",false,true);
            B(g,"Pannello incassato",0,1.2f,-.122f,.44f,.51f,.015f,"dark",false,true);
            Cyl(g,"Disco bobina",new Vector3(0,1.19f,-.139f),.42f,.026f,"red",Quaternion.Euler(90,0,0));
            Cyl(g,"Bobina tubo",new Vector3(0,1.19f,-.16f),.33f,.025f,"black",Quaternion.Euler(90,0,0));
            Cyl(g,"Mozzo",new Vector3(0,1.19f,-.178f),.11f,.027f,"steel",Quaternion.Euler(90,0,0));
            B(g,"Targa naspo",0,1.43f,-.145f,.35f,.075f,.014f,"white");
            Label(g,"Targa","NASPO",new Vector3(0,1.43f,-.154f),Vector3.zero,.024f,Color.black);
            B(g,"Fermo",.22f,1.18f,-.145f,.03f,.12f,.04f,"steel",false,true);
        }
    }
}
#endif
