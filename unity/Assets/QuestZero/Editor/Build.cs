using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;

namespace QuestZero.Vr.EditorTools
{
    /// <summary>Crea l'APK di sviluppo per il Quest in unity/Build/. Anche da riga di comando con -executeMethod.</summary>
    public static class Build
    {
        /// <summary>Da giocare sul PC con mouse e tastiera, senza visore (vedi ComandiPc).</summary>
        [MenuItem("QuestZero/Crea versione per PC")]
        public static void Pc()
        {
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.runInBackground = true;
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = "Build/PC/QuestZero.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None, // dal PC si entra comunque senza codice
            });
            foreach (var f in new[] { "CREDITI.txt", "COME-SI-GIOCA.txt" }) System.IO.File.Copy(f, "Build/PC/" + f, true);
            Debug.Log($"PC: {r.summary.result}, {r.summary.totalErrors} errori, {r.summary.totalSize / 1000000} MB");
            if (Application.isBatchMode && r.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        [MenuItem("QuestZero/Crea APK di sviluppo")]
        public static void Apk()
        {
            // Con questa opzione l'APK chiede il permesso per lo sguardo, vietato da RNF-13.
            var sfocatura = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android)
                .GetFeature<FoveatedRenderingFeature>();
            if (sfocatura.enabled && sfocatura.UseEyeTracking)
                throw new BuildFailedException("Foveated Rendering: spegnere Use Eye Tracking (RNF-13)");

            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = "Build/QuestZero-dev.apk",
                target = BuildTarget.Android,
                options = BuildOptions.Development,
            });
            Debug.Log($"APK: {r.summary.result}, {r.summary.totalErrors} errori, {r.summary.totalSize / 1000000} MB");
            if (Application.isBatchMode && r.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }
    }
}
