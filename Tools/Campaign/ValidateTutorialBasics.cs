using System;
using System.IO;
using System.Reflection;
using HoAndTheBells.World;
using HoAndTheBells.Player;
using HoAndTheBells.Party;
using HoAndTheBells.NPC;
using UnityEngine;
using UnityEditor;
public sealed class ValidateTutorialBasics
{
 private TutorialMentor t;private PartyController p;private AdventurePlayerMotor m;private AdventurePlayerInput input;private CatDialogueController d;private int phase;private float at,start;private readonly System.Collections.Generic.List<string> checks=new System.Collections.Generic.List<string>();
 public static void Begin(){if(CampaignStore.Root!=Path.GetFullPath("Temp/GuidedTutorial/Profile"))throw new Exception("Temporary profile required");var x=new ValidateTutorialBasics();CampaignStore.NewGame();CampaignStore.Mark("opening");CampaignStore.Save(false);PartySession.ReloadProfile();IslandTravel.Load(IslandTravel.BaseScene);x.start=x.at=Time.realtimeSinceStartup;EditorApplication.update+=x.Tick;}
 private void Check(bool v,string name){if(!v)throw new Exception(name);checks.Add(name);}
 private void Next(int n){phase=n;at=Time.realtimeSinceStartup;}
 private bool Quiet=>!p.Busy && !d.HasConversation;
 private void Explain(int step)
 {
  m.ResetToPose(t.playerStarts[step].position-Vector3.up*.16f,Quaternion.Euler(0,180,0));m.Simulate(Vector2.zero,false,false,.1f);t.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(t.stations[step].position);
  if(d.ActiveActor!=null)d.Abort();if(!d.Begin(t.GetComponent<CatDialogueActor>()))throw new Exception("explain "+step);d.Skip();
 }
 private void Observe()=>typeof(TutorialMentor).GetMethod("Update",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(t,null);
 private void Set(string name,object value)=>typeof(AdventurePlayerInput).GetProperty(name).GetSetMethod(true).Invoke(input,new[]{value});
 private void Tick()
 {
  try{
   if(Time.realtimeSinceStartup-start>90)throw new Exception("timeout "+phase);
   switch(phase){
    case 0:
     t=TutorialMentor.Instance;p=PartyController.Instance;if(!t || !p || !CampaignScene.Instance.Ready || !t.InPracticeArea || Time.realtimeSinceStartup-at<3)return;
     m=p.GetComponent<AdventurePlayerMotor>();input=p.GetComponent<AdventurePlayerInput>();d=UnityEngine.Object.FindAnyObjectByType<CatDialogueController>();Explain(0);Next(1);break;
    case 1:
     if(!Quiet)return;input.SetControlEnabled(true);Check(input.HasControl,"controle livre durante a prática");Set("Look",new Vector2(50,0));
     for(int i=0;i<40 && t.Step==0;i++){m.Simulate(Vector2.up,false,false,.02f);Observe();}Set("Look",Vector2.zero);Check(t.Step==1,"olhar e caminhada reais concluem primeira etapa");Explain(1);Next(2);break;
    case 2:
     if(!Quiet)return;input.SetControlEnabled(true);Set("Sprint",true);
     for(int i=0;i<40 && t.Step==1;i++){m.Simulate(Vector2.up,true,false,.02f);Observe();}Set("Sprint",false);Check(t.Step==2,"corrida real conclui segunda etapa");Explain(2);Next(3);break;
    case 3:
     if(!Quiet)return;input.SetControlEnabled(true);m.Simulate(Vector2.zero,false,true,.02f);Check(t.Step==3,"salto do motor conclui terceira etapa");Explain(3);Next(4);break;
    case 4:
     if(!Quiet)return;input.SetControlEnabled(true);m.Simulate(Vector2.zero,false,true,.02f);m.Simulate(Vector2.zero,false,true,.02f);Check(t.Step==4,"segundo salto no ar conclui pulo duplo");Explain(4);Next(5);break;
    case 5:
     if(!Quiet)return;input.SetControlEnabled(true);m.ResetToPose(t.playerStarts[4].position-Vector3.up*.16f,Quaternion.Euler(0,180,0));
     for(int i=0;i<30;i++)m.Simulate(Vector2.up,false,false,.02f);m.Simulate(Vector2.up,false,true,.02f);
     for(int i=0;i<100 && t.Step==4;i++){m.Simulate(Vector2.up,false,false,.02f);Observe();}
     Check(t.Step==5,"agarrar painel real conclui escalada");
     input.SetControlEnabled(false);m.ResetToPose(t.playerStarts[5].position-Vector3.up*.16f,Quaternion.identity);m.Simulate(Vector2.zero,false,false,.1f);p.GetComponent<PlayerSafeGround>().ResetHistory();p.GetComponent<CatHealth>().RestoreAll();
     m.ResetToPose(p.transform.position+Vector3.down*80,Quaternion.identity);Next(6);break;
    case 6:
     var recovery=p.GetComponent<PlayerVoidRecovery>();if(Time.realtimeSinceStartup-at<2 || recovery.Active)return;
     Check(p.GetComponent<CatHealth>().Current==6,"queda aplica um coração pelo fluxo existente");Check(Vector3.Distance(p.transform.position,t.playerStarts[5].position)<3,"void retorna ao trecho seguro do exercício");Check(t.Step==5,"queda não pula etapa");Finish(null);break;
   }
  }catch(Exception e){Finish(e.ToString());}
 }
 private void Finish(string error){EditorApplication.update-=Tick;File.WriteAllText("Temp/GuidedTutorial/basics-results.txt",string.Join("\n",checks)+"\n"+(error==null?"PASSED":"FAILED phase "+phase+"\n"+error));Debug.Log(error==null?"Tutorial basics passed":"Tutorial basics: "+error);}
}
