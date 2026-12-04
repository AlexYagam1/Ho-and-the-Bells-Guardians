using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using HoAndTheBells.World;
using HoAndTheBells.Player;
using HoAndTheBells.Party;
using HoAndTheBells.Combat;
public static class ValidateImpactsAndLift
{
 static string output="core-results.txt";static int phase;static float at;static List<string> checks=new List<string>();static PartyController p;static YarnAnchorFlight flight;static YarnAnchor target;static bool landed,sawSlash;static BreakableBarrel barrel;static Bounds colliderBounds;static Vector3 first;
 static void Check(bool good,string name){if(!good)throw new Exception(name);checks.Add("PASS "+name);}
 static void Next(int n){phase=n;at=Time.realtimeSinceStartup;}
 public static void Begin(){if(!CampaignStore.Root.Contains("ImpactValidation"))throw new Exception("isolated profile required");phase=0;at=Time.realtimeSinceStartup;EditorApplication.update+=Tick;}
 public static void BeginRuins(){output="ruins-results.txt";phase=9;at=Time.realtimeSinceStartup;EditorApplication.update+=Tick;}
 static void Stand(Vector3 point){var m=p.GetComponent<AdventurePlayerMotor>();var c=p.GetComponent<CharacterController>();if(!SlingshotTrajectory.SafeLanding(point,c,out var root))throw new Exception("unsafe stand "+point);m.ResetToPose(root,Quaternion.identity);m.Simulate(Vector2.zero,false,false,.1f);}
 static void Landed(YarnAnchor a){landed=true;}
 static void Tick()
 {
  try{
   if(Time.realtimeSinceStartup-at>40)throw new Exception("timeout "+phase);
   p=PartyController.Instance;var chapter=CampaignScene.Instance;if(!p || !chapter || !chapter.Ready)return;
   if(chapter.Sequencing){chapter.SkipCurrent();return;}
   var m=p.GetComponent<AdventurePlayerMotor>();
   switch(phase)
   {
    case 0:
     if(p.Busy)return;Check(p.Character("grao").TypeLabel=="Tricoteiro" && p.Character("ho").TypeLabel=="Utilitário","tipos centralizados");
     Check(Vector3.Dot(UnityEngine.Object.FindAnyObjectByType<CampaignBook>().transform.forward,Vector3.back)>.99f,"livro voltado à entrada");
     var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Combat/BreakableBarrel.prefab");barrel=UnityEngine.Object.Instantiate(prefab).GetComponent<BreakableBarrel>();barrel.transform.position=new Vector3(1000,0,1000);barrel.criticalChance=0;barrel.persistentId="QA-normal";Physics.SyncTransforms();colliderBounds=barrel.GetComponent<Collider>().bounds;
     Check(barrel.ReceiveHit(new AttackImpact(80001,1,p.transform,barrel.AimPoint)) && barrel.Resistance==2,"golpe normal tira um ponto");Check(!barrel.ReceiveHit(new AttackImpact(80001,1,p.transform,barrel.AimPoint)) && barrel.Hits==1,"mesmo ataque não conta duas vezes");Next(1);break;
    case 1:
     if(Time.realtimeSinceStartup-at<.04f)return;
     Check(barrel.transform.GetChild(0).localRotation!=Quaternion.identity,"visual reage ao impacto");Check(barrel.GetComponent<Collider>().bounds.center==colliderBounds.center && barrel.GetComponent<Collider>().bounds.size==colliderBounds.size,"reação não move collider");
     barrel.ReceiveHit(new AttackImpact(80002,1,p.transform,barrel.AimPoint));Check(barrel.IsAlive,"dois normais não quebram");barrel.ReceiveHit(new AttackImpact(80003,1,p.transform,barrel.AimPoint));Check(!barrel.IsAlive && barrel.Hits==3,"três normais quebram");
     var crit=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Combat/BreakableBarrel.prefab")).GetComponent<BreakableBarrel>();crit.transform.position=new Vector3(1003,0,1000);crit.criticalChance=1;crit.persistentId="QA-critical";crit.ReceiveHit(new AttackImpact(80101,1,p.transform,crit.AimPoint));Check(crit.IsAlive && crit.LastHitCritical && crit.Resistance==1,"crítico remove dois sem quebrar em um golpe");crit.ReceiveHit(new AttackImpact(80102,1,p.transform,crit.AimPoint));Check(!crit.IsAlive && crit.Hits==2,"crítico permite quebra em dois golpes");
     Check(p.GetComponent<CatFighter>().TryAttack(),"ataque tricoteiro iniciado");Next(2);break;
    case 2:
     var slash=p.GetComponentsInChildren<LineRenderer>().FirstOrDefault(l=>l.name=="Arco do tricoteiro");if(slash && slash.enabled)sawSlash=true;if(p.GetComponent<CatFighter>().Busy)return;Check(sawSlash,"arco visível sincronizado ao golpe");
     p.RequestSwitch(Array.IndexOf(PartySession.Team,"ho"));Next(3);break;
    case 3:
     if(p.Busy)return;target=UnityEngine.Object.FindAnyObjectByType<YarnAnchor>();flight=p.GetComponent<YarnAnchorFlight>();Stand(target.activationCircle.position);Check(target.InCircle(p.transform),"utilitário dentro do círculo");Check(flight.TryPlan(target,out var route),"tutorial possui trajeto vertical livre");
     var obstacle=GameObject.CreatePrimitive(PrimitiveType.Cube);obstacle.transform.position=p.transform.position+Vector3.up*2;Physics.SyncTransforms();Check(!flight.TryPlan(target,out _),"teto bloqueia a subida");UnityEngine.Object.DestroyImmediate(obstacle);Physics.SyncTransforms();
     m.ResetToPose(p.transform.position+Vector3.right*3,Quaternion.identity);m.Simulate(Vector2.zero,false,false,.1f);Check(!flight.TryPlan(target,out _),"fora do círculo não ativa");Stand(target.activationCircle.position);flight.Landed+=Landed;first=p.transform.position;landed=false;Check(flight.Launch(target),"subida do tutorial iniciada");Check(!p.RequestSwitch(0),"troca bloqueada durante subida");Next(4);break;
    case 4:
     if(flight.State==YarnAnchorFlight.LiftState.Ascending)Check(Vector3.ProjectOnPlane(p.transform.position-first,Vector3.up).magnitude<.03f,"trecho de subida é vertical");
     if(flight.Active)return;Check(landed,"pouso emite evento do tutorial");flight.Landed-=Landed;CampaignStore.Mark("vista:"+IslandTravel.LevelTwoScene);IslandTravel.Load(IslandTravel.LevelTwoScene);Next(5);break;
    case 5:
     if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=IslandTravel.LevelTwoScene)return;
     if(p.Busy)return;foreach(var brain in UnityEngine.Object.FindObjectsByType<EnemyBrain>()){brain.enabled=false;brain.GetComponent<CatFighter>()?.Cancel();var agent=brain.GetComponent<UnityEngine.AI.NavMeshAgent>();if(agent && agent.enabled && agent.isOnNavMesh)agent.isStopped=true;}Check(UnityEngine.Object.FindObjectsByType<SlingshotSite>().Length==0 && !UnityEngine.Object.FindAnyObjectByType<RaisingPuzzleStairs>(),"Ruínas sem escada ou estilingue alternativo");
     target=UnityEngine.Object.FindObjectsByType<YarnAnchor>().First(a=>a.requiredPuzzles.Length==2);foreach(var puzzle in target.requiredPuzzles)puzzle.ResetForPractice();Check(!target.Activated,"brilho bloqueado pelos dois mecanismos");
     foreach(var puzzle in target.requiredPuzzles){puzzle.BeginPull();puzzle.PullTowards(puzzle.handle.position+puzzle.transform.forward*10,2);puzzle.EndPull();Check(puzzle.Complete,"mecanismo apoiado completa seu curso");}
     Check(target.Activated,"dois mecanismos ativam brilho");flight=p.GetComponent<YarnAnchorFlight>();Stand(target.activationCircle.position);Check(flight.TryPlan(target,out _),"primeira plataforma tem percurso livre");landed=false;flight.Landed+=Landed;Check(flight.Launch(target),"subida das Ruínas iniciada");Next(6);break;
    case 6:
     if(flight.Active)return;Check(landed && p.transform.position.y>12,"chegada real à plataforma de treze metros");flight.Landed-=Landed;Next(8);break;
    case 9:
     if(p.Busy)return;foreach(var brain in UnityEngine.Object.FindObjectsByType<EnemyBrain>()){brain.enabled=false;brain.GetComponent<CatFighter>()?.Cancel();var agent=brain.GetComponent<UnityEngine.AI.NavMeshAgent>();if(agent && agent.enabled && agent.isOnNavMesh)agent.isStopped=true;}
     PartySession.HealAll();p.GetComponent<CatHealth>().RestoreAll();if(p.ActiveCharacter.id!="ho"){p.RequestSwitch(Array.IndexOf(PartySession.Team,"ho"));return;}Next(5);break;
    case 8:
     if(Time.realtimeSinceStartup-at<1.1f)return;target=UnityEngine.Object.FindObjectsByType<YarnAnchor>().First(a=>a.requiredPuzzles.Length==0);Stand(target.activationCircle.position);landed=false;flight.Landed+=Landed;Check(flight.TryPlan(target,out _),"segunda plataforma tem percurso livre");Check(flight.Launch(target),"segunda subida iniciada");Next(7);break;
    case 7:
     if(flight.Active)return;Check(landed && p.transform.position.y>19,"chegada real à plataforma de vinte metros");flight.Landed-=Landed;Finish(null);break;
   }
  }catch(Exception e){Finish(e.ToString());}
 }
 static void Finish(string error){EditorApplication.update-=Tick;File.WriteAllText("Temp/ImpactValidation/"+output,string.Join("\n",checks.Distinct())+"\n"+(error==null?"PASSED":"FAILED phase "+phase+" "+error));}
}
