using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HoAndTheBells.Combat;
using HoAndTheBells.NPC;
using HoAndTheBells.Player;
using HoAndTheBells.UI;
using UnityEngine;
using UnityEngine.AI;
namespace HoAndTheBells.Party
{
    [DefaultExecutionOrder(-50)]
    public sealed class PartyController : MonoBehaviour
    {
        public static PartyController Instance {get;private set;}
        public PartyCharacter[] roster;
        public GameObject companionPrefab;
        public CatAppearance appearance;
        public bool Busy=>switching || !initialized || input.CampaignActive || input.SlingshotActive || input.SceneTransitionActive || input.RecruitmentActive || input.PortalActive || input.DialogueActive || input.RecoveryActive || Time.timeScale<=0;
        public event System.Action<string,string> SwitchCompleted;
        public PartyCharacter ActiveCharacter=>Character(PartySession.ActiveId);
        public IReadOnlyDictionary<string,CompanionFollower> Followers=>followers;
        private readonly Dictionary<string,CompanionFollower> followers=new Dictionary<string,CompanionFollower>();
        private AdventurePlayerInput input;
        private AdventurePlayerMotor motor;
        private CatHealth health;
        private PartyTarget target;
        private CanvasGroup fade;
        private float reconcileAt;
        private bool initialized,switching;
        private void Awake()
        {
            if(Instance && Instance!=this){enabled=false;return;}
            Instance=this;input=GetComponent<AdventurePlayerInput>();motor=GetComponent<AdventurePlayerMotor>();health=GetComponent<CatHealth>();
        }
        private void Start()
        {
            if(roster==null || roster.Length<2 || !companionPrefab){enabled=false;return;}
            PartySession.Initialize(roster);
            if(!appearance)appearance=GetComponentInChildren<CatAppearance>(true);
            target=GetComponent<PartyTarget>();if(!target)target=gameObject.AddComponent<PartyTarget>();target.controller=this;
            var canvas=GameUi.Canvas("Party Fade",180);var panel=GameUi.Panel("Troca de integrante",canvas.transform,Vector2.zero,Vector2.one,Color.black);
            panel.GetComponent<UnityEngine.UI.Image>().raycastTarget=false;fade=panel.gameObject.AddComponent<CanvasGroup>();fade.alpha=0;
            var hud=gameObject.AddComponent<PartyHud>();hud.controller=this;
            health.LivesChanged+=OnControlledDamage;PartySession.Changed+=Synchronize;
            initialized=true;ApplyActive();ReconcileFollowers();
        }
        private void Update()
        {
            if(!initialized || input.SceneTransitionActive || Time.timeScale<=0)return;
            PartySession.Tick(Time.deltaTime);
            if(!Busy && input.PartySlotPressed>=0)RequestSwitch(input.PartySlotPressed);
            if(Time.time>=reconcileAt){reconcileAt=Time.time+.3f;ReconcileFollowers();}
        }
        public void OnControlledDamage(int lives)
        {
            if(!initialized)return;
            if(PartySession.Member(PartySession.ActiveId)?.lives!=lives)PartySession.SetLives(PartySession.ActiveId,lives);
            if(lives<=0){GetComponent<PlayerCombatController>()?.Cancel();CatDeathPresentation.Play(appearance,PartySession.ActiveId);}
        }
        private void Synchronize()
        {
            if(!initialized || switching)return;
            var member=PartySession.Member(PartySession.ActiveId);
            if(member!=null && health.Current!=member.lives)health.RestoreLives(member.lives);
        }
        public PartyCharacter Character(string id)=>roster?.FirstOrDefault(c=>c && c.id==id);
        public static bool SafeAt(Vector3 point)=>SafeRecruitmentZone.All.Any(z=>z && z.Contains(point));
        public static NavMeshQueryFilter NavigationFilter=>new NavMeshQueryFilter {agentTypeID=Instance && Instance.companionPrefab && Instance.companionPrefab.GetComponent<NavMeshAgent>()?Instance.companionPrefab.GetComponent<NavMeshAgent>().agentTypeID:0,areaMask=NavMesh.AllAreas};
        public void HealAtSafeArea()
        {
            if(!initialized)return;PartySession.HealAll();Synchronize();ReconcileFollowers();
        }
        public bool CommitTeam(string[] ids)
        {
            if(HoAndTheBells.World.CampaignStore.Active && (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=HoAndTheBells.World.IslandTravel.BaseScene || (!SafeRecruitmentZone.Active || !SafeRecruitmentZone.Active.boardSurface)))return false;
            if(!SafeAt(transform.position) || !PartySession.SetTeam(ids))return false;
            PartySession.HealAll();ApplyActive();ReconcileFollowers();return true;
        }
        public bool RequestSwitch(int slot)
        {
            if(Busy || slot<0 || slot>=PartySession.Team.Length || motor.State!=AdventurePlayerMotor.MovementState.Locomotion)return false;
            string id=PartySession.Team[slot];
            if(id==PartySession.ActiveId || !PartySession.Member(id).Available || !followers.ContainsKey(id))return false;
            var combat=GetComponent<PlayerCombatController>();if(combat && combat.Busy)return false;
            StartCoroutine(Switch(id,true));return true;
        }
        public bool HandleControlledDefeat()
        {
            GetComponent<YarnAnchorFlight>()?.Abort();
            GetComponent<PlayerSlingshotController>()?.Abort();
            if(!initialized || switching)return false;
            PartySession.SetLives(PartySession.ActiveId,health.Current);
            ReconcileFollowers();
            string next=PartySession.Team.FirstOrDefault(id=>id!=PartySession.ActiveId && PartySession.Member(id).Available && followers.ContainsKey(id));
            if(next==null)return false;
            StartCoroutine(Switch(next,false));return true;
        }
        private IEnumerator Switch(string id,bool manual)
        {
            if(!followers.TryGetValue(id,out var chosen) || !chosen)yield break;
            switching=true;input.SetPartySwitchActive(true);
            var combat=GetComponent<PlayerCombatController>();if(combat)combat.Cancel();
            yield return Fade(0,1);
            if(!chosen || !PartySession.Member(id).Available)
            {
                yield return Fade(1,0);switching=false;input.SetPartySwitchActive(false);
                if(!PartySession.Member(PartySession.ActiveId).Available && !HandleControlledDefeat())FindAnyObjectByType<ContinueMenuController>()?.Open();
                yield break;
            }
            string oldId=PartySession.ActiveId;var oldMotion=motor.CaptureMotion();var selectedMotion=chosen.CaptureMotion();
            var recovery=GetComponent<PlayerVoidRecovery>();if(recovery)recovery.CancelRecovery();
            chosen.gameObject.SetActive(false);Destroy(chosen.gameObject);followers.Remove(id);
            PartySession.ActiveId=id;ApplyActive();motor.RestoreMotion(selectedMotion);
            var firstPerson=transform.Find("First Person Cinemachine")?.GetComponent<Unity.Cinemachine.CinemachineCamera>();
            if(firstPerson){firstPerson.OnTargetObjectWarped(GetComponent<AdventurePlayerLook>().EyeTarget,selectedMotion.position-oldMotion.position);firstPerson.PreviousStateIsValid=false;}
            if(PartySession.Member(oldId).Available)
            {
                var previous=SpawnFollower(oldId,oldMotion.position);if(previous)previous.RestoreMotion(oldMotion);
            }
            GetComponent<PlayerSafeGround>()?.ResetHistory();
            ReconcileFollowers();yield return Fade(1,0);switching=false;input.SetPartySwitchActive(false);
            if(manual)SwitchCompleted?.Invoke(oldId,id);
        }
        private IEnumerator Fade(float from,float to)
        {
            for(float t=0;t<.15f;t+=Time.unscaledDeltaTime){fade.alpha=Mathf.Lerp(from,to,t/.15f);yield return null;}
            fade.alpha=to;
        }
        private void ApplyActive()
        {
            var character=ActiveCharacter;if(!character || !appearance)return;
            character.Apply(appearance);target.characterId=character.id;
            var fighter=GetComponent<CatFighter>();if(fighter){fighter.appearance=appearance;fighter.faction=CombatFaction.Party;fighter.Cancel();}
            health.RestoreLives(PartySession.Member(character.id).lives);
        }
        public void RebuildCompanions()=>ReconcileFollowers();
        private void ReconcileFollowers()
        {
            foreach(var id in followers.Keys.ToArray())
            {
                if(followers[id] && PartySession.Team.Contains(id) && id!=PartySession.ActiveId && PartySession.Member(id).Available)continue;
                if(followers[id])
                {
                    if(!PartySession.Member(id).Available)CatDeathPresentation.Play(followers[id].GetComponent<CatFighter>()?.appearance,id);
                    followers[id].gameObject.SetActive(false);Destroy(followers[id].gameObject);
                }
                followers.Remove(id);
            }
            foreach(string id in PartySession.Team)
            {
                if(id==PartySession.ActiveId || !PartySession.Member(id).Available || followers.ContainsKey(id))continue;
                if(TryPlaceNear(transform.position,out var position))SpawnFollower(id,position);
            }
        }
        private CompanionFollower SpawnFollower(string id,Vector3 position)
        {
            if(followers.TryGetValue(id,out var existing) && existing)return existing;
            var instance=Instantiate(companionPrefab,position,transform.rotation);instance.name="Aliado — "+Character(id).displayName;
            var follower=instance.GetComponent<CompanionFollower>();if(!follower)follower=instance.AddComponent<CompanionFollower>();
            follower.Configure(this,Character(id));followers[id]=follower;return follower;
        }
        public static bool TryPlaceNear(Vector3 origin,out Vector3 point)
        {
            for(int i=0;i<16;i++)
            {
                float angle=i*Mathf.PI*.625f;float radius=i<8?2.5f:3.7f;
                var candidate=origin+new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle))*radius;
                if(!NavMesh.SamplePosition(candidate,out var nav,2,NavigationFilter) || Mathf.Abs(nav.position.y-origin.y)>3)continue;
                if(!Physics.Raycast(nav.position+Vector3.up*.5f,Vector3.down,out var floor,1,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
                if(Vector3.Angle(floor.normal,Vector3.up)>45)continue;
                var colliders=Physics.OverlapCapsule(nav.position+Vector3.up*.35f,nav.position+Vector3.up*1.1f,.25f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
                if(colliders.Length>0)continue;
                point=nav.position;return true;
            }
            point=origin;return false;
        }
        private void OnDestroy()
        {
            if(health)health.LivesChanged-=OnControlledDamage;PartySession.Changed-=Synchronize;
            foreach(var follower in followers.Values)if(follower)Destroy(follower.gameObject);
            if(Instance==this)Instance=null;
        }
    }
}
