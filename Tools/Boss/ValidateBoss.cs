using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.AI;
using UnityEditor;
using HoAndTheBells.Combat;
using HoAndTheBells.Party;
using HoAndTheBells.Player;
using HoAndTheBells.World;
public static class ValidateBoss
{
 static readonly List<string> checks=new List<string>();static int phase;static float at;static int frame;static DesfiadorBoss boss;static PartyController party;static BossBombDispenser cage;static int before;static float paused;static bool sawDrop,sawFuse,sawFade,sawBlack;static HashSet<string> states=new HashSet<string>();
 const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
 static void Check(bool value,string label){if(!value)throw new Exception(label);checks.Add("PASS "+label);}
 static void Set(object o,string field,object value)=>o.GetType().GetField(field,Flags).SetValue(o,value);
 static void Call(object o,string method)=>o.GetType().GetMethod(method,Flags).Invoke(o,null);
 static void Next(int n){phase=n;at=Time.realtimeSinceStartup;}
 static void Attack(DesfiadorBoss.BossAttack attack){Set(boss,"<CurrentAttack>k__BackingField",attack);Set(boss,"attackOrigin",Vector3.zero);Set(boss,"direction",Vector3.back);Set(boss,"attackId",786001+checks.Count);Call(boss,"ExecuteAttack");}
 static void BossAt(Vector3 p){var a=boss.GetComponent<NavMeshAgent>();if(a.enabled && a.isOnNavMesh)a.Warp(p);else boss.transform.position=p;}
 static void PlayerAt(Vector3 p)=>party.GetComponent<AdventurePlayerMotor>().ResetToPose(p,Quaternion.identity);
 public static void Geometry()
 {
  var b=UnityEngine.Object.FindAnyObjectByType<DesfiadorBoss>();Check(b && b.settings.arenaRadius==24,"arena de 48m e configurações presentes");
  Check(UnityEngine.Object.FindObjectsByType<BossPullLever>().Length==4,"quatro alavancas compartilham gaiola");Check(UnityEngine.Object.FindObjectsByType<BossYarnRing>().Length==0,"argola antiga removida");
  Check(UnityEngine.Object.FindObjectsByType<BreakableBarrel>().Length==8,"oito barris de recompensa preservados nas bordas");
  foreach(var l in UnityEngine.Object.FindObjectsByType<BossPullLever>())
  {
   Check(l.dispenser==b.dispenser,"alavanca ligada à única gaiola");var p=l.transform.position-l.transform.forward*2;
   Check(Physics.Raycast(p+Vector3.up*3,Vector3.down,out var ground,6) && ground.normal.y>.95f && Math.Abs(ground.point.y)<.1f,"apoio real diante da alavanca");
   Check(NavMesh.SamplePosition(p,out var nav,1.5f,NavMesh.AllAreas),"aproximação navegável da alavanca");
  }
  Check(b.dispenser.barrel.GetComponentsInChildren<Collider>().Length==0,"barril explosivo não empurra nem recebe hits");
  foreach(var s in UnityEngine.Object.FindObjectsByType<SafeRecruitmentZone>())Check(!s.Contains(new Vector3(0,0,-24)),"área segura não cobre arena");
  Check(UnityEngine.Object.FindObjectsByType<Unity.AI.Navigation.NavMeshSurface>().Length==2,"navegação separada do gigante e da party");
  File.WriteAllText("Temp/BossValidation/geometry.txt",string.Join("\n",checks)+"\nPASSED");checks.Clear();
 }
 public static void Begin(){Check(CampaignStore.Root.Contains("BossValidation"),"perfil temporário ativo");phase=0;at=Time.realtimeSinceStartup;frame=Time.frameCount;EditorApplication.update+=Tick;}
 static void Tick()
 {
  try
  {
   if(Time.realtimeSinceStartup-at>55)throw new Exception("timeout phase "+phase);
   party=PartyController.Instance;var chapter=CampaignScene.Instance;if(!party || !chapter || !chapter.Ready)return;
   if(phase<13 && chapter.Sequencing){chapter.SkipCurrent();return;}
   switch(phase)
   {
    case 0:
     boss=UnityEngine.Object.FindAnyObjectByType<DesfiadorBoss>();cage=boss.dispenser;
     if(Time.frameCount-frame<3)return;Check(Time.frameCount>frame+2,"Play avançando frames");
     Check(boss.BellsRemaining==3 && cage.Ready,"encontro inicia com três guizos e barril pronto");Check(!boss.ReceiveHit(new AttackImpact(770001,100,party.transform,boss.AimPoint)) && boss.BellsRemaining==3,"hits comuns não causam dano ao chefe");Check(!boss.CanBePulled && !boss.VulnerableRing,"chefe sem puxada ou argola vulnerável");
     PlayerAt(new Vector3(0,0,-8));Next(1);break;
    case 1:
     if(!boss.Engaged)return;boss.enabled=false;BossAt(Vector3.zero);party.HealAtSafeArea();
     var members=CombatTarget.All.OfType<PartyTarget>().Where(t=>t && t.IsAlive).ToArray();int k=0;foreach(var t in members){if(t.gameObject!=party.gameObject){var a=t.GetComponent<NavMeshAgent>();if(a && a.isOnNavMesh)a.Warp(new Vector3(2+k++,0,-6));t.GetComponent<CompanionFollower>().enabled=false;}}
     Attack(DesfiadorBoss.BossAttack.Roar);
     Check(PartySession.Team.All(id=>PartySession.Member(id).lives==5),"grito aplica dois corações a toda equipe dentro da área");
     int lives=party.GetComponent<CatHealth>().Current;Call(boss,"ExecuteAttack");Check(party.GetComponent<CatHealth>().Current==lives,"mesmo ataque não repete dano");
     party.HealAtSafeArea();PlayerAt(new Vector3(0,0,-15));Next(2);break;
    case 2:
     if(Time.realtimeSinceStartup-at<.8f)return;Attack(DesfiadorBoss.BossAttack.Roar);Check(party.GetComponent<CatHealth>().Current==7,"fora do círculo não recebe grito");
     party.HealAtSafeArea();party.GetComponent<CatHealth>().RecoveryProtected=true;
     Set(boss,"orbEnd",new Vector3(1,0,1));Call(boss,"SpawnMinions");foreach(var e in boss.Summoned)e.agent.enabled=false;
     Check(boss.Summoned.Count==3 && boss.Summoned.Count(e=>e.ranged)==1,"invocação inicial com três Obscurus e um range");
     Call(boss,"SpawnMinions");Check(boss.Summoned.Count==3,"invocação não acumula acima da etapa");
     var lever=UnityEngine.Object.FindObjectsByType<BossPullLever>().First();Check(lever.CanBePulled,"alavanca disponível antes do disparo");Check(!lever.AcceptsPullHit(lever.GetComponentsInChildren<MeshCollider>().First()),"pilar não substitui prendedor como alvo");
     Check(lever.AcceptsPullHit(lever.handle.GetComponentInChildren<SphereCollider>()),"prendedor aceita a lã");
     BossAt(Vector3.zero);before=boss.BellsRemaining;lever.PullTowards(party.transform.position,.1f);Check(!cage.Ready && !cage.Activate(),"acionamento bloqueia imediatamente outras alavancas");sawDrop=sawFuse=false;Time.timeScale=3;Next(3);break;
    case 3:
     sawDrop|=cage.State==BossBombDispenser.DispenserState.Dropping;sawFuse|=cage.State==BossBombDispenser.DispenserState.Fuse;
     if(cage.State==BossBombDispenser.DispenserState.Fuse){paused=cage.Remaining;Time.timeScale=0;Next(4);}break;
    case 4:
     if(Time.realtimeSinceStartup-at<.35f)return;Check(Math.Abs(cage.Remaining-paused)<.001f,"pausa congela fusível");Time.timeScale=3;Next(5);break;
    case 5:
     if(cage.State!=BossBombDispenser.DispenserState.Reloading)return;
     Check(sawDrop && sawFuse,"barril percorre queda e fusível antes de explodir");Check(boss.BellsRemaining==before-1,"explosão remove exatamente um guizo");
     Check(boss.Summoned.All(e=>!e.IsAlive),"explosão causa dano aos Obscurus");Check(PartySession.Team.All(id=>PartySession.Member(id).lives==7),"explosão não causa dano à equipe");
     var used=(HashSet<int>)typeof(DesfiadorBoss).GetField("bombs",Flags).GetValue(boss);Check(!boss.ReceiveBomb(used.First(),Vector3.zero,7),"explosão duplicada é rejeitada");
     Check(cage.Remaining>11 && cage.Remaining<=12,"recarga de doze segundos após explosão");paused=cage.Remaining;Time.timeScale=0;Next(6);break;
    case 6:
     if(Time.realtimeSinceStartup-at<.3f)return;Check(Math.Abs(cage.Remaining-paused)<.001f,"pausa congela recarga");Time.timeScale=3;Next(7);break;
    case 7:
     if(!cage.Ready)return;BossAt(new Vector3(15,0,0));before=boss.BellsRemaining;Check(cage.Activate(),"gaiola permite novo barril após recarga");Next(8);break;
    case 8:
     if(cage.State!=BossBombDispenser.DispenserState.Reloading)return;Check(boss.BellsRemaining==before,"explosão longe do chefe não remove guizo");Next(9);break;
    case 9:
     if(!cage.Ready)return;BossAt(Vector3.zero);Check(cage.Activate(),"nova tentativa permanece possível após errar");Next(10);break;
    case 10:
     if(boss.BellsRemaining!=1)return;Set(boss,"orbEnd",new Vector3(1,0,1));Call(boss,"SpawnMinions");foreach(var e in boss.Summoned)e.agent.enabled=false;
     Check(boss.Summoned.Count==5 && boss.Summoned.Count(e=>e.ranged)==2,"última etapa invoca cinco, com até dois ranges");Call(boss,"SpawnMinions");Check(boss.Summoned.Count==5,"limite global de cinco invocados vivos");
     Set(boss,"<CurrentAttack>k__BackingField",DesfiadorBoss.BossAttack.Roar);Set(boss,"attackOrigin",Vector3.zero);Set(boss,"<State>k__BackingField",DesfiadorBoss.BossState.Windup);
     Check(boss.Threatens(new Vector3(0,9,5)) && !boss.Threatens(new Vector3(0,0,12)),"grito inclui gatos no ar e exclui quem saiu do raio");Check(boss.TryEscape(new Vector3(3,0,3),out var escape) && !boss.Threatens(escape),"companheiro encontra saída navegável da área vermelha");
     boss.enabled=true;Set(boss,"timer",3f);Next(11);break;
    case 11:
     states.Add(boss.State+"/"+boss.CurrentAttack);foreach(var e in boss.Summoned)if(e)e.agent.enabled=false;
     if(Time.realtimeSinceStartup-at<8)return;Check(states.Any(s=>s.Contains("Moving")) && states.Any(s=>s.Contains("Windup")),"FSM avança entre deslocamento e preparação");boss.enabled=false;BossAt(Vector3.zero);Next(12);break;
    case 12:
     if(!cage.Ready)return;Check(cage.Activate(),"último barril disponível");Next(13);break;
    case 13:
     if(!CampaignStore.HasEvent("boss-defeated"))return;
     Check(boss.BellsRemaining==0 && !boss.IsAlive,"terceiro acerto liberta o chefe");Check(boss.Summoned.Count==0 && cage.State==BossBombDispenser.DispenserState.Disabled,"vitória limpa invocados e desativa gaiola");
     Check(CampaignStore.Data.bells==3,"vitória registra os três guizos");chapter.SkipCurrent();Next(14);break;
    case 14:
     var fade=GameObject.Find("Cortina de transição")?.GetComponent<CanvasGroup>();if(fade && fade.alpha>.01f && fade.alpha<.99f)sawFade=true;
     if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path==IslandTravel.BaseScene){sawBlack|=fade && fade.alpha>.95f;if(chapter.Sequencing){chapter.SkipCurrent();Next(15);}}break;
    case 15:
     if(chapter.Sequencing)return;Check(CampaignStore.Data.finished && CampaignStore.HasEvent("ending"),"encerramento e save concluídos uma vez");Check(sawFade && sawBlack,"fade preservado entre templo e vila");Finish(null);break;
   }
  }
  catch(Exception e){Finish(e.ToString());}
 }
 static void Finish(string error){EditorApplication.update-=Tick;Time.timeScale=1;File.WriteAllText("Temp/BossValidation/runtime.txt",string.Join("\n",checks)+"\n"+(error==null?"PASSED":"FAILED phase "+phase+" "+error));}
}
