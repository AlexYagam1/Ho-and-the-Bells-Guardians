using System.Linq;
using HoAndTheBells.World;
using HoAndTheBells.Party;
using HoAndTheBells.Player;
using HoAndTheBells.NPC;
using UnityEngine;
namespace HoAndTheBells.Combat
{
    public sealed class DesfiadorBoss : CombatTarget
    {
        public enum BossState {Waiting,Windup,Attack,Recover,Stunned,Defeated}
        public BossState State {get;private set;}
        public CatAppearance appearance;
        public Renderer ring;
        public Transform needle,bag,bells,templeDoor;
        public TextMesh status;
        public LineRenderer telegraph;
        public Unity.AI.Navigation.NavMeshSurface navigation;
        public float Health {get;private set;}=36;
        public int Phase=>Health>24?1:Health>12?2:3;
        public override CombatFaction Faction=>CombatFaction.Enemy;
        public override bool IsAlive=>Health>0;
        public override Vector3 AimPoint=>transform.position+Vector3.up*1.5f;
        public bool VulnerableRing=>IsAlive && State==BossState.Recover && Time.time>=ringAt;
        private float timer,ringAt,waveAge;
        private int lastHit,attackId,attacks;
        private bool bagMode,slam;
        private Vector3 direction;
        private CombatTarget victim;
        private readonly System.Collections.Generic.HashSet<CombatTarget> waveHit=new System.Collections.Generic.HashSet<CombatTarget>();
        private UnityEngine.AI.NavMeshData runtimeNavigation;
        private float liberatedTime;
        private bool navigationUpdated;
        private void Start()
        {
            if(navigation && navigation.navMeshData){runtimeNavigation=Instantiate(navigation.navMeshData);navigation.RemoveData();navigation.navMeshData=runtimeNavigation;navigation.AddData();}
            if(CampaignStore.HasEvent("boss-defeated")){Health=0;State=BossState.Defeated;Liberate();}timer=2;
        }
        private void Liberate()
        {
            if(bells)bells.gameObject.SetActive(false);if(ring)ring.enabled=false;if(status)status.text="Guardião liberto · Os três guizos estão livres";
            var friendly=PartyController.Instance?.Character("grao");if(friendly && appearance){appearance.palette=friendly.palette;appearance.personality=null;appearance.Apply();}
        }
        private void Update()
        {
            if(Time.timeScale<=0)return;
            if(State==BossState.Defeated)
            {
                if(templeDoor)templeDoor.localPosition=Vector3.Lerp(templeDoor.localPosition,new Vector3(0,7,0),Time.deltaTime);
                liberatedTime+=Time.deltaTime;if(liberatedTime>4 && !navigationUpdated && navigation && runtimeNavigation){navigationUpdated=true;navigation.UpdateNavMesh(runtimeNavigation);}return;
            }
            if(CampaignScene.Instance?.Sequencing==true)return;
            if(ring)ring.enabled=VulnerableRing;
            if(status){status.text="O DESFIADOR · "+Health.ToString("0.#")+" / 36\n"+(Phase==1?"AGULHA":Phase==2?"BOLSA":"ÚLTIMO FIO");if(Camera.main)status.transform.rotation=Camera.main.transform.rotation;}
            timer-=Time.deltaTime;
            if(waveAge>0)AdvanceWave();
            if(State==BossState.Stunned){if(timer<=0){State=BossState.Recover;timer=2;}return;}
            if(State==BossState.Windup)
            {
                DrawWarning();if(timer<=0){State=BossState.Attack;Strike();timer=.25f;}return;
            }
            if(State==BossState.Attack)
            {
                if(bagMode && victim && victim.IsAlive && CombatQueries.Visible(transform,victim,AimPoint))PullVictim(Time.deltaTime);
                if(timer<=0){State=BossState.Recover;timer=2;if(telegraph)telegraph.enabled=false;}return;
            }
            if(timer>0)return;
            victim=CombatTarget.All.Where(t=>t && t.IsAlive && t.Faction==CombatFaction.Party && !PartyController.SafeAt(t.transform.position)).OrderBy(t=>Vector3.Distance(t.transform.position,transform.position)).FirstOrDefault();
            if(!victim || Vector3.Distance(victim.transform.position,transform.position)>25){State=BossState.Waiting;timer=.5f;return;}
            bagMode=Phase==2 || Phase==3 && (attacks/2)%2==1;slam=Phase==3 && attacks%3==2;attacks++;
            direction=Vector3.ProjectOnPlane(victim.transform.position-transform.position,Vector3.up).normalized;
            transform.rotation=Quaternion.LookRotation(direction);State=BossState.Windup;timer=1.2f;attackId=GetEntityId().GetHashCode()+attacks;
            if(appearance){appearance.needle=!bagMode;appearance.Apply();appearance.GetComponent<Animator>()?.CrossFadeInFixedTime("Hit",.08f);}
            if(needle)needle.gameObject.SetActive(!bagMode);if(bag)bag.gameObject.SetActive(bagMode);
        }
        private void DrawWarning()
        {
            if(!telegraph)return;telegraph.enabled=true;telegraph.positionCount=2;
            telegraph.SetPosition(0,AimPoint);telegraph.SetPosition(1,bagMode && victim?victim.AimPoint:AimPoint+direction*7);
            telegraph.startWidth=telegraph.endWidth=.08f+.05f*Mathf.Sin(Time.time*18);
        }
        private void Strike()
        {
            if(slam){waveAge=.001f;waveHit.Clear();return;}
            if(bagMode){timer=.9f;return;}
            foreach(var target in CombatTarget.All.ToArray())
            {
                if(!target || !target.IsAlive || target.Faction!=CombatFaction.Party)continue;
                var delta=target.transform.position-transform.position;
                float angle=Vector3.Angle(direction,Vector3.ProjectOnPlane(delta,Vector3.up));
                if(delta.magnitude<=7 && angle<((attacks%2==0)?65:18) && CombatQueries.Visible(transform,target,AimPoint))target.ReceiveHit(new AttackImpact(attackId,1,transform,target.AimPoint));
            }
        }
        private void PullVictim(float dt)
        {
            if(!victim || PartyController.SafeAt(victim.transform.position))return;
            var destination=transform.position+direction*2.5f;
            var player=victim.GetComponent<AdventurePlayerMotor>();
            if(player)
            {
                var capsule=player.GetComponent<CharacterController>();var delta=Vector3.ClampMagnitude(destination-player.transform.position,8*dt);
                if(SlingshotTrajectory.ClearSegment(player.transform.position,player.transform.position+delta,capsule))capsule.Move(delta);
            }
            if(timer<.08f && Vector3.Distance(victim.transform.position,destination)<2)victim.ReceiveHit(new AttackImpact(attackId,1,transform,victim.AimPoint));
        }
        private void AdvanceWave()
        {
            waveAge+=Time.deltaTime;float radius=waveAge*10;
            if(telegraph)
            {
                telegraph.enabled=true;telegraph.positionCount=65;
                for(int i=0;i<65;i++){float a=i*Mathf.PI/32;telegraph.SetPosition(i,transform.position+new Vector3(Mathf.Cos(a)*radius,.25f,Mathf.Sin(a)*radius));}
            }
            foreach(var t in CombatTarget.All.ToArray())
            {
                if(!t || t.Faction!=CombatFaction.Party || !t.IsAlive || waveHit.Contains(t))continue;
                float distance=Vector3.ProjectOnPlane(t.transform.position-transform.position,Vector3.up).magnitude;
                if(Mathf.Abs(distance-radius)<.8f && t.transform.position.y-transform.position.y<.7f && CombatQueries.Visible(transform,t,AimPoint))
                {waveHit.Add(t);t.ReceiveHit(new AttackImpact(attackId,1,transform,t.AimPoint));}
            }
            if(radius>24){waveAge=0;if(telegraph)telegraph.enabled=false;}
        }
        public void Stun(){if(!VulnerableRing)return;State=BossState.Stunned;timer=3;ringAt=Time.time+8;if(telegraph)telegraph.enabled=false;}
        public override bool ReceiveHit(AttackImpact impact)
        {
            if(!IsAlive || impact.id==lastHit)return false;
            var source=impact.source?impact.source.GetComponentInParent<CombatTarget>():null;if(source && source.Faction!=CombatFaction.Party)return false;
            lastHit=impact.id;Health=Mathf.Max(0,Health-impact.damage);
            if(Health<=0)
            {
                State=BossState.Defeated;if(telegraph)telegraph.enabled=false;if(ring)ring.enabled=false;
                if(status)status.text="Os três guizos estão livres!";
                if(appearance)appearance.GetComponent<Animator>()?.CrossFadeInFixedTime("Idle",.3f);
                Liberate();CampaignScene.Instance?.BossDefeated();
            }
            return true;
        }
        private void OnDestroy(){if(runtimeNavigation)Destroy(runtimeNavigation);}
    }
}
