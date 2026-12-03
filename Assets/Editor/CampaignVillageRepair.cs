using System;
using System.Linq;
using System.Collections.Generic;
using HoAndTheBells.Player;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;
namespace HoAndTheBells.Editor
{
    public static class CampaignVillageRepair
    {
        private static bool Overlap(Bounds a,Bounds b)=>a.min.x<b.max.x && a.max.x>b.min.x && a.min.z<b.max.z && a.max.z>b.min.z;
        public static void Place(Transform parent)
        {
            var village=GameObject.Find("Elevated Village").transform;
            var placed=Enumerable.Range(1,6).Select(i=>VillagePlacement.HouseBounds(village.Find("House0"+i).gameObject)).ToList();
            foreach(var b in placed)if(!VillagePlacement.Supported(b,out _,out _))throw new Exception("Uma casa original está sem apoio seguro; inspecione antes de mover.");
            var old=parent.Find("Apoios das casas");if(old)Object.DestroyImmediate(old.gameObject);
            var supports=new GameObject("Apoios das casas").transform;supports.SetParent(parent,false);
            Vector2[] preferred={new Vector2(-59,-78),new Vector2(-25,-58),new Vector2(28,-46),new Vector2(52,-65)};
            var candidates=(from x in Enumerable.Range(0,64) from z in Enumerable.Range(0,31)
                let p=new Vector2(-66+x*2,-88+z*2) where VillagePlacement.OnHilltop(p.x,p.y) select p).ToArray();
            for(int i=0;i<4;i++)
            {
                var house=parent.Find("Casa adicional "+(i+1));if(!house)throw new Exception("Casa adicional ausente");
                var asset=AssetDatabase.LoadAssetAtPath<GameObject>(BaseIslandImport.Art+"/House0"+(i+1)+".fbx");
                bool found=false;
                foreach(float factor in new[]{1f,.9f,.8f,.7f,.6f,.55f})
                {
                    house.localScale=asset.transform.localScale*factor;
                    foreach(var point in candidates.OrderBy(p=>(p-preferred[i]).sqrMagnitude))
                    {
                        if(!BaseIslandSetup.Ray(point.x,point.y,out var hit))continue;
                        var forward=Vector3.ProjectOnPlane(VillagePlacement.Square-hit.point,Vector3.up);
                        house.SetPositionAndRotation(hit.point,Quaternion.LookRotation(forward)*asset.transform.rotation);
                        var bounds=VillagePlacement.HouseBounds(house.gameObject);
                        if(!VillagePlacement.Supported(bounds,out float low,out float high))continue;
                        var padded=bounds;padded.Expand(new Vector3(1.2f,0,1.2f));if(placed.Any(b=>Overlap(padded,b)))continue;
                        house.position+=Vector3.up*(high+.03f-bounds.min.y);bounds=VillagePlacement.HouseBounds(house.gameObject);placed.Add(bounds);
                        foreach(var collider in house.GetComponents<Collider>())Object.DestroyImmediate(collider);
                        var blocker=new GameObject("Colisão da casa "+(i+1));blocker.transform.SetParent(supports,false);
                        var box=blocker.AddComponent<BoxCollider>();box.center=bounds.center;box.size=bounds.size;
                        float bottom=low-.25f,top=bounds.min.y;
                        CampaignAssets.Primitive("Fundação "+(i+1),PrimitiveType.Cube,supports,new Vector3(bounds.center.x,(bottom+top)*.5f,bounds.center.z),new Vector3(bounds.size.x+.15f,top-bottom,bounds.size.z+.15f),CampaignAssets.Material("VillageFoundation",new Color(.3f,.29f,.23f)));
                        found=true;break;
                    }
                    if(found)break;
                }
                if(!found)throw new Exception("Não foi encontrado apoio seguro para "+house.name);
            }
            Physics.SyncTransforms();CampaignSetup.ConfigureWorld(parent);
        }
        public static void RebuildNavigation()
        {
            var player=Object.FindAnyObjectByType<AdventurePlayerMotor>();bool active=player.gameObject.activeSelf;player.gameObject.SetActive(false);
            try
            {
                foreach(var surface in Object.FindObjectsByType<Unity.AI.Navigation.NavMeshSurface>())
                {
                    var previous=surface.navMeshData;string path=AssetDatabase.GetAssetPath(previous);surface.collectObjects=Unity.AI.Navigation.CollectObjects.All;surface.BuildNavMesh();
                    var built=surface.navMeshData;
                    if(previous && !string.IsNullOrEmpty(path)){surface.RemoveData();EditorUtility.CopySerialized(built,previous);surface.navMeshData=previous;surface.AddData();EditorUtility.SetDirty(previous);if(!AssetDatabase.Contains(built))Object.DestroyImmediate(built);}
                    EditorUtility.SetDirty(surface);
                }
            }
            finally{player.gameObject.SetActive(active);}
        }
    }
}
