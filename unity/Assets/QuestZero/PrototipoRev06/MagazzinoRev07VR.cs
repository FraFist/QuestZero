// QuestZero - prova VR indipendente del magazzino Rev07.
// Riusa Attesa, Giocatore, Ingresso, Sipario, Pannello e XRI di Fra.
// Non usa backend, registrazione eventi o la valutazione di incendio-magazzino.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Unity.XR.CoreUtils;
using QuestZero.Vr;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using QuestZero.Tracciamento.Unity;
using Object=UnityEngine.Object;
#endif

public sealed class MagazzinoRev07VR : MonoBehaviour
{
    public Giocatore giocatore;
    public Ingresso ingresso;
    public Sipario sipario;
    public Pannello pannello;
    public Transform partenzaIngresso,partenzaMagazzino;
    public GameObject ambiente;
    public MagazzinoRev07Correzioni.Interazione[] oggetti;
    public Transform vano,cabina;
    public MagazzinoRev07Collaudo.Piano[] piani;
    public MagazzinoRev07Collaudo.Anta[] anteCabina;
    public BoxCollider barrieraCabina;
    public Collider[] pulsantiInterni;
    public Renderer indicatoreCabina;
    public Material numero0,numero1;
    public MagazzinoRev07Collaudo.Sedia[] sedie;
    public float quotaSuperiore=4.08f;
    // Luce del blockout, separata dall'aspetto della home originale.
    public Material cieloMagazzino;
    public AmbientMode modoAmbienteMagazzino;
    public Color cieloAmbienteMagazzino,equatoreMagazzino,suoloMagazzino;
    public float intensitaMagazzino;
    Material cieloIngresso;
    AmbientMode modoIngresso;
    Color coloreIngresso,equatoreIngresso,suoloIngresso;
    float intensitaIngresso;
    CameraClearFlags clearIngresso;

    enum StatoAscensore { Chiuso,Apertura,Aperto,Chiusura,Viaggio }
    StatoAscensore stato;
    int piano,destinazione;
    float apertura,viaggio,inizioViaggio;
    bool aBordo,inMagazzino,transizione,seduto;
    Vector3 posizioneTestaPrima;
    Quaternion orientamentoPrima;
    InputAction menu,ricentra;
    XROrigin origine;
    readonly HashSet<Collider> collegati=new HashSet<Collider>();
    readonly Dictionary<MagazzinoRev07Correzioni.Interazione,float> ultimaSelezione=new Dictionary<MagazzinoRev07Correzioni.Interazione,float>();

