using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace HoAndTheBells.Editor
{
    public static class VillagePlacement
    {
        public static Vector3 Square => BaseIslandSetup.Ground(0, -80);
        private static readonly Vector2[] sites = {
            new Vector2(-44,-78), new Vector2(-25,-79), new Vector2(31,-61),
            new Vector2(49,-58), new Vector2(39,-38), new Vector2(-47,-58) };

        public static bool OnHilltop(float x, float z) =>
            (x >= -67 && x <= -18 && z >= -89 && z <= -36) ||
            (x >= 22 && x <= 60 && z >= -71 && z <= -26);

        public static bool ClearOfRamp(Bounds bounds) =>
            bounds.max.x <= -8 || bounds.min.x >= 8 || bounds.max.z <= -82 || bounds.min.z >= -20;

        public static Bounds HouseBounds(GameObject house)
        {
            var renderers = house.GetComponentsInChildren<Renderer>();
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            return bounds;
        }

        public static bool Supported(Bounds bounds, out float low, out float high)
        {
            low = float.PositiveInfinity; high = float.NegativeInfinity;
            bounds.Expand(new Vector3(1, 0, 1));
            if (!ClearOfRamp(bounds)) return false;
            for (int x = 0; x < 3; x++) for (int z = 0; z < 3; z++)
            {
                float px = Mathf.Lerp(bounds.min.x, bounds.max.x, x * .5f);
                float pz = Mathf.Lerp(bounds.min.z, bounds.max.z, z * .5f);
                if (!OnHilltop(px,pz) || !BaseIslandSetup.Ray(px,pz,out var hit) || hit.normal.y < .9f || hit.point.y < 8) return false;
                low = Mathf.Min(low,hit.point.y); high = Mathf.Max(high,hit.point.y);
            }
            return high - low <= 2;
        }

        public static void Arrange(Transform village)
        {
            Undo.RegisterFullObjectHierarchyUndo(village.gameObject,"Move village to hilltop");
            var collisions = village.GetComponentsInChildren<BoxCollider>().Where(c=>c.name.StartsWith("House Collision"))
                .OrderBy(c=>c.transform.GetSiblingIndex()).ToArray();
            if (collisions.Length != 6) throw new InvalidOperationException("Expected six house collision envelopes");
            var placed = new List<Bounds>();
            var offsets = (from x in Enumerable.Range(-5,11) from z in Enumerable.Range(-5,11)
                orderby x*x+z*z select new Vector2(x*2,z*2)).ToArray();
            for (int i = 0; i < sites.Length; i++)
            {
                var house = village.Find("House0"+(i+1)).gameObject;
                var source = AssetDatabase.LoadAssetAtPath<GameObject>(BaseIslandImport.Art+"/House0"+(i+1)+".fbx");
                bool found = false;
                foreach (var offset in offsets)
                {
                    var at = sites[i] + offset;
                    if (!BaseIslandSetup.Ray(at.x,at.y,out var hit)) continue;
                    house.transform.position = hit.point;
                    var facing = Square - hit.point; facing.y = 0;
                    house.transform.rotation = Quaternion.LookRotation(facing)*source.transform.rotation;
                    var bounds = HouseBounds(house);
                    if (!Supported(bounds,out var low,out var high)) continue;
                    var separation = bounds; separation.Expand(new Vector3(2,0,2));
                    if (placed.Any(p=>OverlapXZ(separation,p))) continue;
                    house.transform.position += Vector3.up*(high+.03f-bounds.min.y);
                    bounds = HouseBounds(house);
                    var box = collisions[i]; box.name = "House Collision "+(i+1);
                    box.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity); box.transform.localScale=Vector3.one;
                    box.center=bounds.center;box.size=bounds.size;
                    var foundation=village.Find("Stone Foundation "+(i+1));
                    float bottom=low-.25f,top=bounds.min.y;
                    foundation.SetPositionAndRotation(new Vector3(bounds.center.x,(bottom+top)*.5f,bounds.center.z),Quaternion.identity);
                    foundation.localScale=new Vector3(bounds.size.x+.2f,top-bottom,bounds.size.z+.2f);
                    var footprint=bounds; footprint.Expand(new Vector3(1,0,1));placed.Add(footprint);
                    found=true;break;
                }
                if (!found) throw new InvalidOperationException("No supported hilltop position for "+house.name);
            }
            Physics.SyncTransforms();
        }
        private static bool OverlapXZ(Bounds a,Bounds b) =>
            a.min.x<b.max.x && a.max.x>b.min.x && a.min.z<b.max.z && a.max.z>b.min.z;
    }
}
