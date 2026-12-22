using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace QuestZero.Vr.EditorTools
{
    /// <summary>
    /// Play parte sempre dalla schermata d'ingresso, qualunque scena sia aperta: le scene degli scenari da sole non
    /// hanno il partecipante. I test PlayMode usano una scena temporanea loro, che va lasciata partire.
    /// </summary>
    [InitializeOnLoad]
    static class PlayDallIngresso
    {
        static PlayDallIngresso() => EditorApplication.playModeStateChanged += stato =>
        {
            if (stato != PlayModeStateChange.ExitingEditMode) return;
            var scena = SceneManager.GetActiveScene();
            var test = scena.name.StartsWith("InitTestScene");
            // Il blockout ha un controller locale di collaudo, separato dal percorso VR.
            var provaMagazzino = scena.path == "Assets/QuestZero/Scene/Magazzino_Rev06_Blockout.unity" ||
                scena.path == "Assets/QuestZero/Scene/Magazzino_Rev07_VR_Prova.unity";
            EditorSceneManager.playModeStartScene = test || provaMagazzino
                ? null
                : AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/QuestZero/Scene/Attesa.unity");
        };
    }
}