    void Awake()
    {
        origine=giocatore.GetComponent<XROrigin>();
        cieloIngresso=RenderSettings.skybox;modoIngresso=RenderSettings.ambientMode;
        coloreIngresso=RenderSettings.ambientSkyColor;equatoreIngresso=RenderSettings.ambientEquatorColor;
        suoloIngresso=RenderSettings.ambientGroundColor;intensitaIngresso=RenderSettings.ambientIntensity;
        clearIngresso=origine.Camera.clearFlags;
        giocatore.PuoMuoversi=false;
        ambiente.SetActive(false);
        pannello.Nascondi();ingresso.Nascondi();
        ingresso.Prova+=Comandi;
        ingresso.Entra+=Comandi; // nel collaudo entrambi indicano esplicitamente che è una prova locale
        ingresso.Indietro+=Home;
        ingresso.Riprendi+=Comandi;
        menu=new InputAction(type:InputActionType.Button);
        menu.AddBinding("<XRController>{LeftHand}/{MenuButton}");
        menu.AddBinding("<XRController>{LeftHand}/menu");
        menu.performed+=_=>Esci();
        menu.Enable();
        ricentra=new InputAction(type:InputActionType.Button);
        ricentra.AddBinding("<XRController>/{SecondaryButton}");
        ricentra.performed+=_=>{if(ingresso.isActiveAndEnabled)ingresso.Ricentra(giocatore.Testa);};
        ricentra.Enable();

        foreach(var t in oggetti)
        {
            var target=t;
            foreach(var c in target.sensori)Collega(c,()=>Attiva(target));
        }
        for(int i=0;i<piani.Length;i++)
        {
            int n=i;Collega(piani[i].chiamata,()=>Richiedi(n));
            Collega(pulsantiInterni[i],()=>{if(DentroCabina())Richiedi(n);});
        }
        foreach(var s in sedie)
        {
            var seat=s;
            foreach(var c in seat.sensori)Collega(c,()=>Siediti(seat));
        }
    }
    void OnDestroy()
    {
        menu?.Dispose();ricentra?.Dispose();
    }
    async void Start()
    {
        await Awaitable.WaitForSecondsAsync(1);
        if(this==null)return;
        giocatore.Sposta(partenzaIngresso);
        Home();ingresso.Ricentra(giocatore.Testa);
        await sipario.Apri();
    }
    void Home()=>ingresso.MostraHome(false,true);
    void Comandi()
    {
        if(transizione||inMagazzino)return;
        ingresso.MostraMessaggio("Prova magazzino Rev07",
            "<b>Esplorazione locale, senza codice.</b>\nNessun punteggio o risultato viene inviato.\n\n"+
            "<b>Comandi</b>\nLevetta sinistra: cammini\nLevetta destra: ti giri\n"+
            "Pulsante laterale: usi l'oggetto che punti\nPulsante menu a sinistra: ritorni alla home",
            ("Inizia",Entra),("Indietro",Home));
        ingresso.Ricentra(giocatore.Testa);
    }
    async void Entra()
    {
        if(transizione||inMagazzino)return;
        transizione=true;
        await sipario.Chiudi();
        if(this==null)return;
        ingresso.Nascondi();pannello.Nascondi();
        RipristinaOggetti();
        ambiente.SetActive(true);
        Luce(true);
        giocatore.Sposta(partenzaMagazzino);
        giocatore.PuoMuoversi=true;
        inMagazzino=true;
        await Awaitable.NextFrameAsync();
        if(this==null)return;
        await sipario.Apri();
        if(this!=null)transizione=false;
    }
    async void Esci()
    {
        if(!inMagazzino||transizione)return;
        transizione=true;
        await sipario.Chiudi();
        if(this==null)return;
        inMagazzino=false;seduto=false;aBordo=false;
        giocatore.PuoMuoversi=false;
        pannello.Nascondi();ambiente.SetActive(false);Luce(false);
        giocatore.Sposta(partenzaIngresso);
        Home();ingresso.Ricentra(giocatore.Testa);
        await sipario.Apri();
        if(this!=null)transizione=false;
    }
    void Luce(bool magazzino)
    {
        RenderSettings.skybox=magazzino?cieloMagazzino:cieloIngresso;
        RenderSettings.ambientMode=magazzino?modoAmbienteMagazzino:modoIngresso;
        RenderSettings.ambientSkyColor=magazzino?cieloAmbienteMagazzino:coloreIngresso;
        RenderSettings.ambientEquatorColor=magazzino?equatoreMagazzino:equatoreIngresso;
        RenderSettings.ambientGroundColor=magazzino?suoloMagazzino:suoloIngresso;
        RenderSettings.ambientIntensity=magazzino?intensitaMagazzino:intensitaIngresso;
        origine.Camera.clearFlags=magazzino?CameraClearFlags.Skybox:clearIngresso;
    }
    void Collega(Collider c,Action azione)
    {
        if(c==null||!collegati.Add(c))return;
        var xr=c.GetComponent<XRSimpleInteractable>();
        if(xr==null){Debug.LogError("Prova Rev07: sensore XR mancante "+c.name);return;}
        xr.selectEntered.AddListener(e=>
        {
            if(!inMagazzino||transizione||seduto)return;
            // Come OggettoScenario di Fra: distanza dalla mano al collider.
            Vector3 mano=e.interactorObject.transform.position;
            if(Vector3.Distance(mano,c.ClosestPoint(mano))>2.2f)
            {
                if(stato==StatoAscensore.Viaggio)return;
                pannello.Mostra("Avvicinati","Usa il controller vicino all'oggetto.",("Ho capito",pannello.Nascondi));
                pannello.PortaDavanti(giocatore.Testa);
                return;
            }
            azione();
        });
    }
    Vector3 Piedi()=>giocatore.Testa.position-Vector3.up*origine.CameraInOriginSpaceHeight;
    void Attiva(MagazzinoRev07Correzioni.Interazione t)
    {
        if(stato==StatoAscensore.Viaggio)return;
        if(ultimaSelezione.TryGetValue(t,out float prima)&&Time.time-prima<.28f)return;
        ultimaSelezione[t]=Time.time;
        t.aperta=!t.aperta;
        if(t.movimenti==null||t.movimenti.Length==0)
        {t.progresso=t.aperta?1:0;Applica(t,t.progresso,false);}
    }
    void RipristinaOggetti()
    {
        ultimaSelezione.Clear();
        foreach(var t in oggetti)
        {
            t.aperta=t.iniziale;t.progresso=t.iniziale?1:0;
            Applica(t,t.progresso,false);
        }
        piano=destinazione=0;stato=StatoAscensore.Chiuso;apertura=0;viaggio=0;
        cabina.localPosition=Vector3.zero;AggiornaPorte();Indicatori();
    }
    void Update()
    {
        if(!inMagazzino||transizione)return;
        float dt=Time.deltaTime;
        foreach(var t in oggetti)
        {
            float n=Mathf.MoveTowards(t.progresso,t.aperta?1:0,dt/Mathf.Max(.08f,t.secondi));
            if(!Mathf.Approximately(n,t.progresso)&&Applica(t,n,true))t.progresso=n;
        }
        if(!seduto)AggiornaAscensore(dt);
        if(!seduto&&giocatore.Testa.position.y<-1.5f&&stato!=StatoAscensore.Viaggio)
            giocatore.Sposta(partenzaMagazzino);
    }
    bool Applica(MagazzinoRev07Correzioni.Interazione t,float progress,bool verifica)
    {
        if(t.movimenti!=null)
        {
            float k=Mathf.SmoothStep(0,1,progress);
            foreach(var m in t.movimenti)Posa(m,k);
            if(verifica)
            {
                Vector3 foot=Piedi();
                float altezza=Mathf.Max(.8f,origine.CameraInOriginSpaceHeight);
                Vector3 centro=foot+Vector3.up*(altezza*.5f);
                foreach(var m in t.movimenti)
                {
                    if(m.controlloGiocatore==null)continue;
                    var c=m.controlloGiocatore;
                    Vector3 size=Vector3.Scale(c.size,c.transform.lossyScale)*.5f;
                    Vector3 local=c.transform.InverseTransformPoint(centro)-c.center;
                    Vector3 s=c.transform.lossyScale;
                    if(Mathf.Abs(local.x)*s.x<size.x+.32f&&Mathf.Abs(local.z)*s.z<size.z+.32f&&
                       Mathf.Abs(centro.y-c.transform.TransformPoint(c.center).y)<altezza*.5f+size.y)
                    {
                        foreach(var p in t.movimenti)Posa(p,Mathf.SmoothStep(0,1,t.progresso));
                        return false;
                    }
                }
            }
        }
        if(t.schermo!=null)
        {var m=t.aperta?t.acceso:t.spento;if(m!=null)t.schermo.sharedMaterial=m;}
        if(t.luci!=null)foreach(var l in t.luci)if(l!=null)l.enabled=progress>=.5f;
        return true;
    }
    static void Posa(MagazzinoRev07Correzioni.Movimento m,float k)
    {
        if(m==null||m.parte==null)return;
        if(m.posizione)m.parte.localPosition=Vector3.Lerp(m.chiusa,m.aperta,k);
        if(m.rotazione)m.parte.localRotation=Quaternion.Slerp(Quaternion.Euler(m.rotChiusa),Quaternion.Euler(m.rotAperta),k);
        if(m.scala)m.parte.localScale=Vector3.Lerp(m.scalaChiusa,m.scalaAperta,k);
        if(m.lamella&&m.renderLamella!=null)m.renderLamella.enabled=m.parte.localPosition.y<m.quotaCassonetto;
    }
    bool DentroCabina()
    {
        Vector3 p=vano.InverseTransformPoint(Piedi());
        return p.x>-.32f&&p.x<.49f&&Mathf.Abs(p.z)<.60f&&Mathf.Abs(p.y-cabina.localPosition.y)<.30f;
    }
    bool SullaSoglia()
    {
        Vector3 p=vano.InverseTransformPoint(Piedi());
        return p.x>-1.03f&&p.x<-.30f&&Mathf.Abs(p.z)<.94f&&Mathf.Abs(p.y-cabina.localPosition.y)<.45f;
    }
    void Richiedi(int n)
    {
        if(stato==StatoAscensore.Viaggio)return;
        destinazione=n;
        if(piano==n){stato=StatoAscensore.Apertura;return;}
        if(SullaSoglia()){destinazione=piano;stato=StatoAscensore.Apertura;return;}
        stato=StatoAscensore.Chiusura;
    }
    void AggiornaAscensore(float dt)
    {
        switch(stato)
        {
            case StatoAscensore.Apertura:
                apertura=Mathf.MoveTowards(apertura,1,dt/1.1f);
                if(apertura>=1)stato=StatoAscensore.Aperto;
                break;
            case StatoAscensore.Chiusura:
                if(SullaSoglia()){destinazione=piano;stato=StatoAscensore.Apertura;break;}
                apertura=Mathf.MoveTowards(apertura,0,dt/1.1f);
                if(apertura<=0)
                {
                    if(destinazione==piano)stato=StatoAscensore.Chiuso;
                    else
                    {
                        aBordo=DentroCabina();
                        if(aBordo)giocatore.PuoMuoversi=false;
                        viaggio=0;inizioViaggio=cabina.localPosition.y;stato=StatoAscensore.Viaggio;
                    }
                }
                break;
            case StatoAscensore.Viaggio:
                viaggio=Mathf.MoveTowards(viaggio,1,dt/4.0f);
                float y=Mathf.Lerp(inizioViaggio,destinazione==0?0:quotaSuperiore,Mathf.SmoothStep(0,1,viaggio));
                Vector3 old=cabina.position;
                cabina.localPosition=new Vector3(0,y,0);
                if(aBordo)origine.MoveCameraToWorldLocation(giocatore.Testa.position+cabina.position-old);
                if(viaggio>=1)
                {
                    piano=destinazione;stato=StatoAscensore.Apertura;Indicatori();
                }
                break;
            case StatoAscensore.Aperto:
                // Lascia riprendere la locomozione soltanto dopo l'apertura completa.
                if(aBordo){aBordo=false;giocatore.PuoMuoversi=true;}
                break;
        }
        AggiornaPorte();
    }
    void AggiornaPorte()
    {
        for(int i=0;i<piani.Length;i++)
        {
            float a=i==piano&&stato!=StatoAscensore.Viaggio?apertura:0;
            PosaAnte(piani[i].ante,a);
            piani[i].barriera.enabled=a<.98f;
        }
        PosaAnte(anteCabina,stato==StatoAscensore.Viaggio?0:apertura);
        barrieraCabina.enabled=stato==StatoAscensore.Viaggio||apertura<.98f;
    }
    static void PosaAnte(MagazzinoRev07Collaudo.Anta[] ante,float t)
    {
        foreach(var a in ante)a.parte.localPosition=Vector3.Lerp(a.chiusa,a.aperta,Mathf.SmoothStep(0,1,t));
    }
    void Indicatori()
    {
        Material m=piano==0?numero0:numero1;
        foreach(var p in piani)if(p.indicatore!=null)p.indicatore.sharedMaterial=m;
        if(indicatoreCabina!=null)indicatoreCabina.sharedMaterial=m;
    }
    async void Siediti(MagazzinoRev07Collaudo.Sedia s)
    {
        if(seduto||transizione||stato==StatoAscensore.Viaggio||aBordo)return;
        transizione=true;
        posizioneTestaPrima=giocatore.Testa.position;orientamentoPrima=origine.transform.rotation;
        await sipario.Chiudi();
        if(this==null)return;
        giocatore.PuoMuoversi=false;
        origine.MatchOriginUpCameraForward(Vector3.up,s.orientamento.forward);
        origine.MoveCameraToWorldLocation(s.sedile.TransformPoint(new Vector3(0,.5f,0))+Vector3.up*.79f);
        seduto=true;
        pannello.Mostra("Seduta","Seleziona il pulsante per rialzarti.",("Alzati",Alzati));
        pannello.PortaDavanti(giocatore.Testa);
        await sipario.Apri();
        if(this!=null)transizione=false;
    }
    async void Alzati()
    {
        if(!seduto||transizione)return;
        transizione=true;
        await sipario.Chiudi();
        if(this==null)return;
        pannello.Nascondi();
        origine.transform.rotation=orientamentoPrima;
        origine.MoveCameraToWorldLocation(posizioneTestaPrima);
        seduto=false;giocatore.PuoMuoversi=true;
        await sipario.Apri();
        if(this!=null)transizione=false;
    }
}

