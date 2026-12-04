using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Reflection;
using HoAndTheBells.World;
using HoAndTheBells.Player;
using HoAndTheBells.Party;
using HoAndTheBells.Combat;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;
public sealed class ValidateCampaignPresentation
{
 private int phase;private float at,start,paused,clock;private CampaignScene scene;private PartyController party;private YarnAbility yarn;private YarnAnchorFlight flight;private DesfiadorBoss boss;private GameObject cover;
 private readonly List<string> checks=new List<string>();
 public static void Begin(){var t=new ValidateCampaignPresentation();if(!Application.isPlaying || string.IsNullOrEmpty(CampaignStore.RootOverride))throw new Exception("Temporary Play session required");if(!CampaignStore.Continue())throw new Exception("Save required");PartySession.ReloadProfile();IslandTravel.Load(CampaignStore.Data.scene);t.at=t.start=Time.realtimeSinceStartup;EditorApplication.update+=t.Tick;}
 private void Check(bool c,string s){if(!c)throw new Exception(s);checks.Add(s);}
 private void Next(int p){phase=p;at=Time.realtimeSinceStartup;clock=Time.time;}
 private Vector3 Ground(Vector3 p){if(!SlingshotTrajectory.Ground(p+Vector3.up*30,70,party.transform,out var hit))throw new Exception("floor");return hit.point;}
 private void Place(Vector3 p){var m=party.GetComponent<AdventurePlayerMotor>();m.ResetToPose(Ground(p)-Vector3.up*.16f,Quaternion.identity);m.Simulate(Vector2.zero,false,false,.1f);party.GetComponent<AdventurePlayerInput>().SetControlEnabled(false);}
 private void Tick()
 {
  try{
   if(Time.realtimeSinceStartup-start>130)throw new Exception("timeout phase "+phase);
   switch(phase){
    case 0:
     scene=CampaignScene.Instance;if(!scene || !scene.Ready || scene.Sequencing)return;party=PartyController.Instance;
     Check(party.GetComponent<CatHealth>().Current==7,"Continue recupera equipe e conclui chegada");CampaignStore.Data.events.Remove("opening");scene.StartCoroutine(scene.Play(scene.opening));
     Object.FindAnyObjectByType<HoAndTheBells.UI.PauseMenuController>().Pause();paused=(float)Object.FindAnyObjectByType<UnityEngine.Playables.PlayableDirector>().time;Next(1);break;
    case 1:
     if(Time.realtimeSinceStartup-at<.6f)return;Check(Mathf.Abs((float)Object.FindAnyObjectByType<UnityEngine.Playables.PlayableDirector>().time-paused)<.03f,"pausa suspende Timeline");
     Object.FindAnyObjectByType<HoAndTheBells.UI.PauseMenuController>().Resume();scene.SkipCurrent();Next(2);break;
    case 2:
     if(scene.Sequencing)return;Check(CampaignStore.HasEvent("opening") && !party.GetComponent<AdventurePlayerInput>().CampaignActive,"pular cutscene conclui uma vez e libera controle");
     var book=Object.FindAnyObjectByType<CampaignBook>();Place(book.transform.position+Vector3.back*1.4f);book.Open();Check(book.IsOpen,"livro abre após Continue");book.Save();
     ScreenCapture.CaptureScreenshot("Screenshots/Campaign/book-village-4x3.png");book.TryClose();
     var anchor=Object.FindAnyObjectByType<YarnAnchor>();Place(anchor.transform.position+Vector3.back*4);party.appearance.needle=false;party.appearance.Apply();
     var brain=Camera.main.GetComponent<Unity.Cinemachine.CinemachineBrain>();brain.enabled=false;Camera.main.transform.position=party.GetComponent<AdventurePlayerLook>().EyeTarget.position;Camera.main.transform.LookAt(anchor.AimPoint);
     yarn=party.GetComponent<YarnAbility>();flight=party.GetComponent<YarnAnchorFlight>();yarn.Tick(true,false,.01f);Check(yarn.Target==anchor,"mira identifica a âncora");yarn.Tick(false,true,.016f);Check(!flight.Active,"carga insuficiente não lança");
     yarn.Tick(true,false,2.05f);Check(yarn.Ready,"carga completa reconhece alcance da âncora");yarn.Tick(false,true,.016f);Check(flight.Active,"soltar a lã inicia impulso real");brain.enabled=true;Next(3);break;
    case 3:
     if(flight.Active)return;Check(party.GetComponent<AdventurePlayerInput>().SlingshotActive==false,"pouso da âncora devolve controle");
     var a=Object.FindAnyObjectByType<YarnAnchor>();Place(a.transform.position+Vector3.back*4);var obstruction=GameObject.CreatePrimitive(PrimitiveType.Cube);obstruction.transform.position=a.landing.position+Vector3.up*.7f;obstruction.transform.localScale=Vector3.one*1.5f;Physics.SyncTransforms();Check(!flight.TryPlan(a,out _),"chegada ocupada rejeita impulso");Object.Destroy(obstruction);
     CampaignStore.Data.events.Remove("boss-defeated");CampaignStore.Mark("boss-intro");IslandTravel.Load(IslandTravel.TempleScene);Next(4);break;
    case 4:
     scene=CampaignScene.Instance;if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=IslandTravel.TempleScene || !scene.Ready || scene.Sequencing)return;
     party=PartyController.Instance;boss=Object.FindAnyObjectByType<DesfiadorBoss>();Place(boss.transform.position+Vector3.back*4);party.GetComponent<CatHealth>().RestoreAll();foreach(var f in party.Followers.Values)if(f)f.gameObject.SetActive(false);
     typeof(DesfiadorBoss).GetField("timer",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(boss,0f);Next(5);break;
    case 5:
     if(party.GetComponent<CatHealth>().Current>=7){if(Time.time-clock>6)throw new Exception("boss did not hit");return;}
     Check(party.GetComponent<CatHealth>().Current==6,"golpe real do chefe causa um coração");party.GetComponent<CatHealth>().RestoreAll();
     cover=GameObject.CreatePrimitive(PrimitiveType.Cube);cover.transform.position=boss.transform.position+new Vector3(0,1.5f,-2);cover.transform.localScale=new Vector3(3,3,.5f);Physics.SyncTransforms();Next(6);break;
    case 6:
     if(Time.time-clock<4.5f)return;Check(party.GetComponent<CatHealth>().Current==7,"cobertura bloqueia golpe do chefe");Object.Destroy(cover);
     Check(!boss.VulnerableRing && Object.FindAnyObjectByType<BossYarnRing>()==null,"argola antiga removida do encontro");Check(boss.ReceiveBomb(633001,boss.transform.position,7) && boss.State==DesfiadorBoss.BossState.Stunned,"bomba interrompe chefe na recuperação");Check(!boss.ReceiveBomb(633001,boss.transform.position,7),"mesma explosão não retira outro guizo");
     Finish(null);break;
   }
  }catch(Exception e){Finish(e.ToString());}
 }
 private void Finish(string error){EditorApplication.update-=Tick;Time.timeScale=1;File.WriteAllText("Temp/CampaignValidation/presentation-results.txt",string.Join("\n",checks.Select(x=>"PASS "+x))+"\n"+(error==null?"PASSED":"FAILED phase "+phase+"\n"+error));Debug.Log(error==null?"Campaign presentation validation passed":"Campaign presentation validation: "+error);}
}
