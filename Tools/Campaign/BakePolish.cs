using System;
using System.IO;
using HoAndTheBells.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class BakePolish
{
 static int index;static bool started;static string[] scenes={IslandTravel.BaseScene,IslandTravel.LevelOneScene,IslandTravel.LevelTwoScene,IslandTravel.TempleScene};
 public static void Begin(){index=0;started=false;EditorApplication.update+=Tick;}
 static void Tick()
 {
  if(StaticOcclusionCulling.isRunning)return;
  if(started){EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());index++;started=false;}
  if(index==scenes.Length){EditorApplication.update-=Tick;AssetDatabase.SaveAssets();EditorSceneManager.OpenScene(IslandTravel.BaseScene);File.WriteAllText("Temp/PolishValidation/occlusion.txt","BaseIsland, IslandOne, IslandTwo, Temple: completed");return;}
  EditorSceneManager.OpenScene(scenes[index]);HoAndTheBells.Editor.PresentationEnvironment.Culling();started=true;StaticOcclusionCulling.Compute();
 }
}
