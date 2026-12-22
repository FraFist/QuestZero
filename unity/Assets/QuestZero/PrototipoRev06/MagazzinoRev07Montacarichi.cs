// QuestZero - fase 7: finitura industriale MC. Installa in PrototipoRev06 (non in Editor).
// Nessuna modifica ai riferimenti delle ante, pulsanti o alla logica di valutazione.
using System;
using UnityEngine;
#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;
#endif

// Suono sintetico 3D del prototipo: motore, porte telescopiche e segnale di arrivo.
// Legato alle posizioni effettive, compatibile con entrambi i controller esistenti.
[DefaultExecutionOrder(1000)]
public sealed class MagazzinoRev07Montacarichi : MonoBehaviour
{
    public Transform cabina,anta;
    public AudioSource motore,porte,segnale;
    AudioClip clipMotore,clipPorte,clipSegnale;
    float precedY,precedZ;
    bool eraInViaggio;
    void OnEnable()
    {
        if(cabina==null||anta==null||motore==null||porte==null||segnale==null)return;
        precedY=cabina.localPosition.y;precedZ=anta.localPosition.z;eraInViaggio=false;
        if(clipMotore==null){clipMotore=Genera("MC - motoriduttore",1,0);clipPorte=Genera("MC - porte",1,1);clipSegnale=Genera("MC - arrivo",.75f,2);}
        motore.clip=clipMotore;porte.clip=clipPorte;segnale.clip=clipSegnale;
    }
    void LateUpdate()
    {
        if(cabina==null||anta==null||clipMotore==null)return;
        float dt=Mathf.Max(Time.deltaTime,.0001f);
        float dy=Mathf.Abs(cabina.localPosition.y-precedY)/dt;
        float dz=Mathf.Abs(anta.localPosition.z-precedZ)/dt;
        bool viaggia=dy>.005f;
        Gestisci(motore,viaggia,.15f,dt);Gestisci(porte,dz>.003f,.12f,dt);
        if(eraInViaggio&&!viaggia)segnale.Play();
        eraInViaggio=viaggia;precedY=cabina.localPosition.y;precedZ=anta.localPosition.z;
    }
    static void Gestisci(AudioSource a,bool ativo,float livello,float dt)
    {
        if(ativo&&!a.isPlaying){a.volume=0;a.Play();}
        a.volume=Mathf.MoveTowards(a.volume,ativo?livello:0,dt*.65f);
        if(!ativo&&a.volume<.001f&&a.isPlaying)a.Stop();
    }
    void OnDisable(){if(motore!=null)motore.Stop();if(porte!=null)porte.Stop();if(segnale!=null)segnale.Stop();}
    void OnDestroy(){if(clipMotore!=null)Destroy(clipMotore);if(clipPorte!=null)Destroy(clipPorte);if(clipSegnale!=null)Destroy(clipSegnale);}
    static AudioClip Genera(string name,float seconds,int kind)
    {
        const int sr=24000;int n=Mathf.RoundToInt(sr*seconds);float[] data=new float[n];
        for(int i=0;i<n;i++)
        {
            float t=(float)i/sr;float tau=2*Mathf.PI*t;
            if(kind==0)data[i]=.38f*Mathf.Sin(60*tau)+.20f*Mathf.Sin(120*tau)+.09f*Mathf.Sin(180*tau)+.045f*Mathf.Sin(360*tau);
            else if(kind==1)data[i]=(.18f*Mathf.Sin(85*tau)+.12f*Mathf.Sin(170*tau)+.06f*Mathf.Sin(485*tau))*(.8f+.2f*Mathf.Sin(12*tau));
            else data[i]=.4f*(Mathf.Sin(660*tau)+.28f*Mathf.Sin(990*tau))*Mathf.Exp(-6*t)*Mathf.Min(1,t/.025f)*Mathf.Clamp01((seconds-t)/.07f);
        }
        var c=AudioClip.Create(name,n,1,sr,false);c.SetData(data,0);return c;
    }
}

