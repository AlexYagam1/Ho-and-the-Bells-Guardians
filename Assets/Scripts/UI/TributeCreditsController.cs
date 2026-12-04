using System.Collections.Generic;
using HoAndTheBells.Audio;
using HoAndTheBells.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
namespace HoAndTheBells.UI
{
    public sealed class TributeCreditsController:MonoBehaviour
    {
        public enum CreditsStage {Closed,Opening,Scroll,FinalPhoto,FinalMessage,Returning}
        public TributeCreditsDefinition definition;
        public CreditsStage Stage {get;private set;}
        public bool IsOpen=>Stage!=CreditsStage.Closed;
        public bool Paused {get;private set;}
        public float Elapsed {get;private set;}
        public int CurrentPhoto {get;private set;}=-1;
        public AudioSource MusicSource=>music;
        public RectTransform TextViewport=>viewport;
        public Text TestimonyLabel=>body;
        public Image PhotoImage=>photo;
        public Image TogetherImage=>together;
        private Canvas overlay;
        private CanvasGroup fade,photoFade,togetherFade,messageFade;
        private RectTransform safeRoot,viewport,textRect,photoPanel;
        private Text body,caption,message,hint;
        private Image photo,together;
        private AudioSource music;
        private CreditsBackButton back;
        private CampaignBook owner;
        private GameObject selected;
        private readonly List<AudioSource> pausedSources=new List<AudioSource>();
        private float textHeight,viewportHeight,returnAge,returnGain,returnAlpha;
        private int width,height;
        private Rect safeArea;
        private bool shuttingDown;
        private void Build()
        {
            if(overlay)return;
            overlay=GameUi.Canvas("Homenagem · Ho e Granulado",250);
            fade=overlay.gameObject.AddComponent<CanvasGroup>();
            GameUi.Panel("Fundo preto",overlay.transform,Vector2.zero,Vector2.one,Color.black);
            safeRoot=GameUi.Node("Área de leitura",overlay.transform,Vector2.zero,Vector2.one);
            viewport=GameUi.Node("Letreiro",safeRoot,new Vector2(.29f,.10f),new Vector2(.71f,.94f));viewport.gameObject.AddComponent<RectMask2D>();
            body=GameUi.Label("",viewport,Vector2.zero,Vector2.one,34);body.color=Color.white;body.alignment=TextAnchor.UpperLeft;body.lineSpacing=1.2f;body.supportRichText=false;body.verticalOverflow=VerticalWrapMode.Overflow;
            textRect=body.rectTransform;textRect.anchorMin=textRect.anchorMax=new Vector2(.5f,1);textRect.pivot=new Vector2(.5f,1);
            foreach(bool top in new[]{false,true})
            {
                var rect=GameUi.Node(top?"Desaparecer no topo":"Surgir na base",safeRoot,new Vector2(.29f,top?.88f:.10f),new Vector2(.71f,top?.94f:.16f));
                var edge=rect.gameObject.AddComponent<TributeEdgeFade>();edge.top=top;edge.color=Color.black;edge.raycastTarget=false;
            }
            photoPanel=GameUi.Node("Fotografias laterais",safeRoot,new Vector2(.025f,.18f),new Vector2(.255f,.85f));
            photoFade=photoPanel.gameObject.AddComponent<CanvasGroup>();
            photo=Picture("Fotografia",photoPanel,new Vector2(0,.12f),Vector2.one);
            caption=GameUi.Label("",photoPanel,Vector2.zero,new Vector2(1,.11f),28);caption.color=Color.white;caption.alignment=TextAnchor.MiddleCenter;
            var center=GameUi.Node("Os dois pequenos",safeRoot,new Vector2(.22f,.18f),new Vector2(.78f,.86f));togetherFade=center.gameObject.AddComponent<CanvasGroup>();
            together=Picture("Ho e Granulado juntos",center,Vector2.zero,Vector2.one);
            var thanks=GameUi.Node("Agradecimento",safeRoot,new Vector2(.15f,.32f),new Vector2(.85f,.70f));messageFade=thanks.gameObject.AddComponent<CanvasGroup>();
            message=GameUi.Label("",thanks,Vector2.zero,Vector2.one,38);message.color=Color.white;message.alignment=TextAnchor.MiddleCenter;message.supportRichText=false;
            var returnRect=GameUi.Panel("Voltar",safeRoot,new Vector2(.025f,.018f),new Vector2(.12f,.065f),Color.clear);
            back=returnRect.gameObject.AddComponent<CreditsBackButton>();back.targetGraphic=returnRect.GetComponent<Image>();
            var backText=GameUi.Label("Voltar",returnRect,Vector2.zero,Vector2.one,24);backText.color=Color.white;backText.alignment=TextAnchor.MiddleCenter;
            back.targetGraphic=backText;
            back.onClick.AddListener(Close);
            hint=GameUi.Label("Espaço — pausar · Esc — voltar",safeRoot,new Vector2(.46f,.018f),new Vector2(.975f,.065f),21);hint.color=new Color(1,1,1,.7f);hint.alignment=TextAnchor.MiddleRight;
            var sound=new GameObject("Melodia da homenagem");sound.transform.SetParent(transform,false);music=sound.AddComponent<AudioSource>();music.playOnAwake=false;music.loop=true;music.spatialBlend=0;
            overlay.gameObject.SetActive(false);
        }
        private static Image Picture(string name,Transform parent,Vector2 min,Vector2 max)
        {
            var image=GameUi.Node(name,parent,min,max).gameObject.AddComponent<Image>();image.preserveAspect=true;image.raycastTarget=false;image.color=Color.white;return image;
        }
        public bool Open(CampaignBook book)
        {
            if(IsOpen || !definition || !definition.testimony || definition.photos==null || definition.photos.Length!=5 || !definition.together || !book || !book.titleScreen || !book.IsOpen || SettingsMenu.IsOpen)return false;
            foreach(var p in definition.photos)if(!p.image)return false;
            Build();owner=book;selected=EventSystem.current?EventSystem.current.currentSelectedGameObject:null;
            Stage=CreditsStage.Opening;Elapsed=returnAge=0;Paused=false;CurrentPhoto=-1;
            body.text=definition.testimony.text.TrimEnd('\r','\n');message.text=definition.closingText;together.sprite=definition.together;
            pausedSources.Clear();
            foreach(var source in FindObjectsByType<AudioSource>())if(source!=music && source.isPlaying){source.Pause();pausedSources.Add(source);}
            music.clip=definition.music;music.outputAudioMixerGroup=definition.ambience;music.volume=0;
            if(definition.ambience && !FindAnyObjectByType<AudioVolumeSettings>())
            {var routing=gameObject.AddComponent<AudioVolumeSettings>();routing.mixer=definition.ambience.audioMixer;}
            if(music.clip)music.Play();
            owner.canvas.gameObject.SetActive(false);overlay.gameObject.SetActive(true);fade.alpha=0;photoFade.alpha=togetherFade.alpha=messageFade.alpha=0;
            viewport.gameObject.SetActive(true);width=height=0;Layout();Render();Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
            EventSystem.current?.SetSelectedGameObject(back.gameObject);return true;
        }
        private void Update()
        {
            if(!IsOpen)return;
            if(Keyboard.current?.escapeKey.wasPressedThisFrame==true || Gamepad.current?.buttonEast.wasPressedThisFrame==true)Close();
            if(Stage==CreditsStage.Returning){AdvanceReturn(Time.unscaledDeltaTime);return;}
            if(Keyboard.current?.spaceKey.wasPressedThisFrame==true)TogglePause();
            if(width!=Screen.width || height!=Screen.height || safeArea!=Screen.safeArea)Layout();
            if(!Paused)Elapsed+=Time.unscaledDeltaTime;
            Render();
        }
        private void Layout()
        {
            width=Screen.width;height=Screen.height;safeArea=Screen.safeArea;
            safeRoot.anchorMin=new Vector2(safeArea.xMin/Mathf.Max(1,width),safeArea.yMin/Mathf.Max(1,height));safeRoot.anchorMax=new Vector2(safeArea.xMax/Mathf.Max(1,width),safeArea.yMax/Mathf.Max(1,height));
            Canvas.ForceUpdateCanvases();textRect.sizeDelta=new Vector2(viewport.rect.width,100);
            Canvas.ForceUpdateCanvases();textHeight=body.preferredHeight;textRect.sizeDelta=new Vector2(viewport.rect.width,textHeight);viewportHeight=viewport.rect.height;
            FitCaption();
        }
        private void FitCaption()
        {
            if(!photo || !photo.sprite)return;
            var area=photo.rectTransform.rect;
            float fittedHeight=Mathf.Min(area.height,area.width*photo.sprite.rect.height/photo.sprite.rect.width);
            var label=caption.rectTransform;label.anchorMin=label.anchorMax=new Vector2(.5f,.5f);label.pivot=new Vector2(.5f,1);
            label.sizeDelta=new Vector2(photoPanel.rect.width,44);
            label.anchoredPosition=new Vector2(0,photo.rectTransform.localPosition.y-fittedHeight*.5f-16);
        }
        private void Render()
        {
            float opening=Mathf.Max(.1f,definition.transitionSeconds),t=Elapsed-opening;
            float lastPhoto=definition.scrollSeconds+definition.FinalPhotoSeconds;
            if(t>=lastPhoto+definition.MessageSeconds){Close();return;}
            Stage=t<0?CreditsStage.Opening:t<definition.scrollSeconds?CreditsStage.Scroll:t<lastPhoto?CreditsStage.FinalPhoto:CreditsStage.FinalMessage;
            fade.alpha=Mathf.SmoothStep(0,1,Mathf.Clamp01(Elapsed/opening));
            viewport.gameObject.SetActive(Stage==CreditsStage.Scroll);photoPanel.gameObject.SetActive(Stage==CreditsStage.Scroll);
            togetherFade.gameObject.SetActive(Stage==CreditsStage.FinalPhoto);messageFade.gameObject.SetActive(Stage==CreditsStage.FinalMessage);
            if(Stage==CreditsStage.Scroll)
            {
                float progress=Mathf.Clamp01(t/definition.scrollSeconds);textRect.anchoredPosition=new Vector2(0,Mathf.Lerp(-viewportHeight-24,textHeight+24,progress));
                float slot=definition.scrollSeconds/definition.photos.Length;int index=Mathf.Clamp(Mathf.FloorToInt(t/slot),0,definition.photos.Length-1);
                if(index!=CurrentPhoto)
                {
                    CurrentPhoto=index;photo.sprite=definition.photos[index].image;caption.text=definition.photos[index].caption;
                    bool right=index%2==1;photoPanel.anchorMin=new Vector2(right?.745f:.025f,.18f);photoPanel.anchorMax=new Vector2(right?.975f:.255f,.85f);
                    FitCaption();
                }
                photoFade.alpha=Envelope(t-index*slot,slot,Mathf.Min(definition.photoFadeSeconds,slot*.5f));
            }
            else CurrentPhoto=-1;
            if(Stage==CreditsStage.FinalPhoto)
            {
                float age=t-definition.scrollSeconds;togetherFade.alpha=Envelope(age,definition.FinalPhotoSeconds,definition.finalFadeSeconds);
                float zoom=Mathf.SmoothStep(0,1,Mathf.Clamp01((age-definition.finalFadeSeconds)/Mathf.Max(.1f,definition.finalHoldSeconds)));
                together.rectTransform.localScale=Vector3.one*Mathf.Lerp(1,definition.finalZoom,zoom);
            }
            if(Stage==CreditsStage.FinalMessage)messageFade.alpha=Envelope(t-lastPhoto,definition.MessageSeconds,definition.messageFadeSeconds);
            float total=opening+lastPhoto+definition.MessageSeconds;
            music.volume=definition.musicGain*Mathf.Min(Mathf.Clamp01(Elapsed/3),Mathf.Clamp01((total-Elapsed)/3));
            hint.text=Paused?"Espaço — continuar · Esc — voltar":"Espaço — pausar · Esc — voltar";
        }
        private static float Envelope(float age,float duration,float fadeTime)
        {return Mathf.SmoothStep(0,1,Mathf.Min(Mathf.Clamp01(age/Mathf.Max(.01f,fadeTime)),Mathf.Clamp01((duration-age)/Mathf.Max(.01f,fadeTime))));}
        public void TogglePause()
        {
            if(!IsOpen || Stage==CreditsStage.Returning)return;Paused=!Paused;
            if(Paused)music.Pause();else if(music.clip)music.UnPause();
        }
        public void Close()
        {
            if(!IsOpen || Stage==CreditsStage.Returning)return;
            Stage=CreditsStage.Returning;returnAge=0;returnGain=music?music.volume:0;returnAlpha=fade.alpha;
            if(owner && owner.canvas)owner.canvas.gameObject.SetActive(true);
        }
        private void AdvanceReturn(float dt)
        {
            returnAge+=dt;float t=Mathf.Clamp01(returnAge/Mathf.Max(.1f,definition.transitionSeconds));fade.alpha=returnAlpha*(1-Mathf.SmoothStep(0,1,t));if(music)music.volume=returnGain*(1-t);
            if(t>=1)FinishClose();
        }
        private void FinishClose()
        {
            Stage=CreditsStage.Closed;Paused=false;if(music)music.Stop();
            if(overlay)overlay.gameObject.SetActive(false);
            if(owner && owner.canvas)owner.canvas.gameObject.SetActive(true);
            foreach(var source in pausedSources)if(source)source.UnPause();pausedSources.Clear();
            if(!shuttingDown && EventSystem.current)EventSystem.current.SetSelectedGameObject(selected?selected:null);
            owner=null;selected=null;
        }
        private void OnDisable(){if(IsOpen)FinishClose();}
        private void OnDestroy(){shuttingDown=true;if(IsOpen)FinishClose();if(overlay)Destroy(overlay.gameObject);}
    }
}
