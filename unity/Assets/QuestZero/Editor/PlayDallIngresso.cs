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
            var test = SceneManager.GetActiveScene().name.StartsWith("InitTestScene");
            EditorSceneManager.playModeStartScene = test
                ? null
                : AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/QuestZero/Scene/Attesa.unity");
        };
    }
}
