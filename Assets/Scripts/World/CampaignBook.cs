using HoAndTheBells.Party;
using HoAndTheBells.Player;
using HoAndTheBells.UI;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
namespace HoAndTheBells.World
{
    [DefaultExecutionOrder(-165)]
    public sealed class CampaignBook : MonoBehaviour
    {
        public static CampaignBook Active {get;private set;}
        public bool titleScreen;
        public Transform pages,view;
        public SafeRecruitmentZone recruitment;
        public Canvas canvas;
        public TributeCreditsDefinition creditsDefinition;
        public TributeCreditsController Credits {get;private set;}
        private CinemachineCamera camera;
        private CinemachineBrain brain;
        private CinemachineBlendDefinition previousBlend;
        private TextMesh[] signs;
        private AdventurePlayerInput input;
        private Text status;
        private Button newButton,continueButton;
        private bool confirming,editing;
        private float opened;
        public bool IsOpen=>Active==this;
        private void Start()
        {
            Build();if(titleScreen){if(creditsDefinition){Credits=gameObject.AddComponent<TributeCreditsController>();Credits.definition=creditsDefinition;}Open();}else canvas.gameObject.SetActive(false);
        }
        private const float InkScale=.0024f;
        private static readonly Color Ink=new Color(.22f,.12f,.055f);
        private CanvasGroup pageFade;
        private MeshCollider paper;
        private Text InkLabel(string value,Transform parent,Vector2 min,Vector2 max,int size)
        {
            var label=GameUi.Label(value,parent,min,max,size);label.color=Ink;label.alignment=TextAnchor.UpperLeft;
            label.gameObject.AddComponent<BookInkSurface>().surface=paper;return label;
        }
        private Button InkButton(string title,Transform parent,float bottom,float top,UnityEngine.Events.UnityAction action)
        {
            var button=GameUi.Button(title,parent,new Vector2(.01f,bottom),new Vector2(.99f,top),action);
            button.GetComponent<Image>().color=Color.clear;
            var label=button.GetComponentInChildren<Text>();label.color=Color.white;label.fontSize=32;label.alignment=TextAnchor.MiddleLeft;label.raycastTarget=true;
            label.gameObject.AddComponent<BookInkSurface>().surface=paper;button.targetGraphic=label;
            var colors=button.colors;colors.normalColor=Ink;colors.highlightedColor=new Color(.48f,.25f,.055f);
            colors.selectedColor=new Color(.42f,.21f,.055f);colors.pressedColor=new Color(.12f,.06f,.025f);colors.disabledColor=new Color(.35f,.27f,.19f,.45f);colors.fadeDuration=.12f;button.colors=colors;
            return button;
        }
        private void Build()
        {
            var model=GetComponentInChildren<MeshFilter>();
            if(model){paper=model.GetComponent<MeshCollider>();if(!paper)paper=model.gameObject.AddComponent<MeshCollider>();paper.sharedMesh=model.sharedMesh;
                var surface=model.GetComponent<AimInteractionSurface>();if(!surface)surface=model.gameObject.AddComponent<AimInteractionSurface>();surface.target=this;}
            var root=new GameObject("Tinta nas páginas",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster));root.transform.SetParent(pages,false);
            canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=Camera.main;
            pageFade=root.AddComponent<CanvasGroup>();
            var rect=(RectTransform)root.transform;rect.sizeDelta=new Vector2(1100,700);rect.localScale=Vector3.one*InkScale;
            var left=GameUi.Node("Página esquerda",rect,new Vector2(.055f,.09f),new Vector2(.455f,.91f));
            var right=GameUi.Node("Página direita",rect,new Vector2(.545f,.09f),new Vector2(.945f,.91f));
            InkLabel("Ho & Grão",left,new Vector2(.04f,.82f),new Vector2(.98f,.99f),44).fontStyle=FontStyle.Bold;
            InkLabel("E OS GUARDIÕES\nDOS GUIZOS",left,new Vector2(.04f,.66f),new Vector2(.98f,.83f),25);
            InkLabel(titleScreen?"Uma aventura a muitas patas":"Diário da aventura",right,new Vector2(.04f,.79f),new Vector2(.98f,.97f),32).fontStyle=FontStyle.Italic;
            status=InkLabel("",right,new Vector2(.04f,.08f),new Vector2(.98f,.72f),27);status.resizeTextForBestFit=true;status.resizeTextMinSize=18;status.resizeTextMaxSize=27;
            if(titleScreen)
            {
                newButton=InkButton("Nova aventura",left,.50f,.61f,NewGame);
                continueButton=InkButton("Continuar",left,.375f,.485f,Continue);
                InkButton("Configurações",left,.25f,.36f,()=>FindAnyObjectByType<SettingsMenu>()?.Open());
                InkButton("Créditos",left,.125f,.235f,ShowCredits);
                InkButton("Sair",left,0,.11f,()=>Application.Quit());
                continueButton.interactable=CampaignStore.CanContinue;
            }
            else
            {
                InkButton("Salvar jogo",left,.43f,.59f,Save);
                InkLabel("Organize seus companheiros no Quadro da vila.",left,new Vector2(.01f,.22f),new Vector2(.99f,.38f),22);
                InkButton("Fechar livro",left,.01f,.17f,()=>TryClose());
            }
            Refresh();
        }
        public void ShowCredits(){if(Credits)Credits.Open(this);}
        private void Refresh()
        {
            status.text=titleScreen?"Uma história tecida a muitas patas.\n\nNova aventura ou continue sua jornada.":CampaignStore.Objective+"\n\nJoias: "+string.Join(", ",CampaignStore.Data.gems)+"\nGuizos: "+CampaignStore.Data.bells+" / 3";
            if(!titleScreen && CampaignStore.Data.finished)status.text+="\n\nFIM · Obrigado por jogar!\nCriação: equipe Ho & Grão\nArte, código e aventura feitos em conjunto.";
        }
        public void Open()
        {
            if(Active || (!titleScreen && (!PartyController.Instance || PartyController.Instance.Busy)))return;
            Active=this;opened=Time.unscaledTime;canvas.gameObject.SetActive(true);
            signs=GetComponentsInChildren<TextMesh>();foreach(var sign in signs)sign.gameObject.SetActive(false);
            brain=Camera.main.GetComponent<CinemachineBrain>();if(brain){previousBlend=brain.DefaultBlend;brain.DefaultBlend=new CinemachineBlendDefinition(titleScreen?CinemachineBlendDefinition.Styles.Cut:CinemachineBlendDefinition.Styles.EaseInOut,titleScreen?0:.35f);}
            if(!titleScreen)
            {
                input=PartyController.Instance.GetComponent<AdventurePlayerInput>();PartyController.Instance.GetComponent<HoAndTheBells.Combat.PlayerCombatController>()?.Cancel();input.SetCampaignActive(true,true);
                CampaignScene.Instance?.TutorialAction("book");
            }
            var node=new GameObject("Câmera superior do livro");camera=node.AddComponent<CinemachineCamera>();camera.Priority=210;camera.Lens.FieldOfView=42;camera.Lens.NearClipPlane=.03f;
            node.transform.SetPositionAndRotation(view.position,view.rotation);Cursor.lockState=CursorLockMode.None;Cursor.visible=true;Refresh();
        }
        public bool TryClose()
        {
            if(!IsOpen || titleScreen || SettingsMenu.IsOpen)return false;
            if(editing && recruitment && recruitment.IsOpen){recruitment.Close();return true;}
            if(camera)Destroy(camera.gameObject);if(brain)brain.DefaultBlend=previousBlend;if(signs!=null)foreach(var sign in signs)if(sign)sign.gameObject.SetActive(true);canvas.gameObject.SetActive(false);if(input)input.SetCampaignActive(false);Active=null;return true;
        }
        private void Edit()
        {
            if(!recruitment || !input)return;
            input.SetCampaignActive(false);if(camera)camera.Priority=100;
            recruitment.OpenFromBook();editing=recruitment.IsOpen;
            if(editing)canvas.gameObject.SetActive(false);else{input.SetCampaignActive(true,true);if(camera)camera.Priority=210;}
        }
        public void Save()
        {
            if(!CampaignStore.Active || !IsOpen)return;
            CampaignStore.Data.scene=IslandTravel.BaseScene;CampaignStore.Data.checkpoint="book";
            status.text=CampaignStore.Save(true)?"Jogo salvo!\nSeu fio está seguro.":"Não foi possível salvar:\n"+CampaignStore.LastError;
        }
        private void NewGame()
        {
            if(!confirming && CampaignStore.CanContinue){confirming=true;newButton.GetComponentInChildren<Text>().text="Confirmar nova aventura";status.text="Uma nova aventura substituirá os saves da campanha.\nClique novamente para confirmar.";return;}
            CampaignStore.NewGame();PartySession.ReloadProfile();IslandTravel.Load(IslandTravel.BaseScene);
        }
        private void Continue(){if(!CampaignStore.Continue())return;PartySession.ReloadProfile();IslandTravel.Load(CampaignStore.Data.scene);}
        private void Update()
        {
            if(Credits && Credits.IsOpen)return;
            if(IsOpen)
            {
                if(editing && (!recruitment || !recruitment.IsOpen)){editing=false;input.SetCampaignActive(true,true);canvas.gameObject.SetActive(true);if(camera)camera.Priority=210;Refresh();}
                // Fade the ink without sliding it over the paper folds.
                if(pageFade)pageFade.alpha=Mathf.Clamp01((Time.unscaledTime-opened)*4);
                return;
            }
            if(titleScreen || !PartyController.Instance)return;
            var party=PartyController.Instance;
            if(party.GetComponent<AdventurePlayerInput>().HasControl && AimQuery.IsAimedAt(this,2.5f,party.transform) && Keyboard.current?.eKey.wasPressedThisFrame==true)Open();
        }
        private void LateUpdate()
        {
            if(IsOpen && camera && view){camera.transform.SetPositionAndRotation(view.position,view.rotation);camera.PreviousStateIsValid=false;}
        }
        private void OnDestroy(){if(Active==this){Active=null;if(brain)brain.DefaultBlend=previousBlend;}if(camera)Destroy(camera.gameObject);if(input)input.SetCampaignActive(false);}
    }
}
