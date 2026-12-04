using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using HoAndTheBells.World;
public static class WatchImpactSequences
{
 static bool ending,started,captured;static float began,at;
 public static void Emerald(){ending=false;started=false;captured=false;at=Time.realtimeSinceStartup;if(!UnityEngine.Object.FindAnyObjectByType<GemPickup>().Collect())throw new Exception("gem already owned");EditorApplication.update+=Tick;}
 public static void Ending(){ending=true;started=false;captured=false;at=Time.realtimeSinceStartup;CampaignStore.Data.finished=false;CampaignStore.Data.events.Remove("ending");CampaignStore.Mark("boss-defeated");IslandTravel.Load(IslandTravel.BaseScene);EditorApplication.update+=Tick;}
 static void Tick()
 {
  var c=CampaignScene.Instance;if(!c || !c.Ready)return;
  if(!started){if(!c.Sequencing)return;if(ending && UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=IslandTravel.BaseScene)return;started=true;began=Time.realtimeSinceStartup;}
  if(!captured && c.Sequencing && Time.realtimeSinceStartup-began>6){captured=true;ScreenCapture.CaptureScreenshot("Screenshots/Impact/"+(ending?"ending-watched":"emerald-watched")+".png");}
  if(c.Sequencing)return;
  float seconds=Time.realtimeSinceStartup-began;string name=ending?"ending":"emerald";bool good=seconds>=(ending?59:17) && CampaignStore.HasEvent(name);
  EditorApplication.update-=Tick;File.WriteAllText("Temp/ImpactValidation/"+name+"-watched.txt",(good?"PASSED":"FAILED")+" watched without skipping: "+seconds+" seconds");
 }
}
