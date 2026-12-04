using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using HoAndTheBells.World;
using HoAndTheBells.NPC;
using HoAndTheBells.Party;
using HoAndTheBells.Player;
public static class ValidateBaltazarUi
{
 static int phase;static float at;static CatDialogueController d;static System.Collections.Generic.List<string> checks=new System.Collections.Generic.List<string>();
 static void Check(bool ok,string text){if(!ok)throw new Exception(text);checks.Add("PASS "+text);}
 public static void Begin(){if(!CampaignStore.Root.Contains("BaltazarValidation"))throw new Exception("temporary profile required");at=Time.realtimeSinceStartup;EditorApplication.update+=Tick;}
 static void Tick()
 {
  try
  {
   if(Time.realtimeSinceStartup-at>20)throw new Exception("timeout "+phase);var c=CampaignScene.Instance;var p=PartyController.Instance;if(!c || !c.Ready || c.Sequencing || !p)return;
   var r=UnityEngine.Object.FindAnyObjectByType<BaltazarResident>();if(!r || !r.resident.activeInHierarchy)return;var actor=r.resident.GetComponent<CatDialogueActor>();
   switch(phase)
   {
    case 0:
     Check(GameObject.Find("Name - Baltazar")!=null,"etiqueta registra morador inicialmente inativo");
     var point=actor.transform.position+actor.transform.forward*2.3f;if(!SlingshotTrajectory.Ground(point+Vector3.up*3,8,p.transform,out var floor))throw new Exception("floor");
     p.GetComponent<AdventurePlayerMotor>().ResetToPose(floor.point-Vector3.up*.16f,Quaternion.LookRotation(Vector3.ProjectOnPlane(actor.transform.position-floor.point,Vector3.up)));phase=1;at=Time.realtimeSinceStartup;break;
    case 1:
     if(Time.realtimeSinceStartup-at<.6f)return;d=UnityEngine.Object.FindAnyObjectByType<CatDialogueController>();Check(d.Begin(actor),"conversa disponível após carregar save concluído");Check(d.View.BubbleVisible && d.View.CurrentText.Contains("Baltazar"),"fala de apresentação está visível");phase=2;at=Time.realtimeSinceStartup;break;
    case 2:
     if(Time.realtimeSinceStartup-at<.7f)return;ScreenCapture.CaptureScreenshot("Screenshots/Baltazar/dialogue.png");phase=3;at=Time.realtimeSinceStartup;break;
    case 3:
     if(Time.realtimeSinceStartup-at<.3f)return;d.Advance();Check(d.View.CurrentText.Contains("guizos"),"avanço mantém conversa e identidade");d.Skip();Finish(null);break;
   }
  }catch(Exception e){Finish(e.ToString());}
 }
 static void Finish(string error){EditorApplication.update-=Tick;File.WriteAllText("Temp/BaltazarValidation/ui.txt",string.Join("\n",checks)+"\n"+(error==null?"PASSED":"FAILED "+error));}
}
