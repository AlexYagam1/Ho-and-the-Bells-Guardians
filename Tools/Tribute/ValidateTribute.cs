using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEditor;
using HoAndTheBells.World;
using HoAndTheBells.UI;
public static class ValidateTribute
{
 const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 static readonly List<string> checks=new List<string>();static CampaignBook book;static TributeCreditsController credits;static Button button;static AudioSource probe;
 static int phase,frame,photos;static float at,watchAt,pausedElapsed,pausedAudio,initialAmbience;static bool fourThree,photoShot,finalShot,messageShot;static object group;static EditorWindow gameView;static PropertyInfo selectedSize;static int originalSize,originalTotal,builtins;static int originalWidth,originalHeight;
 static T Read<T>(object o,string field)=>(T)o.GetType().GetField(field,Flags).GetValue(o);
 static void Check(bool pass,string label){if(!pass)throw new Exception(label);checks.Add("PASS "+label);}
 static void Next(int value){phase=value;at=Time.realtimeSinceStartup;}
 static Rect World(RectTransform rt){var corners=new Vector3[4];rt.GetWorldCorners(corners);return new Rect(corners[0].x,corners[0].y,corners[2].x-corners[0].x,corners[2].y-corners[0].y);}
 static void Resolution(int w,int h)
 {
  var assembly=typeof(Editor).Assembly;
  if(group==null)
  {
   var type=assembly.GetType("UnityEditor.GameViewSizes");var singleton=typeof(ScriptableSingleton<>).MakeGenericType(type);var instance=singleton.GetProperty("instance",BindingFlags.Public|BindingFlags.Static|BindingFlags.FlattenHierarchy).GetValue(null);
   group=type.GetMethod("GetGroup").Invoke(instance,new[]{Enum.Parse(assembly.GetType("UnityEditor.GameViewSizeGroupType"),"Standalone")});
   gameView=EditorWindow.GetWindow(assembly.GetType("UnityEditor.GameView"));selectedSize=gameView.GetType().GetProperty("selectedSizeIndex",Flags);originalSize=(int)selectedSize.GetValue(gameView);originalTotal=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null);builtins=(int)group.GetType().GetMethod("GetBuiltinCount").Invoke(group,null);
  }
  var size=Activator.CreateInstance(assembly.GetType("UnityEditor.GameViewSize"),new object[]{Enum.Parse(assembly.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"),w,h,"Tribute QA "+w+"x"+h});group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});
  int index=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null)-1;selectedSize.SetValue(gameView,index);gameView.Repaint();
 }
 static void LayoutCheck(string ratio)
 {
  Canvas.ForceUpdateCanvases();var text=World(credits.TextViewport);var image=World(credits.PhotoImage.rectTransform);var label=World(credits.TestimonyLabel.rectTransform);
  Check(text.width>0 && text.height>0 && label.height>0,"letreiro tem conteúdo e recorte válido em "+ratio);
  Check(image.xMax<text.xMin || image.xMin>text.xMax,"fotografia não cobre texto em "+ratio);
  Check(credits.PhotoImage.preserveAspect && credits.TogetherImage.preserveAspect,"fotos preservam proporção em "+ratio);
  Check(credits.TestimonyLabel.color==Color.white && !credits.TestimonyLabel.supportRichText,"fonte branca e depoimento sem interpretação de marcação");
 }
 public static void Begin()
 {
  if(!CampaignStore.Root.Contains("TributeValidation"))throw new Exception("temporary profile required");frame=Time.frameCount;originalWidth=Screen.width;originalHeight=Screen.height;initialAmbience=GamePreferences.AmbienceVolume;Resolution(1920,1080);Next(0);EditorApplication.update+=Tick;
 }
 static void Tick()
 {
  try
  {
   if(Time.realtimeSinceStartup-at>(phase==3?145:25))throw new Exception("timeout "+phase);
   book=UnityEngine.Object.FindObjectsByType<CampaignBook>().FirstOrDefault(b=>b.titleScreen);if(!book || !book.IsOpen || book.Credits==null)return;credits=book.Credits;
   switch(phase)
   {
    case 0:
     if(Screen.width!=1920 || Screen.height!=1080 || Time.frameCount<frame+3)return;
     Check(Time.frameCount>frame,"Play avança frames");var buttons=book.canvas.GetComponentsInChildren<Button>();Check(buttons.Length==5,"livro tem cinco opções");button=buttons.Single(b=>b.GetComponentInChildren<Text>().text=="Créditos");
     var settings=buttons.Single(b=>b.GetComponentInChildren<Text>().text=="Configurações");var exit=buttons.Single(b=>b.GetComponentInChildren<Text>().text=="Sair");Check(((RectTransform)button.transform).anchorMin.y<((RectTransform)settings.transform).anchorMin.y && ((RectTransform)button.transform).anchorMin.y>((RectTransform)exit.transform).anchorMin.y,"Créditos está entre Configurações e Sair");
     Check(UnityEngine.Object.FindObjectsByType<EventSystem>().Length==1,"um EventSystem preservado");Check(!CampaignStore.Active,"homenagem disponível sem campanha iniciada");
     ScreenCapture.CaptureScreenshot("Screenshots/Tribute/menu-16x9.png");Next(1);break;
    case 1:
     if(Time.realtimeSinceStartup-at<.2f)return;var audio=new GameObject("Silent menu audio probe");probe=audio.AddComponent<AudioSource>();probe.clip=book.creditsDefinition.music;probe.volume=0;probe.loop=true;probe.Play();EventSystem.current.SetSelectedGameObject(button.gameObject);button.onClick.Invoke();
     Check(credits.IsOpen && !book.canvas.gameObject.activeSelf,"botão abre homenagem e oculta livro");Check(!probe.isPlaying,"áudio anterior do menu é suspenso");Check(credits.MusicSource.outputAudioMixerGroup==book.creditsDefinition.ambience,"melodia roteada ao grupo Ambiente");
     Check(credits.TestimonyLabel.text==book.creditsDefinition.testimony.text.TrimEnd('\r','\n'),"depoimento exibido é literal");Check(credits.TestimonyLabel.text.Contains("em uma de suas fugas,") && credits.TestimonyLabel.text.Contains("desenvolvido feito") && credits.TestimonyLabel.text.Contains("calda volumosa") && credits.TestimonyLabel.text.Contains("me acom-... Eu os acompanhei crescendo."),"única substituição autorizada preservada");watchAt=Time.realtimeSinceStartup;Next(2);break;
    case 2:
     if(credits.Elapsed<5)return;LayoutCheck("16:9");pausedElapsed=credits.Elapsed;pausedAudio=credits.MusicSource.time;credits.TogglePause();Check(credits.Paused && !credits.MusicSource.isPlaying,"Espaço pausa animação e melodia");Next(4);break;
    case 4:
     if(Time.realtimeSinceStartup-at<.5f)return;Check(Mathf.Abs(credits.Elapsed-pausedElapsed)<.001f && Mathf.Abs(credits.MusicSource.time-pausedAudio)<.06f,"pausa mantém tempo e posição da música");credits.TogglePause();Check(!credits.Paused && credits.MusicSource.isPlaying,"retomada continua música");
     GamePreferences.SetAmbienceVolume(0);book.creditsDefinition.ambience.audioMixer.GetFloat("AmbienceVolume",out float db);Check(db<=-79,"volume Ambiente zero silencia melodia");GamePreferences.SetAmbienceVolume(initialAmbience);Next(3);break;
    case 3:
     if(!credits.IsOpen)
     {
      Check(Time.realtimeSinceStartup-watchAt>=110,"sequência completa assistida em tempo real");Check(photos==31 && finalShot && messageShot,"cinco fotos, imagem conjunta e mensagem percorridas");Check(book.canvas.gameObject.activeInHierarchy && probe.isPlaying && !credits.MusicSource.isPlaying,"retorno automático restaura livro e áudio anterior");Check(EventSystem.current.currentSelectedGameObject==button.gameObject,"foco retorna ao botão Créditos");
      button.onClick.Invoke();Check(credits.IsOpen && credits.Elapsed<.1f && !credits.Paused,"reabrir reinicia apresentação");credits.Close();Next(7);break;
     }
     if(credits.Stage==TributeCreditsController.CreditsStage.Scroll)
     {
      int index=credits.CurrentPhoto;if(index>=0){photos|=1<<index;Check(credits.PhotoImage.sprite==book.creditsDefinition.photos[index].image,"foto "+index+" segue ordem configurada");Check(Read<Text>(credits,"caption").text==(index<2?"Granulado":"Ho"),"foto "+index+" tem nome correto");}
      if(credits.Elapsed>12 && !photoShot){ScreenCapture.CaptureScreenshot("Screenshots/Tribute/roll-16x9.png");photoShot=true;}
      if(credits.Elapsed>21 && !fourThree){fourThree=true;Resolution(1280,960);Next(5);}
     }
     if(credits.Stage==TributeCreditsController.CreditsStage.FinalPhoto && credits.Elapsed>94 && !finalShot)
     {
      Check(!credits.TextViewport.gameObject.activeSelf,"foto conjunta só aparece após letreiro sair");Check(credits.TogetherImage.sprite==book.creditsDefinition.together,"sexta imagem é a foto conjunta");Check(credits.TogetherImage.rectTransform.localScale.x>1 && credits.TogetherImage.rectTransform.localScale.x<=1.061f,"foto final amplia suavemente sem exagero");ScreenCapture.CaptureScreenshot("Screenshots/Tribute/together.png");finalShot=true;
     }
     if(credits.Stage==TributeCreditsController.CreditsStage.FinalMessage && credits.Elapsed>104 && !messageShot)
     {Check(Read<Text>(credits,"message").text=="em agradecimento pelos meus dois pequenos, obrigado por jogar...","agradecimento final exato");ScreenCapture.CaptureScreenshot("Screenshots/Tribute/thanks.png");messageShot=true;}
     break;
    case 5:
     if(Screen.width!=1280 || Screen.height!=960 || Time.realtimeSinceStartup-at<.5f)return;LayoutCheck("4:3");ScreenCapture.CaptureScreenshot("Screenshots/Tribute/roll-4x3.png");pausedElapsed=credits.Elapsed;Time.timeScale=0;Next(6);break;
    case 6:
     if(Time.realtimeSinceStartup-at<.3f)return;Check(credits.Elapsed>pausedElapsed+.15f,"letreiro independe do TimeScale do jogo");Time.timeScale=1;Resolution(1920,1080);Next(3);break;
    case 7:
     if(credits.IsOpen)return;Check(book.canvas.gameObject.activeInHierarchy && probe.isPlaying,"saída antecipada restaura menu");button.onClick.Invoke();credits.TogglePause();credits.Close();Next(8);break;
    case 8:
     if(credits.IsOpen)return;Check(!credits.Paused && book.canvas.gameObject.activeInHierarchy,"sair enquanto pausado não prende interface");Check(!Directory.Exists(CampaignStore.Root) || Directory.GetFiles(CampaignStore.Root,"*.json*").Length==0,"créditos não criam save ou progresso");Finish(null);break;
   }
  }catch(Exception e){Finish(e.ToString());}
 }
 static void Finish(string error)
 {
  EditorApplication.update-=Tick;Time.timeScale=1;GamePreferences.SetAmbienceVolume(initialAmbience);
  if(credits && credits.IsOpen)credits.Close();if(probe)UnityEngine.Object.Destroy(probe.gameObject);
  if(group!=null){selectedSize.SetValue(gameView,originalSize);int count=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null);while(count>originalTotal){group.GetType().GetMethod("RemoveCustomSize").Invoke(group,new object[]{count-1});count--;}gameView.Repaint();}
  File.WriteAllText("Temp/TributeValidation/results.txt",string.Join("\n",checks.Distinct())+"\n"+(error==null?"PASSED":"FAILED phase "+phase+" "+error));
 }
}
