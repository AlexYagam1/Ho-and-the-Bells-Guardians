using HoAndTheBells.UI;
using UnityEngine;
using UnityEngine.UI;

namespace HoAndTheBells.Party
{
    public sealed class PartyHud : MonoBehaviour
    {
        public PartyController controller;
        private Canvas canvas;
        private readonly Image[] faces=new Image[4],backgrounds=new Image[4];
        private readonly Text[] labels=new Text[4],lives=new Text[4],timers=new Text[4];
        private Text coins;
        private void Start()
        {
            canvas=GameUi.Canvas("Equipe e moedas",45);
            var safe=GameUi.Node("Safe Area",canvas.transform,Vector2.zero,Vector2.one);safe.gameObject.AddComponent<HudSafeArea>();
            var row=GameUi.Node("Retratos horizontais",safe,Vector2.one,Vector2.one);
            row.pivot=Vector2.one;row.anchoredPosition=new Vector2(-24,-24);row.sizeDelta=new Vector2(510,160);
            var layout=row.gameObject.AddComponent<HorizontalLayoutGroup>();layout.spacing=10;
            layout.childControlWidth=layout.childControlHeight=true;layout.childForceExpandWidth=layout.childForceExpandHeight=false;
            for(int i=0;i<4;i++)
            {
                var box=GameUi.Panel("Integrante "+(i+1),row,Vector2.zero,Vector2.one,new Color(.05f,.12f,.15f,.86f));
                var size=box.gameObject.AddComponent<LayoutElement>();size.preferredWidth=120;size.preferredHeight=160;
                backgrounds[i]=box.GetComponent<Image>();backgrounds[i].raycastTarget=false;
                faces[i]=GameUi.Panel("Rosto",box,new Vector2(.08f,.34f),new Vector2(.92f,.96f),Color.white).GetComponent<Image>();faces[i].preserveAspect=true;faces[i].raycastTarget=false;
                labels[i]=GameUi.Label("",box,new Vector2(.04f,.17f),new Vector2(.96f,.33f),21);labels[i].alignment=TextAnchor.MiddleCenter;
                labels[i].resizeTextForBestFit=true;labels[i].resizeTextMinSize=14;labels[i].resizeTextMaxSize=21;
                lives[i]=GameUi.Label("",box,new Vector2(.04f,.02f),new Vector2(.96f,.18f),18);lives[i].alignment=TextAnchor.MiddleCenter;
                timers[i]=GameUi.Label("",box,new Vector2(.08f,.34f),new Vector2(.92f,.96f),29);timers[i].alignment=TextAnchor.MiddleCenter;
            }
            coins=GameUi.Label("",safe,Vector2.one,Vector2.one,22);coins.alignment=TextAnchor.MiddleRight;
            var coinRect=(RectTransform)coins.transform;coinRect.pivot=Vector2.one;coinRect.anchoredPosition=new Vector2(-24,-190);coinRect.sizeDelta=new Vector2(510,28);
        }
        private void Update()
        {
            if(!canvas || !controller)return;
            canvas.enabled=!controller.GetComponent<HoAndTheBells.Player.AdventurePlayerInput>().RecruitmentActive && !(HoAndTheBells.World.CampaignScene.Instance?.Sequencing??false);
            for(int i=0;i<4;i++)
            {
                if(i>=PartySession.Team.Length){faces[i].enabled=false;labels[i].text="—";lives[i].text="";timers[i].text="";backgrounds[i].color=new Color(.05f,.1f,.12f,.35f);continue;}
                string id=PartySession.Team[i];var character=controller.Character(id);var member=PartySession.Member(id);
                if(!character)continue;
                faces[i].enabled=true;faces[i].sprite=character.portrait;faces[i].color=member.Available?Color.white:new Color(1,.15f,.2f,.9f);
                backgrounds[i].color=id==PartySession.ActiveId?new Color(.30f,.39f,.20f,.95f):new Color(.05f,.12f,.15f,.86f);
                labels[i].text=character.displayName;lives[i].text="vida: "+member.lives+"/7";
                timers[i].text=member.Available?"":Mathf.CeilToInt(member.unavailable)+"s";
            }
            coins.text="Moedas: "+PartySession.Coins;
        }
        private void OnDestroy(){if(canvas)Destroy(canvas.gameObject);}
    }
}
