using System;
using HoAndTheBells.World;
using HoAndTheBells.Party;
using HoAndTheBells.Player;
using UnityEngine;
using UnityEditor;
public static class CampaignBookShot
{
 private static int phase;private static float at;
 public static void Begin(){phase=0;EditorApplication.update+=Tick;}
 private static void Tick()
 {
  var chapter=CampaignScene.Instance;var party=PartyController.Instance;if(!chapter || !chapter.Ready || !party || chapter.Sequencing)return;
  if(phase==0)
  {
   if(party.Busy)return;var book=UnityEngine.Object.FindAnyObjectByType<CampaignBook>();var m=party.GetComponent<AdventurePlayerMotor>();var from=book.transform.position+Vector3.back*1.4f;
   if(!SlingshotTrajectory.Ground(from+Vector3.up*8,20,party.transform,out var hit))throw new Exception("floor");m.ResetToPose(hit.point-Vector3.up*.16f,Quaternion.identity);m.Simulate(Vector2.zero,false,false,.1f);book.Open();at=Time.time;phase=1;return;
  }
  if(Time.time-at<1f)return;ScreenCapture.CaptureScreenshot("Screenshots/Campaign/book-village-4x3-settled.png");EditorApplication.update-=Tick;
 }
}
