using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using HoAndTheBells.World;
public static class PrepareCapture
{
 public static string Run()
 {
  var folder=Path.GetFullPath("Temp/GameplayCapture/Profile");Directory.CreateDirectory(folder);
  SessionState.SetString("Campaign.TestRoot",folder);
  var data=new CampaignStore.SaveData{tutorial=10,team=new[]{"grao","ho","brasa","orion"},coins=12};
  data.events.AddRange(new[]{"opening","departure","tutorial-sling","vista:"+IslandTravel.LevelOneScene,"vista:"+IslandTravel.LevelTwoScene});
  data.gems.AddRange(new[]{"ruby","sapphire"});
  File.WriteAllText(Path.Combine(folder,"campaign-auto.json"),JsonUtility.ToJson(data,true));
  var real=Application.persistentDataPath;
  if(Directory.Exists(real))File.WriteAllText("Temp/GameplayCapture/real-save-baseline.json",JsonUtility.ToJson(new Baseline{paths=Directory.GetFiles(real,"*.json*",SearchOption.AllDirectories).Select(p=>p+"|"+Convert.ToBase64String(System.Security.Cryptography.SHA256.Create().ComputeHash(File.ReadAllBytes(p)))).ToArray()},true));
  var window=EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView"));window.Focus();window.maximized=true;
  return folder+" real saves="+real;
 }
 [Serializable] public class Baseline {public string[] paths;}
}
