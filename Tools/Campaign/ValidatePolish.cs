using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using HoAndTheBells.World;
using HoAndTheBells.Party;
using HoAndTheBells.Player;
using HoAndTheBells.NPC;
public static class ValidatePolish
{
 private static int phase;private static float at;private static List<string> checks=new List<string>();private static bool landed;
 private static PartyController p;private static TutorialMentor mentor;private static PlayerSlingshotController sling;
 private static void Check(bool ok,string note){if(!ok)throw new Exception(note);checks.Add("PASS "+note);}
 private static void Next(int value){phase=value;at=Time.realtimeSinceStartup;}
 public static void Begin(){if(!CampaignStore.Root.Contains("PolishValidation"))throw new Exception("perfil não isolado");phase=0;at=Time.realtimeSinceStartup;EditorApplication.update+=Tick;}
 private static void Tick()
 {
  try{
   if(Time.realtimeSinceStartup-at>50)throw new Exception("timeout etapa "+phase);
   p=PartyController.Instance;var chapter=CampaignScene.Instance;if(!p || !chapter || !chapter.Ready || chapter.Sequencing)return;
   var input=p.GetComponent<AdventurePlayerInput>();var motor=p.GetComponent<AdventurePlayerMotor>();
   switch(phase)
   {
    case 0:
     if(p.Busy)return;
     var safe=UnityEngine.Object.FindAnyObjectByType<SafeRecruitmentZone>();motor.ResetToPose(safe.console.position+Vector3.back*2,Quaternion.identity);motor.Simulate(Vector2.zero,false,false,.1f);safe.Open();Check(safe.IsOpen,"quadro abre na vila");var menu=safe.GetComponent<RecruitmentMenu>();
     Check(menu.Assign(2,"brasa") && menu.Assign(3,"cosmo"),"cartazes preenchem quatro espaços");Check(menu.Assign(0,"ho") && menu.Draft[1]=="grao","cartazes trocam ordem sem duplicar");Check(!menu.Assign(0,"neve"),"irmãos não são substituídos");Check(!menu.Reserve("ho"),"irmãos não saem para reservas");Check(menu.Reserve("cosmo"),"opcional retorna às reservas");Check(menu.Confirm() && PartySession.Team.Length==3 && PartySession.Team[0]=="ho","confirmar aplica composição e ordem");
     safe.Open();menu.Assign(2,"cosmo");safe.Close();Check(PartySession.Team[2]=="brasa","voltar descarta alterações");
     CampaignStore.Data.tutorial=9;CampaignStore.Data.events.Remove("tutorial-slingshot");mentor=TutorialMentor.Instance;Check(mentor.trainingSlingshot && mentor.slingStart,"lição adicional mantém referências autoradas");
     Check(!mentor.Record("book"),"livro não ignora lição de estilingue pendente");p.RequestSwitch(1);Next(1);break;
    case 1:
     if(p.Busy)return;
     if(!p.ActiveCharacter.needle){p.RequestSwitch(Array.IndexOf(PartySession.Team,"grao"));return;}
     motor.ResetToPose(mentor.slingStart.position,mentor.slingStart.rotation);motor.Simulate(Vector2.zero,false,false,.1f);
     var agent=mentor.GetComponent<UnityEngine.AI.NavMeshAgent>();agent.Warp(mentor.slingStation.position);
     var dialogue=UnityEngine.Object.FindAnyObjectByType<CatDialogueController>();if(!dialogue.HasConversation)dialogue.Begin(mentor.GetComponent<CatDialogueActor>());dialogue.Skip();Next(2);break;
    case 2:
     if(p.Busy)return;
     sling=p.GetComponent<PlayerSlingshotController>();var site=mentor.trainingSlingshot;
     Camera.main.transform.LookAt(site.interaction.position);Physics.SyncTransforms();
     Check(sling.TryBegin(site),"Grão inicia no estilingue mirando na corda");sling.Landed+=OnLanded;Next(3);break;
    case 3:
     if(sling.Phase!=PlayerSlingshotController.Stage.Selecting)return;
     Check(!CampaignStore.HasEvent("tutorial-slingshot"),"preparação não conclui tutorial");
     Check(SlingshotTrajectory.Ground(new Vector3(58,30,16),80,p.transform,out var ground),"destino tem chão");
     Check(sling.TryLaunch(ground.point),"trajetória da lição é válida");Next(4);break;
    case 4:
     if(sling.Active)return;
     Check(landed,"pouso bem-sucedido emite evento após retorno");Check(CampaignStore.HasEvent("tutorial-slingshot"),"pouso registra lição sem mudar índice antigo");Check(CampaignStore.Data.tutorial==9,"índice do livro permanece nove");
     sling.Landed-=OnLanded;Finish(null);break;
   }
  }catch(Exception e){Finish(e.ToString());}
 }
 private static void OnLanded(SlingshotSite site){landed=true;}
 private static void Finish(string error){EditorApplication.update-=Tick;File.WriteAllText("Temp/PolishValidation/results.txt",string.Join("\n",checks)+"\n"+(error==null?"PASSED":"FAILED "+error));Debug.Log(error==null?"Polish checks passed":"Polish checks: "+error);}
}
