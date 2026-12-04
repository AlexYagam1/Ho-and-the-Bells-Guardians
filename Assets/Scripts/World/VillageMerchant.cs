using System.Linq;
using HoAndTheBells.Party;
using HoAndTheBells.Player;
using HoAndTheBells.UI;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
namespace HoAndTheBells.World
{
 [DefaultExecutionOrder(650)]
 public sealed class VillageMerchant:MonoBehaviour
 {
  public static VillageMerchant Active {get;private set;}
  public Transform surface,view,indicator;
  public string displayName="Tobias";
  private readonly System.Collections.Generic.Dictionary<Renderer,bool> hidden=new System.Collections.Generic.Dictionary<Renderer,bool>();
  private Canvas canvas;private Text balance,message;private Button[] offers;
  private PartyCharacter[] contracts;private CinemachineCamera camera;private Vector3 markerRest;
  public bool IsOpen=>Active==this;
  private void Start(){var actor=GetComponent<HoAndTheBells.NPC.CatDialogueActor>();if(actor)displayName=actor.Personality.DisplayName;if(indicator)markerRest=indicator.localPosition;}
  private void Build()
  {
   if(canvas)return;
   var go=new GameObject("Contratos do mercador",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster));go.transform.SetParent(surface,false);canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=Camera.main;
   var rect=(RectTransform)go.transform;rect.sizeDelta=new Vector2(1100,720);rect.localScale=Vector3.one*.002f;
   var paper=GameUi.Panel("Pergaminho",rect,Vector2.zero,Vector2.one,new Color(.88f,.78f,.57f));
   var title=GameUi.Label(displayName+" · CONTRATOS",paper,new Vector2(.04f,.88f),new Vector2(.96f,.99f),36);title.color=new Color(.18f,.11f,.05f);title.alignment=TextAnchor.MiddleCenter;
   balance=GameUi.Label("",paper,new Vector2(.04f,.80f),new Vector2(.96f,.88f),24);balance.color=new Color(.18f,.11f,.05f);balance.alignment=TextAnchor.MiddleCenter;
   contracts=PartyController.Instance.roster.Where(c=>c.contractPrice>0).ToArray();offers=new Button[contracts.Length];
   for(int i=0;i<contracts.Length;i++)
   {
    int index=i,col=i%3,row=i/3;float x=.04f+col*.315f,y=.48f-row*.31f;
    var card=GameUi.Panel(contracts[i].displayName,paper,new Vector2(x,y),new Vector2(x+.29f,y+.29f),new Color(.67f,.53f,.33f));
    var image=GameUi.Panel("Retrato",card,new Vector2(.04f,.29f),new Vector2(.47f,.96f),Color.white).GetComponent<Image>();image.sprite=contracts[i].portrait;image.preserveAspect=true;image.raycastTarget=false;
    var name=GameUi.Label(contracts[i].displayName+"\n"+contracts[i].TypeLabel,card,new Vector2(.49f,.44f),new Vector2(.98f,.94f),25);name.resizeTextForBestFit=true;name.resizeTextMinSize=14;name.resizeTextMaxSize=25;name.alignment=TextAnchor.MiddleCenter;
    offers[i]=GameUi.Button("",card,new Vector2(.03f,.03f),new Vector2(.97f,.29f),()=>Buy(contracts[index].id));offers[i].GetComponentInChildren<Text>().fontSize=20;
   }
   message=GameUi.Label("Contratos permanentes. Recrute no Quadro da vila.",paper,new Vector2(.03f,.08f),new Vector2(.75f,.16f),20);message.color=new Color(.18f,.11f,.05f);message.resizeTextForBestFit=true;
   GameUi.Button("Voltar",paper,new Vector2(.77f,.03f),new Vector2(.97f,.12f),Close);
  }
  public bool Buy(string id){bool result=RecruitmentContracts.Buy(id,out var status);if(message)message.text=status;Refresh();if(result)CampaignScene.Instance?.Vocalize();return result;}
  private void Refresh()
  {
   if(!canvas)return;balance.text="Suas moedas: "+PartySession.Coins;
   for(int i=0;i<offers.Length;i++){bool owned=RecruitmentContracts.IsUnlocked(contracts[i].id);offers[i].GetComponentInChildren<Text>().text=owned?"Contratado":contracts[i].contractPrice+" moedas";offers[i].interactable=!owned && PartySession.Coins>=contracts[i].contractPrice;}
  }
  public bool Open()
  {
   var party=PartyController.Instance;if(Active || !party || party.Busy || !CampaignStore.Active)return false;
   Build();Active=this;party.GetComponent<HoAndTheBells.Combat.PlayerCombatController>()?.Cancel();party.GetComponent<AdventurePlayerInput>().SetRecruitmentActive(true);canvas.gameObject.SetActive(true);
   var go=new GameObject("Câmera do mercador");camera=go.AddComponent<CinemachineCamera>();camera.Priority=205;camera.Lens.FieldOfView=45;go.transform.SetPositionAndRotation(view.position,view.rotation);Refresh();return true;
  }
  public void Close(){foreach(var r in hidden)if(r.Key)r.Key.forceRenderingOff=r.Value;hidden.Clear();if(canvas)canvas.gameObject.SetActive(false);if(camera)Destroy(camera.gameObject);if(Active==this){Active=null;PartyController.Instance?.GetComponent<AdventurePlayerInput>().SetRecruitmentActive(false);}}
  private void Update()
  {
   if(indicator){indicator.localPosition=markerRest+Vector3.up*Mathf.Sin(Time.time*2)*.08f;indicator.Rotate(0,35*Time.deltaTime,0,Space.World);}
   if(IsOpen)return;var party=PartyController.Instance;if(party && party.GetComponent<AdventurePlayerInput>().HasControl && AimQuery.IsAimedAt(this,3.5f,party.transform) && Keyboard.current?.eKey.wasPressedThisFrame==true)Open();
  }
  private void LateUpdate(){if(!IsOpen)return;var p=PartyController.Instance;if(!p)return;void Hide(Renderer r){if(!hidden.ContainsKey(r))hidden[r]=r.forceRenderingOff;r.forceRenderingOff=true;}foreach(var r in p.GetComponentsInChildren<Renderer>())Hide(r);foreach(var f in p.Followers.Values)if(f)foreach(var r in f.GetComponentsInChildren<Renderer>())Hide(r);}
  private void OnDisable()=>Close();
  private void OnDestroy(){Close();if(canvas)Destroy(canvas.gameObject);}
 }
}
