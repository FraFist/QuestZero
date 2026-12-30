using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace QuestZero.Vr.EditorTools
{
    /// <summary>Importa le persone come Humanoid, prepara i clip e le mette in scena (vedi PERSONE-CAMION.md).</summary>
    static class PersoneEditor
    {
        const string Modelli = "Assets/QuestZero/Modelli/", Regista = "Assets/QuestZero/Modelli/Persone_Animazioni/Persone.controller";
        static readonly string[] Cicliche =
        {
            "Fermo", "SiGuardaIntorno", "Disorientato", "Agitato", "ChiedeAiuto", "Cammina", "CamminaBasso", "Corri", "TendeMano", "GuardaPlanimetria", "Indica",
        };

        static ModelImporter Umano(string file)
        {
            var i = (ModelImporter)AssetImporter.GetAtPath(file) ?? throw new FileNotFoundException(file);
            i.animationType = ModelImporterAnimationType.Human;
            i.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            i.materialImportMode = ModelImporterMaterialImportMode.None;
            return i;
        }

        // Il file delle animazioni a riposo non è a T: con le sue misure testa e gamba sinistra restavano girate in ogni clip.
        // Nel suo .meta lo scheletro dell'avatar ha perciò le misure del collega, che a T lo è davvero: non rifarlo da zero.
        static AnimatorController Clip()
        {
            var file = Modelli + "Persone_Animazioni/Persone_Animazioni.fbx";
            var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(Regista);
            if (c != null) return c;
            var i = Umano(file);
            i.importAnimation = true;
            i.SaveAndReimport();
            var clip = i.defaultClipAnimations;
            foreach (var a in clip)
            {
                a.name = a.name.Split('|').Last();
                a.loopTime = Cicliche.Contains(a.name);
                a.lockRootRotation = a.lockRootHeightY = a.lockRootPositionXZ = true;
                a.keepOriginalOrientation = a.keepOriginalPositionY = a.keepOriginalPositionXZ = true;
            }
            i.clipAnimations = clip;
            i.SaveAndReimport();
            var avatar = AssetDatabase.LoadAllAssetsAtPath(file).OfType<Avatar>().First();
            c = AnimatorController.CreateAnimatorControllerAtPath(Regista);
            var stati = c.layers[0].stateMachine;
            foreach (var a in AssetDatabase.LoadAllAssetsAtPath(file).OfType<AnimationClip>().Where(a => !a.name.StartsWith("__")).OrderBy(a => a.name))
            {
                var s = stati.AddState(a.name);
                s.motion = a;
                if (a.name == "Fermo") stati.defaultState = s;
            }
            Debug.Log($"Persone: avatar valido {avatar.isValid} umano {avatar.isHuman}, stati {string.Join(", ", stati.states.Select(s => s.state.name))}");
            AssetDatabase.SaveAssets();
            return c;
        }

        public static Figura Persona(Transform padre, string modello, string nome, bool principale)
        {
            var regista = Clip();
            var cartella = Modelli + modello;
            var file = $"{cartella}/{modello}.fbx";
            var i = (ModelImporter)AssetImporter.GetAtPath(file);
            if (i.animationType != ModelImporterAnimationType.Human)
            {
                i = Umano(file);
                i.importAnimation = false;
                i.importBlendShapes = true;
                i.SaveAndReimport();
            }
            foreach (var t in new[] { "Colore", "Normali", "Maschera" })
            {
                var x = (TextureImporter)AssetImporter.GetAtPath($"{cartella}/{modello}_{t}.png");
                var misura = principale ? 2048 : 1024;
                if (x.maxTextureSize == misura) continue;
                x.maxTextureSize = misura;
                x.SaveAndReimport();
            }

            var radice = new GameObject(nome).transform;
            radice.SetParent(padre, false);
            var m = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(file), radice);
            PrefabUtility.UnpackPrefabInstance(m, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            var a = m.GetComponent<Animator>();
            if (a.avatar == null || !a.avatar.isHuman) throw new Exception(modello + ": avatar non valido");
            a.runtimeAnimatorController = regista;
            a.applyRootMotion = false;
            a.cullingMode = principale ? AnimatorCullingMode.AlwaysAnimate : AnimatorCullingMode.CullUpdateTransforms;
            // Il viso deve guardare verso +Z della radice, comunque sia uscito il file.
            var destra = a.GetBoneTransform(HumanBodyBones.RightUpperLeg).position - a.GetBoneTransform(HumanBodyBones.LeftUpperLeg).position;
            var avanti = Vector3.Cross(destra, Vector3.up);
            m.transform.Rotate(0, Vector3.SignedAngle(new Vector3(avanti.x, 0, avanti.z), radice.forward, Vector3.up), 0, Space.World);
            if (a.GetBoneTransform(HumanBodyBones.Head).position.y < radice.position.y + 1) throw new Exception(modello + ": non sta in piedi");

            var pelli = m.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var materiale = IncendioEditor.MaterialeModello(cartella, modello);
            foreach (var r in pelli)
            {
                r.sharedMaterials = Enumerable.Repeat(materiale, r.sharedMaterials.Length).ToArray();
                r.quality = SkinQuality.Bone2;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            var g = m.GetComponent<LODGroup>() ?? m.AddComponent<LODGroup>();
            Renderer[] Livello(int n) => pelli.Where(r => r.name.EndsWith("LOD" + n)).ToArray();
            // Chi si vede solo a qualche metro parte dal livello medio.
            g.SetLODs(principale
                ? new[] { new LOD(0.55f, Livello(0)), new LOD(0.16f, Livello(1)), new LOD(0.01f, Livello(2)) }
                : new[] { new LOD(0.28f, Livello(1)), new LOD(0.01f, Livello(2)) });
            if (!principale) foreach (var r in Livello(0)) Object.DestroyImmediate(r.gameObject);
            g.RecalculateBounds();

            var f = radice.gameObject.AddComponent<Figura>();
            var dati = new SerializedObject(f);
            dati.FindProperty("animatore").objectReferenceValue = a;
            var volti = dati.FindProperty("volti");
            var con = m.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.sharedMesh.blendShapeCount > 0).ToArray();
            volti.arraySize = con.Length;
            for (var n = 0; n < con.Length; n++) volti.GetArrayElementAtIndex(n).objectReferenceValue = con[n];
            dati.ApplyModifiedPropertiesWithoutUndo();
            return f;
        }
    }
}