#if UNITY_EDITOR
internal static class MagazzinoRev07VREditor
{
    const string Source="Assets/QuestZero/Scene/Magazzino_Rev06_Blockout.unity";
    const string Original="Assets/QuestZero/Scene/Attesa.unity";
    const string Target="Assets/QuestZero/Scene/Magazzino_Rev07_VR_Prova.unity";
    static readonly Dictionary<Transform,Transform> map=new Dictionary<Transform,Transform>();

    [MenuItem("QuestZero/Magazzino/Genera prova VR Rev07")]
    public static void Generate()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        var source=SceneManager.GetActiveScene();
        if(source.path!=Source)
        {EditorUtility.DisplayDialog("QuestZero","Apri Magazzino_Rev06_Blockout, dopo la fase 5.","OK");return;}
        GameObject warehouse=null,player=null;
        foreach(var g in source.GetRootGameObjects())
        {
            if(g.name=="Magazzino_Rev06")warehouse=g;
            if(g.name=="Prova geometrica - Giocatore")player=g;
        }
        var prev=player==null?null:player.GetComponent<MagazzinoRev07Correzioni>();
        var collaudo=player==null?null:player.GetComponent<MagazzinoRev07Collaudo>();
        if(warehouse==null||prev==null||collaudo==null||warehouse.transform.Find("09_Collaudo_e_correzioni")==null)
        {EditorUtility.DisplayDialog("QuestZero","Completa e salva prima le fasi 4 e 5 del blockout.","OK");return;}
        if(AssetDatabase.LoadAssetAtPath<SceneAsset>(Target)!=null)
        {EditorUtility.DisplayDialog("QuestZero","La copia VR esiste già. Aprila dal Project. Per rigenerarla elimina soltanto la copia VR (mai il blockout).","OK");return;}
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        if(source.isDirty){EditorUtility.DisplayDialog("QuestZero","Salva il blockout con Ctrl+S prima di copiare.","OK");return;}
        if(!EditorUtility.DisplayDialog("QuestZero - prova VR",
           "Copio Attesa e il magazzino attuale in una scena separata, mantenendo home, comandi e rig XR originali. "+
           "La copia non si collega al backend e non altera il percorso antincendio. Nessuna scena verrà aggiunta alla build originale.","Crea copia","Annulla"))return;

