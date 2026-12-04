using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using HoAndTheBells.World;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
public static class ValidatePolishGeometry
{
 public static object Run()
 {
  var checks=new List<string>();int islands=0;
  foreach(var path in new[]{IslandTravel.BaseScene,IslandTravel.LevelOneScene,IslandTravel.LevelTwoScene,IslandTravel.TempleScene})
  {
   EditorSceneManager.OpenScene(path);
   foreach(var f in UnityEngine.Object.FindObjectsByType<MeshFilter>().Where(f=>AssetDatabase.GetAssetPath(f.sharedMesh).EndsWith("BonusIsland.fbx")))
   {
    var mesh=f.sharedMesh;var vertices=mesh.vertices.Select(f.transform.TransformPoint).ToArray();var bounds=f.GetComponent<Renderer>().bounds;var tris=mesh.triangles;float volume=0;int inward=0,sides=0;
    for(int i=0;i<tris.Length;i+=3){var a=vertices[tris[i]];var b=vertices[tris[i+1]];var c=vertices[tris[i+2]];var normal=Vector3.Cross(b-a,c-a);volume+=Vector3.Dot(a,Vector3.Cross(b,c))/6;if(Mathf.Abs(normal.normalized.y)<.95f){sides++;var radial=(a+b+c)/3-bounds.center;radial.y=0;if(Vector3.Dot(normal,radial)<-.001f)inward++;}}
    if(inward>0 || volume<=0)throw new Exception(path+" "+f.name+" inverted sides="+inward+" volume="+volume);checks.Add("PASS "+path+" "+f.name+" outward sides="+sides+" positive volume="+volume);islands++;
   }
   var zone=UnityEngine.Object.FindAnyObjectByType<HoAndTheBells.Party.SafeRecruitmentZone>();if(zone && (!zone.boundary || !zone.boundary.wall || zone.boundary.wall.GetComponent<Collider>()))throw new Exception("boundary collider/missing");
   checks.Add("PASS visual safe boundary without collider: "+path);
   foreach(var gem in UnityEngine.Object.FindObjectsByType<GemPickup>())if(!gem.GetComponentsInChildren<MeshCollider>().Any(c=>c.name=="Pedestal"))throw new Exception("pedestal collider");
  }
  EditorSceneManager.OpenScene(IslandTravel.BaseScene);File.WriteAllText("Temp/PolishValidation/geometry-results.txt",string.Join("\n",checks)+"\nPASSED");return new{islands,checks=checks.Count};
 }
}
