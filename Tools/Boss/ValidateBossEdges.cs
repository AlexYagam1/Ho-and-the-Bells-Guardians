using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEditor;
using HoAndTheBells.Combat;
using HoAndTheBells.Party;
using HoAndTheBells.Player;
using HoAndTheBells.UI;
using HoAndTheBells.World;
public static class ValidateBossEdges
{
 static List<string> checks=new List<string>();static int phase;static float at;static DesfiadorBoss b;static PartyController p;static GameObject wall;static CompanionFollower follower;static Vector3 start;static int attack=880100;const BindingFlags Flags=BindingFlags.NonPublic|BindingFlags.Instance;
 static void Check(bool pass,string name){if(!pass)throw new Exception(name);checks.Add("PASS "+name);}
 static void Next(int n){phase=n;at=Time.realtimeSinceStartup;}
 static void Set(string field,object value)=>typeof(DesfiadorBoss).GetField(field,Flags).SetValue(b,value);
 static void Call(string method)=>typeof(DesfiadorBoss).GetMethod(method,Flags).Invoke(b,null);
 static void Stand(Vector3 v)=>p.GetComponent<AdventurePlayerMotor>().ResetToPose(v,Quaternion.identity);
 static void Strike(){Set("attackId",attack++);Call("ExecuteAttack");}
 public static void Begin()
 {
  if(!CampaignStore.Root.Contains("BossValidation"))throw new Exception("temporary profile required");
  CampaignStore.Data.events.Remove("boss-defeated");CampaignStore.Data.events.Remove("ending");CampaignStore.Data.finished=false;CampaignStore.Data.bells=0;CampaignStore.Save(false);PartySession.RestoreTeam();
  EditorApplication.update+=Tick;Next(0);UnityEngine.SceneManagement.SceneManager.LoadScene(IslandTravel.TempleScene);
 }
 static void Tick()
 {
  try
  {
   if(Time.realtimeSinceStartup-at>35)throw new Exception("timeout "+phase);
   p=PartyController.Instance;var chapter=CampaignScene.Instance;if(!p || !chapter || !chapter.Ready)return;if(chapter.Sequencing){chapter.SkipCurrent();return;}
   switch(phase)
   {
    case 0:
     b=UnityEngine.Object.FindAnyObjectByType<DesfiadorBoss>();if(!b)return;Check(b.BellsRemaining==3 && b.dispenser.Ready && b.Summoned.Count==0,"nova visita reinicia guizos, gaiola e invocados");
     b.enabled=false;Set("<Engaged>k__BackingField",true);b.GetComponent<NavMeshAgent>().Warp(Vector3.zero);b.transform.rotation=Quaternion.identity;
     p.HealAtSafeArea();Stand(new Vector3(0,0,5));foreach(var f in p.Followers.Values)f.enabled=false;
     Set("<CurrentAttack>k__BackingField",DesfiadorBoss.BossAttack.Needle);Set("attackOrigin",Vector3.zero);Set("direction",Vector3.forward);
     wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="Temporary cover";wall.transform.position=new Vector3(0,1.5f,3);wall.transform.localScale=new Vector3(3,3,.4f);Physics.SyncTransforms();Strike();Check(p.GetComponent<CatHealth>().Current==7,"parede sólida bloqueia agulhada");UnityEngine.Object.Destroy(wall);Next(1);break;
    case 1:
     if(Time.realtimeSinceStartup-at<.8f)return;Strike();Check(p.GetComponent<CatHealth>().Current==6,"agulhada sem parede causa um coração");p.HealAtSafeArea();Stand(new Vector3(3,0,5));Next(2);break;
    case 2:
     if(Time.realtimeSinceStartup-at<.8f)return;Strike();Check(p.GetComponent<CatHealth>().Current==7,"fora da largura vermelha não recebe agulhada");Stand(new Vector3(0,0,9));Strike();Check(p.GetComponent<CatHealth>().Current==7,"fora dos oito metros não recebe agulhada");
     b.transform.rotation=Quaternion.identity;Set("victim",p.GetComponent<PartyTarget>());Call("BeginWindup");Set("timer",.8f);Stand(new Vector3(6,0,4));var rotation=b.transform.rotation;Call("Update");Check(Quaternion.Angle(rotation,b.transform.rotation)<.1f,"último segundo da agulhada não acompanha alvo");Check(b.telegraph.positionCount==4 && b.telegraph.enabled,"previsão retangular corresponde à agulhada");
     Call("ClearWarnings");var yarn=p.GetComponent<YarnAbility>();yarn.Tick(true,false,2);Check(!yarn.Charging && !b.dispenser.Ready==false,"tricoteiro não inicia carga da lã");yarn.Cancel();
     Check(p.RequestSwitch(Array.IndexOf(PartySession.Team,"ho")),"troca real para utilitário permitida");Next(3);break;
    case 3:
     if(p.ActiveCharacter.id!="ho" || p.Busy)return;
     var lever=UnityEngine.Object.FindObjectsByType<BossPullLever>().OrderBy(l=>l.transform.position.z).First();var point=lever.transform.position-lever.transform.forward*4;
     Stand(point);var camera=Camera.main;camera.transform.position=point+Vector3.up*1.15f;camera.transform.LookAt(lever.AimPoint);var y=p.GetComponent<YarnAbility>();y.Tick(true,false,2.01f);
     Check(y.Target==lever && y.Ready,"lã reconhece prendedor pela mira com carga suficiente");y.Tick(false,true,.01f);y.Tick(false,false,.14f);Check(b.dispenser.State==BossBombDispenser.DispenserState.Opening,"soltar lã aciona escotilha pelo fluxo real");y.Cancel();b.dispenser.ResetEncounter();
     camera.transform.position=point+Vector3.up*1.15f;camera.transform.LookAt(lever.AimPoint);wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.transform.position=Vector3.Lerp(camera.transform.position,lever.AimPoint,.5f);wall.transform.localScale=new Vector3(2,3,1);Physics.SyncTransforms();y.Tick(true,false,2.01f);Check(y.Target==null && !y.Ready,"parede impede mirar alavanca");y.Cancel();UnityEngine.Object.Destroy(wall);
     Stand(new Vector3(0,0,-15));follower=p.Followers.Values.First();follower.GetComponent<NavMeshAgent>().Warp(new Vector3(3,0,3));follower.enabled=true;start=follower.transform.position;Set("<CurrentAttack>k__BackingField",DesfiadorBoss.BossAttack.Roar);Set("<State>k__BackingField",DesfiadorBoss.BossState.Windup);Set("attackOrigin",Vector3.zero);Next(4);break;
    case 4:
     if(Time.realtimeSinceStartup-at<2.3f)return;Check((follower.transform.position-start).magnitude>3 && !b.Threatens(follower.transform.position),"companheiro sai andando da área do grito");follower.enabled=false;Call("ClearWarnings");
     p.HealAtSafeArea();Stand(new Vector3(0,0,-5));p.GetComponent<CatHealth>().RecoveryProtected=false;
     foreach(var t in CombatTarget.All.OfType<PartyTarget>().Where(t=>t.IsAlive).ToArray()){if(t.gameObject==p.gameObject)p.GetComponent<CatHealth>().RestoreLives(1);else{t.GetComponent<NavMeshAgent>().Warp(new Vector3(2,0,-5));PartySession.SetLives(t.characterId,1);}}
     Strike();Check(PartySession.Team.All(id=>!PartySession.Member(id).Available),"grito resolve derrota coletiva antes de transferir controle");Check(!p.GetComponent<AdventurePlayerInput>().PartySwitchActive,"derrota coletiva não inicia troca duplicada");Check(b.EncounterFailed && b.dispenser.State==BossBombDispenser.DispenserState.Disabled && !b.ReceiveBomb(987655,Vector3.zero,7),"derrota desativa bomba e impede vitória tardia");Next(5);break;
    case 5:
     var menu=UnityEngine.Object.FindAnyObjectByType<ContinueMenuController>();if(!menu.Showing)return;Check(true,"derrota coletiva abre Continuar existente");menu.RestartPhase();Next(6);break;
    case 6:
     if(Time.realtimeSinceStartup-at<1 || p.Busy)return;b=UnityEngine.Object.FindAnyObjectByType<DesfiadorBoss>();Check(b.BellsRemaining==3 && b.dispenser.Ready && b.Summoned.Count==0,"continuar restaura encontro completo");Check(PartySession.Team.All(id=>PartySession.Member(id).lives==7),"continuar recupera equipe no checkpoint");Finish(null);break;
   }
  }
  catch(Exception e){Finish(e.ToString());}
 }
 static void Finish(string error){EditorApplication.update-=Tick;Time.timeScale=1;if(wall)UnityEngine.Object.Destroy(wall);File.WriteAllText("Temp/BossValidation/edges.txt",string.Join("\n",checks)+"\n"+(error==null?"PASSED":"FAILED phase "+phase+" "+error));}
}
