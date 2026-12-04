using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using HoAndTheBells.World;
using HoAndTheBells.Party;
using HoAndTheBells.Player;
using HoAndTheBells.NPC;
public static class ValidatePolishScenes
{
 static int phase;static float at;static List<string> checks=new List<string>();static float pausedTime;
 static void Check(bool value,string name){if(!value)throw new Exception(name);checks.Add("PASS "+name);}
 static void Next(int n){phase=n;at=Time.realtimeSinceStartup;}
 public static void Begin(){if(!CampaignStore.Root.Contains("PolishValidation"))throw new Exception("test root");phase=0;at=Time.realtimeSinceStartup;EditorApplication.update+=Tick;}
 static void Tick()
 {
  try{
   if(Time.realtimeSinceStartup-at>30)throw new Exception("timeout "+phase);
   var p=PartyController.Instance;var scene=CampaignScene.Instance;if(!p || !scene || !scene.Ready)return;
   switch(phase)
   {
    case 0:
     var dialogue=UnityEngine.Object.FindAnyObjectByType<CatDialogueController>();dialogue.Abort();if(p.Busy)return;
     var zone=UnityEngine.Object.FindAnyObjectByType<SafeRecruitmentZone>();var m=p.GetComponent<AdventurePlayerMotor>();m.ResetToPose(zone.console.position+Vector3.back*2,Quaternion.identity);zone.Open();
     var menu=zone.GetComponent<RecruitmentMenu>();var source=UnityEngine.Object.FindObjectsByType<PartyPoster>().First(x=>x.id=="cosmo");var target=UnityEngine.Object.FindObjectsByType<PartyPoster>().First(x=>x.slot==2);
     var pointer=new PointerEventData(EventSystem.current){pointerDrag=source.gameObject,position=new Vector2(600,400)};
     ExecuteEvents.Execute(source.gameObject,pointer,ExecuteEvents.beginDragHandler);ExecuteEvents.Execute(source.gameObject,pointer,ExecuteEvents.dragHandler);ExecuteEvents.Execute(target.gameObject,pointer,ExecuteEvents.dropHandler);ExecuteEvents.Execute(source.gameObject,pointer,ExecuteEvents.endDragHandler);
     Check(menu.Draft[2]=="cosmo","eventos reais de arrastar e soltar substituem cartaz");zone.Close();
     CampaignStore.Data.events.Remove("opening");scene.StartCoroutine(scene.Play(scene.opening));Next(1);break;
    case 1:
     if(Time.realtimeSinceStartup-at<8)return;
     Check(scene.Sequencing,"cutscene executa com Timeline");
     Check(!UnityEngine.Object.FindObjectsByType<Canvas>().First(c=>c.name=="Equipe e moedas").enabled,"party e moedas ficam ocultas");
     Check(p.Followers.Values.All(f=>!f || f.GetComponentsInChildren<Renderer>().All(r=>r.forceRenderingOff)),"companheiros não atravessam a encenação");
     Check(scene.stage.GetComponentsInChildren<CatAppearance>().Count()==3,"abertura mostra apenas os três interlocutores");
     var title=UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Text>().First(t=>t.text=="O presente");Check(((RectTransform)title.transform).anchorMin.y>.8f,"título separado no alto à esquerda");
     Check(!scene.stage.Find("Cachecol dourado"),"cubo amarelo removido");ScreenCapture.CaptureScreenshot("Screenshots/Polish/opening-final.png");
     var d=UnityEngine.Object.FindAnyObjectByType<UnityEngine.Playables.PlayableDirector>();pausedTime=(float)d.time;Time.timeScale=0;Next(2);break;
    case 2:
     if(Time.realtimeSinceStartup-at<.4f)return;
     Check(Mathf.Abs((float)UnityEngine.Object.FindAnyObjectByType<UnityEngine.Playables.PlayableDirector>().time-pausedTime)<.01f,"pausa suspende Timeline");Time.timeScale=1;scene.SkipCurrent();Next(3);break;
    case 3:
     if(scene.Sequencing)return;
     Check(CampaignStore.HasEvent("opening"),"pular registra resultado narrativo");Check(!p.GetComponent<AdventurePlayerInput>().CampaignActive,"fim restaura controle");
     CampaignStore.Data.events.Remove("departure");scene.StartCoroutine(scene.Play(scene.departure));Next(4);break;
    case 4:
     if(Time.realtimeSinceStartup-at<1)return;Check(scene.Sequencing,"partida usa sequência própria");scene.SkipCurrent();Next(5);break;
    case 5:
     if(scene.Sequencing)return;
     Check(CampaignStore.HasEvent("departure"),"partida pode ser pulada e concluída");
     File.WriteAllText("Temp/PolishValidation/cinematic-results.txt",string.Join("\n",checks)+"\nPASSED");EditorApplication.update-=Tick;break;
   }
  }catch(Exception e){Time.timeScale=1;EditorApplication.update-=Tick;File.WriteAllText("Temp/PolishValidation/cinematic-results.txt",string.Join("\n",checks)+"\nFAILED "+e);}
 }
}
