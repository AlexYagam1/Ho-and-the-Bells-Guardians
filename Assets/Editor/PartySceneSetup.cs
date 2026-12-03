using System;
using System.Linq;
using HoAndTheBells.Combat;
using HoAndTheBells.NPC;
using HoAndTheBells.Party;
using HoAndTheBells.Player;
using HoAndTheBells.UI;
using HoAndTheBells.World;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace HoAndTheBells.Editor
{
    public static class PartySceneSetup
    {
        public static PartyCharacter[] Roster;
        public static Mesh[] BackpackMeshes,NeedleMeshes;
        [MenuItem("Ho & Grão/Instalar combate e party")]
        public static void Install()
        {
            if(Application.isPlaying)throw new InvalidOperationException("Saia do Play Mode.");
            CombatArtwork.Folder(CombatArtwork.Root);AssetDatabase.Refresh();Animations();
            BackpackMeshes=CombatArtwork.Headless(false);NeedleMeshes=CombatArtwork.Headless(true);
            CombatActorAssets.PrepareSettings();var enemyPalette=CombatArtwork.EnemyPalette();Roster=CombatArtwork.Roster();
            var companion=CombatActorAssets.Actor(false,enemyPalette);var enemy=CombatActorAssets.Actor(true,enemyPalette);
            var heart=CombatActorAssets.Loot(true);var coin=CombatActorAssets.Loot(false);var barrel=CombatActorAssets.Barrel(heart,coin);
            RefreshPrefabs(companion);
            foreach(string name in new[]{"SampleScene","BaseIsland","MainMenu"})
            {
                var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");
                if(name!="MainMenu")
                {
                    foreach(var appearance in Object.FindObjectsByType<CatAppearance>(FindObjectsInactive.Include))RefreshVisual(appearance);
                    ConfigurePlayer(Object.FindAnyObjectByType<AdventurePlayerMotor>().gameObject,companion);
                    MarkInteractions();CombatSceneContent.Build(name=="SampleScene",Roster,enemy,barrel);
                }
                var menu=Object.FindAnyObjectByType<SettingsMenu>();if(menu){menu.Build();EditorUtility.SetDirty(menu);}
                EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        }
        private static void Animations()
        {
            foreach(string path in new[]{CatNpcAssets.ModelPath,NeedleCatAssets.Model})
            {
                var importer=(ModelImporter)AssetImporter.GetAtPath(path);importer.isReadable=true;
                importer.animationType=ModelImporterAnimationType.Generic;importer.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
                importer.materialImportMode=ModelImporterMaterialImportMode.None;importer.animationCompression=ModelImporterAnimationCompression.Off;
                var clips=importer.defaultClipAnimations;
                foreach(var clip in clips)
                {clip.loopTime=clip.name!="Hit" && clip.name!="Die" && !clip.name.EndsWith("_Jump") && !clip.name.EndsWith("_DoubleJump");clip.loopPose=clip.loopTime;clip.lockRootRotation=clip.lockRootHeightY=clip.lockRootPositionXZ=true;clip.keepOriginalPositionY=true;}
                importer.clipAnimations=clips;importer.SaveAndReimport();
            }
            PresentationSetup.Palettes=PresentationAssets.PaletteIds.Select(id=>AssetDatabase.LoadAssetAtPath<CatPalette>("Assets/Settings/CatPalettes/"+id+".asset")).ToArray();
            PresentationSetup.Controller=CatNpcAssets.Prepare();
            var controller=AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(NeedleCatAssets.Controller);
            controller.runtimeAnimatorController=PresentationSetup.Controller;
            var replacements=new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<AnimationClip,AnimationClip>>();controller.GetOverrides(replacements);
            var clipsByName=AssetDatabase.LoadAllAssetsAtPath(NeedleCatAssets.Model).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__preview__")).ToDictionary(c=>c.name);
            if(clipsByName.Count!=9 || !clipsByName.ContainsKey("Die"))throw new InvalidOperationException("Agulha precisa de nove clipes, incluindo Hit e Die.");
            controller.ApplyOverrides(replacements.Select(p=>new System.Collections.Generic.KeyValuePair<AnimationClip,AnimationClip>(p.Key,clipsByName[p.Key.name])).ToList());EditorUtility.SetDirty(controller);
            var barrel=(ModelImporter)AssetImporter.GetAtPath(CombatArtwork.Root+"/Barril.fbx");barrel.materialImportMode=ModelImporterMaterialImportMode.None;barrel.SaveAndReimport();
        }
        private static void RefreshVisual(CatAppearance appearance)
        {
            NeedleCatAssets.Configure(appearance);appearance.GetComponent<CatEquipmentAnimation>().RefreshSource();appearance.Apply();
        }
        private static void RefreshPrefabs(GameObject companion)
        {
            foreach(string path in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Prefabs/Cats","Assets/Prefabs/Player"}).Select(AssetDatabase.GUIDToAssetPath))
            {
                var root=PrefabUtility.LoadPrefabContents(path);
                foreach(var appearance in root.GetComponentsInChildren<CatAppearance>(true))RefreshVisual(appearance);
                if(root.GetComponent<AdventurePlayerMotor>())ConfigurePlayer(root,companion);
                PrefabUtility.SaveAsPrefabAsset(root,path);PrefabUtility.UnloadPrefabContents(root);
            }
        }
        private static void ConfigurePlayer(GameObject player,GameObject companion)
        {
            CatAppearance appearance=null;
            var recovery=player.GetComponent<VoidCameraRig>();
            if(recovery)
            {
                var fields=new SerializedObject(recovery);var visual=(GameObject)fields.FindProperty("playerVisual").objectReferenceValue;
                if(visual)appearance=visual.GetComponent<CatAppearance>();
            }
            if(!appearance)appearance=player.GetComponentsInChildren<CatAppearance>(true).FirstOrDefault();
            if(!appearance)
            {
                var visual=new GameObject("Player Cat Visual");visual.transform.SetParent(player.transform,false);visual.transform.localScale=Vector3.one*.25f;
                PresentationSetup.ReplaceVisual(visual,0,null);appearance=visual.GetComponent<CatAppearance>();
            }
            foreach(var extra in player.GetComponentsInChildren<CatAppearance>(true))if(extra!=appearance)extra.gameObject.SetActive(false);
            PresentationSetup.Ensure<CatHealth>(player);
            player.GetComponent<AdventurePlayerLook>().EyeTarget.localPosition=new Vector3(0,1.32f,.22f);
            var fighter=PresentationSetup.Ensure<CatFighter>(player);fighter.settings=CombatActorAssets.Settings;fighter.appearance=appearance;fighter.faction=CombatFaction.Party;
            if(!fighter.voice)fighter.voice=CombatActorAssets.Voice(player,true);
            var yarn=PresentationSetup.Ensure<YarnAbility>(player);yarn.settings=CombatActorAssets.Settings;yarn.fighter=fighter;
            yarn.firstPerson=player.GetComponentsInChildren<CinemachineCamera>(true).First(c=>c.name.Contains("First Person"));
            var controller=PresentationSetup.Ensure<PlayerCombatController>(player);controller.fighter=fighter;controller.yarn=yarn;
            var party=PresentationSetup.Ensure<PartyController>(player);party.roster=Roster;party.companionPrefab=companion;party.appearance=appearance;
            PresentationSetup.Ensure<PartyTarget>(player);
            var body=PresentationSetup.Ensure<FirstPersonBody>(player);body.appearance=appearance;body.backpackMeshes=BackpackMeshes;body.needleMeshes=NeedleMeshes;
            var existing=player.GetComponentInChildren<AttackTrailGraphic>(true);
            if(!existing)
            {
                var canvas=GameUi.Canvas("Combat Feedback",45);canvas.transform.SetParent(player.transform,false);
                var rect=GameUi.Node("Rastro de ataque",canvas.transform,Vector2.zero,Vector2.one);existing=rect.gameObject.AddComponent<AttackTrailGraphic>();existing.raycastTarget=false;
                yarn.aimLabel=GameUi.Label("",canvas.transform,new Vector2(.32f,.40f),new Vector2(.68f,.46f),22);yarn.aimLabel.alignment=TextAnchor.MiddleCenter;
            }
            existing.fighter=fighter;
            if(!yarn.line)
            {
                var line=new GameObject("Linha de lã").AddComponent<LineRenderer>();line.transform.SetParent(player.transform,false);
                line.startWidth=line.endWidth=.035f;line.numCapVertices=4;line.numCornerVertices=3;
                var material=CombatArtwork.Material("YarnThread",new Color(1,.8f,.75f));material.shader=Shader.Find("Universal Render Pipeline/Unlit");line.sharedMaterial=material;line.enabled=false;yarn.line=line;
            }
        }
        private static void MarkInteractions()
        {
            foreach(var cat in Object.FindObjectsByType<CatDialogueActor>())
            {
                var old=cat.transform.Find("Aim Target");if(old)Object.DestroyImmediate(old.gameObject);
                var marker=new GameObject("Aim Target");marker.transform.SetParent(cat.transform,false);
                var collider=marker.AddComponent<CapsuleCollider>();collider.center=Vector3.up*.675f;collider.height=1.35f;collider.radius=.36f;collider.isTrigger=true;
                marker.AddComponent<AimInteractionSurface>().target=cat;
            }
            var site=Object.FindAnyObjectByType<IslandPortalSite>();var prior=site.transform.Find("Aim Target");if(prior)Object.DestroyImmediate(prior.gameObject);
            var target=new GameObject("Aim Target");target.transform.SetParent(site.transform,false);
            var renderer=site.transform.Find("Portal Surface").GetComponent<Renderer>();target.transform.position=renderer.bounds.center;
            var box=target.AddComponent<BoxCollider>();box.isTrigger=true;
            var size=renderer.bounds.size;box.size=new Vector3(Mathf.Max(1,size.x),Mathf.Max(1.5f,size.y),Mathf.Max(.25f,size.z));
            target.AddComponent<AimInteractionSurface>().target=site;
        }
    }
}
