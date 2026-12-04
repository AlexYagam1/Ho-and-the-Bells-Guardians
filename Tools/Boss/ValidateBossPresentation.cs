using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEngine.Playables;
using HoAndTheBells.Combat;
using HoAndTheBells.Party;
using HoAndTheBells.Player;
using HoAndTheBells.World;
public static class ValidateBossPresentation
{
 static int phase;static float at;static bool sawHit;static int frame;static DesfiadorBoss b;static List<string> checks=new List<string>();const BindingFlags Flags=BindingFlags.NonPublic|BindingFlags.Instance;
 static void Set(string field,object v)=>typeof(DesfiadorBoss).GetField(field,Flags).SetValue(b,v);
 static void Check(bool ok,string label){if(!ok)throw new Exception(label);checks.Add("PASS "+label);}
 static void Next(int n){phase=n;at=Time.realtimeSinceStartup;}
 public static void Begin(){if(!CampaignStore.Root.Contains("BossValidation"))throw new Exception("isolated profile required");frame=Time.frameCount;Next(0);EditorApplication.update+=Tick;}
 static void Tick()
 {
  try
  {
   if(Time.realtimeSinceStartup-at>40)throw new Exception("timeout "+phase);var chapter=CampaignScene.Instance;var p=PartyController.Instance;if(!chapter || !chapter.Ready || !p)return;
   switch(phase)
   {
    case 0:
     if(!chapter.Sequencing)return;Check(Time.frameCount>frame,"frames avançam na introdução");Time.timeScale=2;Next(1);break;
    case 1:
     var d=UnityEngine.Object.FindAnyObjectByType<PlayableDirector>();if(!d)return;if(d.time<6.3)return;ScreenCapture.CaptureScreenshot("Temp/BossValidation/intro-cage.png");Check(p.GetComponent<AdventurePlayerInput>().CampaignActive,"introdução assume controle sem HUD de combate");Check(chapter.stage.GetComponentsInChildren<HoAndTheBells.NPC.CatAppearance>().All(c=>c.transform.position.y<.3f),"atores permanecem no piso e não no teto da gaiola");Next(2);break;
    case 2:
     var e=UnityEngine.Object.FindAnyObjectByType<PlayableDirector>();if(!e)return;if(e.time<10)return;ScreenCapture.CaptureScreenshot("Temp/BossValidation/intro-lever.png");Next(3);break;
    case 3:
     if(chapter.Sequencing)return;Check(CampaignStore.HasEvent("boss-intro"),"introdução completa registra evento sem pulo");Time.timeScale=1;
     b=UnityEngine.Object.FindAnyObjectByType<DesfiadorBoss>();p.GetComponent<AdventurePlayerMotor>().ResetToPose(new Vector3(0,0,-5),Quaternion.identity);p.GetComponent<CatHealth>().RecoveryProtected=true;b.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(Vector3.zero);b.transform.rotation=Quaternion.Euler(0,180,0);Set("<Engaged>k__BackingField",true);Set("victim",p.GetComponent<PartyTarget>());Set("<CurrentAttack>k__BackingField",DesfiadorBoss.BossAttack.Needle);typeof(DesfiadorBoss).GetMethod("BeginWindup",Flags).Invoke(b,null);Next(4);break;
    case 4:
     var a=b.appearance.GetComponent<Animator>();bool hit=a.GetCurrentAnimatorStateInfo(0).IsName("Hit") || a.IsInTransition(0) && a.GetNextAnimatorStateInfo(0).IsName("Hit");if(b.State==DesfiadorBoss.BossState.Windup && hit && b.telegraph.enabled)sawHit=true;
     if(b.State==DesfiadorBoss.BossState.Windup)return;Check(sawHit,"animação Hit inicia antes do fim da marcação de impacto");b.enabled=false;Set("orbEnd",new Vector3(2,0,2));typeof(DesfiadorBoss).GetMethod("SpawnMinions",Flags).Invoke(b,null);foreach(var m in b.Summoned)m.agent.enabled=false;Next(5);break;
    case 5:
     var health=b.Summoned.Select(m=>m.Health).ToArray();Set("<CurrentAttack>k__BackingField",DesfiadorBoss.BossAttack.Roar);Set("attackOrigin",Vector3.zero);Set("attackId",9998100);typeof(DesfiadorBoss).GetMethod("ExecuteAttack",Flags).Invoke(b,null);Check(b.Summoned.Select(m=>m.Health).SequenceEqual(health),"supergrito não causa fogo amigo nos Obscurus");Finish(null);break;
   }
  }catch(Exception e){Finish(e.ToString());}
 }
 static void Finish(string error){EditorApplication.update-=Tick;Time.timeScale=1;File.WriteAllText("Temp/BossValidation/presentation.txt",string.Join("\n",checks)+"\n"+(error==null?"PASSED":"FAILED phase "+phase+" "+error));}
}
