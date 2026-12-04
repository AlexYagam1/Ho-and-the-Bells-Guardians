using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using HoAndTheBells.World;
using HoAndTheBells.Party;
using HoAndTheBells.Player;
using HoAndTheBells.Combat;
public static class ValidateImpactNarrative
{
 static int phase;static float at,pauseTime;static bool fading,blackOnBase;static List<string> checks=new List<string>();
 static void Check(bool good,string note){if(!good)throw new Exception(note);checks.Add("PASS "+note);}
 static void Next(int n){phase=n;at=Time.realtimeSinceStartup;}
 public static void Begin(){if(!CampaignStore.Root.Contains("ImpactValidation"))throw new Exception("test profile");phase=0;at=Time.realtimeSinceStartup;EditorApplication.update+=Tick;}
 static float Opacity(){var go=GameObject.Find("Cortina de transição");return go?go.GetComponent<CanvasGroup>().alpha:0;}
 static void Tick()
 {
  try{
   if(Time.realtimeSinceStartup-at>40)throw new Exception("timeout "+phase);
   var chapter=CampaignScene.Instance;var p=PartyController.Instance;if(!chapter || !chapter.Ready || !p)return;
   switch(phase)
   {
    case 0:
     if(p.Busy)return;var gem=UnityEngine.Object.FindAnyObjectByType<GemPickup>();Check(gem.Collect(),"esmeralda concedida uma vez");Next(1);break;
    case 1:
     if(!chapter.Sequencing)return;Check(chapter.emerald && chapter.emerald.seconds==18,"sequência própria de dezoito segundos");Check(GameObject.Find("Fios da esmeralda"),"joia animada com partículas na apresentação");Check(!UnityEngine.Object.FindObjectsByType<Canvas>().First(c=>c.name=="Equipe e moedas").enabled,"HUD oculto durante apresentação");
     if(Time.realtimeSinceStartup-at<2)return;Directory.CreateDirectory("Screenshots/Impact");ScreenCapture.CaptureScreenshot("Screenshots/Impact/emerald.png");pauseTime=(float)UnityEngine.Object.FindAnyObjectByType<UnityEngine.Playables.PlayableDirector>().time;Time.timeScale=0;Next(2);break;
    case 2:
     if(Time.realtimeSinceStartup-at<.4f)return;Check(Mathf.Abs((float)UnityEngine.Object.FindAnyObjectByType<UnityEngine.Playables.PlayableDirector>().time-pauseTime)<.01f,"pausa suspende sequência da esmeralda");Time.timeScale=1;chapter.SkipCurrent();Next(3);break;
    case 3:
     if(chapter.Sequencing)return;Check(CampaignStore.HasEvent("emerald") && GemProgress.Has("emerald"),"pular mantém joia e resultado narrativo");Check(!UnityEngine.Object.FindAnyObjectByType<GemPickup>().Collect(),"não repete coleta");
     CampaignStore.Mark("boss-intro");IslandTravel.Load(IslandTravel.TempleScene);Next(4);break;
    case 4:
     if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=IslandTravel.TempleScene || p.Busy)return;
     var giant=UnityEngine.Object.FindAnyObjectByType<DesfiadorBoss>();for(int hit=0;hit<3;hit++)Check(giant.ReceiveBomb(929001+hit,giant.transform.position,7),"derrota do chefe pelo receptor de bombas");Next(5);break;
    case 5:
     if(!chapter.Sequencing)return;if(Time.realtimeSinceStartup-at<1)return;chapter.SkipCurrent();Next(6);break;
    case 6:
     float alpha=Opacity();if(alpha>0 && alpha<1)fading=true;
     if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=IslandTravel.BaseScene)return;if(alpha>.95f)blackOnBase=true;
     if(!chapter.Sequencing)return;if(alpha>.01f)return;
     Check(fading,"fade progressivo antes da viagem");Check(blackOnBase,"preto preservado na chegada à vila");Check(!p.GetComponent<AdventurePlayerInput>().HasControl,"encerramento assume controle antes de revelar");
     Check(Vector3.Distance(chapter.GetComponent<NarrativeStaging>().celebration.position,UnityEngine.Object.FindAnyObjectByType<CampaignBook>().transform.position)>10,"palco final afastado do livro e quadro");Next(7);break;
    case 7:
     if(Time.realtimeSinceStartup-at<2)return;ScreenCapture.CaptureScreenshot("Screenshots/Impact/ending.png");Next(8);break;
    case 8:
     chapter.SkipCurrent();Next(9);break;
    case 9:
     if(chapter.Sequencing)return;Check(CampaignStore.Data.finished && CampaignStore.HasEvent("ending"),"final pulado registra conclusão uma vez");Check(!p.GetComponent<AdventurePlayerInput>().CampaignActive && Opacity()<.01f,"câmera e controle restaurados sem preto residual");Finish(null);break;
   }
  }catch(Exception e){Time.timeScale=1;Finish(e.ToString());}
 }
 static void Finish(string error){EditorApplication.update-=Tick;File.WriteAllText("Temp/ImpactValidation/narrative-results.txt",string.Join("\n",checks.Distinct())+"\n"+(error==null?"PASSED":"FAILED phase "+phase+" "+error));}
}
