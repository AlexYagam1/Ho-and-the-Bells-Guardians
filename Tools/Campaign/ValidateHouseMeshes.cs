using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;
public static class ValidateHouseMeshes
{
 public static object Run()
 {
  var rows=new List<string>();int gaps=0;
  var village=GameObject.Find("Elevated Village").transform;var campaign=GameObject.Find("Campanha · Vila").transform;
  for(int h=0;h<10;h++)
  {
   var house=h<6?village.Find("House0"+(h+1)):campaign.Find("Casa adicional "+(h-5));
   if(house.GetComponentsInChildren<BoxCollider>().Length!=0)throw new Exception("Box envelope "+house.name);
   var filters=house.GetComponentsInChildren<MeshFilter>();bool wall=false,roof=false;
   foreach(var filter in filters)
   {
    var collider=filter.GetComponent<MeshCollider>();if(!collider || collider.convex || collider.sharedMesh!=filter.sharedMesh)throw new Exception("Mesh collider mismatch "+house.name);
    var mesh=filter.sharedMesh;var vertices=mesh.vertices;var indices=mesh.triangles;var bounds=collider.bounds;
    for(int i=0;i<indices.Length;i+=3)
    {
     var a=filter.transform.TransformPoint(vertices[indices[i]]);var b=filter.transform.TransformPoint(vertices[indices[i+1]]);var c=filter.transform.TransformPoint(vertices[indices[i+2]]);
     var normal=Vector3.Cross(b-a,c-a);if(normal.sqrMagnitude<.0001f)continue;normal.Normalize();var center=(a+b+c)/3;
     bool testWall=!wall && Mathf.Abs(normal.y)<.2f && center.y>bounds.min.y+.4f;
     bool testRoof=!roof && normal.y>.2f && center.y>bounds.center.y;
     if(!testWall && !testRoof)continue;
     if(collider.Raycast(new Ray(center+normal*.2f,-normal),out var hit,.4f)){if(testWall)wall=true;if(testRoof)roof=true;}
     if(wall && roof)break;
    }
    var ray=new Ray(new Vector3(bounds.min.x-.5f,bounds.max.y-.04f,bounds.min.z+.05f),Vector3.right);
    if(bounds.IntersectRay(ray) && !collider.Raycast(ray,out _,bounds.size.x+1))gaps++;
   }
   if(!wall || !roof)throw new Exception("Wall/roof ray failed "+house.name+" "+wall+" "+roof);
   rows.Add("PASS "+house.name+": exact meshes, wall and roof rays, no box envelope");
  }
  if(gaps==0)throw new Exception("No empty corner detected");rows.Add("PASS empty mesh corners remain free: "+gaps);
  if(village.Cast<Transform>().Any(t=>t.name.StartsWith("House Collision")))throw new Exception("Old original envelope remains");
  var supports=campaign.Find("Apoios das casas");if(supports && supports.Cast<Transform>().Any(t=>t.name.StartsWith("Colisão da casa")))throw new Exception("Old extra envelope remains");
  rows.Add("PASS old separate envelopes removed; actual foundations retained");
  File.WriteAllLines("Temp/GuidedTutorial/house-results.txt",rows);return rows.ToArray();
 }
}