#if UNITY_EDITOR
internal static class MagazzinoRev07MontacarichiEditor
{
    const string Blockout="Assets/QuestZero/Scene/Magazzino_Rev06_Blockout.unity";
    const string VR="Assets/QuestZero/Scene/Magazzino_Rev07_VR_Prova.unity";
    const string Folder="Assets/QuestZero/Materiali/MagazzinoRev07_Industriale";
    const string Version="10_Finitura_industriale_MC";
    const string U="QuestZero - montacarichi industriale";
    const float PianoCabina=.003f; // 3 mm sopra il pavimento per evitare superfici coincidenti al piano terra.
    const float Gioco=.005f; // luce tra soglia fissa e piattaforma mobile, in metri.
    static Material inox,zinco,antracite,gomma,alluminio,giallo,verde;
    static Mesh cube;

    [MenuItem("QuestZero/Magazzino/Rifinisci montacarichi industriale - fase 7")]
    public static void Apply()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        var scene=SceneManager.GetActiveScene();
        if(scene.path!=Blockout&&scene.path!=VR)
        {EditorUtility.DisplayDialog("QuestZero","Apri il blockout Rev07 dopo la fase 5, oppure la sua copia VR.","OK");return;}
        Transform root=null;GameObject player=null;
        foreach(var g in scene.GetRootGameObjects())
        {if(g.name=="Magazzino_Rev06")root=g.transform;if(g.name=="Prova geometrica - Giocatore")player=g;}
        var vano=root==null?null:root.Find("09_Collaudo_e_correzioni/05_Montacarichi_funzionante/Vano");
        if(vano==null){EditorUtility.DisplayDialog("QuestZero","Vano della fase 5 non trovato. Applica prima la fase 5 al blockout.","OK");return;}
        if(vano.Find(Version)!=null){EditorUtility.DisplayDialog("QuestZero","Finitura industriale già applicata a questa scena.","OK");return;}
        if(scene.isDirty&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        if(!EditorUtility.DisplayDialog("QuestZero","Aggiorno solamente il montacarichi MC: finiture industriali, soglie, pavimento, comandi esistenti e suono. Quote 0 / 4,08 m e ingombro della pianta invariati. Nessuna portata certificata viene attribuita.","Applica","Annulla"))return;
        Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName(U);
        try
        {
            // Validazione PRIMA di toccare la scena: non sovrascrivere una geometria cambiata a mano.
            var cabin=Need(vano,"Cabina_mobile");var floor=Need(cabin,"Pavimento");
            var terra=Need(vano,"Terra");var sopra=Need(vano,"Soppalco");
            Check(vano.lossyScale,Vector3.one,"scala del vano");Check(cabin.localPosition,Vector3.zero,"posizione cabina");
            Check(terra.localPosition,Vector3.zero,"quota terra");Check(sopra.localPosition,new Vector3(0,4.08f,0),"quota soppalco");
            Check(floor.localScale,new Vector3(1.23f,.11f,1.60f),"dimensioni pavimento");
            Check(floor.localPosition,new Vector3(-.005f,-.015f,0),"pavimento precedente");
            Check(Need(cabin,"Parete posteriore").localPosition,new Vector3(.56f,1.15f,0),"parete cabina");
            Check(Need(terra,"Architrave senza gap").localPosition,new Vector3(-.695f,2.29f,0),"architrave");
            foreach(var p in new[]{terra,sopra,cabin})if(Children(p,"Anta telescopica").Count!=6)throw new InvalidOperationException("Sei ante originali attese in "+p.name);
            if(Children(cabin,"Parete cabina").Count!=2)throw new InvalidOperationException("Pareti cabina non previste.");
            foreach(var p in new[]{terra,sopra}){Need(p,"Chiamata");Need(p,"Pulsantiera");}
            Need(cabin,"Pannello comandi interno");Need(cabin,"Pulsante piano 0");Need(cabin,"Pulsante piano 1");
            Prepare();
            var marker=Group(vano,Version);
            // La soletta originale rimane intatta: la faccia superiore della cabina passa da +40 a +3 mm.
            Undo.RecordObject(floor,U);floor.localPosition=new Vector3(-.005f,PianoCabina-.055f,0);Set(floor,alluminio,true);
            var dettagli=Group(cabin,"MC - dettagli mobili");
            var pedana=Group(dettagli,"Lamiera mandorlata - rilievi 1,5 mm");
            var mf=Undo.AddComponent<MeshFilter>(pedana.gameObject);mf.sharedMesh=TreadMesh();
            Undo.AddComponent<MeshRenderer>(pedana.gameObject).sharedMaterial=alluminio;
            AllineaParete(Need(cabin,"Parete posteriore"));
            foreach(var side in Children(cabin,"Parete cabina"))AllineaParete(side);
            Set(Need(cabin,"Soffitto"),zinco,true);
            Set(Need(cabin,"Pannello comandi interno"),antracite,true);
            foreach(var p in new[]{terra,sopra,cabin})
            {
                int i=0;
                foreach(var leaf in Children(p,"Anta telescopica"))
                {
                    // Solo mesh/materiale: nessuna modifica alle quote delle ante e ai riferimenti di animazione.
                    Set(leaf,i++%3==2?zinco:inox,true);
                    // Centro di animazione invariato (y=1.10); bordo inferiore a +5 mm.
                    Undo.RecordObject(leaf,U);var size=leaf.localScale;size.y=2.19f;leaf.localScale=size;
                }
            }
            // Fasce protettive: montate sulla superficie interna, senza invadere il tragitto delle porte.
            foreach(float sign in new[]{-1f,1f})
            {
                foreach(float h in new[]{.20f,.57f})
                {
                    Box(dettagli,"Paracolpi in gomma",new Vector3(.02f,h,sign*.728f),new Vector3(.88f,.075f,.024f),gomma);
                    Box(dettagli,"Profilo inox paracolpi",new Vector3(.02f,h+.044f,sign*.735f),new Vector3(.88f,.012f,.014f),zinco);
                }
                Box(dettagli,"Zoccolo lamiera",new Vector3(.015f,.075f,sign*.739f),new Vector3(1.0f,.12f,.009f),zinco);
                // Giunti di pannellatura sottili, sul lato interno del rivestimento.
                foreach(float x in new[]{-.27f,.26f})Box(dettagli,"Giunto rivestimento",new Vector3(x,1.40f,sign*.743f),new Vector3(.002f,1.56f,.004f),antracite);
            }
            foreach(float h in new[]{.20f,.57f})Box(dettagli,"Paracolpi fondo",new Vector3(.506f,h,0),new Vector3(.025f,.075f,1.40f),gomma);
            Box(dettagli,"Zoccolo fondo",new Vector3(.516f,.075f,0),new Vector3(.008f,.12f,1.45f),zinco);
            // Soglia MOBILE: una sottile fascia visiva, tutta all'interno del bordo esistente x=-0.620.
            Box(dettagli,"Profilo bordo mobile",new Vector3(-.595f,PianoCabina+.0008f,0),new Vector3(.045f,.0016f,1.48f),zinco);
            foreach(float x in new[]{-.61f,-.597f,-.584f})
                Box(dettagli,"Scanalatura soglia mobile",new Vector3(x,PianoCabina+.0017f,0),new Vector3(.002f,.0006f,1.44f),antracite);
            // Pulsanti 0 e 1 mantengono i sensori e le etichette originali, aggiungo solo finitura.
            foreach(int i in new[]{0,1})Set(Need(cabin,"Pulsante piano "+i),verde,true);
            Box(dettagli,"Supporto targa cabina",new Vector3(.5155f,1.96f,0),new Vector3(.009f,.258f,.555f),antracite);
            Label(dettagli,"Targa cabina", "interno",new Vector3(.510f,1.96f,0),.55f,.2535f);
            foreach(float z in new[]{-.165f,.165f})foreach(float y in new[]{1.167f,1.612f})
                Bolt(dettagli,"Fissaggio pulsantiera",new Vector3(.476f,y,z),.009f);
            // Illuminazione a diffusore protetto, senza sovrapporre una seconda luce.
            var lum=Need(cabin,"Lampada");
            foreach(float z in new[]{-.153f,.153f})Box(dettagli,"Profilo plafoniera",new Vector3(0,2.195f,z),new Vector3(.65f,.012f,.012f),antracite);

            foreach(var p in new[]{terra,sopra})
            {
                Set(Need(p,"Architrave senza gap"),antracite,true);
                foreach(var t in Children(p,"Stipite"))Set(t,zinco,true);
                Set(Need(p,"Pulsantiera"),antracite,true);Set(Need(p,"Chiamata"),verde,true);
                var f=Group(p,"MC - dettagli fissi");
                // x fine pavimento mobile=-0.620, fine soglia fissa=-0.625 -> 5 mm di gioco.
                float fineMobile=floor.localPosition.x-floor.localScale.x*.5f;
                float fineFissa=fineMobile-Gioco;const float inizio=-.752f;
                float width=fineFissa-inizio;
                Box(f,"Soglia fissa con appoggio",new Vector3((inizio+fineFissa)*.5f,PianoCabina-.0225f,0),new Vector3(width,.045f,1.49f),zinco,true);
                foreach(float x in new[]{-.731f,-.704f,-.677f,-.650f})
                    Box(f,"Scanalatura soglia fissa",new Vector3(x,PianoCabina+.0007f,0),new Vector3(.002f,.0014f,1.44f),antracite);
                // Targa laterale all'indicatore: non copre il numero del piano e resta nell'ingombro frontale.
                Box(f,"Supporto targa MC",new Vector3(-.706f,2.46f,.58f),new Vector3(.012f,.143f,.305f),antracite);
                Label(f,"Targa identificativa MC","esterno",new Vector3(-.713f,2.46f,.58f),.30f,.1383f);
                // Stipiti con fascia visiva giallo/nera sul lato esterno: non aggiunge collider alla luce porta.
                foreach(float sign in new[]{-1f,1f})
                for(int i=0;i<8;i++)Box(f,"Marcatura stipite",new Vector3(-.7564f,.11f+i*.052f,sign*.791f),new Vector3(.003f,.052f,.079f),i%2==0?giallo:antracite);
                foreach(float y in new[]{1.094f,1.285f})Bolt(f,"Vite pulsantiera chiamata",new Vector3(-.781f,y,.842f),.009f);
            }
            var audio=Undo.AddComponent<MagazzinoRev07Montacarichi>(marker.gameObject);
            audio.cabina=cabin;audio.anta=Children(cabin,"Anta telescopica")[0];
            var sound=Group(cabin,"MC - suono 3D");sound.localPosition=new Vector3(0,2.12f,0);
            audio.motore=Source(sound,"Motoriduttore",true);audio.porte=Source(sound,"Porte telescopiche",true);audio.segnale=Source(sound,"Avviso arrivo",false);
            if(player!=null)
            {
                var cam=player.GetComponentInChildren<Camera>(true);
                bool listener=false;
                foreach(var g in scene.GetRootGameObjects())if(g.GetComponentInChildren<AudioListener>(false)!=null)listener=true;
                if(cam!=null&&!listener)Undo.AddComponent<AudioListener>(cam.gameObject);
            }
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);Undo.CollapseUndoOperations(undo);
            Selection.activeGameObject=marker.gameObject;
            Debug.Log("QuestZero MC: finitura industriale completata. Soglie +3 mm, gioco nominale 5 mm, quote 0/4.08 m. Ctrl+S, poi Play.");
        }
        catch(Exception e){Undo.RevertAllDownToGroup(undo);Debug.LogError("QuestZero MC: aggiornamento annullato. "+e);}
    }
    static Transform Need(Transform p,string n){var t=p.Find(n);if(t==null)throw new InvalidOperationException("Oggetto mancante: "+p.name+"/"+n);return t;}
    static void Check(Vector3 actual,Vector3 expected,string field)
    {if((actual-expected).magnitude>.001f)throw new InvalidOperationException(field+" differisce dal modello previsto: "+actual+" / "+expected);}
    static List<Transform> Children(Transform p,string n){var a=new List<Transform>();foreach(Transform t in p)if(t.name==n)a.Add(t);return a;}
    static Transform Group(Transform p,string n){var g=new GameObject(n);g.transform.SetParent(p,false);Undo.RegisterCreatedObjectUndo(g,U);return g.transform;}
    static void AllineaParete(Transform t)
    {
        Set(t,inox,true);Undo.RecordObject(t,U);
        var scale=t.localScale;var pos=t.localPosition;float top=pos.y+scale.y*.5f;
        scale.y=top-PianoCabina;pos.y=PianoCabina+scale.y*.5f;t.localScale=scale;t.localPosition=pos;
    }
    static void Set(Transform t,Material mat,bool uvCube)
    {
        var r=t.GetComponent<MeshRenderer>();var f=t.GetComponent<MeshFilter>();
        if(r==null||f==null)throw new InvalidOperationException("Mesh mancante: "+t.name);
        Undo.RecordObject(r,U);r.sharedMaterial=mat;
        if(uvCube){Undo.RecordObject(f,U);f.sharedMesh=cube;}
    }
    static Transform Box(Transform p,string n,Vector3 pos,Vector3 size,Material mat,bool solid=false)
    {
        var t=Group(p,n);t.localPosition=pos;t.localScale=size;
        Undo.AddComponent<MeshFilter>(t.gameObject).sharedMesh=cube;Undo.AddComponent<MeshRenderer>(t.gameObject).sharedMaterial=mat;
        if(solid)Undo.AddComponent<BoxCollider>(t.gameObject);return t;
    }
    static void Bolt(Transform p,string n,Vector3 pos,float diameter)
    {
        var g=GameObject.CreatePrimitive(PrimitiveType.Cylinder);g.name=n;g.transform.SetParent(p,false);
        g.transform.localPosition=pos;g.transform.localRotation=Quaternion.Euler(0,0,90);g.transform.localScale=new Vector3(diameter,.0015f,diameter);
        Object.DestroyImmediate(g.GetComponent<Collider>());g.GetComponent<Renderer>().sharedMaterial=zinco;Undo.RegisterCreatedObjectUndo(g,U);
    }
    static AudioSource Source(Transform p,string name,bool loop)
    {
        var t=Group(p,name);var a=Undo.AddComponent<AudioSource>(t.gameObject);a.playOnAwake=false;a.loop=loop;a.spatialBlend=.9f;
        a.minDistance=.9f;a.maxDistance=8;a.rolloffMode=AudioRolloffMode.Logarithmic;a.volume=loop?0:.19f;a.dopplerLevel=0;return a;
    }
    static Color RGB(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var c);return c;}
    static void Prepare()
    {
        if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/QuestZero/Materiali","MagazzinoRev07_Industriale");
        var temp=GameObject.CreatePrimitive(PrimitiveType.Cube);cube=temp.GetComponent<MeshFilter>().sharedMesh;Object.DestroyImmediate(temp);
        inox=Metal("Inox_spazzolato", RGB("B2B7BB"),.65f,.36f,true);
        zinco=Metal("Acciaio_zincato", RGB("929DA3"),.45f,.34f,true);
        alluminio=Metal("Lamiera_mandorlata",RGB("A4AAAB"),.44f,.24f,true);
        antracite=Metal("Telaio_antracite",RGB("353D42"),.25f,.31f,false);
        gomma=Metal("Gomma_paracolpi",RGB("23282B"),0,.12f,false);
        giallo=Metal("Marcatura_gialla",RGB("E6B62E"),.06f,.30f,false);
        verde=Metal("Pulsante_industriale",RGB("148255"),.10f,.42f,false);
    }
    static Material Metal(string name,Color color,float metallic,float smoothness,bool brushed)
    {
        string path=Folder+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m!=null)return m;
        var shader=Shader.Find("Universal Render Pipeline/Lit");if(shader==null)shader=Shader.Find("Standard");
        if(shader==null)throw new InvalidOperationException("Shader Lit non trovato.");
        m=new Material(shader){name=name};m.color=color;
        if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",color);
        if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",metallic);
        if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",smoothness);
        if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",smoothness);
        if(brushed)
        {
            var tex=Brush();if(m.HasProperty("_BaseMap"))m.SetTexture("_BaseMap",tex);else m.mainTexture=tex;
        }
        AssetDatabase.CreateAsset(m,path);return m;
    }
    static Texture2D Brush()
    {
        string path=Folder+"/Texture_spazzolatura.asset";var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);if(tex!=null)return tex;
        const int n=256;tex=new Texture2D(n,n,TextureFormat.RGBA32,true){name="Spazzolatura fine",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Bilinear,anisoLevel=4};
        var rng=new System.Random(704);var spectrum=new float[n];for(int i=0;i<n;i++)spectrum[i]=(float)rng.NextDouble();
        var px=new Color32[n*n];for(int y=0;y<n;y++)for(int x=0;x<n;x++)
        {
            float v=.83f+spectrum[x]*.10f+(float)rng.NextDouble()*.035f;byte b=(byte)Mathf.RoundToInt(v*255);px[y*n+x]=new Color32(b,b,b,255);
        }
        tex.SetPixels32(px);tex.Apply(true,false);AssetDatabase.CreateAsset(tex,path);return tex;
    }
    static Mesh TreadMesh()
    {
        string path=Folder+"/Mesh_mandorlatura.asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(mesh!=null)return mesh;
        var v=new List<Vector3>();var tris=new List<int>();
        // Ogni rilievo è una losanga affusolata, alternata di 90°; mesh unica (no collider separati).
        for(int ix=0;ix<12;ix++)for(int iz=0;iz<16;iz++)
        {
            float x=-.46f+ix*.083f,z=-.64f+iz*.084f;
            var q=Quaternion.Euler(0,(ix+iz)%2==0?45:-45,0);var c=new Vector3(x,PianoCabina,z);
            Vector3[] ring={new Vector3(-.027f,0,0),new Vector3(0,0,.009f),new Vector3(.027f,0,0),new Vector3(0,0,-.009f)};
            int k=v.Count;
            foreach(var p in ring)v.Add(c+q*p+Vector3.up*.0001f);
            foreach(var p in ring)v.Add(c+q*(p*.60f)+Vector3.up*.0015f);
            tris.AddRange(new[]{k+4,k+5,k+6,k+4,k+6,k+7});
            for(int j=0;j<4;j++){int b=(j+1)%4;tris.AddRange(new[]{k+j,k+b,k+4+b,k+j,k+4+b,k+4+j});}
        }
        mesh=new Mesh{name="Lamiera mandorlata 192 rilievi"};mesh.SetVertices(v);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,path);return mesh;
    }
    static void Label(Transform p,string name,string key,Vector3 pos,float width,float height)
    {
        string path=Folder+"/Targa_"+key+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(mat==null)
        {
            string tp=Folder+"/Targa_"+key+".asset";var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(tp);
            if(tex==null){tex=new Texture2D(2,2,TextureFormat.RGBA32,true);tex.LoadImage(Convert.FromBase64String(key=="esterno"?Esterno:Interno));tex.name="Targa MC "+key;tex.wrapMode=TextureWrapMode.Clamp;tex.filterMode=FilterMode.Trilinear;AssetDatabase.CreateAsset(tex,tp);}
            var shader=Shader.Find("Universal Render Pipeline/Unlit");if(shader==null)shader=Shader.Find("Unlit/Texture");if(shader==null)throw new InvalidOperationException("Shader targhe assente.");
            mat=new Material(shader);if(mat.HasProperty("_BaseMap"))mat.SetTexture("_BaseMap",tex);else mat.mainTexture=tex;
            if(mat.HasProperty("_Surface"))mat.SetFloat("_Surface",0);if(mat.HasProperty("_Cull"))mat.SetFloat("_Cull",2);if(mat.HasProperty("_ZWrite"))mat.SetFloat("_ZWrite",1);mat.renderQueue=2000;AssetDatabase.CreateAsset(mat,path);
        }
        var g=GameObject.CreatePrimitive(PrimitiveType.Quad);g.name=name;g.transform.SetParent(p,false);g.transform.localPosition=pos;g.transform.localRotation=Quaternion.Euler(0,90,0);g.transform.localScale=new Vector3(width,height,1);
        Object.DestroyImmediate(g.GetComponent<Collider>());var r=g.GetComponent<MeshRenderer>();r.sharedMaterial=mat;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;Undo.RegisterCreatedObjectUndo(g,U);
    }
    const string Esterno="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";
    const string Interno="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";
}
#endif
