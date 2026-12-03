using System;
using System.IO;
using System.Linq;
using HoAndTheBells.NPC;
using HoAndTheBells.Player;
using HoAndTheBells.UI;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace HoAndTheBells.Editor
{
    public static class PresentationSetup
    {
        public static T Ensure<T>(GameObject obj) where T:Component { var component=obj.GetComponent<T>();return component?component:obj.AddComponent<T>(); }
        public static CatPalette[] Palettes;
        public static AnimatorController Controller;
        [MenuItem("Ho & Grão/Instalar apresentação e cabine")]
        public static void Install()
        {
            if(Application.isPlaying)throw new InvalidOperationException("Saia do Play Mode.");
            Backup();
            Palettes=PresentationAssets.Cats();Controller=CatNpcAssets.Prepare();
            var needle=(ModelImporter)AssetImporter.GetAtPath("Assets/Art/Cats/ProtaCatNeedle.fbx");
            needle.animationType=ModelImporterAnimationType.Generic;needle.materialImportMode=ModelImporterMaterialImportMode.None;needle.SaveAndReimport();
            for(int i=0;i<4;i++)
            {
                string path="Assets/Prefabs/Cats/"+CatAppearance.Models[i]+".prefab";
                var root=PrefabUtility.LoadPrefabContents(path);
                ConfigureActor(root,i,true);PrefabUtility.SaveAsPrefabAsset(root,path);PrefabUtility.UnloadPrefabContents(root);
            }
            var playerPrefab=PrefabUtility.LoadPrefabContents("Assets/Prefabs/Player/AdventurePlayer.prefab");
            PlayerMotion(playerPrefab);PrefabUtility.SaveAsPrefabAsset(playerPrefab,"Assets/Prefabs/Player/AdventurePlayer.prefab");PrefabUtility.UnloadPrefabContents(playerPrefab);
            var sky=PresentationAssets.Sky();var portal=PresentationAssets.Portal();
            foreach(string name in new[]{"SampleScene","BaseIsland","MainMenu"})
            {
                var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");
                RenderSettings.skybox=sky;
                var camera=Camera.main;if(camera)camera.clearFlags=CameraClearFlags.Skybox;
                InstallSettings();
                if(name=="MainMenu")
                {
                    foreach(var image in Object.FindObjectsByType<RawImage>(FindObjectsInactive.Include))
                        if(image.name.StartsWith("Background Image"))image.gameObject.SetActive(false);
                }
                else
                {
                    foreach(var actor in Object.FindObjectsByType<CatDialogueActor>())
                    {
                        int index=Array.FindIndex(CatAppearance.Models,n=>actor.name.Contains(n));
                        if(index<0)index=Array.FindIndex(CatAppearance.Models,n=>actor.GetComponentsInChildren<SkinnedMeshRenderer>(true).Any(r=>r.name==n && r.gameObject.activeSelf));
                        ConfigureActor(actor.gameObject,Mathf.Max(0,index),false);
                    }
                    var player=Object.FindAnyObjectByType<AdventurePlayerMotor>();PlayerMotion(player.gameObject);
                    var playerVisual=player.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="Dialogue Only Player Cat");
                    if(playerVisual)ReplaceVisual(playerVisual.gameObject,0,null);
                    InstallLines(player.gameObject);
                    PresentationEnvironment.Portals(portal);
                    if(name=="SampleScene")ShowcaseSetup.Build();
                    else PresentationEnvironment.Decorate();
                    PresentationEnvironment.Culling();
                }
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            Debug.Log("Apresentação instalada: gatos, cabine, configurações e ambientação.");
        }
        private static void Backup()
        {
            string root="Temp/PresentationValidation/Backup";Directory.CreateDirectory(root);
            foreach(var path in Directory.GetFiles("Assets/Scenes","*.unity").Concat(Directory.GetFiles("Assets/Prefabs/Cats","*.prefab")))
                if(!File.Exists(root+"/"+Path.GetFileName(path)))File.Copy(path,root+"/"+Path.GetFileName(path));
        }
        public static void ConfigureActor(GameObject actor,int index,bool replace)
        {
            var personality=actor.GetComponent<CatDialogueActor>()?.Personality;
            int[] defaults={0,2,1,3};
            if(personality && !personality.Palette)
            {
                var fields=new SerializedObject(personality);fields.FindProperty("palette").objectReferenceValue=Palettes[defaults[index]];
                fields.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(personality);
            }
            var visual=actor.transform.Find("Visual");
            if(!visual)visual=actor.GetComponentInChildren<Animator>(true)?.transform;
            if(!visual)return;
            if(replace)ReplaceVisual(visual.gameObject,index,personality);
            else
            {
                var appearance=Ensure<CatAppearance>(visual.gameObject);
                appearance.model=index;appearance.personality=personality;appearance.palette=Palettes[defaults[index]];appearance.Apply();
            }
        }
        public static void ReplaceVisual(GameObject visual,int index,CatPersonality personality)
        {
            var imported=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(CatNpcAssets.ModelPath));
            PrefabUtility.UnpackPrefabInstance(imported,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
            var animator=Ensure<Animator>(visual);
            var source=imported.GetComponent<Animator>();
            var old=visual.transform.Cast<Transform>().ToArray();foreach(var child in old)Object.DestroyImmediate(child.gameObject);
            foreach(var child in imported.transform.Cast<Transform>().ToArray())child.SetParent(visual.transform,false);
            if(source)animator.avatar=source.avatar;
            animator.runtimeAnimatorController=Controller;animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.CullUpdateTransforms;
            Object.DestroyImmediate(imported);
            var appearance=Ensure<CatAppearance>(visual);
            appearance.model=index;appearance.palette=Palettes[0];appearance.personality=personality;NeedleCatAssets.Configure(appearance);appearance.Apply();
        }
        public static void PlayerMotion(GameObject player)
        {
            var eye=player.transform.Find("Eye Target");if(!eye)return;
            var offset=eye.Find("Locomotion Offset");
            if(!offset){offset=new GameObject("Locomotion Offset").transform;offset.SetParent(eye,false);}
            var motion=Ensure<PlayerCameraMotion>(player);motion.offsetTarget=offset;
            var first=player.transform.Find("First Person Cinemachine");if(first)first.GetComponent<CinemachineCamera>().Follow=offset;
        }
        private static void InstallLines(GameObject player)
        {
            var previous=Object.FindAnyObjectByType<SprintLinesGraphic>();if(previous){previous.motion=player.GetComponent<PlayerCameraMotion>();return;}
            var canvas=GameUi.Canvas("Speed Lines Canvas",10);var rect=GameUi.Node("Linhas de velocidade",canvas.transform,Vector2.zero,Vector2.one);
            var lines=rect.gameObject.AddComponent<SprintLinesGraphic>();lines.raycastTarget=false;lines.motion=player.GetComponent<PlayerCameraMotion>();
        }
        private static void InstallSettings()
        {
            if(Object.FindAnyObjectByType<SettingsMenu>())return;
            var canvas=GameUi.Canvas("Settings Canvas",250);var menu=canvas.gameObject.AddComponent<SettingsMenu>();menu.Build();
            var pause=Object.FindAnyObjectByType<PauseMenuController>();
            Button target=null;
            if(pause)
            {
                var fields=new SerializedObject(pause);var resume=(Button)fields.FindProperty("resumeButton").objectReferenceValue;
                target=pause.GetComponentsInChildren<Button>(true).FirstOrDefault(b=>b.name.Contains("Configurações"));
                if(!target)target=Object.Instantiate(resume,resume.transform.parent);target.name="Configurações";
                target.transform.SetSiblingIndex(resume.transform.GetSiblingIndex()+1);target.onClick=new Button.ButtonClickedEvent();
            }
            else target=Object.FindObjectsByType<Button>(FindObjectsInactive.Include).FirstOrDefault(b=>b.name.Contains("Opções"));
            if(target)
            {
                target.interactable=true;target.GetComponentInChildren<Text>().text="Configurações";target.GetComponentInChildren<Text>().color=GameUi.Cream;
                var launch=target.gameObject.AddComponent<SettingsLauncher>();launch.menu=menu;
            }
        }
    }
}
