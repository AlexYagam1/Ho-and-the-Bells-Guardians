using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace HoAndTheBells.Editor
{
    public static class PresentationOcclusionBake
    {
        public static string Result {get;private set;}="Not started";
        private static int scene;
        private static string[] sceneNames;
        public static void Begin()
        {
            if(Application.isPlaying || StaticOcclusionCulling.isRunning)throw new InvalidOperationException("Saia do Play Mode e aguarde o bake atual.");
            sceneNames=new[]{"SampleScene","BaseIsland","IslandOne","IslandTwo","Temple","MainMenu"}.Where(name=>System.IO.File.Exists("Assets/Scenes/"+name+".unity")).ToArray();
            scene=0;Result="Baking";Next();EditorApplication.update+=Tick;
        }
        private static void Next()
        {
            string name=sceneNames[scene];
            EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");PresentationEnvironment.Culling();
            var existing=GameObject.Find("Camera Occlusion Volume");if(existing)Object.DestroyImmediate(existing);
            var area=new GameObject("Camera Occlusion Volume").AddComponent<OcclusionArea>();
            var renderers=Object.FindObjectsByType<MeshRenderer>().Where(r=>r.sharedMaterial && r.sharedMaterial.renderQueue<2500).ToArray();
            var bounds=new Bounds(Vector3.zero,Vector3.one);foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
            area.center=bounds.center;area.size=bounds.size+new Vector3(30,50,30);
            StaticOcclusionCulling.smallestOccluder=2.5f;StaticOcclusionCulling.smallestHole=.25f;StaticOcclusionCulling.backfaceThreshold=100;
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            if(!StaticOcclusionCulling.Compute())throw new InvalidOperationException("Falha ao iniciar bake de "+name);
        }
        private static void Tick()
        {
            if(StaticOcclusionCulling.isRunning)return;
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
            if(++scene<sceneNames.Length){Next();return;}
            EditorApplication.update-=Tick;Result="Passed";EditorSceneManager.OpenScene("Assets/Scenes/"+sceneNames.Last()+".unity");
            Debug.Log("Occlusion culling baked for "+string.Join(", ",sceneNames)+".");
        }
    }
}
