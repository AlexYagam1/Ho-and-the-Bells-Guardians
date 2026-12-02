using System;
using System.Linq;
using HoAndTheBells.Player;
using HoAndTheBells.UI;
using HoAndTheBells.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace HoAndTheBells.Editor
{
    public static class BaseIslandSetup
    {
        public static void Prepare()
        {
            if(Application.isPlaying)throw new InvalidOperationException("Saia do Play Mode.");
            var sample=EditorSceneManager.OpenScene(IslandTravel.TestScene);
            EditorSceneManager.SaveScene(sample,IslandTravel.BaseScene,true);
            var scene=EditorSceneManager.OpenScene(IslandTravel.BaseScene);
            string[] keep={"Main Camera","Directional Light","Global Volume","Adventure Player","Pause Menu Canvas","Gameplay EventSystem","Cat Dialogue","Void and Life System"};
            foreach(var root in scene.GetRootGameObjects())if(!keep.Contains(root.name))Object.DestroyImmediate(root);
            var environment=new GameObject("Base Island Environment");
            var ground=BaseIslandImport.Model("IslandGround",environment.transform);
            BaseIslandImport.MeshColliders(ground);
            Physics.SyncTransforms();
            EditorSceneManager.MarkSceneDirty(scene);
        }
        public static bool Ray(float x,float z,out RaycastHit hit)
        {
            var collider=GameObject.Find("IslandGround").GetComponentInChildren<MeshCollider>();
            return collider.Raycast(new Ray(new Vector3(x,100,z),Vector3.down),out hit,200);
        }
        public static Vector3 Ground(float x,float z)
        {if(!Ray(x,z,out var hit))throw new InvalidOperationException("No island ground at "+x+", "+z);return hit.point;}
        public static void Finish(Vector3 village,Vector3 treePoint,float treeYaw,Vector3 holeLocal)
        {
            var environment=GameObject.Find("Base Island Environment").transform;
            var tree=BaseIslandImport.Model("GreatTree",environment);
            tree.transform.position=treePoint;tree.transform.Rotate(Vector3.up,treeYaw,Space.World);
            BaseIslandImport.MeshColliders(tree);
            IslandVillageSetup.Build(environment,village);
            var anchor=new GameObject("Tree Portal Anchor").transform;
            anchor.position=treePoint+Quaternion.Euler(0,treeYaw,0)*holeLocal;
            anchor.rotation=Quaternion.Euler(0,treeYaw,0);anchor.SetParent(environment,true);
            var site=IslandPortalSetup.Build(anchor,false);
            foreach(var marker in new[]{site.entrance,site.inside,site.arrival})
            {var point=Ground(marker.position.x,marker.position.z);marker.position=new Vector3(point.x,point.y-.16f,point.z);}
            ConfigureGameplay(site,environment);
            BaseIslandRevision.AlignTreePortal();
            IslandVillageSetup.Npcs(environment,village);
            AddBuildScenes();
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
        }
        private static void ConfigureGameplay(IslandPortalSite site,Transform environment)
        {
            var player=Object.FindAnyObjectByType<AdventurePlayerMotor>();
            player.transform.SetPositionAndRotation(site.arrival.position,site.arrival.rotation);
            var island=Object.FindAnyObjectByType<VoidIsland>();island.name="Base Island Void";
            var spawn=new SerializedObject(island).FindProperty("spawn").objectReferenceValue as Transform;
            spawn.SetPositionAndRotation(site.arrival.position,site.arrival.rotation);
            var data=new SerializedObject(island);data.FindProperty("voidHeight").floatValue=-32;
            var solids=environment.GetComponentsInChildren<Collider>().Where(c=>!c.isTrigger).ToArray();
            var surfaces=data.FindProperty("surfaces");surfaces.arraySize=solids.Length;
            for(int i=0;i<solids.Length;i++)surfaces.GetArrayElementAtIndex(i).objectReferenceValue=solids[i];
            data.ApplyModifiedPropertiesWithoutUndo();
            var continuation=Object.FindAnyObjectByType<ContinueMenuController>();
            var menu=new SerializedObject(continuation);menu.FindProperty("baseScene").stringValue=IslandTravel.BaseScene;menu.ApplyModifiedPropertiesWithoutUndo();
            Camera.main.farClipPlane=650;
            foreach(var camera in Object.FindObjectsByType<Unity.Cinemachine.CinemachineCamera>())camera.Lens.FarClipPlane=650;
        }
        public static void ConfigureTestPortal()
        {
            var scene=EditorSceneManager.OpenScene(IslandTravel.TestScene);
            if(Object.FindAnyObjectByType<IslandPortalController>()==null)
            {
                var anchor=new GameObject("Test Portal Anchor").transform;anchor.position=new Vector3(8,0,-6);
                IslandPortalSetup.Build(anchor,true);
            }
            var menu=new SerializedObject(Object.FindAnyObjectByType<ContinueMenuController>());
            menu.FindProperty("baseScene").stringValue=IslandTravel.BaseScene;menu.ApplyModifiedPropertiesWithoutUndo();
            AddBuildScenes();EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        }
        private static void AddBuildScenes()
        {
            var scenes=EditorBuildSettings.scenes.ToList();
            if(!scenes.Any(s=>s.path==IslandTravel.BaseScene))scenes.Add(new EditorBuildSettingsScene(IslandTravel.BaseScene,true));
            EditorBuildSettings.scenes=scenes.ToArray();
        }
    }
}
