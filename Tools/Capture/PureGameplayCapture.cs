using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using Unity.Cinemachine;
using HoAndTheBells.Player;
using HoAndTheBells.Party;
using HoAndTheBells.NPC;
using HoAndTheBells.Combat;
using HoAndTheBells.World;

// Session-only staging: compiled in memory by Pipeline; never installed in game scenes.
public sealed class PureGameplayCapture
{
 int mode; float start=-1,last; bool a,b,c; string token; Vector3 origin,forward;
 PartyController party; AdventurePlayerMotor motor; AdventurePlayerInput input; CatFighter fighter;
 RailPuzzle rail; BreakableBarrel barrel; YarnAbility yarn;
 SlingshotSite site; YarnAnchor anchor;
 const string Trigger="Temp/GameplayCapture/go.txt";
 public static string Run(int mode)
 {
  var s=new PureGameplayCapture{mode=mode,token=Guid.NewGuid().ToString()};
  SessionState.SetString("Capture.Token",s.token);
  if(File.Exists(Trigger))File.Delete(Trigger);
  s.Prepare(); EditorApplication.update+=s.Tick;
  return "Ready "+mode+" at "+s.party.transform.position;
 }
 void Prepare()
 {
  if(!CampaignStore.Root.Contains("GameplayCapture"))throw new Exception("Isolated capture profile required");
  party=PartyController.Instance;motor=party.GetComponent<AdventurePlayerMotor>();input=party.GetComponent<AdventurePlayerInput>();fighter=party.GetComponent<CatFighter>();yarn=party.GetComponent<YarnAbility>();
  if(CampaignScene.Instance.Sequencing)CampaignScene.Instance.SkipCurrent();
  party.GetComponent<PlayerSlingshotController>()?.Abort();party.GetComponent<YarnAnchorFlight>()?.Abort();
  foreach(var old in UnityEngine.Object.FindObjectsByType<CinemachineCamera>())if(old.name=="Capture shot")UnityEngine.Object.Destroy(old.gameObject);
  input.enabled=false;input.SetControlEnabled(true);input.SetShowcaseActive(false);input.SetCampaignActive(false);input.SetSlingshotActive(false);
  motor.enabled=false;party.GetComponent<PlayerCombatController>().enabled=false;fighter.Cancel();yarn.Cancel();
  PartySession.HealAll();PartySession.ActiveId=(mode==4 || mode==6)?"ho":"grao";
  typeof(PartyController).GetMethod("ApplyActive",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(party,null);
  party.RebuildCompanions();
  origin=new Vector3(14,-5.1f,48);forward=Vector3.back;
  if(mode==4)
  {
   rail=UnityEngine.Object.FindObjectsByType<RailPuzzle>().First(p=>!p.name.ToLower().Contains("tutorial"));rail.ResetForPractice();
   foreach(var other in UnityEngine.Object.FindObjectsByType<RailPuzzle>().Where(p=>p!=rail))
   {other.BeginPull();for(int i=0;i<120;i++)other.PullTowards(other.handle.position+other.transform.forward*12,.03f);other.EndPull();}
   forward=-rail.transform.forward;origin=rail.handle.position+rail.transform.forward*(rail.travel+3);origin.y=rail.transform.position.y-.12f;
  }
  if(mode==5){site=SlingshotSite.All.First(s=>s.gameObject.activeInHierarchy);origin=site.approach.position;forward=(site.interaction.position-origin);forward.y=0;forward.Normalize();}
  if(mode==6){anchor=UnityEngine.Object.FindObjectsByType<YarnAnchor>().First();foreach(var r in anchor.requiredPuzzles??Array.Empty<RailPuzzle>()){r.BeginPull();for(int i=0;i<120;i++)r.PullTowards(r.handle.position+r.transform.forward*15,.03f);r.EndPull();}origin=anchor.activationCircle.position-Vector3.up*.12f;forward=Vector3.ProjectOnPlane(anchor.transform.position-origin,Vector3.up).normalized;}
  if(mode<7)
  {
   if(SlingshotTrajectory.Ground(origin+Vector3.up*3,10,party.transform,out var floor))origin=floor.point-Vector3.up*.16f;
   motor.ResetToPose(origin,Quaternion.LookRotation(forward));party.GetComponent<AdventurePlayerLook>().ResetLook();motor.Simulate(Vector2.zero,false,false,.02f);
   if(mode==4){var look=party.GetComponent<AdventurePlayerLook>();var delta=rail.AimPoint-look.EyeTarget.position;look.ApplyLook(new Vector2(0,Mathf.Asin(delta.normalized.y)*Mathf.Rad2Deg/.12f));}
   if(mode==0){forward=Vector3.forward;motor.ResetToPose(origin,Quaternion.LookRotation(forward));}
   if(mode==5){var look=party.GetComponent<AdventurePlayerLook>();var delta=site.interaction.position-look.EyeTarget.position;look.ApplyLook(new Vector2(0,Mathf.Asin(delta.normalized.y)*Mathf.Rad2Deg/.12f));}
   if(mode==3)
   {
    barrel=UnityEngine.Object.FindObjectsByType<BreakableBarrel>().First(v=>v.IsAlive && !v.persistentId.Contains("capture") && v.transform.lossyScale.magnitude>.1f);barrel.criticalChance=0;
    var bounds=barrel.GetComponentsInChildren<Renderer>().First().bounds;origin=bounds.center-forward*1.5f;
    if(SlingshotTrajectory.Ground(origin+Vector3.up*3,10,party.transform,out var ground))origin=ground.point-Vector3.up*.16f;
    motor.ResetToPose(origin,Quaternion.LookRotation(forward));motor.Simulate(Vector2.zero,false,false,.02f);
    var look=party.GetComponent<AdventurePlayerLook>();look.ResetLook();var delta=bounds.center-look.EyeTarget.position;look.ApplyLook(new Vector2(0,Mathf.Asin(delta.normalized.y)*Mathf.Rad2Deg/.12f));
   }
  }
  if(mode>=7){motor.enabled=true;input.enabled=true;input.SetShowcaseActive(false);var scene=CampaignScene.Instance;var seq=mode==7?scene.opening:mode==8?scene.emerald:mode==9?scene.bossIntro:scene.ending;CampaignStore.Data.events.Remove(seq.id);}
  File.WriteAllText("Temp/GameplayCapture/ready.txt",mode.ToString());
 }
 void Mark(string name){File.AppendAllText("Temp/GameplayCapture/markers.tsv",mode+"\t"+name+"\t"+DateTime.UtcNow.ToString("O")+"\n");}
 void Tick()
 {
  if(SessionState.GetString("Capture.Token","")!=token || !EditorApplication.isPlaying){EditorApplication.update-=Tick;return;}
  if(start<0){if(!File.Exists(Trigger))return;start=Time.realtimeSinceStartup;last=start;Mark("start");return;}
  float t=Time.realtimeSinceStartup-start,dt=Mathf.Clamp(Time.realtimeSinceStartup-last,.001f,.05f);last=Time.realtimeSinceStartup;
  try
  {
   if(mode==0){motor.Simulate(Vector2.zero,false,false,dt);if(!a && t>.4f){a=true;int n=0;foreach(var f in UnityEngine.Object.FindObjectsByType<CompanionFollower>()){var pos=origin+forward*(5+n*.7f)+party.transform.right*(n-1)*1.4f;if(UnityEngine.AI.NavMesh.SamplePosition(pos,out var hit,3,UnityEngine.AI.NavMesh.AllAreas))f.GetComponent<UnityEngine.AI.NavMeshAgent>()?.Warp(hit.position);n++;}}}
   if(mode==1){Vector2 move=t<7?Vector2.up:Vector2.zero;motor.Simulate(move,t>3,false,dt);}
   if(mode==2)
   {
    bool jump=!a && t>.8f || !b && t>1.25f;
    if(jump){if(!a){a=true;Mark("jump");}else {b=true;Mark("double-jump");}}
    motor.Simulate(t<6?Vector2.up*.65f:Vector2.zero,false,jump,dt);
    var animator=party.appearance.GetComponent<Animator>();animator.SetFloat("Speed",t<6?2.5f:0);
    string wanted=!motor.IsGrounded?(motor.IsAirImpulsing?"DoubleJump":"Jump"):t<6?"Walk":"Idle";
    if(!animator.GetCurrentAnimatorStateInfo(0).IsName(wanted) && !animator.IsInTransition(0))animator.CrossFadeInFixedTime(wanted,.06f);

   }
   if(mode==3)
   {
    motor.Simulate(Vector2.zero,false,false,dt);
    if(t>.5f && !a){a=true;fighter.TryAttack(barrel);Mark("hit-1");}
    if(t>2.1f && !b){b=true;fighter.TryAttack(barrel);Mark("hit-2");}
    if(t>3.7f && !c){c=true;fighter.TryAttack(barrel);Mark("hit-3");}
   }
   if(mode==4)
   {
    if(t>.5f) { bool released=!a && t>3; if(released){a=true;Mark("yarn-release");} yarn.Tick(t<3,released,dt); }
    if(rail.Complete && !b){b=true;Mark("stairs");}
   }
   if(mode==5)
   {
    if(!a && t>1.2f){a=true;input.enabled=true;motor.enabled=true;bool ok=party.GetComponent<PlayerSlingshotController>().TryBegin(site);Mark("begin:"+ok);}
    var sling=party.GetComponent<PlayerSlingshotController>();
    if(a && !b && t>2 && sling.Phase==PlayerSlingshotController.Stage.Selecting)
    {for(float d=18;d<=32;d+=2){if(SlingshotTrajectory.Ground(site.launch.position+site.transform.forward*d+Vector3.up*15,50,party.transform,out var f) && sling.TryLaunch(f.point)){b=true;Mark("launch");break;}}}
   }
   if(mode==6 && !a && t>.5f){a=true;bool ok=party.GetComponent<YarnAnchorFlight>().Launch(anchor);Mark("lift:"+ok);}
   if(mode>=7 && !a && t>.5f)
   {
    a=true;var scene=CampaignScene.Instance;NarrativeSequence seq=mode==7?scene.opening:mode==8?scene.emerald:mode==9?scene.bossIntro:scene.ending;
    scene.StartCoroutine(scene.Play(seq));Mark("cutscene");
   }
   if(t>9 && mode<7 || t>12 && mode>=7)
   {
    if(mode==1 || mode==2)motor.Simulate(Vector2.zero,false,false,.02f);
   if(mode==4){var look=party.GetComponent<AdventurePlayerLook>();var delta=rail.AimPoint-look.EyeTarget.position;look.ApplyLook(new Vector2(0,Mathf.Asin(delta.normalized.y)*Mathf.Rad2Deg/.12f));}
    Mark("end");File.WriteAllText("Temp/GameplayCapture/done.txt",mode.ToString());EditorApplication.update-=Tick;
   }
  }
  catch(Exception e){File.WriteAllText("Temp/GameplayCapture/error.txt",e.ToString());EditorApplication.update-=Tick;}
 }
}
