using System;
using System.Linq;
using System.IO;
using System.Reflection;
using System.Collections;
using System.Collections.Generic;
using HoAndTheBells.World;
using HoAndTheBells.Player;
using HoAndTheBells.Party;
using HoAndTheBells.Combat;
using HoAndTheBells.NPC;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;
public sealed class ValidateGuidedTutorial
{
 private int phase,events;private float at,start;private TutorialMentor mentor;private PartyController party;private AdventurePlayerMotor motor;private CatDialogueController dialogue;private string before;private readonly List<string> checks=new List<string>();
 public static void Begin()
 {
  if(!Application.isPlaying || CampaignStore.Root!=Path.GetFullPath("Temp/GuidedTutorial/Profile"))throw new Exception("Explicit temporary profile required");
  var t=new ValidateGuidedTutorial();CampaignStore.NewGame();CampaignStore.Data.tutorial=5;CampaignStore.Mark("opening");CampaignStore.Mark("departure");CampaignStore.Save(false);PartySession.ReloadProfile();IslandTravel.Load(IslandTravel.BaseScene);t.at=t.start=Time.realtimeSinceStartup;EditorApplication.update+=t.Tick;
 }
 private void Check(bool c,string text){if(!c)throw new Exception(text);checks.Add(text);}
 private void Next(int p){phase=p;at=Time.realtimeSinceStartup;}
 private bool Quiet=>!party.Busy && !dialogue.HasConversation;
 private void Place(Vector3 ground)
 {
  motor.ResetToPose(ground-Vector3.up*.16f,Quaternion.Euler(0,180,0));motor.Simulate(Vector2.zero,false,false,.1f);party.GetComponent<AdventurePlayerInput>().SetControlEnabled(false);
 }
 private void Explain(int step)
 {
  Place(mentor.playerStarts[step].position);mentor.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(mentor.stations[step].position);
  if(dialogue.ActiveActor==mentor.GetComponent<CatDialogueActor>())dialogue.Skip();
  else{if(dialogue.HasConversation)dialogue.Abort();if(!dialogue.Begin(mentor.GetComponent<CatDialogueActor>()))throw new Exception("Cannot explain step "+step);dialogue.Skip();}
 }
 private void Tick()
 {
  try
  {
   if(Time.realtimeSinceStartup-start>150)throw new Exception("timeout "+phase);
   switch(phase)
   {
    case 0:
     mentor=TutorialMentor.Instance;party=PartyController.Instance;if(!mentor || !party || !CampaignScene.Instance.Ready || CampaignScene.Instance.Sequencing || Time.realtimeSinceStartup-at<3)return;
     motor=party.GetComponent<AdventurePlayerMotor>();dialogue=Object.FindAnyObjectByType<CatDialogueController>();
     if(!mentor.InPracticeArea)return;
     Check(mentor.Step==5,"save retoma etapa de troca");Check(Vector3.Distance(party.transform.position,mentor.playerStarts[5].position)<1,"jogador retorna à estação pendente");
     Check(mentor.GetComponent<CatDialogueActor>().Personality.DisplayName=="Mestre Linho","mentor com personalidade própria e nome editável");
     Explain(5);Check(mentor.ExplainedStep==5,"mentor explica a etapa restaurada");Next(1);break;
    case 1:
     if(!Quiet)return;
     Check(dialogue.Begin(mentor.GetComponent<CatDialogueActor>()),"explicação pode repetir");dialogue.Skip();Check(mentor.Step==5,"repetir fala não avança o exercício");Next(2);break;
    case 2:
     if(!Quiet)return;
     Check(!mentor.Record("jump"),"ação fora da etapa é rejeitada");
     var pose=party.transform.position;Place(mentor.playerStarts[0].position);Check(!mentor.Record("switch"),"ação fora da estação é rejeitada");Place(mentor.playerStarts[5].position);
     before=PartySession.ActiveId;int slot=Array.IndexOf(PartySession.Team,before);Check(!party.RequestSwitch(slot),"troca para o integrante atual é bloqueada");Check(mentor.Step==5,"troca bloqueada não avança");
     party.SwitchCompleted+=(a,b)=>events++;
     var id=PartySession.Team.First(x=>x!=before);var routine=(IEnumerator)typeof(PartyController).GetMethod("Switch",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(party,new object[]{id,false});party.StartCoroutine(routine);Next(3);break;
    case 3:
     if(!Quiet || Time.realtimeSinceStartup-at<.8f)return;Check(events==0 && mentor.Step==5,"transferência automática não conta como troca manual");
     Check(party.RequestSwitch(Array.IndexOf(PartySession.Team,before)),"troca manual entre irmãos iniciada");Next(4);break;
    case 4:
     if(!Quiet)return;Check(events==1,"troca concluída emite um evento após o fade");Check(mentor.Step==6,"troca real desbloqueia a etapa seguinte");
     Explain(6);Next(5);break;
    case 5:
     if(!Quiet)return;
     var fighter=party.GetComponent<CatFighter>();party.GetComponent<PlayerCombatController>().enabled=false;
     Place(mentor.dummy.transform.position+Vector3.forward*1.2f-Vector3.up*.8f);
     Check(fighter.TryAttack(mentor.dummy),"golpe de prática real iniciado");for(int i=0;i<100 && fighter.Busy;i++)fighter.Simulate(.02f);
     Check(mentor.Step==7,"golpe no boneco conclui exercício");
     if(party.ActiveCharacter.needle){Check(party.RequestSwitch(Array.IndexOf(PartySession.Team,"ho")),"Ho selecionado para lição de lã");Next(6);}else Next(6);break;
    case 6:
     if(!Quiet)return;Explain(7);Next(7);break;
    case 7:
     if(!Quiet)return;
     Check(mentor.rail.Distance==0,"trilho reiniciado ao entrar na prática");
     var origin=mentor.rail.transform.position+Vector3.forward*6;if(!SlingshotTrajectory.Ground(origin+Vector3.up*20,40,party.transform,out var h))throw new Exception("floor");Place(h.point);
     var brain=Camera.main.GetComponent<Unity.Cinemachine.CinemachineBrain>();brain.enabled=false;Camera.main.transform.position=party.GetComponent<AdventurePlayerLook>().EyeTarget.position;Camera.main.transform.LookAt(mentor.rail.AimPoint);
     var yarn=party.GetComponent<YarnAbility>();yarn.Tick(true,false,2.1f);Check(yarn.Target==mentor.rail && yarn.Ready,"lã identifica prendedor pelo lado correto");yarn.Tick(false,true,.02f);Check(mentor.Step==7,"disparar sem mover não conclui puxada");Next(8);break;
    case 8:
     var y=party.GetComponent<YarnAbility>();if(y.Pulling)y.Tick(false,false,.03f);
     if(mentor.Step<8){if(Time.realtimeSinceStartup-at>6)throw new Exception("pull did not move "+mentor.rail.Distance);return;}
     y.Cancel();Camera.main.GetComponent<Unity.Cinemachine.CinemachineBrain>().enabled=true;Check(mentor.rail.Distance>=.25f,"puxada exige deslocamento real no trilho");Explain(8);Next(9);break;
    case 9:
     if(!Quiet)return;Place(mentor.playerStarts[8].position);
     var flight=party.GetComponent<YarnAnchorFlight>();Check(flight.Launch(mentor.anchor),"impulso para patamar iniciado");Check(mentor.Step==8,"lançar não conclui etapa da âncora");Next(10);break;
    case 10:
     if(party.GetComponent<YarnAnchorFlight>().Active)return;Check(mentor.Step==9,"pouso válido conclui impulso");Explain(9);Next(11);break;
    case 11:
     if(!Quiet)return;var book=Object.FindAnyObjectByType<CampaignBook>();Place(mentor.playerStarts[9].position);book.Open();Check(book.IsOpen && mentor.Step==10,"livro conclui tutorial na vila");Check(Object.FindAnyObjectByType<RubyNpcReward>().Pending,"rubi disponível após tutorial");book.TryClose();
     Check(!Object.FindObjectsByType<UnityEngine.UI.Text>().Any(t=>t.name=="" && t.text.Contains("Olhe com o mouse")),"instruções antigas não aparecem no topo");Finish(null);break;
   }
  }catch(Exception e){Finish(e.ToString());}
 }
 private void Finish(string error)
 {
  EditorApplication.update-=Tick;if(party)party.GetComponent<PlayerCombatController>().enabled=true;if(Camera.main)Camera.main.GetComponent<Unity.Cinemachine.CinemachineBrain>().enabled=true;
  File.WriteAllText("Temp/GuidedTutorial/focused-results.txt",string.Join("\n",checks.Select(s=>"PASS "+s))+"\n"+(error==null?"PASSED":"FAILED phase "+phase+"\n"+error));Debug.Log(error==null?"Guided tutorial focused checks passed":"Guided tutorial check stopped: "+error);
 }
}