        var sky=RenderSettings.skybox;var ambient=RenderSettings.ambientMode;
        var skyColor=RenderSettings.ambientSkyColor;var equator=RenderSettings.ambientEquatorColor;
        var soil=RenderSettings.ambientGroundColor;float intensity=RenderSettings.ambientIntensity;
        Scene target=default;bool created=false;GameObject clone=null;
        try
        {
            if(!AssetDatabase.CopyAsset(Original,Target))throw new InvalidOperationException("Impossibile copiare Attesa.");
            created=true;
            target=EditorSceneManager.OpenScene(Target,OpenSceneMode.Additive);
            var flow=Find<FlussoApp>(target);
            if(flow==null)throw new InvalidOperationException("FlussoApp originale non trovato.");
            var so=new SerializedObject(flow);
            var vr=flow.gameObject.AddComponent<MagazzinoRev07VR>();
            vr.cieloMagazzino=sky;vr.modoAmbienteMagazzino=ambient;
            vr.cieloAmbienteMagazzino=skyColor;vr.equatoreMagazzino=equator;vr.suoloMagazzino=soil;vr.intensitaMagazzino=intensity;
            // Riferimenti originali della scena di Fra, senza ricostruire prefab o Canvas.
            vr.giocatore=Ref<Giocatore>(so,"giocatore");
            vr.ingresso=Ref<Ingresso>(so,"ingresso");
            vr.sipario=Ref<Sipario>(so,"sipario");
            vr.pannello=Ref<Pannello>(so,"pannello");
            vr.partenzaIngresso=Ref<Transform>(so,"partenza");
            var progressi=Ref<PannelloProgressi>(so,"progressi");
            progressi.gameObject.SetActive(false);
            if(vr.giocatore.GetComponent<XROrigin>()==null)throw new InvalidOperationException("Prefab XR originale mancante.");
            Object.DestroyImmediate(flow); // solo sulla copia
            foreach(var g in target.GetRootGameObjects())
                foreach(var c in g.GetComponentsInChildren<ClientQuestZero>(true))
                    Object.DestroyImmediate(c); // conserva eventuali altri componenti sullo stesso oggetto
            EditorUtility.DisplayProgressBar("QuestZero","Copia geometria Rev07",.28f);
            clone=Object.Instantiate(warehouse);
            clone.name=warehouse.name;
            SceneManager.MoveGameObjectToScene(clone,target);
            map.Clear();MapTree(warehouse.transform,clone.transform);
            vr.ambiente=clone;
            var spawn=new GameObject("Partenza VR Rev07");
            SceneManager.MoveGameObjectToScene(spawn,target);
            spawn.transform.SetPositionAndRotation(new Vector3(player.transform.position.x,.03f,player.transform.position.z),player.transform.rotation);
            vr.partenzaMagazzino=spawn.transform;
            // Copia solo dati serializzati dei test desktop, non i comportamenti da tastiera.
            var all=new List<MagazzinoRev07Correzioni.Interazione>();
            if(prev.demoPrecedente!=null)
                foreach(var b in prev.demoPrecedente.bersagli)
                {
                    if(b==null||b.sensore==null||(b.luci!=null&&b.luci.Length>0))continue;
                    var i=new MagazzinoRev07Correzioni.Interazione{nome=b.nome,sensori=new[]{b.sensore},schermo=b.schermo,
                        acceso=b.acceso,spento=b.spento,iniziale=b.statoIniziale,secondi=.65f};
                    if(b.parteMobile!=null)i.movimenti=new[]{new MagazzinoRev07Correzioni.Movimento{parte=b.parteMobile,posizione=true,chiusa=b.posizioneChiusa,aperta=b.posizioneAperta}};
                    all.Add(Copy(i));
                }
            foreach(var t in prev.interazioni)if(t!=null&&t.gruppoEsclusivo==0)all.Add(Copy(t));
            vr.oggetti=all.ToArray();
            vr.vano=T(collaudo.vano);vr.cabina=T(collaudo.cabina);vr.anteCabina=Ante(collaudo.anteCabina);
            vr.barrieraCabina=C(collaudo.barrieraCabina);
            vr.pulsantiInterni=Array.ConvertAll(collaudo.pulsantiInterni,x=>C(x));
            vr.indicatoreCabina=C(collaudo.indicatoreCabina);
            vr.numero0=collaudo.numero0;vr.numero1=collaudo.numero1;vr.quotaSuperiore=collaudo.quotaSuperiore;
            vr.piani=Array.ConvertAll(collaudo.piani,p=>new MagazzinoRev07Collaudo.Piano{
                chiamata=C(p.chiamata),barriera=C(p.barriera),ante=Ante(p.ante),indicatore=C(p.indicatore)});
            vr.sedie=Array.ConvertAll(collaudo.sedie,s=>new MagazzinoRev07Collaudo.Sedia{
                sensori=Array.ConvertAll(s.sensori,c=>C(c)),sedile=T(s.sedile),orientamento=T(s.orientamento)});
            EditorUtility.DisplayProgressBar("QuestZero","Collegamento ai controller originali",.70f);
            var sensors=new HashSet<Collider>();
            foreach(var t in vr.oggetti)foreach(var c in t.sensori)sensors.Add(c);
            foreach(var p in vr.piani)sensors.Add(p.chiamata);
            foreach(var c in vr.pulsantiInterni)sensors.Add(c);
            foreach(var s in vr.sedie)foreach(var c in s.sensori)sensors.Add(c);
            foreach(var c in sensors)
            {
                if(c==null)throw new InvalidOperationException("Un sensore non è stato copiato.");
                var xr=c.GetComponent<XRSimpleInteractable>();
                if(xr==null)xr=c.gameObject.AddComponent<XRSimpleInteractable>();
                if(!xr.colliders.Contains(c))xr.colliders.Add(c);
            }
            // I sensori di porte/monitor sono trigger. Nel solo rig della copia,
            // includi trigger nelle query esistenti senza cambiare input, movimenti o prefab.
            foreach(var b in vr.giocatore.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if(b==null||b.GetType().Namespace==null||!b.GetType().Namespace.StartsWith("UnityEngine.XR.Interaction.Toolkit"))continue;
                var ser=new SerializedObject(b);
                var prop=ser.FindProperty("m_RaycastTriggerInteraction");
                if(prop!=null&&prop.propertyType==SerializedPropertyType.Enum)
                {prop.enumValueIndex=(int)QueryTriggerInteraction.Collide;ser.ApplyModifiedPropertiesWithoutUndo();}
            }
            clone.SetActive(false);
            EditorUtility.SetDirty(vr);
            EditorSceneManager.MarkSceneDirty(target);
            if(!EditorSceneManager.SaveScene(target))throw new InvalidOperationException("Salvataggio copia VR non riuscito.");
            EditorSceneManager.CloseScene(source,true);
            SceneManager.SetActiveScene(target);
            Selection.activeGameObject=vr.gameObject;
            Debug.Log("QuestZero: creata copia VR con "+vr.oggetti.Length+" interazioni e "+sensors.Count+" sensori. Premi Play dalla copia.");
        }
        catch(Exception ex)
        {
            if(target.IsValid()&&target.isLoaded)EditorSceneManager.CloseScene(target,true);
            if(clone!=null&&clone.scene==source)Object.DestroyImmediate(clone);
            if(created)AssetDatabase.DeleteAsset(Target);
            Debug.LogError("QuestZero: generazione copia VR annullata. "+ex);
        }
        finally{map.Clear();EditorUtility.ClearProgressBar();}
    }
    static T Find<T>(Scene scene)where T:Component
    {
        foreach(var g in scene.GetRootGameObjects()){var c=g.GetComponentInChildren<T>(true);if(c!=null)return c;}return null;
    }
    static T Ref<T>(SerializedObject obj,string name)where T:Object
    {
        var p=obj.FindProperty(name);var value=p==null?null:p.objectReferenceValue as T;
        if(value==null)throw new InvalidOperationException("Riferimento originale mancante: "+name);
        return value;
    }
    static void MapTree(Transform a,Transform b)
    {
        if(a.childCount!=b.childCount)throw new InvalidOperationException("Gerarchia clone incoerente.");
        map.Add(a,b);
        for(int i=0;i<a.childCount;i++)MapTree(a.GetChild(i),b.GetChild(i));
    }
    static Transform T(Transform t)
    {
        if(t==null)return null;
        if(!map.TryGetValue(t,out var copy))throw new InvalidOperationException("Riferimento esterno al magazzino: "+t.name);
        return copy;
    }
    static K C<K>(K source)where K:Component
    {
        if(source==null)return null;
        var old=source.GetComponents<K>();var clone=T(source.transform).GetComponents<K>();
        int i=Array.IndexOf(old,source);
        if(i<0||i>=clone.Length)throw new InvalidOperationException("Componente non rimappato: "+source.name);
        return clone[i];
    }
    static MagazzinoRev07Collaudo.Anta[] Ante(MagazzinoRev07Collaudo.Anta[] a)=>
        Array.ConvertAll(a,x=>new MagazzinoRev07Collaudo.Anta{parte=T(x.parte),chiusa=x.chiusa,aperta=x.aperta});
    static MagazzinoRev07Correzioni.Interazione Copy(MagazzinoRev07Correzioni.Interazione s)
    {
        var x=new MagazzinoRev07Correzioni.Interazione {
            nome=s.nome,sensori=Array.ConvertAll(s.sensori,c=>C(c)),schermo=C(s.schermo),acceso=s.acceso,spento=s.spento,
            luci=s.luci==null?null:Array.ConvertAll(s.luci,l=>C(l)),iniziale=s.iniziale,secondi=s.secondi};
        if(s.movimenti!=null)x.movimenti=Array.ConvertAll(s.movimenti,m=>new MagazzinoRev07Correzioni.Movimento{
            parte=T(m.parte),chiusa=m.chiusa,aperta=m.aperta,rotChiusa=m.rotChiusa,rotAperta=m.rotAperta,
            scalaChiusa=m.scalaChiusa,scalaAperta=m.scalaAperta,posizione=m.posizione,rotazione=m.rotazione,scala=m.scala,
            lamella=m.lamella,quotaCassonetto=m.quotaCassonetto,renderLamella=C(m.renderLamella),controlloGiocatore=C(m.controlloGiocatore)});
        return x;
    }
}
#endif
