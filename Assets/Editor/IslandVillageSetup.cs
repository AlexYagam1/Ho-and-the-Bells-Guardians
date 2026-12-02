using System;
using System.Linq;
using HoAndTheBells.NPC;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

namespace HoAndTheBells.Editor
{
    public static class IslandVillageSetup
    {
        public static void Build(Transform environment,Vector3 center)
        {
            var village=new GameObject("Elevated Village").transform;village.SetParent(environment,false);
            Vector2[] offsets={new Vector2(-17,-13),new Vector2(0,-18),new Vector2(18,-13),new Vector2(-17,13),new Vector2(0,20),new Vector2(19,14)};
            for(int i=0;i<6;i++)
            {
                var offset=offsets[i];var point=BaseIslandSetup.Ground(center.x+offset.x,center.z+offset.y);
                var house=BaseIslandImport.Model("House0"+(i+1),village);
                house.transform.position=point;
                var direction=center-point;direction.y=0;
                house.transform.Rotate(Vector3.up,Quaternion.LookRotation(direction).eulerAngles.y,Space.World);
                // The authored house detail is decorative; use one stable collision envelope per building.
                var bounds=house.GetComponentInChildren<Renderer>().bounds;
                var blocker=new GameObject("House Collision");blocker.transform.SetParent(village,false);
                var box=blocker.AddComponent<BoxCollider>();box.center=bounds.center;box.size=bounds.size;
                var foundation=GameObject.CreatePrimitive(PrimitiveType.Cube);foundation.name="Stone Foundation "+(i+1);
                foundation.transform.SetParent(village,false);foundation.transform.position=point+Vector3.down*1.2f;
                foundation.transform.localScale=new Vector3(bounds.size.x+.2f,2.5f,bounds.size.z+.2f);
                foundation.GetComponent<Renderer>().sharedMaterial=IslandPortalSetup.Paint("Village Stone",new Color(.25f,.29f,.25f));
            }
            VillagePlacement.Arrange(village);
        }
        public static void Npcs(Transform environment,Vector3 center)
        {
            center=VillagePlacement.Square;
            int agentType=-1;
            for(int i=0;i<NavMesh.GetSettingsCount();i++)
            {var s=NavMesh.GetSettingsByIndex(i);if(NavMesh.GetSettingsNameFromID(s.agentTypeID)=="Cat NPC")agentType=s.agentTypeID;}
            if(agentType==-1)throw new InvalidOperationException("Cat NPC agent type missing");
            Bake(environment,agentType);
            var npcRoot=new GameObject("Base Island Cats").transform;
            var points=new GameObject("Village Walk Points").transform;points.SetParent(npcRoot,false);
            var filter=new NavMeshQueryFilter{agentTypeID=agentType,areaMask=NavMesh.AllAreas};
            var markers=new System.Collections.Generic.List<Transform>();
            for(int i=0;i<12;i++)
            {
                float angle=i*Mathf.PI/6;var target=center+new Vector3(Mathf.Cos(angle)*8,0,Mathf.Sin(angle)*8);
                target=BaseIslandSetup.Ground(target.x,target.z);
                if(!NavMesh.SamplePosition(target,out var hit,4,filter))continue;
                var marker=IslandPortalSetup.Marker(points,"Village Walk "+i,hit.position);markers.Add(marker);
            }
            if(markers.Count<4)throw new InvalidOperationException("Village has too few navigable points");
            for(int i=0;i<4;i++)
            {
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Cats/"+CatNpcAssets.Models[i]+".prefab");
                var cat=(GameObject)PrefabUtility.InstantiatePrefab(prefab);cat.transform.SetParent(npcRoot,false);
                cat.transform.position=markers[i*markers.Count/4].position;
                var animator=cat.GetComponentInChildren<Animator>();
                cat.GetComponent<CatNpcWander>().Configure(animator,animator.transform,markers.ToArray(),Array.Empty<CatStairRoute>(),i);
                cat.GetComponent<CatNpcWander>().ConfigureParkour(Array.Empty<CatParkourRoute>());
            }
        }
        public static void Bake(Transform environment,int agentType)
        {
            var surface=environment.GetComponent<NavMeshSurface>();
            if(surface==null)surface=environment.gameObject.AddComponent<NavMeshSurface>();
            surface.agentTypeID=agentType;surface.collectObjects=CollectObjects.Children;
            surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;
            surface.overrideVoxelSize=true;surface.voxelSize=.1f;surface.buildHeightMesh=true;
            surface.BuildNavMesh();
            BaseIslandImport.Folder("Assets/Navigation/BaseIsland");
            const string path="Assets/Navigation/BaseIsland/BaseIslandNavigation.asset";
            var existing=AssetDatabase.LoadAssetAtPath<NavMeshData>(path);
            if(existing==null)AssetDatabase.CreateAsset(surface.navMeshData,path);
            else
            {
                var baked=surface.navMeshData;
                if(baked!=existing)
                {
                    surface.RemoveData();EditorUtility.CopySerialized(baked,existing);
                    surface.navMeshData=existing;Object.DestroyImmediate(baked);surface.AddData();
                }
                EditorUtility.SetDirty(existing);
            }
        }
    }
}
