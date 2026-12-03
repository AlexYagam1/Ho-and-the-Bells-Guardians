using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HoAndTheBells.Combat;
using HoAndTheBells.Audio;
using HoAndTheBells.NPC;
using HoAndTheBells.Party;
using HoAndTheBells.Player;
using HoAndTheBells.UI;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

public static class FinalizeCombatScenes
{
    public static object Run()
    {
        if(Application.isPlaying)throw new Exception("Exit Play Mode.");
        var checks=new List<string>();void Check(bool value,string text){if(!value)throw new Exception(text);checks.Add(text);}
        foreach(string name in new[]{"SampleScene","BaseIsland","MainMenu"})
        {
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");
            var menu=Object.FindAnyObjectByType<SettingsMenu>();menu.Build();EditorUtility.SetDirty(menu);
            Check(new SerializedObject(menu).FindProperty("aimDistortion").objectReferenceValue,name+": opção de distorção disponível");
            Check(Object.FindObjectsByType<AudioVolumeSettings>(FindObjectsInactive.Include).Length==1,name+": volumes preservados");
            if(name!="MainMenu")
            {
                var zone=Object.FindAnyObjectByType<SafeRecruitmentZone>();Check(zone && zone.previewRoots.Length==8,name+": oito recrutas");
                zone.camera.transform.localPosition=new Vector3(0,2.5f,-7);zone.camera.transform.LookAt(zone.transform.position+new Vector3(0,-.4f,2));
                Check(zone.previewRoots.All(t=>t && !t.gameObject.activeSelf),name+": prévias começam ocultas");
                var party=Object.FindAnyObjectByType<PartyController>();Check(party && party.roster.Length==8 && party.companionPrefab,name+": elenco e prefab vinculados");
                party.GetComponent<AdventurePlayerLook>().EyeTarget.localPosition=new Vector3(0,1.32f,.22f);
                var body=party.GetComponent<FirstPersonBody>();Check(body && body.appearance && body.backpackMeshes.Length==4 && body.needleMeshes.Length==4,name+": corpo em primeira pessoa configurado");
                Check(party.GetComponent<PlayerCombatController>() && party.GetComponent<YarnAbility>(),name+": combate do jogador vinculado");
                Check(Object.FindObjectsByType<BreakableBarrel>().Length==(name=="SampleScene"?6:18),name+": quantidade de barris");
                Check(Object.FindObjectsByType<BreakableBarrel>().All(b=>b.heartPrefab && b.coinPrefab && !string.IsNullOrEmpty(b.persistentId)),name+": recompensas e IDs persistentes");
                var surface=Object.FindObjectsByType<NavMeshSurface>().FirstOrDefault(s=>s.agentTypeID==0);Check(surface && surface.navMeshData,name+": navegação da party salva");
                surface.navMeshData.name=Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(surface.navMeshData));EditorUtility.SetDirty(surface.navMeshData);
                Check(Object.FindObjectsByType<CatDialogueActor>().All(c=>c.GetComponentsInChildren<AimInteractionSurface>().Any(s=>s.target==c)),name+": gatos interagem pela mira");
                var portal=Object.FindAnyObjectByType<HoAndTheBells.World.IslandPortalSite>();Check(portal.GetComponentsInChildren<AimInteractionSurface>().Any(s=>s.target==portal),name+": portal interage pela mira");
                if(name=="SampleScene")
                {
                    var enemies=Object.FindObjectsByType<EnemyBrain>();Check(enemies.Length==3,"três gatos inimigos");
                    Check(enemies.All(e=>e.defeatParticles && e.defeatParticles.GetComponent<ParticleSystemRenderer>().sharedMaterial),"efeito de derrota com material");
                }
                var island=Object.FindAnyObjectByType<VoidIsland>();var fields=new SerializedObject(island);var surfaces=fields.FindProperty("surfaces");
                var current=Enumerable.Range(0,surfaces.arraySize).Select(i=>surfaces.GetArrayElementAtIndex(i).objectReferenceValue).Where(c=>c).Distinct().ToArray();
                surfaces.arraySize=current.Length;for(int i=0;i<current.Length;i++)surfaces.GetArrayElementAtIndex(i).objectReferenceValue=current[i];fields.ApplyModifiedPropertiesWithoutUndo();
            }
            Check(scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).All(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)==0),name+": nenhum script ausente");
            EditorSceneManager.SaveScene(scene);
        }
        string playerPath="Assets/Prefabs/Player/AdventurePlayer.prefab";var player=PrefabUtility.LoadPrefabContents(playerPath);
        try{player.GetComponent<AdventurePlayerLook>().EyeTarget.localPosition=new Vector3(0,1.32f,.22f);PrefabUtility.SaveAsPrefabAsset(player,playerPath);}
        finally{PrefabUtility.UnloadPrefabContents(player);}
        AssetDatabase.SaveAssets();EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        string json=Newtonsoft.Json.JsonConvert.SerializeObject(new{passed=true,count=checks.Count,checks},Newtonsoft.Json.Formatting.Indented);
        File.WriteAllText("Temp/CombatValidation/scenes.json",json);return json;
    }
}
