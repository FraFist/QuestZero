// QuestZero - controller locale di collaudo del blockout (solo Play nell'Editor).
using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
#endif

[RequireComponent(typeof(CharacterController))]
public sealed class MagazzinoRev06Camminata : MonoBehaviour
{
#if UNITY_EDITOR
    public Camera vista;
    private CharacterController controller;
    private Vector3 partenza;
    private Quaternion orientamento;
    private float verticale;
    private const float VelocitaNormale = 3.4f;
    private const float VelocitaRapida = 5.2f;
    private float velocita = VelocitaNormale;
    private float pitch;
    private int ripristini;
    private float messaggioFino;
    private bool ready;
    private void Start()
    {
        controller = GetComponent<CharacterController>();
        partenza = transform.position;
        orientamento = transform.rotation;
        if (vista == null)
        {
            Debug.LogError("Prova Rev06: camera mancante.");
            enabled = false;
            return;
        }
        ready = true;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        if (!ready) return;
        var k = Keyboard.current;
        var m = Mouse.current;
        if (k == null || m == null) return;
        if (k.escapeKey.wasPressedThisFrame) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        if (m.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
        {
            Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
        }
        if (k.rKey.wasPressedThisFrame) Ripristina(false);
        if (Cursor.lockState == CursorLockMode.Locked)
        {
            Vector2 look = m.delta.ReadValue() * .12f;
            transform.Rotate(0,look.x,0,Space.Self);
            pitch = Mathf.Clamp(pitch-look.y,-80,80);
            vista.transform.localRotation = Quaternion.Euler(pitch,0,0);
        }
        Vector2 input = Vector2.zero;
        if (Cursor.lockState == CursorLockMode.Locked)
        {
            input.x = (k.dKey.isPressed?1:0) - (k.aKey.isPressed?1:0);
            input.y = (k.wKey.isPressed?1:0) - (k.sKey.isPressed?1:0);
            input = Vector2.ClampMagnitude(input,1);
        }
        // Un solo Move per frame: appoggio, gradini e collisioni usano CharacterController.
        if (controller.isGrounded && verticale < 0) verticale = -2f;
        verticale += -9.81f * Time.deltaTime;
        // Shift premuto: passo rapido (solo collaudo desktop). Nessun aumento in diagonale.
        bool rapido = (k.leftShiftKey.isPressed || k.rightShiftKey.isPressed) && input.sqrMagnitude > .001f;
        velocita = Mathf.MoveTowards(velocita, rapido ? VelocitaRapida : VelocitaNormale, 8f * Time.deltaTime);
        Vector3 movimento = (transform.right*input.x + transform.forward*input.y)*velocita;
        movimento.y = verticale;
        CollisionFlags hit=controller.Move(movimento*Time.deltaTime);
        if ((hit & CollisionFlags.Below)!=0 && verticale<0) verticale=-2f;
        // La scena ha un piazzale finito. Una caduta è registrata nel log e resetta la prova.
        if (transform.position.y < -2f) Ripristina(true);
    }

    private void Ripristina(bool caduta)
    {
        controller.enabled=false;
        transform.SetPositionAndRotation(partenza,orientamento);
        if(vista!=null) vista.transform.localRotation=Quaternion.identity;
        controller.enabled=true;
        pitch=0; verticale=0; velocita=VelocitaNormale;
        if(caduta)
        {
            ripristini++;
            messaggioFino=Time.unscaledTime+4f;
            Debug.LogWarning("Prova Rev06: caduta fuori dal modello. Ripristino alla partenza. Cadute: "+ripristini);
        }
    }

    private void OnGUI()
    {
        if(!ready) return;
        GUI.Box(new Rect(12,12,420,98),"");
        GUI.Label(new Rect(22,17,400,21),"QuestZero - prova geometrica Rev06");
        GUI.Label(new Rect(22,39,400,21),"WASD: cammina  •  Mouse: guarda  •  R: riparti");
        GUI.Label(new Rect(22,59,400,21),"Shift: passo rapido  |  "+velocita.ToString("F1")+" m/s (max)");
        GUI.Label(new Rect(22,79,400,22),"Esc: libera mouse  |  Quota: "+transform.position.y.ToString("F2")+" m");
        if(Time.unscaledTime<messaggioFino)
            GUI.Box(new Rect(12,118,420,30),"Caduta rilevata: ritorno alla partenza.");
    }

    private void OnDisable()
    {
        velocita=VelocitaNormale;
        Cursor.lockState=CursorLockMode.None;
        Cursor.visible=true;
    }
#endif
}

#if UNITY_EDITOR
internal static class MagazzinoRev06CamminataEditor
{
    const string Source="Assets/QuestZero/Scene/Magazzino_Rev06_Blockout.unity";

    [MenuItem("QuestZero/Magazzino/Prova camminata Rev06")]
    public static void Walk()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("QuestZero: interrompere Play prima della prova.");
            return;
        }
        if(AssetDatabase.LoadAssetAtPath<SceneAsset>(Source)==null)
        {
            EditorUtility.DisplayDialog("QuestZero","Generare prima il blockout.", "OK");
            return;
        }
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Scene scene=SceneManager.GetActiveScene();
        if(scene.path!=Source) scene=EditorSceneManager.OpenScene(Source,OpenSceneMode.Single);
        GameObject player=GameObject.Find("Prova geometrica - Giocatore");
        if(player==null)
        {
            player=new GameObject("Prova geometrica - Giocatore");
            player.transform.position=new Vector3(11.0f,.05f,-24.0f);
            player.transform.rotation=Quaternion.identity; // Guarda verso nord.
            var cc=player.AddComponent<CharacterController>();
            cc.height=1.75f; cc.radius=.30f; cc.center=new Vector3(0,.875f,0);
            cc.stepOffset=.26f; cc.slopeLimit=50; cc.skinWidth=.03f; cc.minMoveDistance=0;
            var move=player.AddComponent<MagazzinoRev06Camminata>();
            var cameraObject=new GameObject("Camera ispezione");
            cameraObject.transform.SetParent(player.transform,false);
            cameraObject.transform.localPosition=new Vector3(0,1.65f,0);
            var cam=cameraObject.AddComponent<Camera>();
            cam.nearClipPlane=.05f; cam.farClipPlane=130f; cam.fieldOfView=70;
            cam.stereoTargetEye=StereoTargetEyeMask.None;
            move.vista=cam;
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene)) {Debug.LogError("Prova Rev06: salvataggio non riuscito.");return;}
        }
        // PlayDallIngresso riserva un'eccezione esplicita a questa scena di collaudo.
        EditorSceneManager.playModeStartScene=null;
        EditorApplication.EnterPlaymode();
    }
}
#endif
