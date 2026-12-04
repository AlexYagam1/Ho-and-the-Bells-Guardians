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
using HoAndTheBells.Combat;
public static class ValidateVillageEconomy
{
 static int phase,frame;static float at;static List<string> checks=new List<string>();static SafeRecruitmentZone zone;static RecruitmentMenu menu;static PartyController p;static int before;
 static void Check(bool good,string name){if(!good)throw new Exception(name);checks.Add("PASS "+name);}
 static void Next(int n){phase=n;at=Time.realtimeSinceStartup;frame=Time.frameCount;}
 static PartyPoster Poster(string id,int slot=-99)=>UnityEngine.Object.FindObjectsByType<PartyPoster>().First(c=>c.menu==menu && (id==null?c.slot==slot:c.id==id));
 static PointerEventData Drag(PartyPoster source){var e=new PointerEventData(EventSystem.current){pointerDrag=source.gameObject,position=new Vector2(650,400)};source.OnBeginDrag(e);source.OnDrag(e);return e;}
 static void Clean(){Check(!menu.HasDragGhost && !UnityEngine.Object.FindObjectsByType<RectTransform>().Any(r=>r.name=="Cartaz em arraste"),"sem cópia órfã após soltar/recriar cartazes");var cards=UnityEngine.Object.FindObjectsByType<PartyPoster>().Where(c=>c.menu==menu && !string.IsNullOrEmpty(c.id)).ToArray();Check(cards.Length==10 && cards.Select(c=>c.id).Distinct().Count()==10,"dez cartazes únicos após atualização");}
 public static void Begin(){if(!CampaignStore.Root.Contains("EconomyValidation"))throw new Exception("perfil isolado obrigatório");phase=0;at=Time.realtimeSinceStartup;EditorApplication.update+=Tick;}
 static void Tick()
 {
  try{
   if(Time.realtimeSinceStartup-at>30)throw new Exception("timeout "+phase);
   p=PartyController.Instance;var chapter=CampaignScene.Instance;if(!p || !chapter || !chapter.Ready || chapter.Sequencing)return;
   switch(phase)
   {
    case 0:
     if(p.Busy)return;Check(RecruitmentContracts.IsUnlocked("ho") && RecruitmentContracts.IsUnlocked("brasa") && !RecruitmentContracts.IsUnlocked("nimbo"),"início distingue gratuitos e contratos");
     zone=UnityEngine.Object.FindAnyObjectByType<SafeRecruitmentZone>();menu=zone.GetComponent<RecruitmentMenu>();p.GetComponent<AdventurePlayerMotor>().ResetToPose(zone.console.position+Vector3.back*2,Quaternion.identity);zone.Open();
     var source=Poster("brasa");var e=Drag(source);Check(menu.HasDragGhost,"arraste usa uma cópia centralizada");Poster(null,2).OnDrop(e);Check(menu.Draft[2]=="brasa","soltar adiciona gato ao slot");Next(1);break;
    case 1:
     if(Time.frameCount-frame<2)return;Clean();var hero=Poster("ho");Poster(null,-1).OnDrop(Drag(hero));Next(2);break;
    case 2:
     if(Time.frameCount-frame<2)return;Clean();Check(menu.Draft.Contains("ho"),"devolver irmão às reservas é rejeitado sem deixar cópia");var locked=Poster("nimbo");var le=Drag(locked);Check(!menu.HasDragGhost,"gato bloqueado não cria arraste");Poster(null,3).OnDrop(le);Check(!menu.Draft.Contains("nimbo"),"bloqueio validado ao soltar");
     Drag(Poster("brasa"));menu.EndPosterDrag();Next(3);break;
    case 3:
     if(Time.frameCount-frame<2)return;Clean();Drag(Poster("grao"));zone.Close();Next(4);break;
    case 4:
     if(Time.frameCount-frame<2)return;Check(!menu.HasDragGhost,"fechar quadro durante arraste limpa a cópia");
     var merchant=UnityEngine.Object.FindAnyObjectByType<VillageMerchant>();Check(merchant && merchant.indicator,"mercador e indicador azul instalados");
     Check(!RecruitmentContracts.Buy("nimbo",out _),"compra sem moedas rejeitada");PartySession.AddCoins(12);before=PartySession.Coins;Check(RecruitmentContracts.Buy("nimbo",out _),"contrato adquirido");Check(PartySession.Coins==before-3 && RecruitmentContracts.IsUnlocked("nimbo"),"compra debita preço exato e libera gato");before=PartySession.Coins;Check(!RecruitmentContracts.Buy("nimbo",out _) && PartySession.Coins==before,"compra repetida não cobra");
     Check(CampaignStore.Save(false) && CampaignStore.Continue(),"contrato salvo e relido");Check(RecruitmentContracts.IsUnlocked("nimbo"),"desbloqueio permanece após leitura");
     var old=new CampaignStore.SaveData{team=new[]{"grao","ho","neve"}};RecruitmentContracts.Migrate(old);Check(old.events.Contains("recruit-contract:neve"),"migração preserva gato selecionado anteriormente");
     p.GetComponent<AdventurePlayerMotor>().ResetToPose(merchant.transform.position+merchant.transform.forward*2,Quaternion.identity);Check(merchant.Open(),"loja abre com controle bloqueado");Check(p.GetComponent<AdventurePlayerInput>().RecruitmentActive,"loja libera cursor e bloqueia gameplay");merchant.Close();Check(!p.GetComponent<AdventurePlayerInput>().RecruitmentActive,"fechar loja restaura input");Finish(null);break;
   }
  }catch(Exception e){Finish(e.ToString());}
 }
 static void Finish(string error){EditorApplication.update-=Tick;File.WriteAllText("Temp/EconomyValidation/results.txt",string.Join("\n",checks)+"\n"+(error==null?"PASSED":"FAILED "+error));}
}
