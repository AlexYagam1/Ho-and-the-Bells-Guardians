using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using HoAndTheBells.World;
public static class PolishShots
{
 static void Shot(string path,string name,Vector3 position,Vector3 target)
 {
  EditorSceneManager.OpenScene(path);var go=new GameObject("QA camera");var camera=go.AddComponent<Camera>();camera.fieldOfView=55;go.transform.position=position;go.transform.LookAt(target);
  var rt=new RenderTexture(1280,720,24);camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1280,720),0,0);tex.Apply();File.WriteAllBytes("Screenshots/Polish/"+name+".png",tex.EncodeToPNG());RenderTexture.active=null;camera.targetTexture=null;Object.DestroyImmediate(tex);Object.DestroyImmediate(rt);Object.DestroyImmediate(go);
 }
 public static void Run(){Shot(IslandTravel.LevelOneScene,"bonus-sides",new Vector3(-75,22,-28),new Vector3(-97,20,-5));Shot(IslandTravel.LevelTwoScene,"ruins-sides",new Vector3(60,15,-30),new Vector3(0,-2,0));EditorSceneManager.OpenScene(IslandTravel.BaseScene);}
}
