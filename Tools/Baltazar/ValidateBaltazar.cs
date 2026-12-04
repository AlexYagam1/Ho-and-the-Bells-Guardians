using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using UnityEditor;
using HoAndTheBells.NPC;
using HoAndTheBells.Party;
using HoAndTheBells.Player;
using HoAndTheBells.World;
using HoAndTheBells.Combat;
public static class ValidateBaltazar
{
 const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
 static int phase,frame;static float at,scaledAt;static List<string> checks=new List<string>();
 static Dictionary<Transform,Pose> poses;static Pose stagePose;static BaltazarResident resident;static CatDialogueActor actor;static Vector3 residentStart;static int coins;static bool sawBaltazar,sawHop;
 static T Read<T>(object o,string field)=>(T)o.GetType().GetField(field,Flags).GetValue(o);
 static void Check(bool good,string text){if(!good)throw new Exception(text);checks.Add("PASS "+text);}
 static void Next(int n){phase=n;at=Time.realtimeSinceStartup;}
 static void Snapshot(NarrativeStaging s){poses=Read<Dictionary<Transform,Pose>>(s,"poses").ToDictionary(k=>k.Key,k=>k.Value);stagePose=Read<Pose>(s,"stagePose");}
 static void Restored(CampaignScene c)
 {
  Check(poses.All(x=>x.Key && Vector3.Distance(x.Key.localPosition,x.Value.position)<.001f && Quaternion.Angle(x.Key.localRotation,x.Value.rotation)<.1f),"poses e rotações restauradas ao terminar/pular");
  Check(Vector3.Distance(c.stage.position,stagePose.position)<.001f && Quaternion.Angle(c.stage.rotation,stagePose.rotation)<.1f,"palco restaura posição e rotação");
 }
 static void Floor(CampaignScene c)
 {
  foreach(var a in c.stage.GetComponentsInChildren<CatAppearance>())Check(a.transform.position.y<.3f && a.transform.position.y>=0,"ator "+a.name+" permanece no piso da arena");
 }
 public static void Begin(){if(!CampaignStore.Root.Contains("BaltazarValidation"))throw new Exception("temporary profile required");frame=Time.frameCount;Next(0);EditorApplication.update+=Tick;}
 static void Tick()
 {
  try
  {
   if(Time.realtimeSinceStartup-at>(phase==8?90:55))throw new Exception("timeout "+phase);
   var c=CampaignScene.Instance;var p=PartyController.Instance;if(!c || !c.Ready || !p)return;var s=c.GetComponent<NarrativeStaging>();
   switch(phase)
   {
    case 0:
     if(!c.Sequencing || Time.frameCount<=frame+2)return;Check(Time.frameCount>frame,"Play avança frames");Check(s.templeActors.Length==3 && s.templeActors.All(m=>m.transform.position.y<.1f),"três marcas autoradas no chão");
     CampaignStore.Data.tutorial=10;Snapshot(s);scaledAt=Time.time;Time.timeScale=3;Next(1);break;
    case 1:
     if(c.Sequencing)
     {
      if(Time.time-scaledAt>13 && !File.Exists("Screenshots/Baltazar/arena.png")){Floor(c);ScreenCapture.CaptureScreenshot("Screenshots/Baltazar/arena.png");}
      return;
     }
     Check(Time.time-scaledAt>=29,"apresentação assistida integralmente");Restored(c);Check(CampaignStore.HasEvent("boss-intro") && !p.GetComponent<AdventurePlayerInput>().CampaignActive,"apresentação registra evento e devolve controle");
     UnityEngine.Object.FindAnyObjectByType<DesfiadorBoss>().enabled=false;CampaignStore.Data.events.Remove("boss-intro");c.StartCoroutine(c.Play(c.bossIntro));Snapshot(s);Next(2);break;
    case 2:
     if(Time.realtimeSinceStartup-at<.2f)return;Floor(c);c.SkipCurrent();Next(3);break;
    case 3:
     if(c.Sequencing)return;Restored(c);Check(!p.GetComponent<AdventurePlayerInput>().CampaignActive,"pulo da apresentação restaura input");c.StartCoroutine(c.Play(c.templeVictory));Snapshot(s);scaledAt=Time.time;Next(4);break;
    case 4:
     if(c.Sequencing)
     {
      if(Time.realtimeSinceStartup-at>.7f && !File.Exists("Screenshots/Baltazar/redemption.png"))
      {
       Floor(c);var giant=c.stage.GetComponentsInChildren<CatAppearance>().First(a=>a.name=="Desfiador");Check(giant.personality==c.redeemedBoss,"redenção usa aparência amigável");Check(!giant.GetComponentsInChildren<SkinnedMeshRenderer>().Any(r=>r.name=="Agulha" && r.gameObject.activeInHierarchy),"gigante redimido guarda a agulha");ScreenCapture.CaptureScreenshot("Screenshots/Baltazar/redemption.png");
      }
      return;
     }
     Check(Time.time-scaledAt>=15,"redenção assistida integralmente");Restored(c);CampaignStore.Data.events.Remove("temple-victory");c.StartCoroutine(c.Play(c.templeVictory));Snapshot(s);Next(5);break;
    case 5:
     if(Time.realtimeSinceStartup-at<.2f)return;Floor(c);c.SkipCurrent();Next(6);break;
    case 6:
     if(c.Sequencing)return;Restored(c);Check(!p.GetComponent<AdventurePlayerInput>().CampaignActive,"pulo da redenção restaura input");CampaignStore.Mark("opening");c.BossDefeated();Next(7);break;
    case 7:
     if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=IslandTravel.BaseScene || !c.Sequencing)return;
     resident=UnityEngine.Object.FindAnyObjectByType<BaltazarResident>();Check(resident && !resident.resident.activeInHierarchy,"morador não duplica ator durante celebração");Check(c.ending.seconds==60 && c.ending.lines.Length==9,"encerramento preserva duração e falas principais");scaledAt=Time.time;Next(8);break;
    case 8:
     if(c.Sequencing)
     {
      Check(!resident.resident.activeInHierarchy,"residente permanece oculto enquanto final toca");
      string text=Read<Text>(c,"text").text;
      if(text.StartsWith(c.redeemedBoss.DisplayName+":"))
      {
       sawBaltazar=true;Check(Read<string>(s,"speaker")=="Desfiador","nome Baltazar mantém vínculo ao ator Desfiador");
       var giant=c.stage.GetComponentsInChildren<CatAppearance>().First(a=>a.name=="Desfiador");
       var starts=Read<Dictionary<Transform,Vector3>>(s,"starts");sawHop|=giant.transform.localPosition.y-starts[giant.transform].y>.025f;
       if(!File.Exists("Screenshots/Baltazar/ending.png"))ScreenCapture.CaptureScreenshot("Screenshots/Baltazar/ending.png");
      }
      return;
     }
     Check(Time.time-scaledAt>=55,"encerramento assistido sem pular");Check(sawBaltazar && sawHop,"Baltazar aparece com nome próprio e gesto de fala");Check(CampaignStore.Data.finished && resident.resident.activeInHierarchy,"morador ativado após créditos");
     actor=resident.resident.GetComponent<CatDialogueActor>();Check(actor.Personality==c.redeemedBoss && actor.Personality.CatId=="baltazar","identidade centralizada e ID estável");Check(actor.CanTalk && actor.GetComponent<NavMeshAgent>().isOnNavMesh,"morador está navegável e pode conversar");
     Check(!actor.GetComponent<CatFighter>() && !actor.GetComponent<EnemyBrain>() && !actor.GetComponent<VillageMerchant>(),"morador não tem combate, contrato ou recompensa");Check(actor.GetComponent<CapsuleCollider>().height==4.5f,"colisão acompanha porte gigante");
     Check(UnityEngine.Object.FindObjectsByType<BaltazarResident>().Length==1,"existe um único Baltazar residente");
     residentStart=actor.transform.position;coins=PartySession.Coins;
     var point=actor.transform.position+actor.transform.forward*2.3f;if(!SlingshotTrajectory.Ground(point+Vector3.up*3,8,p.transform,out var hit))throw new Exception("approach ground");
     p.GetComponent<AdventurePlayerMotor>().ResetToPose(hit.point-Vector3.up*.16f,Quaternion.LookRotation(Vector3.ProjectOnPlane(actor.transform.position-hit.point,Vector3.up)));Next(9);break;
    case 9:
     if(Time.realtimeSinceStartup-at<.6f)return;Check(Vector3.Distance(residentStart,actor.transform.position)<.05f,"Baltazar permanece em seu espaço sem rotas pela vila");
     var camera=Camera.main;camera.transform.position=p.transform.position+Vector3.up*1.2f;camera.transform.LookAt(actor.transform.position+Vector3.up*1.8f);
     var dialogue=UnityEngine.Object.FindAnyObjectByType<CatDialogueController>();Check(dialogue.FindTarget()==actor,"mira reconhece Baltazar ao alcance");Check(dialogue.Begin(actor),"E usa sistema existente de conversa");Check(Read<string[]>(dialogue,"lines").Length==3,"primeira conversa conta retorno e agradecimento");Next(10);break;
    case 10:
     if(Time.realtimeSinceStartup-at<.7f)return;ScreenCapture.CaptureScreenshot("Screenshots/Baltazar/dialogue.png");Next(14);break;
    case 14:
     if(Time.realtimeSinceStartup-at<.2f)return;UnityEngine.Object.FindAnyObjectByType<CatDialogueController>().Skip();Next(11);break;
    case 11:
     var d=UnityEngine.Object.FindAnyObjectByType<CatDialogueController>();if(d.HasConversation)return;
     Check(CampaignStore.HasEvent("dialogue:baltazar:welcome"),"primeira conversa concluída tem progresso próprio");Check(d.Begin(actor),"segunda conversa disponível");Check(Read<string[]>(d,"lines").Length==1,"conversas seguintes usam falas contextuais");d.Skip();Next(12);break;
    case 12:
     if(UnityEngine.Object.FindAnyObjectByType<CatDialogueController>().HasConversation)return;Check(PartySession.Coins==coins,"conversas não concedem moedas");
     CampaignStore.Data.events.Remove("dialogue:baltazar:welcome");Check(CampaignStore.Save(false) && CampaignStore.Continue(),"save final antigo sem progresso de Baltazar é compatível");UnityEngine.SceneManagement.SceneManager.LoadScene(IslandTravel.BaseScene);Next(13);break;
    case 13:
     if(Time.realtimeSinceStartup-at<.8f)return;resident=UnityEngine.Object.FindAnyObjectByType<BaltazarResident>();if(!resident || !resident.resident.activeInHierarchy)return;
     Check(!c.Sequencing && CampaignStore.HasEvent("ending"),"save final não repete encerramento");Check(UnityEngine.Object.FindObjectsByType<BaltazarResident>().Length==1 && resident.resident.GetComponent<CatDialogueActor>().CanTalk,"save concluído carrega único morador acessível");
     Check(!resident.appearance.GetComponentsInChildren<SkinnedMeshRenderer>().Any(r=>r.name=="Agulha" && r.gameObject.activeInHierarchy),"morador mantém agulha guardada após recarregar");Finish(null);break;
   }
  }catch(Exception e){Finish(e.ToString());}
 }
 static void Finish(string error){EditorApplication.update-=Tick;Time.timeScale=1;File.WriteAllText("Temp/BaltazarValidation/results.txt",string.Join("\n",checks.Distinct())+"\n"+(error==null?"PASSED":"FAILED phase "+phase+" "+error));}
}
