using System;
using System.Linq;
using System.Collections.Generic;
using HoAndTheBells.NPC;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace HoAndTheBells.Editor
{
    public static class NeedleCatAssets
    {
        public const string Model="Assets/Art/Cats/ProtaCatNeedle.fbx";
        public const string Controller="Assets/Animations/Cats/CatNeedleLocomotion.overrideController";
        [MenuItem("Ho & Grão/Atualizar animações do gato com agulha")]
        public static void Install()
        {
            if(Application.isPlaying)throw new InvalidOperationException("Saia do Play Mode.");
            var importer=(ModelImporter)AssetImporter.GetAtPath(Model);
            importer.animationType=ModelImporterAnimationType.Generic;
            importer.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
            importer.materialImportMode=ModelImporterMaterialImportMode.None;
            importer.animationCompression=ModelImporterAnimationCompression.Off;
            var clips=importer.defaultClipAnimations;
            foreach(var c in clips)
            {
                c.loopTime=c.name!="Hit" && c.name!="Die" && !c.name.EndsWith("_Jump") && !c.name.EndsWith("_DoubleJump");c.loopPose=c.loopTime;
                c.lockRootRotation=c.lockRootHeightY=c.lockRootPositionXZ=true;c.keepOriginalPositionY=true;
            }
            importer.clipAnimations=clips;importer.SaveAndReimport();
            var needleClips=AssetDatabase.LoadAllAssetsAtPath(Model).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__preview__")).ToDictionary(c=>c.name);
            if(needleClips.Count!=9 || !needleClips.ContainsKey("Die"))throw new InvalidOperationException("Esperados nove clipes incluindo Hit e Die.");
            var controller=AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(Controller);
            if(!controller){controller=new AnimatorOverrideController();AssetDatabase.CreateAsset(controller,Controller);}
            controller.runtimeAnimatorController=AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animations/Cats/CatLocomotion.controller");
            var replacements=new List<KeyValuePair<AnimationClip,AnimationClip>>();controller.GetOverrides(replacements);
            controller.ApplyOverrides(replacements.Select(p=>new KeyValuePair<AnimationClip,AnimationClip>(p.Key,needleClips[p.Key.name])).ToList());EditorUtility.SetDirty(controller);
            foreach(string path in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Prefabs/Cats","Assets/Prefabs/Player"}).Select(AssetDatabase.GUIDToAssetPath))
            {
                var root=PrefabUtility.LoadPrefabContents(path);
                foreach(var appearance in root.GetComponentsInChildren<CatAppearance>(true))Configure(appearance);
                PrefabUtility.SaveAsPrefabAsset(root,path);PrefabUtility.UnloadPrefabContents(root);
            }
            foreach(string name in new[]{"SampleScene","BaseIsland"})
            {
                var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");
                foreach(var appearance in Object.FindObjectsByType<CatAppearance>(FindObjectsInactive.Include))Configure(appearance);
                EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        }
        public static void Configure(CatAppearance appearance)
        {
            var equipment=appearance.GetComponent<CatEquipmentAnimation>();
            if(!equipment)equipment=appearance.gameObject.AddComponent<CatEquipmentAnimation>();
            equipment.backpackModel=AssetDatabase.LoadAssetAtPath<GameObject>(CatNpcAssets.ModelPath);
            equipment.needleModel=AssetDatabase.LoadAssetAtPath<GameObject>(Model);
            equipment.backpackController=AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animations/Cats/CatLocomotion.controller");
            equipment.needleController=AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Controller);
            EditorUtility.SetDirty(equipment);
        }
    }
}
