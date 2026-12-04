using HoAndTheBells.Party;
using UnityEngine;
using UnityEngine.AI;

namespace HoAndTheBells.Combat
{
    [RequireComponent(typeof(NavMeshAgent),typeof(CharacterController))]
    public sealed class EnemyBrain : CombatTarget
    {
        public Bounds arena;
        public bool circularArena;
        public float arenaRadius=23;
        public Vector3 home;
        public CatFighter fighter;
        public NavMeshAgent agent;
        public CharacterController capsule;
        public ParticleSystem defeatParticles;
        public float maximumHealth=6,respawnSeconds=15;
        public bool respawnEnabled=true;
        public enum BehaviourState {Patrol,Chase,Windup,Attack,Recover,Return,Pulled,Dead}
        public BehaviourState State {get;private set;}
        public bool ranged;
        public Material projectileMaterial;
        private float shotAt,nextShot;
        private Vector3 shotDirection;
        private CombatTarget shotTarget;
        public float Health {get;private set;}
        public bool Pulled {get;private set;}
        public bool Returning=>!Inside(transform.position);
        public override CombatFaction Faction=>CombatFaction.Enemy;
        public override bool IsAlive=>Health>0;
        public override bool CanBePulled=>IsAlive;
        private CapsuleCollider solid;
        private float respawnAt,nextPath,nextPatrol,flashRemaining;
        private Vector3 patrol,visualScale;
        private int lastAttack;
        private Renderer[] renderers;
        private NavMeshPath path;
        private bool outsideAllowed;
        private NavMeshQueryFilter Filter=>new NavMeshQueryFilter {agentTypeID=agent.agentTypeID,areaMask=agent.areaMask};
        private MaterialPropertyBlock tint;
        private void Awake()
        {
            path=new NavMeshPath();
            tint=new MaterialPropertyBlock();
            if(!agent)agent=GetComponent<NavMeshAgent>();if(!capsule)capsule=GetComponent<CharacterController>();
            if(!fighter)fighter=GetComponent<CatFighter>();
            solid=GetComponent<CapsuleCollider>();if(!solid)solid=gameObject.AddComponent<CapsuleCollider>();
            solid.height=1.35f;solid.radius=.26f;solid.center=Vector3.up*.675f;
            capsule.enabled=false;Health=maximumHealth;patrol=home;
            if(ranged){maximumHealth=4;Health=4;}
            if(fighter){fighter.faction=Faction;fighter.damageOverride=1;fighter.reachOverride=1.6f;fighter.minimumInterval=1.2f;}
            renderers=GetComponentsInChildren<Renderer>(true);
            if(fighter && fighter.appearance)visualScale=fighter.appearance.transform.localScale;
        }
        public bool Inside(Vector3 point)
        {if(circularArena)return Vector3.ProjectOnPlane(point-arena.center,Vector3.up).sqrMagnitude<=arenaRadius*arenaRadius;point.y=arena.center.y;return arena.Contains(point);}
        private void Update()
        {
            if(Time.timeScale<=0)return;
            if(HoAndTheBells.World.CampaignScene.Instance?.Sequencing==true){shotTarget=null;fighter?.Cancel();if(agent && agent.enabled && agent.isOnNavMesh)agent.isStopped=true;return;}
            if(!IsAlive)
            {
                State=BehaviourState.Dead;
                if(respawnEnabled && Time.time>=respawnAt)Respawn();return;
            }
            if(flashRemaining>0)
            {
                flashRemaining-=Time.deltaTime;
                if(flashRemaining<=0)Tint(Color.white);
            }
            if(Pulled){State=BehaviourState.Pulled;shotTarget=null;return;}
            if(!agent || !agent.enabled || !agent.isOnNavMesh)return;
            if(shotTarget)
            {
                agent.isStopped=true;State=BehaviourState.Windup;
                if(Time.time>=shotAt)
                {
                    if(shotTarget.IsAlive && CombatQueries.Visible(transform,shotTarget,AimPoint))
                        DarkYarnProjectile.Fire(this,AimPoint,shotDirection,projectileMaterial);
                    shotTarget=null;nextShot=Time.time+1.2f;State=BehaviourState.Attack;
                }
                return;
            }
            if(!outsideAllowed && !Inside(transform.position))
            {
                var point=arena.ClosestPoint(new Vector3(transform.position.x,arena.center.y,transform.position.z));point.y=home.y;
                point=Vector3.MoveTowards(point,new Vector3(arena.center.x,home.y,arena.center.z),.35f);
                if(NavMesh.SamplePosition(point,out var leash,1,Filter) && Inside(leash.position))agent.Warp(leash.position);
                else agent.Warp(home);
                agent.ResetPath();return;
            }
            if(outsideAllowed && Inside(transform.position))outsideAllowed=false;
            agent.isStopped=fighter && fighter.Busy;
            if(fighter && fighter.Animator)fighter.Animator.SetFloat("Speed",agent.velocity.magnitude);
            if(agent.isStopped){State=fighter.Progress<fighter.settings.hitMoment?BehaviourState.Windup:fighter.Progress<.65f?BehaviourState.Attack:BehaviourState.Recover;return;}
            if(Returning || PartyController.SafeAt(transform.position)){State=BehaviourState.Return;Move(home);return;}
            CombatTarget nearest=null;float distance=12;
            foreach(var candidate in All)
            {
                if(!candidate || !candidate.IsAlive || candidate.Faction!=CombatFaction.Party || !Inside(candidate.transform.position) || PartyController.SafeAt(candidate.transform.position))continue;
                float d=Vector3.Distance(transform.position,candidate.transform.position);
                if(d<distance){distance=d;nearest=candidate;}
            }
            if(nearest)
            {
                State=BehaviourState.Chase;
                var direction=Vector3.ProjectOnPlane(nearest.AimPoint-transform.position,Vector3.up);
                if(direction.sqrMagnitude>.01f)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(direction),360*Time.deltaTime);
                if(ranged)
                {
                    if(distance<6){Move(transform.position+(transform.position-nearest.transform.position).normalized*4);return;}
                    if(distance<=10 && CombatQueries.Visible(transform,nearest,AimPoint))
                    {
                        agent.isStopped=true;State=BehaviourState.Recover;
                        if(Time.time>=nextShot){shotTarget=nearest;shotDirection=(nearest.AimPoint-AimPoint).normalized;shotAt=Time.time+.8f;State=BehaviourState.Windup;fighter?.Animator?.CrossFadeInFixedTime("Hit",.1f);}
                        return;
                    }
                    Move(nearest.transform.position);
                }
                else if(distance<=1.55f && CombatQueries.Visible(transform,nearest,AimPoint))
                {agent.isStopped=true;State=BehaviourState.Windup;if(fighter.TryAttack(nearest))State=BehaviourState.Attack;}
                else Move(nearest.transform.position);
            }
            else
            {
                State=BehaviourState.Patrol;
                if(Time.time>=nextPatrol)
                {
                    nextPatrol=Time.time+Random.Range(3,6);
                    var point=home+new Vector3(Random.Range(-4,4),0,Random.Range(-4,4));
                    point.x=Mathf.Clamp(point.x,arena.min.x+1,arena.max.x-1);point.z=Mathf.Clamp(point.z,arena.min.z+1,arena.max.z-1);
                    if(NavMesh.SamplePosition(point,out var hit,2,Filter))patrol=hit.position;
                }
                Move(patrol);
            }
        }
        private void Move(Vector3 point)
        {
            if(Time.time<nextPath)return;nextPath=Time.time+.2f;
            if(!NavMesh.SamplePosition(point,out var hit,1.5f,Filter))return;
            if(!agent.CalculatePath(hit.position,path) || path.status!=NavMeshPathStatus.PathComplete)return;
            if(!outsideAllowed)
            {
                foreach(var corner in path.corners)if(!Inside(corner)){agent.ResetPath();return;}
            }
            agent.SetPath(path);
        }
        public override bool ReceiveHit(AttackImpact impact)
        {
            if(!IsAlive || impact.id==lastAttack || PartyController.SafeAt(transform.position))return false;
            lastAttack=impact.id;Health=Mathf.Max(0,Health-impact.damage);flashRemaining=.12f;Tint(new Color(1,.35f,.35f));
            if(Health<=0)
            {
                fighter?.Cancel();Pulled=false;agent.enabled=false;capsule.enabled=false;solid.enabled=false;
                if(fighter && fighter.appearance)
                {
                    CatDeathPresentation.Play(fighter.appearance,null,defeatParticles);
                    fighter.appearance.gameObject.SetActive(false);
                }
                respawnAt=Time.time+respawnSeconds;
            }
            return true;
        }
        private void Tint(Color color)
        {tint.SetColor("_BaseColor",color);foreach(var renderer in renderers)if(renderer)renderer.SetPropertyBlock(tint);}
        private void Respawn()
        {
            if(!NavMesh.SamplePosition(home,out var hit,2,Filter))return;
            transform.position=hit.position;Health=maximumHealth;outsideAllowed=false;solid.enabled=true;capsule.enabled=false;agent.enabled=true;
            if(fighter && fighter.appearance){fighter.appearance.transform.localScale=visualScale;fighter.appearance.gameObject.SetActive(true);}Tint(Color.white);nextPath=0;
            if(fighter && fighter.Animator){fighter.Animator.Play("Idle",0,0);fighter.Animator.Update(0);}
        }
        public override void BeginPull()
        {
            shotTarget=null;
            if(!IsAlive)return;Pulled=true;outsideAllowed=true;fighter?.Cancel();
            if(agent.enabled && agent.isOnNavMesh)agent.ResetPath();agent.enabled=false;solid.enabled=false;capsule.enabled=true;
        }
        public override void PullTowards(Vector3 destination,float dt)
        {
            if(!Pulled || !IsAlive)return;
            var step=Vector3.ClampMagnitude(destination-transform.position,12*dt);
            int samples=Mathf.Max(1,Mathf.CeilToInt(step.magnitude/.15f));
            for(int i=1;i<=samples;i++)if(PartyController.SafeAt(transform.position+step*((float)i/samples)))return;
            capsule.Move(step);
        }
        public override void EndPull()
        {
            if(!Pulled)return;Pulled=false;capsule.enabled=false;solid.enabled=IsAlive;
            if(!IsAlive)return;
            if(NavMesh.SamplePosition(transform.position,out var hit,1,Filter))transform.position=hit.position;
            else if(NavMesh.SamplePosition(home,out hit,2,Filter))transform.position=hit.position;
            agent.enabled=true;nextPath=0;
        }
        protected override void OnDisable(){base.OnDisable();fighter?.Cancel();}
    }
}
