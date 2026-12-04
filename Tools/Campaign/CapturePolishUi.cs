using System.IO;
using UnityEngine;
public static class CapturePolishUi
{
 static void Shot(string name,int width,int height)
 {
  var c=Camera.main;float aspect=c.aspect;c.aspect=(float)width/height;var rt=new RenderTexture(width,height,24);c.targetTexture=rt;c.Render();RenderTexture.active=rt;var tex=new Texture2D(width,height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,width,height),0,0);tex.Apply();File.WriteAllBytes("Screenshots/Polish/"+name+".png",tex.EncodeToPNG());RenderTexture.active=null;c.targetTexture=null;c.aspect=aspect;Object.Destroy(rt);Object.Destroy(tex);
 }
 public static void Board(){Shot("board-final-4x3",1280,960);Shot("board-final-16x9",1280,720);}
 public static void Boss(){Shot("boss-cinematic",1280,720);}
 public static void Book(){Shot("book-scaled",1280,960);}
}
