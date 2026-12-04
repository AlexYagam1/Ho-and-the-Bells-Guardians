using System.Collections.Generic;
using System.Linq;
using HoAndTheBells.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace HoAndTheBells.Party
{
 public sealed class RecruitmentMenu:MonoBehaviour
 {
  public SafeRecruitmentZone zone;
  public Transform boardSurface;
  public bool IsOpen=>canvas && canvas.gameObject.activeSelf;
  private Canvas canvas;private Text description;private RectTransform posters;
  private RectTransform dragGhost;
  public bool HasDragGhost=>dragGhost;
  private readonly List<string> draft=new List<string>();
  public string[] Draft=>draft.ToArray();
  private void Build()
  {
   if(canvas)return;
   var go=new GameObject("Cartazes da equipe",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster));
   go.transform.SetParent(boardSurface?boardSurface:transform,false);canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=Camera.main;
   var rect=(RectTransform)go.transform;rect.sizeDelta=new Vector2(1200,650);rect.localScale=Vector3.one*.0022f;
   GameUi.Label("COMPANHEIROS DE AVENTURA",rect,new Vector2(.04f,.91f),new Vector2(.96f,.99f),36).alignment=TextAnchor.MiddleCenter;
   description=GameUi.Label("",rect,new Vector2(.04f,.83f),new Vector2(.96f,.9f),21);description.alignment=TextAnchor.MiddleCenter;
   posters=GameUi.Node("Cartazes",rect,Vector2.zero,Vector2.one);
   GameUi.Button("Confirmar",rect,new Vector2(.54f,.02f),new Vector2(.77f,.09f),()=>Confirm());
   GameUi.Button("Voltar",rect,new Vector2(.79f,.02f),new Vector2(.97f,.09f),()=>zone.Close());
  }
  public void Open(){Build();draft.Clear();draft.AddRange(PartySession.Team);canvas.gameObject.SetActive(true);Refresh();}
  public void Close(){EndPosterDrag();if(canvas)canvas.gameObject.SetActive(false);}
  public bool Assign(int slot,string id)
  {
   if(slot<0 || slot>=4 || !PartyController.Instance.Character(id))return false;
   if(!RecruitmentContracts.IsUnlocked(id)){description.text="Contrato disponível com o mercador da vila.";return false;}
   int existing=draft.IndexOf(id);slot=Mathf.Min(slot,draft.Count);
   if(existing==slot)return true;
   if(existing>=0){if(slot>=draft.Count)return false;string swap=draft[slot];draft[slot]=id;draft[existing]=swap;}
   else{if(slot<draft.Count && Required(draft[slot])){description.text="Ho e Grão ficam juntos. Escolha outro espaço.";return false;}if(slot==draft.Count)draft.Add(id);else draft[slot]=id;}
   Refresh();return true;
  }
  private bool Required(string id)=>HoAndTheBells.World.CampaignStore.Active && (id=="ho" || id=="grao");
  public bool Reserve(string id)
  {
   if(!draft.Contains(id) || draft.Count<=2 || Required(id)){description.text="Mantenha os dois irmãos na aventura.";return false;}
   draft.Remove(id);Refresh();return true;
  }
  public bool Confirm(){if(!PartyController.Instance.CommitTeam(draft.ToArray()))return false;zone.Close();return true;}
  private void Card(string id,int slot,Vector2 min,Vector2 max)
  {
   var panel=GameUi.Panel(id??"Espaço vazio",posters,min,max,new Color(.88f,.78f,.57f));
   var target=panel.gameObject.AddComponent<PartyPoster>();target.menu=this;target.slot=slot;target.id=id;
   var c=id==null?null:PartyController.Instance.Character(id);
   bool locked=c && !RecruitmentContracts.IsUnlocked(id);if(locked)panel.GetComponent<Image>().color=new Color(.48f,.45f,.4f);
   if(c){var image=GameUi.Panel("Retrato",panel,new Vector2(.05f,.38f),new Vector2(.95f,.95f),Color.white).GetComponent<Image>();image.sprite=c.portrait;image.preserveAspect=true;image.raycastTarget=false;if(locked)image.color=new Color(.55f,.55f,.55f,.7f);}
   var text=GameUi.Label((slot>=0?(slot+1)+" · ":"")+(c?c.displayName+"\n"+c.TypeLabel+(locked?" · Contrato":""):"Vazio"),panel,new Vector2(.03f,.02f),new Vector2(.97f,.35f),23);text.resizeTextForBestFit=true;text.resizeTextMinSize=12;text.resizeTextMaxSize=23;text.color=new Color(.19f,.1f,.04f);text.alignment=TextAnchor.MiddleCenter;text.raycastTarget=false;
  }
  private void Refresh()
  {
   if(!canvas)return;EndPosterDrag();foreach(Transform t in posters){t.gameObject.SetActive(false);Destroy(t.gameObject);}
   description.text="Arraste os cartazes. Em cima, sua equipe; embaixo, os reservas.";
   for(int i=0;i<4;i++)Card(i<draft.Count?draft[i]:null,i,new Vector2(.05f+i*.235f,.52f),new Vector2(.245f+i*.235f,.82f));
   var reserve=GameUi.Panel("Reservas",posters,new Vector2(.03f,.12f),new Vector2(.97f,.48f),new Color(.25f,.16f,.09f,.25f));var drop=reserve.gameObject.AddComponent<PartyPoster>();drop.menu=this;drop.slot=-1;
   var roster=PartyController.Instance.roster.Where(c=>!draft.Contains(c.id)).ToArray();
   for(int i=0;i<roster.Length;i++){int col=i%5,row=i/5;Card(roster[i].id,-1,new Vector2(.05f+col*.185f,.30f-row*.18f),new Vector2(.21f+col*.185f,.47f-row*.18f));}
  }
  public void BeginPosterDrag(PartyPoster source,PointerEventData e)
  {
   EndPosterDrag();if(!RecruitmentContracts.IsUnlocked(source.id)){description.text="Este gato precisa de um contrato do mercador.";return;}
   var go=new GameObject("Cartaz em arraste",typeof(RectTransform),typeof(CanvasGroup));go.transform.SetParent(canvas.transform,false);dragGhost=(RectTransform)go.transform;
   dragGhost.anchorMin=dragGhost.anchorMax=Vector2.one*.5f;dragGhost.sizeDelta=((RectTransform)source.transform).rect.size;dragGhost.localScale=Vector3.one;
   var fade=go.GetComponent<CanvasGroup>();fade.blocksRaycasts=false;fade.interactable=false;fade.alpha=.8f;
   var face=GameUi.Panel("Retrato",dragGhost,Vector2.zero,Vector2.one,new Color(.88f,.78f,.57f)).GetComponent<Image>();face.sprite=PartyController.Instance.Character(source.id).portrait;face.preserveAspect=true;face.raycastTarget=false;
   MovePosterDrag(e);
  }
  public void MovePosterDrag(PointerEventData e){if(dragGhost && RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)canvas.transform,e.position,e.pressEventCamera,out var p))dragGhost.anchoredPosition=p;}
  public void EndPosterDrag(){if(!dragGhost)return;dragGhost.gameObject.SetActive(false);Destroy(dragGhost.gameObject);dragGhost=null;}
  private void OnApplicationFocus(bool focused){if(!focused)EndPosterDrag();}
  private void OnDisable()=>EndPosterDrag();
  private void OnDestroy(){EndPosterDrag();if(canvas)Destroy(canvas.gameObject);}
 }
}
