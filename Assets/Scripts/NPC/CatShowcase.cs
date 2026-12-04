using HoAndTheBells.Player;
using HoAndTheBells.UI;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HoAndTheBells.NPC
{
    public sealed class CatShowcase : MonoBehaviour
    {
        public static CatShowcase OpenShowcase { get; private set; }
        public CatAppearance appearance;
        public ShowcaseCircuit circuit;
        public CatPalette[] palettes;
        public CinemachineCamera observationCamera;
        public Transform console;
        [SerializeField] private GameObject panel;
        [SerializeField] private Text hint,phase,modelLabel,paletteLabel,equipmentLabel;
        [SerializeField] private Button modelButton,paletteButton,equipmentButton,back;
        [SerializeField] private Button viewButton;
        private AdventurePlayerInput input;
        private int color;
        public bool IsOpen => panel && panel.activeSelf;
        public void Build()
        {
            if(panel)return;
            var canvas=GameUi.Canvas("Cabine — aparência",70);canvas.transform.SetParent(transform,false);
            hint=GameUi.Label("",canvas.transform,new Vector2(.28f,.11f),new Vector2(.75f,.18f),28);
            var area=GameUi.Panel("Controles",canvas.transform,new Vector2(.02f,.70f),new Vector2(.32f,.96f),new Color(.06f,.12f,.15f,.94f));
            panel=area.gameObject;
            phase=GameUi.Label("",area,new Vector2(.04f,.76f),new Vector2(.97f,.97f),24);
            modelButton=GameUi.Button("",area,new Vector2(.04f,.55f),new Vector2(.96f,.73f),null);modelLabel=modelButton.GetComponentInChildren<Text>();
            paletteButton=GameUi.Button("",area,new Vector2(.04f,.34f),new Vector2(.96f,.52f),null);paletteLabel=paletteButton.GetComponentInChildren<Text>();
            equipmentButton=GameUi.Button("",area,new Vector2(.04f,.13f),new Vector2(.70f,.31f),null);equipmentLabel=equipmentButton.GetComponentInChildren<Text>();
            back=GameUi.Button("Voltar",area,new Vector2(.73f,.13f),new Vector2(.96f,.31f),null);panel.SetActive(false);
            viewButton=GameUi.Button("Visão de perto / geral",area,new Vector2(.04f,.01f),new Vector2(.96f,.11f),null);
        }
        private void Awake()
        {
            Build();input=FindAnyObjectByType<AdventurePlayerInput>();
            modelButton.onClick.AddListener(()=>{appearance.model=(appearance.model+1)%4;Apply();});
            paletteButton.onClick.AddListener(()=>{color=(color+1)%palettes.Length;Apply();});
            equipmentButton.onClick.AddListener(()=>{appearance.needle=!appearance.needle;Apply();});
            back.onClick.AddListener(Close);observationCamera.Priority=-100;observationCamera.enabled=false;
            if(viewButton)viewButton.onClick.AddListener(()=>{var follow=observationCamera.GetComponent<ShowcaseCameraFollow>();if(follow)follow.overview=!follow.overview;});
        }
        private void Apply()
        {
            appearance.palette=palettes[color];appearance.Apply();
            modelLabel.text="Formato: "+new[]{"Cauda fina","Cauda grossa","Gordinho","Cauda reta"}[appearance.model]+"  ›";
            paletteLabel.text="Cor: "+palettes[color].displayName+"  ›";
            equipmentLabel.text="Tipo: "+HoAndTheBells.Party.PartyCharacter.TypeName(appearance.needle)+"  ›";
        }
        private void Update()
        {
            if(!input)return;
            bool near=Vector3.Distance(input.transform.position,console.position)<3;
            hint.text=!IsOpen && near && input.HasControl?"E — observar a cabine dos gatos":"";
            if(!IsOpen && near && input.HasControl && Keyboard.current?.eKey.wasPressedThisFrame==true)Open();
            if(IsOpen)
            {
                string label=circuit.Phase switch {"Walk"=>"Andando","Run"=>"Correndo","Jump"=>"Pulando","FallJump"=>"Caindo","DoubleJump"=>"Salto duplo","FallDoubleJump"=>"Caindo após salto duplo",_=>"Parado"};
                phase.text="CABINE · "+label+"\nEsc para sair";
            }
        }
        public void Open()
        { if(IsOpen || !input || Time.timeScale<=0)return;OpenShowcase=this;input.SetShowcaseActive(true);observationCamera.enabled=true;observationCamera.Priority=150;panel.SetActive(true);Apply();UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(modelButton.gameObject); }
        public void Close()
        { if(!panel)return;panel.SetActive(false);if(observationCamera){observationCamera.Priority=-100;observationCamera.enabled=false;}if(input)input.SetShowcaseActive(false);if(OpenShowcase==this)OpenShowcase=null; }
        private void OnDisable() { if(IsOpen)Close(); }
    }
}
