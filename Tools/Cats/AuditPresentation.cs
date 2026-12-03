using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HoAndTheBells.Editor;
using HoAndTheBells.NPC;
using HoAndTheBells.Player;
using HoAndTheBells.UI;
using HoAndTheBells.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

public static class AuditPresentation
{
    public static object Run()
    {
        if(Application.isPlaying)throw new InvalidOperationException("Exit Play Mode first.");
        var checks=new List<string>();
        void Check(bool value,string text){if(!value)throw new Exception(text);checks.Add(text);}
        foreach(string name in new[]{"SampleScene","BaseIsland","MainMenu"})
        {
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");
            Check(Object.FindObjectsByType<SettingsMenu>().Length==1,name+": uma tela de configurações");
            Check(Object.FindObjectsByType<SettingsLauncher>(FindObjectsInactive.Include).Length==1,name+": um botão de configurações");
            Check(Object.FindObjectsByType<Graphic>(FindObjectsInactive.Include).All(g=>g.GetComponent<CanvasRenderer>()),name+": CanvasRenderers presentes");
            Check(scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).All(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)==0),name+": nenhum script ausente");
            Check(RenderSettings.skybox && RenderSettings.skybox.GetTexture("_Tex"),name+": cubemap do horizonte presente");
            var picker=Object.FindAnyObjectByType<SettingsMenu>().GetComponentInChildren<HsvPickerGraphic>(true);
            Check(picker.nextControl,name+": navegação da área HSV configurada");
            if(name=="MainMenu")continue;
            Check(Object.FindObjectsByType<CatDialogueActor>().Length==4,name+": quatro NPCs preservados");
            Check(Object.FindObjectsByType<CatDialogueActor>().All(a=>a.Personality && a.Personality.Palette),name+": personalidades e paletas vinculadas");
            var player=Object.FindAnyObjectByType<AdventurePlayerMotor>();var motion=player.GetComponent<PlayerCameraMotion>();
            Check(motion && motion.offsetTarget && player.transform.Find("First Person Cinemachine").GetComponent<Unity.Cinemachine.CinemachineCamera>().Follow==motion.offsetTarget,name+": alvo de balanço vinculado");
            Check(Object.FindObjectsByType<SprintLinesGraphic>().Length==1,name+": um overlay de corrida");
            var site=Object.FindAnyObjectByType<IslandPortalSite>();var surface=site.transform.Find("Portal Surface");
            Check(surface.GetComponent<Renderer>().sharedMaterial.shader.name=="HoGrao/PortalSwirl",name+": shader do redemoinho");
            Check(!surface.GetComponent<Collider>(),name+": superfície não bloqueia a entrada");
            Check(site.transform.Find("Portal Particles").GetComponent<ParticleSystem>().main.maxParticles==96,name+": orçamento de partículas");
            // Native umbraDataSize updates after the scene-open frame; inspect persisted data here.
            string occlusion="Assets/Scenes/"+name+"/OcclusionCullingData.asset";
            string guid=AssetDatabase.AssetPathToGUID(occlusion);
            Check(AssetDatabase.LoadMainAssetAtPath(occlusion) && new FileInfo(occlusion).Length>1024 && File.ReadAllText(scene.path).Contains("m_OcclusionCullingData: {fileID: 36300000, guid: "+guid),name+": dados de oclusão salvos e vinculados");
            if(name=="SampleScene")
            {
                var showcase=Object.FindAnyObjectByType<CatShowcase>();Check(showcase && !showcase.observationCamera.enabled,"cabine começa com câmera desativada");
                Check(showcase.palettes.Length==5 && Object.FindObjectsByType<ShowcaseCircuit>().Length==1,"cabine: um demonstrador e cinco paletas");
            }
            else
            {
                var root=Object.FindObjectsByType<Transform>().First(t=>t.name.StartsWith("Meadow Decoration"));
                Check(root.childCount==220,"base: quarenta pedras e cento e oitenta matinhos");
                Check(root.Cast<Transform>().Where(t=>t.name.StartsWith("Rock")).All(t=>{var b=t.GetComponent<Collider>().bounds;return b.min.x>4 || b.max.x< -4;}),"base: passagem central de oito metros livre");
                Check(root.GetComponentsInChildren<MeshRenderer>(true).All(r=>!r.sharedMaterial.IsKeywordEnabled("LOD_FADE_CROSSFADE")),"base: variantes de crossfade controladas pelo LODGroup");
                Check(surface.GetComponent<MeshFilter>().sharedMesh.name=="Portal Cavity Surface","base: malha autorada da cavidade preservada");
                Check(surface.GetComponent<Renderer>().bounds.size.y>5,"base: redemoinho ocupa a altura da cavidade");
                int grass=LayerMask.NameToLayer("AmbientGrass"),rocks=LayerMask.NameToLayer("AmbientRocks");
                Check(Camera.main.layerCullDistances[grass]==65 && Camera.main.layerCullDistances[rocks]==130,"base: descarte por distância configurado");
            }
        }
        string json=Newtonsoft.Json.JsonConvert.SerializeObject(new{passed=true,count=checks.Count,checks},Newtonsoft.Json.Formatting.Indented);
        File.WriteAllText("Temp/PresentationValidation/final-audit.json",json);EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");return json;
    }
}
