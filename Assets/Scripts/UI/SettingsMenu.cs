using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HoAndTheBells.UI
{
    public sealed class SettingsMenu : MonoBehaviour
    {
        public static SettingsMenu Active { get; private set; }
        public static bool IsOpen => Active && Active.panel && Active.panel.activeSelf;
        [SerializeField] private GameObject panel;
        [SerializeField] private Toggle bobbing,lines;
        [SerializeField] private Toggle aimDistortion;
        [SerializeField] private Slider intensity,hue;
        [SerializeField] private Slider ambienceVolume,gameplayVolume;
        [SerializeField] private Text ambienceValue,gameplayValue;
        [SerializeField] private InputField hex;
        [SerializeField] private HsvPickerGraphic picker;
        [SerializeField] private UnityEngine.UI.Image preview;
        [SerializeField] private Button back,defaults;
        private GameObject previousSelection;
        private bool syncing;
        public void Build()
        {
            if(panel){BuildAudioControls();BuildCombatControls();return;}
            var overlay=GameUi.Panel("Settings Overlay",transform,Vector2.zero,Vector2.one,new Color(.025f,.06f,.08f,1));
            panel=overlay.gameObject;
            var safe=GameUi.Node("Settings Safe Area",overlay,Vector2.zero,Vector2.one);safe.gameObject.AddComponent<HudSafeArea>();
            var area=GameUi.Node("Safe Settings",safe,new Vector2(.1f,.08f),new Vector2(.9f,.92f));
            GameUi.Label("CONFIGURAÇÕES",area,new Vector2(0,.88f),new Vector2(1,1),42);
            bobbing=GameUi.Toggle("Balanço da câmera",area,new Vector2(0,.73f),new Vector2(.45f,.83f));
            GameUi.Label("Intensidade do balanço",area,new Vector2(0,.61f),new Vector2(.45f,.69f));
            intensity=GameUi.Slider("Intensidade",area,new Vector2(0,.53f),new Vector2(.43f,.61f));
            lines=GameUi.Toggle("Linhas de velocidade",area,new Vector2(0,.37f),new Vector2(.45f,.47f));
            GameUi.Label("COR DA MIRA",area,new Vector2(.55f,.79f),new Vector2(1,.88f),28);
            var sv=GameUi.Node("Saturação e brilho",area,new Vector2(.55f,.30f),new Vector2(.96f,.76f));
            picker=sv.gameObject.AddComponent<HsvPickerGraphic>();sv.gameObject.AddComponent<Selectable>().targetGraphic=picker;
            hue=GameUi.Slider("Matiz",area,new Vector2(.55f,.20f),new Vector2(.96f,.27f));
            picker.nextControl=hue;var navigation=picker.GetComponent<Selectable>().navigation;navigation.mode=Navigation.Mode.None;picker.GetComponent<Selectable>().navigation=navigation;
            hue.transform.Find("Trilho").GetComponent<UnityEngine.UI.Image>().color=Color.clear;
            var rainbow=GameUi.Node("Cores",hue.transform,new Vector2(0,.35f),new Vector2(1,.65f));
            rainbow.SetAsFirstSibling();rainbow.gameObject.AddComponent<HueStripGraphic>().raycastTarget=false;
            GameUi.Label("Matiz",area,new Vector2(.45f,.20f),new Vector2(.54f,.27f),20);
            hex=GameUi.Input("Hexadecimal",area,new Vector2(.55f,.10f),new Vector2(.78f,.18f));hex.characterLimit=7;
            var swatch=GameUi.Panel("Prévia",area,new Vector2(.83f,.10f),new Vector2(.96f,.18f),new Color(.4f,.4f,.4f));
            var dot=GameUi.Panel("Mira",swatch,new Vector2(.45f,.35f),new Vector2(.55f,.65f),Color.white);
            preview=dot.GetComponent<UnityEngine.UI.Image>();
            back=GameUi.Button("Voltar",area,new Vector2(0,0),new Vector2(.20f,.09f),null);
            defaults=GameUi.Button("Restaurar padrões",area,new Vector2(.23f,0),new Vector2(.49f,.09f),null);
            BuildAudioControls();BuildCombatControls();panel.SetActive(false);
        }
        private void BuildCombatControls()
        {
            if(aimDistortion)return;var area=bobbing.transform.parent;
            aimDistortion=GameUi.Toggle("Distorção de mira",area,new Vector2(0,.46f),new Vector2(.43f,.52f));
            void Place(Transform target,float min,float max)
            {var rect=(RectTransform)target;rect.anchorMin=new Vector2(0,min);rect.anchorMax=new Vector2(.43f,max);rect.offsetMin=rect.offsetMax=Vector2.zero;}
            var title=area.Find("ÁUDIO");if(title)Place(title,.39f,.44f);
            Place(ambienceValue.transform,.33f,.38f);Place(ambienceVolume.transform,.28f,.33f);
            Place(gameplayValue.transform,.20f,.25f);Place(gameplayVolume.transform,.15f,.20f);
        }
        private void BuildAudioControls()
        {
            if(ambienceVolume && gameplayVolume)return;
            var area=bobbing.transform.parent;
            void Place(Transform target,float bottom,float top)
            {var rect=(RectTransform)target;rect.anchorMin=new Vector2(0,bottom);rect.anchorMax=new Vector2(.43f,top);rect.offsetMin=rect.offsetMax=Vector2.zero;}
            Place(bobbing.transform,.77f,.85f);Place(intensity.transform,.63f,.69f);Place(lines.transform,.52f,.60f);
            var intensityLabel=area.Find("Intensidade do balanço");if(intensityLabel)Place(intensityLabel,.69f,.75f);
            GameUi.Label("ÁUDIO",area,new Vector2(0,.43f),new Vector2(.43f,.50f),26);
            ambienceValue=GameUi.Label("Ambiente: 100%",area,new Vector2(0,.35f),new Vector2(.43f,.42f),23);
            ambienceVolume=GameUi.Slider("Volume do ambiente",area,new Vector2(0,.30f),new Vector2(.43f,.35f));
            gameplayValue=GameUi.Label("Gameplay: 100%",area,new Vector2(0,.22f),new Vector2(.43f,.29f),23);
            gameplayVolume=GameUi.Slider("Volume do gameplay",area,new Vector2(0,.17f),new Vector2(.43f,.22f));
        }
        private void Awake()
        {
            Build();
            bobbing.onValueChanged.AddListener(GamePreferences.SetBobbing);lines.onValueChanged.AddListener(GamePreferences.SetLines);
            aimDistortion.onValueChanged.AddListener(GamePreferences.SetAimDistortion);
            intensity.onValueChanged.AddListener(GamePreferences.SetIntensity);
            ambienceVolume.onValueChanged.AddListener(v=>{GamePreferences.SetAmbienceVolume(v);RefreshAudioLabels();});
            gameplayVolume.onValueChanged.AddListener(v=>{GamePreferences.SetGameplayVolume(v);RefreshAudioLabels();});
            hue.onValueChanged.AddListener(h=>{if(syncing)return;picker.Hue=h;picker.SetVerticesDirty();ApplyColor(picker.SelectedColor);});
            picker.Picked+=ApplyColor;hex.onEndEdit.AddListener(ParseHex);back.onClick.AddListener(Close);
            defaults.onClick.AddListener(()=>{GamePreferences.ResetDefaults();Refresh();});
        }
        public void Open()
        {
            if(IsOpen)return;Active=this;previousSelection=EventSystem.current?.currentSelectedGameObject;
            panel.SetActive(true);Refresh();EventSystem.current?.SetSelectedGameObject(bobbing.gameObject);
        }
        public void Close()
        {
            if(!panel)return;GamePreferences.Save();panel.SetActive(false);
            if(EventSystem.current)EventSystem.current.SetSelectedGameObject(previousSelection);if(Active==this)Active=null;
        }
        private void Refresh()
        {
            syncing=true;bobbing.SetIsOnWithoutNotify(GamePreferences.Bobbing);lines.SetIsOnWithoutNotify(GamePreferences.SpeedLines);
            aimDistortion.SetIsOnWithoutNotify(GamePreferences.AimDistortion);
            intensity.SetValueWithoutNotify(GamePreferences.Intensity);picker.SetColor(GamePreferences.Crosshair);
            ambienceVolume.SetValueWithoutNotify(GamePreferences.AmbienceVolume);gameplayVolume.SetValueWithoutNotify(GamePreferences.GameplayVolume);RefreshAudioLabels();
            hue.SetValueWithoutNotify(picker.Hue);hex.SetTextWithoutNotify("#"+ColorUtility.ToHtmlStringRGB(GamePreferences.Crosshair));
            preview.color=GamePreferences.Crosshair;syncing=false;
        }
        private void RefreshAudioLabels()
        {ambienceValue.text="Ambiente: "+Mathf.RoundToInt(GamePreferences.AmbienceVolume*100)+"%";gameplayValue.text="Gameplay: "+Mathf.RoundToInt(GamePreferences.GameplayVolume*100)+"%";}
        private void ApplyColor(Color c) { GamePreferences.SetColor(c);hex.SetTextWithoutNotify("#"+ColorUtility.ToHtmlStringRGB(c));preview.color=c; }
        public void ParseHex(string value)
        {
            if(ColorUtility.TryParseHtmlString(value.StartsWith("#")?value:"#"+value,out var c))GamePreferences.SetColor(c);
            Refresh();
        }
        private void Update()
        {
            if(!IsOpen)return;
            if(Gamepad.current?.buttonEast.wasPressedThisFrame==true){Close();return;}
            // Escape in gameplay is consumed by PauseMenuController to preserve its paused state.
            if(!FindAnyObjectByType<PauseMenuController>() && Keyboard.current?.escapeKey.wasPressedThisFrame==true)Close();
        }
        private void OnApplicationPause(bool paused) { if(paused)GamePreferences.Save(); }
        private void OnDestroy() { if(Active==this)Active=null; }
    }
}
