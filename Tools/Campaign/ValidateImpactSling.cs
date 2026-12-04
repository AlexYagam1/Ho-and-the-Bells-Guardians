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
public static class ValidateImpactSling
{
 static int phase;static float at,lastY;static bool fallPose,trailSeen,landed;static List<string> checks=new List<string>();static PlayerSlingshotController sling;
 static void Check(bool good,string text){if(!good)throw new Exception(text);checks.Add("PASS "+text);}
 static void Next(int n){phase=n;at=Time.realtimeSinceStartup;}
 public static void Begin(){if(!CampaignStore.Root.Contains("ImpactValidation"))throw new Exception("temporary root");phase=0;at=Time.realtimeSinceStartup;EditorApplication.update+=Tick;}
 static void Tick()
 {
  try{
   if(Time.realtimeSinceStartup-at>30)throw new Exception("timeout "+phase);var p=PartyController.Instance;var chapter=CampaignScene.Instance;if(!p || !chapter || !chapter.Ready || chapter.Sequencing || Time.timeScale==0)return;
   var m=p.GetComponent<AdventurePlayerMotor>();
   switch(phase)
   {
    case 0:
     if(p.Busy)return;foreach(var brain in UnityEngine.Object.FindObjectsByType<EnemyBrain>())brain.enabled=false;
     var book=UnityEngine.Object.FindAnyObjectByType<CampaignBook>();Check(Vector3.Dot(book.transform.forward,Vector3.back)>.99f,"livro orientado para entrada da vila");var zone=UnityEngine.Object.FindAnyObjectByType<SafeRecruitmentZone>();Check(zone.camera.transform.position.z>zone.boardSurface.position.z,"câmera do quadro fica no lado da entrada");
     foreach(string id in new[]{"grao","ho"}){var f=id==PartySession.ActiveId?p.GetComponent<CatFighter>():p.Followers[id].GetComponent<CatFighter>();Check(f.Animator.HasState(0,Animator.StringToHash("FallDoubleJump")),"rig "+id+" possui queda do salto duplo");}
     var site=TutorialMentor.Instance.trainingSlingshot;Check(SlingshotTrajectory.SafeLanding(site.approach.position,p.GetComponent<CharacterController>(),out var root),"aproximação segura do estilingue");m.ResetToPose(root,site.transform.rotation);m.Simulate(Vector2.zero,false,false,.1f);Camera.main.transform.position=p.transform.position+Vector3.up;Camera.main.transform.LookAt(site.interaction.position);sling=p.GetComponent<PlayerSlingshotController>();sling.Landed+=OnLand;Check(sling.TryBegin(site),"tricoteiro prepara lançamento");Next(1);break;
    case 1:
     if(sling.Phase!=PlayerSlingshotController.Stage.Selecting)return;SlingshotTrajectory.Ground(new Vector3(58,20,16),50,p.transform,out var floor);Check(sling.TryLaunch(floor.point),"voo real iniciado");lastY=p.transform.position.y;Next(2);break;
    case 2:
     var trail=p.GetComponentsInChildren<TrailRenderer>().FirstOrDefault(t=>t.name=="Rastro de lã nas costas");if(trail && trail.emitting && trail.positionCount>1)trailSeen=true;
     if(p.transform.position.y<lastY && sling.Phase==PlayerSlingshotController.Stage.Flying){var a=p.GetComponent<CatFighter>().Animator;if(a.GetCurrentAnimatorStateInfo(0).IsName("FallDoubleJump") || a.GetNextAnimatorStateInfo(0).IsName("FallDoubleJump"))fallPose=true;}lastY=p.transform.position.y;
     if(sling.Active)return;Check(landed,"lançamento termina em pouso válido");Check(fallPose,"descida usa FallDoubleJump");Check(trailSeen,"rastro emite nas costas durante voo");Check(trail && !trail.emitting,"pouso interrompe emissão do rastro");sling.Landed-=OnLand;Next(3);break;
    case 3:
     if(Time.realtimeSinceStartup-at<.4f)return;Check(p.GetComponent<AdventurePlayerInput>().SlingshotActive==false,"controle devolvido após retorno da câmera");Finish(null);break;
   }
  }catch(Exception e){Finish(e.ToString());}
 }
 static void OnLand(SlingshotSite s){landed=true;}
 static void Finish(string error){EditorApplication.update-=Tick;File.WriteAllText("Temp/ImpactValidation/sling-results.txt",string.Join("\n",checks)+"\n"+(error==null?"PASSED":"FAILED "+error));}
}
