using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using HoAndTheBells.World;
using HoAndTheBells.Party;
using HoAndTheBells.Player;
using HoAndTheBells.NPC;
public static class ValidatePolishTravel
{
 static int phase;static float at;static List<string> checks=new List<string>();
 static void Check(bool good,string name){if(!good)throw new Exception(name);checks.Add("PASS "+name);}
 static void Next(int n){phase=n;at=Time.realtimeSinceStartup;}
 public static void Begin(){if(!CampaignStore.Root.Contains("PolishValidation"))throw new Exception("isolated root");phase=0;at=Time.realtimeSinceStartup;EditorApplication.update+=Tick;}
 static void Tick()
 {
  try{
   if(Time.realtimeSinceStartup-at>30)throw new Exception("timeout "+phase);
   var chapter=CampaignScene.Instance;var p=PartyController.Instance;if(!chapter || !chapter.Ready || !p)return;
   switch(phase)
   {
    case 0:
     if(chapter.Sequencing || p.Busy)return;
     CampaignStore.Data.tutorial=0;var mentor=TutorialMentor.Instance;var motor=p.GetComponent<AdventurePlayerMotor>();motor.ResetToPose(mentor.playerStarts[0].position,mentor.playerStarts[0].rotation);motor.Simulate(Vector2.zero,false,false,.1f);mentor.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(mentor.stations[0].position);Next(1);break;
    case 1:
     var dialogue=UnityEngine.Object.FindAnyObjectByType<CatDialogueController>();if(!dialogue.HasConversation)return;dialogue.Skip();Next(2);break;
    case 2:
     if(p.Busy)return;Check(TutorialMentor.Instance.Record("move"),"ação reconhecida inicia transição de lição");Next(3);break;
    case 3:
     var d=UnityEngine.Object.FindAnyObjectByType<CatDialogueController>();if(!d.HasConversation)return;Check(TutorialMentor.Instance.Step==1,"mentor inicia próxima conversa sem E");d.Skip();CampaignStore.Data.tutorial=10;CampaignStore.Mark("opening");CampaignStore.Data.events.Remove("vista:"+IslandTravel.LevelOneScene);CampaignStore.Data.events.Remove("vista:"+IslandTravel.LevelTwoScene);CampaignStore.Save(false);Next(4);break;
    case 4:
     if(p.Busy)return;SceneManager.LoadScene(IslandTravel.LevelOneScene);Next(5);break;
    case 5:
     if(!chapter.Sequencing)return;Check(true,"primeira visita aos mecanismos inicia panorâmica");chapter.SkipCurrent();Next(6);break;
    case 6:
     if(chapter.Sequencing)return;Check(CampaignStore.HasEvent("vista:"+IslandTravel.LevelOneScene),"panorâmica pulada persiste no save");Check(!p.GetComponent<AdventurePlayerInput>().CampaignActive,"panorâmica restaura input");SceneManager.LoadScene(IslandTravel.LevelOneScene);Next(7);break;
    case 7:
     if(Time.realtimeSinceStartup-at<2)return;Check(!chapter.Sequencing,"revisita não repete panorâmica");SceneManager.LoadScene(IslandTravel.LevelTwoScene);Next(8);break;
    case 8:
     if(!chapter.Sequencing)return;Check(true,"Ruínas possuem panorâmica própria");chapter.SkipCurrent();Next(9);break;
    case 9:
     if(chapter.Sequencing)return;Check(CampaignStore.HasEvent("vista:"+IslandTravel.LevelTwoScene),"Ruínas registram apresentação uma vez");CampaignStore.Data.events.Remove("boss-intro");SceneManager.LoadScene(IslandTravel.TempleScene);Next(10);break;
    case 10:
     if(!chapter.Sequencing || Time.realtimeSinceStartup-at<8)return;
     Check(chapter.stage.GetComponentsInChildren<CatAppearance>().Any(a=>a.name=="Desfiador"),"chefe tem ator visual próprio na apresentação");ScreenCapture.CaptureScreenshot("Screenshots/Polish/boss-intro.png");chapter.SkipCurrent();Next(11);break;
    case 11:
     if(chapter.Sequencing)return;Check(CampaignStore.HasEvent("boss-intro"),"introdução do chefe mantém evento único");Finish(null);break;
   }
  }catch(Exception e){Finish(e.ToString());}
 }
 static void Finish(string error){EditorApplication.update-=Tick;File.WriteAllText("Temp/PolishValidation/travel-results.txt",string.Join("\n",checks)+"\n"+(error==null?"PASSED":"FAILED "+error));}
}
