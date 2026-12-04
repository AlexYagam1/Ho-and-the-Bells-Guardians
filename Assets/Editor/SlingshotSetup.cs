using System;
using System.Linq;
using HoAndTheBells.Player;
using HoAndTheBells.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

namespace HoAndTheBells.Editor
{
    public static class SlingshotSetup
    {
        private const string Root="Assets/Art/World/Slingshot";
        [MenuItem("Ho & Grão/Instalar estilingues")]
        public static void Install()
        {
            if(Application.isPlaying)throw new InvalidOperationException("Saia do Play Mode.");
            var importer=(ModelImporter)AssetImporter.GetAtPath(Root+"/Slingshot.fbx");
            importer.isReadable=true;importer.materialImportMode=ModelImporterMaterialImportMode.None;importer.SaveAndReimport();
            string settingsPath="Assets/Settings/SlingshotSettings.asset";
            var settings=AssetDatabase.LoadAssetAtPath<SlingshotSettings>(settingsPath);
            if(!settings){settings=ScriptableObject.CreateInstance<SlingshotSettings>();AssetDatabase.CreateAsset(settings,settingsPath);}
            string prefabPath="Assets/Prefabs/Player/AdventurePlayer.prefab";var prefab=PrefabUtility.LoadPrefabContents(prefabPath);
            try{if(!prefab.GetComponent<PlayerSlingshotController>())prefab.AddComponent<PlayerSlingshotController>();PrefabUtility.SaveAsPrefabAsset(prefab,prefabPath);}
            finally{PrefabUtility.UnloadPrefabContents(prefab);}
            foreach(bool test in new[]{true,false})
            {
                var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+(test?"SampleScene":"BaseIsland")+".unity");
                var player=Object.FindAnyObjectByType<AdventurePlayerMotor>();if(!player.GetComponent<PlayerSlingshotController>())player.gameObject.AddComponent<PlayerSlingshotController>();
                var previous=GameObject.Find("Slingshot Area");if(previous)Object.DestroyImmediate(previous);
                var area=new GameObject("Slingshot Area").transform;
                if(test)
                {
                    Box("Campo de aterrissagem do estilingue",area,new Vector3(68,-.25f,30),new Vector3(44,.5f,52));
                    Box("Acesso ao estilingue",area,new Vector3(45.5f,-.25f,8),new Vector3(3,.5f,4));
                }
                var point=test?new Vector3(68,0,10):BaseIslandSetup.Ground(-12,-25);var site=Build(area,point,settings,test);
                var capsule=player.GetComponent<CharacterController>();float footOffset=capsule.center.y-capsule.height*.5f;
                site.approach.position-=Vector3.up*footOffset;site.launch.position-=Vector3.up*footOffset;
                var sign=new GameObject("Instruções do estilingue",typeof(TextMesh));sign.transform.SetParent(area,false);
                sign.transform.position=site.transform.position+new Vector3(-3.5f,2,-2);
                var text=sign.GetComponent<TextMesh>();text.text="ESTILINGUE · GATO TRICOTEIRO\nMire na corda e clique com o botão direito";text.fontSize=42;text.characterSize=.045f;text.anchor=TextAnchor.MiddleCenter;text.color=new Color(.98f,.92f,.72f);
                var island=Object.FindAnyObjectByType<VoidIsland>();var data=new SerializedObject(island);var surfaces=data.FindProperty("surfaces");
                var keep=Enumerable.Range(0,surfaces.arraySize).Select(i=>surfaces.GetArrayElementAtIndex(i).objectReferenceValue).Where(c=>c).Cast<Collider>().ToList();
                keep.AddRange(area.GetComponentsInChildren<Collider>().Where(c=>!c.isTrigger));keep=keep.Distinct().ToList();
                surfaces.arraySize=keep.Count;for(int i=0;i<keep.Count;i++)surfaces.GetArrayElementAtIndex(i).objectReferenceValue=keep[i];data.ApplyModifiedPropertiesWithoutUndo();
                Physics.SyncTransforms();Navigation(area,test,player);EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        }
        private static SlingshotSite Build(Transform parent,Vector3 point,SlingshotSettings settings,bool test)
        {
            var root=new GameObject("Estilingue");root.transform.SetParent(parent,false);root.transform.position=point;
            var site=root.AddComponent<SlingshotSite>();site.settings=settings;
            var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Slingshot.fbx"));
            model.transform.SetParent(root.transform,false);PrefabUtility.UnpackPrefabInstance(model,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
            foreach(var mesh in model.GetComponentsInChildren<MeshFilter>())
            {
                bool rope=mesh.name.StartsWith("Linha");mesh.GetComponent<Renderer>().sharedMaterial=Material(rope?"LinhaLa":"Madeira",
                    rope?new Color(.8000075f,.0643119f,.5737907f):new Color(.3490246f,.1306087f,.0394189f));
                if(rope)site.rope=mesh;else mesh.gameObject.AddComponent<MeshCollider>().sharedMesh=mesh.sharedMesh;
            }
            site.approach=Marker("Aproximação",root.transform,point-Vector3.forward);site.launch=Marker("Lançamento",root.transform,point-Vector3.forward*2.25f);
            foreach(var marker in new[]{site.approach,site.launch})
            {var position=test?marker.position:BaseIslandSetup.Ground(marker.position.x,marker.position.z);marker.position=position+Vector3.up*.025f;}
            site.interaction=Marker("Centro da corda",root.transform,site.rope.GetComponent<Renderer>().bounds.center);
            var target=site.interaction.gameObject.AddComponent<SphereCollider>();target.isTrigger=true;target.radius=.32f;
            site.interaction.gameObject.AddComponent<AimInteractionSurface>().target=site;return site;
        }
        private static Transform Marker(string name,Transform parent,Vector3 position)
        {var marker=new GameObject(name).transform;marker.SetParent(parent,false);marker.position=position;return marker;}
        private static Material Material(string name,Color color)
        {
            var path=Root+"/"+name+".mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!material){material=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(material,path);}
            material.SetColor("_BaseColor",color);material.SetFloat("_Smoothness",.08f);EditorUtility.SetDirty(material);return material;
        }
        private static void Box(string name,Transform parent,Vector3 position,Vector3 size)
        {var box=GameObject.CreatePrimitive(PrimitiveType.Cube);box.name=name;box.transform.SetParent(parent,false);box.transform.position=position;box.transform.localScale=size;box.GetComponent<Renderer>().sharedMaterial=Material("PisoEstilingue",new Color(.28f,.48f,.44f));}
        private static void Navigation(Transform area,bool test,AdventurePlayerMotor player)
        {
            var surface=Object.FindObjectsByType<NavMeshSurface>().First(s=>s.agentTypeID==0);
            if(test)
            {
                surface.agentTypeID=0;surface.collectObjects=CollectObjects.Volume;
                surface.center=new Vector3(16,3,36);surface.size=new Vector3(156,18,108);surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;
                surface.overrideVoxelSize=true;surface.voxelSize=.1f;surface.buildHeightMesh=true;
            }
            bool active=player.gameObject.activeSelf;
            try{player.gameObject.SetActive(false);surface.BuildNavMesh();}finally{player.gameObject.SetActive(active);}
            string path="Assets/Art/Combat/"+(test?"Test":"Base")+"PartyNavigation.asset";var old=AssetDatabase.LoadAssetAtPath<NavMeshData>(path);
            surface.navMeshData.name=System.IO.Path.GetFileNameWithoutExtension(path);
            if(old){EditorUtility.CopySerialized(surface.navMeshData,old);surface.navMeshData=old;EditorUtility.SetDirty(old);}else AssetDatabase.CreateAsset(surface.navMeshData,path);
            surface.RemoveData();surface.AddData();
        }
    }
}
