using System.Collections;
using System.Linq;
using HoAndTheBells.Player;
using HoAndTheBells.Party;
using HoAndTheBells.Combat;
using HoAndTheBells.UI;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
namespace HoAndTheBells.World
{
    [DefaultExecutionOrder(-250)]
    public sealed class CampaignScene : MonoBehaviour
    {
        public static CampaignScene Instance {get;private set;}
        public Transform arrival,stage;
        public NarrativeSequence opening,departure,sapphire,emerald,bossIntro,templeVictory,ending;
        public HoAndTheBells.NPC.CatPersonality redeemedBoss;
        public AudioClip[] voices;
        public UnityEngine.Audio.AudioMixerGroup gameplay;
        public AudioClip calmMusic,bossMusic,finalMusic;
        public UnityEngine.Audio.AudioMixerGroup ambience;
        public bool menu;
        public bool Sequencing {get;private set;}
        public bool Ready=>input && objective && text;
        public string TutorialHint {get;private set;}
        private AdventurePlayerInput input;
        private Canvas captions;
        private Text text,objective,title;
        private NarrativeStaging staging;
        private PlayableDirector director;
        private CinemachineCamera cinematic;
        private AudioSource voice;
        private AudioSource music;
        private int lastLine=-1;
        private float skipHeld;
        private bool pendingSapphire,pendingDeparture,pendingEmerald;
        private bool skipRequested;
        public void SkipCurrent(){if(Sequencing)skipRequested=true;}
        private string ScenePath=>SceneManager.GetActiveScene().path;
        private void Awake()
        {
            Instance=this;if(!menu)CampaignStore.EnsureSession();if(!menu && ScenePath==IslandTravel.BaseScene && CampaignStore.HasEvent("boss-defeated") && !CampaignStore.Data.finished)SceneCurtain.Hold();
        }
        private IEnumerator Start()
        {
            yield return null;if(menu)yield break;
            var party=PartyController.Instance;if(!party)yield break;
            input=party.GetComponent<AdventurePlayerInput>();
            if(!party.GetComponent<YarnAnchorFlight>())party.gameObject.AddComponent<YarnAnchorFlight>();
            if(CampaignStore.RestorePending)
            {
                CampaignStore.RestorePending=false;party.HealAtSafeArea();
                while(input.PortalActive)yield return null;
                var savedBook=CampaignStore.Data.checkpoint=="book" && ScenePath==IslandTravel.BaseScene?FindAnyObjectByType<CampaignBook>():null;
                if(savedBook && SlingshotTrajectory.Ground(savedBook.transform.position-savedBook.transform.forward*1.8f+Vector3.up*5,20,party.transform,out var floor))
                    party.GetComponent<AdventurePlayerMotor>().ResetToPose(floor.point-Vector3.up*.16f,Quaternion.LookRotation(Vector3.ProjectOnPlane(savedBook.transform.position-floor.point,Vector3.up)));
                else if(arrival)party.GetComponent<AdventurePlayerMotor>().ResetToPose(arrival.position,arrival.rotation);
            }
            GemProgress.Acquired+=Gem;
            captions=GameUi.Canvas("Narrativa da campanha",165);
            text=GameUi.Label("",captions.transform,new Vector2(.12f,.08f),new Vector2(.88f,.25f),27);text.alignment=TextAnchor.MiddleCenter;text.raycastTarget=false;
            objective=GameUi.Label("",captions.transform,new Vector2(.03f,.78f),new Vector2(.47f,.96f),20);objective.raycastTarget=false;
            title=GameUi.Label("",captions.transform,new Vector2(.04f,.82f),new Vector2(.72f,.96f),38);title.fontStyle=FontStyle.Bold;title.raycastTarget=false;
            staging=GetComponent<NarrativeStaging>();
            voice=gameObject.AddComponent<AudioSource>();voice.outputAudioMixerGroup=gameplay;voice.playOnAwake=false;
            music=gameObject.AddComponent<AudioSource>();music.outputAudioMixerGroup=ambience;music.loop=true;music.volume=.18f;music.clip=ScenePath==IslandTravel.TempleScene?bossMusic:calmMusic;if(music.clip)music.Play();
            if(ScenePath==IslandTravel.BaseScene)
            {
                if(CampaignStore.HasEvent("boss-defeated") && !CampaignStore.Data.finished)yield return Play(ending);
                else if(!CampaignStore.HasEvent("opening"))yield return Play(opening);
            }
            if(ScenePath==IslandTravel.TempleScene && !CampaignStore.HasEvent("boss-defeated"))yield return Play(bossIntro);
            if(ScenePath!=IslandTravel.BaseScene && ScenePath!=IslandTravel.TempleScene && !CampaignStore.HasEvent("vista:"+ScenePath))yield return Panorama();
            CampaignStore.Checkpoint(ScenePath);
        }
        private IEnumerator Panorama()
        {
            if(!staging || !staging.overview || !staging.puzzleView)yield break;
            Sequencing=true;input.SetCampaignActive(true);skipHeld=0;skipRequested=false;objective.text="";title.text=ScenePath==IslandTravel.LevelOneScene?"Ilha dos mecanismos":"Ruínas dos fios";
            var go=new GameObject("Vista da ilha");var camera=go.AddComponent<CinemachineCamera>();camera.Priority=220;camera.Lens.FieldOfView=55;
            float age=0;while(age<8){if(Time.timeScale>0){age+=Time.deltaTime;float t=Mathf.SmoothStep(0,1,age/8);go.transform.SetPositionAndRotation(Vector3.Lerp(staging.overview.position,staging.puzzleView.position,t),Quaternion.Slerp(staging.overview.rotation,staging.puzzleView.rotation,t));skipHeld=Keyboard.current?.eKey.isPressed==true?skipHeld+Time.deltaTime:0;if(skipHeld>=1 || skipRequested)break;}yield return null;}
            Destroy(go);title.text="";input.SetCampaignActive(false);Sequencing=false;CampaignStore.Mark("vista:"+ScenePath);CampaignStore.Save(false);
        }
        private void Gem(string id)
        {
            if(id=="ruby")pendingDeparture=true;if(id=="sapphire")pendingSapphire=true;if(id=="emerald")pendingEmerald=true;
        }
        private void Update()
        {
            if(menu || !Ready || !CampaignStore.Active)return;
            if(Sequencing || Time.timeScale<=0)return;
            bool dialogue=FindAnyObjectByType<HoAndTheBells.NPC.CatDialogueController>()?.HasConversation==true;
            if(!dialogue && !input.PortalActive && !input.RecoveryActive && !input.SlingshotActive)
            {
                if(pendingDeparture){pendingDeparture=false;StartCoroutine(Play(departure));return;}
                if(pendingSapphire){pendingSapphire=false;StartCoroutine(Play(sapphire));return;}
                if(pendingEmerald){pendingEmerald=false;StartCoroutine(Play(emerald));return;}
            }
            TutorialHint="";
            objective.text=ScenePath==IslandTravel.BaseScene && CampaignStore.Data.tutorial<10?"":CampaignStore.Objective;
        }
        private void LateUpdate()
        {
            if(!Sequencing || !cinematic || !stage)return;
            float t=director && director.duration>0?(float)(director.time/director.duration):0;
            if(staging)staging.Frame(cinematic.transform,t);
            else {cinematic.transform.position=stage.TransformPoint(new Vector3(Mathf.Lerp(-3,3,t),2.7f,-6));cinematic.transform.LookAt(stage.position+Vector3.up*1.1f);}
            cinematic.PreviousStateIsValid=false;
        }
        public void TutorialAction(string action)=>TutorialMentor.Instance?.Record(action);
        public IEnumerator Play(NarrativeSequence sequence)
        {
            if(!Ready || !sequence || Sequencing || CampaignStore.HasEvent(sequence.id))yield break;
            Sequencing=true;skipHeld=0;lastLine=-1;skipRequested=false;
            if(sequence==ending && music && finalMusic){music.clip=finalMusic;music.Play();}
            var party=PartyController.Instance;input=party.GetComponent<AdventurePlayerInput>();party.GetComponent<PlayerCombatController>()?.Cancel();
            input.SetCampaignActive(true);objective.text="";
            var node=new GameObject("Câmera narrativa");node.transform.SetParent(stage?stage:transform,false);cinematic=node.AddComponent<CinemachineCamera>();cinematic.Priority=220;cinematic.Lens.FieldOfView=50;
            director=node.AddComponent<PlayableDirector>();director.playableAsset=sequence.timeline;director.timeUpdateMode=DirectorUpdateMode.GameTime;
            if(sequence.timeline)foreach(var track in sequence.timeline.GetOutputTracks())if(track is AnimationTrack)director.SetGenericBinding(track,node.AddComponent<Animator>());
            if(staging)staging.Begin(sequence,stage);title.text=sequence.title;
            if(stage)stage.gameObject.SetActive(true);director.Play();
            if(sequence==ending){yield return null;yield return null;yield return SceneCurtain.Reveal(.6f);}
            float elapsed=0;
            while(elapsed<sequence.seconds)
            {
                if(Time.timeScale>0)
                {
                    elapsed+=Time.deltaTime;
                    if(stage)node.transform.LookAt(stage.position+Vector3.up*1.1f);
                    int line=Mathf.Min(sequence.lines.Length-1,Mathf.FloorToInt(elapsed/sequence.seconds*sequence.lines.Length));
                    if(line>=0 && line!=lastLine)
                    {
                        lastLine=line;var who=sequence.lines[line].speaker;
                        if(sequence.lines[line].ActorKey=="Desfiador" && !string.IsNullOrEmpty(sequence.lines[line].actorId) && redeemedBoss)who=redeemedBoss.DisplayName;
                        if(who=="Morador")who=FindObjectsByType<HoAndTheBells.NPC.CatDialogueActor>().FirstOrDefault(a=>a.Personality.CatId=="cat0")?.Personality.DisplayName??"Seu Bento";
                        text.text=who+": "+sequence.lines[line].text+"\n<color=#B6D5CE><size=17>Segure E para pular</size></color>";
                        Vocalize();if(staging)staging.Speak(sequence.lines[line].ActorKey);
                        if(stage)foreach(var actor in stage.GetComponentsInChildren<HoAndTheBells.NPC.CatAppearance>())
                        {
                            var animator=actor.GetComponent<Animator>();if(animator && animator.isActiveAndEnabled){animator.SetFloat("Speed",0);animator.CrossFadeInFixedTime("Idle",.15f);}
                        }
                    }
                    skipHeld=Application.isFocused && Keyboard.current?.eKey.isPressed==true?skipHeld+Time.deltaTime:0;
                    if(skipHeld>=1 || skipRequested)break;
                }
                yield return null;
            }
            director.Stop();Destroy(node);cinematic=null;director=null;
            if(staging)staging.End();title.text="";
            if(stage)stage.gameObject.SetActive(false);text.text="";input.SetCampaignActive(false);Sequencing=false;
            CampaignStore.Mark(sequence.id);
            if(sequence==ending){CampaignStore.Data.finished=true;CampaignStore.Data.bells=3;CampaignStore.Mark("credits");}
            CampaignStore.Save(false);
        }
        public void Vocalize()
        {if(voice && voices!=null && voices.Length>0){voice.pitch=Random.Range(.9f,1.15f);voice.PlayOneShot(voices[Random.Range(0,voices.Length)],.5f);}}
        public void BossDefeated()
        {
            CampaignStore.Mark("boss-defeated");CampaignStore.Data.bells=3;CampaignStore.Checkpoint(IslandTravel.BaseScene);StartCoroutine(ReturnForEnding());
        }
        private IEnumerator ReturnForEnding(){yield return Play(templeVictory);yield return SceneCurtain.FadeOut(.6f);if(!IslandTravel.Load(IslandTravel.BaseScene))yield return SceneCurtain.Reveal(.6f);}
        private void OnDestroy()
        {
            if(Instance==this)Instance=null;GemProgress.Acquired-=Gem;
            if(staging)staging.End();if(input){input.SetCampaignActive(false);}
            if(captions)Destroy(captions.gameObject);
        }
    }
}
