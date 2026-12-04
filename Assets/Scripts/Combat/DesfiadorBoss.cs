using System.Collections.Generic;
using System.Linq;
using HoAndTheBells.World;
using HoAndTheBells.Party;
using HoAndTheBells.NPC;
using UnityEngine;
using UnityEngine.AI;
namespace HoAndTheBells.Combat
{
    public sealed class DesfiadorBoss : CombatTarget
    {
        public enum BossState {Waiting,Moving,Windup,Attack,Recover,Stunned,Defeated}
        public enum BossAttack {Needle,Summon,Roar}
        public BossState State {get;private set;}
        public BossAttack CurrentAttack {get;private set;}
        public BossEncounterSettings settings;
        public Vector3 arenaCenter;
        public CatAppearance appearance;
        public Renderer ring;
        public Transform needle,bag,bells,templeDoor,entranceGate;
        public TextMesh status;
        public LineRenderer telegraph;
        public Unity.AI.Navigation.NavMeshSurface navigation;
        public BossBombDispenser dispenser;
        public GameObject enemyPrefab;
        public Material warningMaterial,effectMaterial,darkMaterial;
        public AudioClip needleClip,summonClip,roarClip,impactClip;
        public UnityEngine.Audio.AudioMixerGroup gameplay;
        public int BellsRemaining {get;private set;}=3;
        public float Health=>BellsRemaining;
        public int Phase=>4-BellsRemaining;
        public override CombatFaction Faction=>CombatFaction.Enemy;
        public override bool IsAlive=>BellsRemaining>0;
        public override bool ReceivesBasicDamage=>false;
        public override Vector3 AimPoint=>transform.position+Vector3.up*2.3f;
        public bool VulnerableRing=>false;
        public bool Engaged {get;private set;}
        public bool EncounterFailed {get;private set;}
        public IReadOnlyList<EnemyBrain> Summoned=>summoned;
        private readonly List<EnemyBrain> summoned=new List<EnemyBrain>();
        private readonly HashSet<int> bombs=new HashSet<int>();
        private NavMeshAgent agent;
        private LineRenderer inner;
        private AudioSource voice;
        private Animator actor;
        private float hitLead=.4f;
        private bool hitAnimation;
        private float timer,repathAt,moveTime,liberatedTime;
        private int cycle,attackId,alcove;
        private Vector3 direction,attackOrigin,destination,visualRest;
        private CombatTarget victim;
        private GameObject orb;
        private Vector3 orbStart,orbEnd;
        private bool summonedThisAttack,navigationUpdated;
        private UnityEngine.AI.NavMeshData runtimeNavigation;
        private void Start()
        {
            if(!settings)settings=ScriptableObject.CreateInstance<BossEncounterSettings>();
            agent=GetComponent<NavMeshAgent>();if(agent){agent.speed=settings.speed;agent.stoppingDistance=.25f;agent.acceleration=12;}
            if(appearance){visualRest=appearance.transform.localPosition;actor=appearance.GetComponent<Animator>();if(actor){actor.applyRootMotion=false;var hit=actor.runtimeAnimatorController.animationClips.FirstOrDefault(c=>c.name=="Hit");if(hit)hitLead=Mathf.Clamp(hit.length*.45f,.1f,.8f);}}
            voice=gameObject.AddComponent<AudioSource>();voice.outputAudioMixerGroup=gameplay;voice.spatialBlend=.6f;voice.maxDistance=65;
            inner=BossEncounterVisuals.Line("Carga do supergrito",transform,warningMaterial,.13f);
            if(navigation && navigation.navMeshData){runtimeNavigation=Instantiate(navigation.navMeshData);navigation.RemoveData();navigation.navMeshData=runtimeNavigation;navigation.AddData();}
            if(CampaignStore.HasEvent("boss-defeated")){BellsRemaining=0;State=BossState.Defeated;Liberate();}
            timer=2;
        }
        private CombatTarget Nearest()=>All.Where(t=>t && t.IsAlive && t.Faction==CombatFaction.Party && !PartyController.SafeAt(t.transform.position) && Flat(t.transform.position-arenaCenter)<settings.arenaRadius-.5f).OrderBy(t=>(t.transform.position-transform.position).sqrMagnitude).FirstOrDefault();
        private static float Flat(Vector3 v)=>new Vector2(v.x,v.z).magnitude;
        private void Update()
        {
            if(Time.timeScale<=0)return;
            if(CampaignScene.Instance?.Sequencing==true){StopMoving();return;}
            UpdateStatus();
            if(!IsAlive)
            {
                if(templeDoor)templeDoor.localPosition=Vector3.MoveTowards(templeDoor.localPosition,new Vector3(0,10,0),Time.deltaTime*2);
                liberatedTime+=Time.deltaTime;
                if(liberatedTime>5 && !navigationUpdated && navigation && runtimeNavigation){navigationUpdated=true;navigation.UpdateNavMesh(runtimeNavigation);}return;
            }
            if(!Engaged){if(!Nearest() || !PartyController.Instance || Flat(PartyController.Instance.transform.position-arenaCenter)>settings.arenaRadius-4.5f)return;Engaged=true;if(entranceGate)entranceGate.gameObject.SetActive(true);}
            if(EncounterFailed)return;
            if(!PartySession.Team.Any(id=>PartySession.Member(id).Available)){FailEncounter();return;}
            timer-=Time.deltaTime;
            if(State==BossState.Moving){MoveToAttack();return;}
            if(State==BossState.Windup)
            {
                if(CurrentAttack==BossAttack.Needle)
                {
                    if(timer>Mathf.Min(1,settings.needleWindup) && victim && victim.IsAlive)Face(victim.transform.position);
                    attackOrigin=transform.position;direction=transform.forward;DrawNeedle();
                    if(timer<=hitLead && !hitAnimation){hitAnimation=true;actor?.CrossFadeInFixedTime("Hit",.04f);}
                }
                else if(CurrentAttack==BossAttack.Roar)
                {BossEncounterVisuals.Circle(telegraph,attackOrigin,settings.roarRadius);BossEncounterVisuals.Circle(inner,attackOrigin,settings.roarRadius*Mathf.Clamp01(1-timer/settings.roarWindup));}
                else AnimateSummon();
                if(timer<=0)ExecuteAttack();return;
            }
            if(State==BossState.Attack || State==BossState.Recover || State==BossState.Stunned)
            {if(timer<=0)NextAttack();return;}
            if(timer<=0)NextAttack();
        }
        private void NextAttack()
        {
            ClearWarnings();actor?.CrossFadeInFixedTime("Idle",.1f);victim=Nearest();if(!victim){State=BossState.Waiting;timer=.5f;return;}
            CurrentAttack=cycle%5==2?BossAttack.Summon:cycle%5==4?BossAttack.Roar:BossAttack.Needle;cycle++;
            attackId=AttackIds.Next();State=BossState.Moving;moveTime=0;repathAt=0;
            if(CurrentAttack==BossAttack.Roar)destination=arenaCenter;
            else if(CurrentAttack==BossAttack.Summon){float angle=(45+(alcove++%4)*90)*Mathf.Deg2Rad;destination=arenaCenter+new Vector3(Mathf.Sin(angle)*17,0,Mathf.Cos(angle)*17);}
        }
        private void MoveToAttack()
        {
            moveTime+=Time.deltaTime;
            if(CurrentAttack==BossAttack.Needle)
            {
                if(!victim || !victim.IsAlive)victim=Nearest();if(!victim){State=BossState.Waiting;return;}
                Vector3 delta=Vector3.ProjectOnPlane(victim.transform.position-transform.position,Vector3.up);
                destination=victim.transform.position-delta.normalized*5;
                if(delta.magnitude<settings.needleLength-1){BeginWindup();return;}
            }
            else if(Flat(transform.position-destination)<.5f){BeginWindup();return;}
            if(agent && agent.enabled && agent.isOnNavMesh)
            {
                agent.isStopped=false;
                if(Time.time>=repathAt){repathAt=Time.time+.25f;if(NavMesh.SamplePosition(destination,out var p,2,new NavMeshQueryFilter{agentTypeID=agent.agentTypeID,areaMask=agent.areaMask}))agent.SetDestination(p.position);}
                if(appearance)appearance.GetComponent<Animator>()?.SetFloat("Speed",agent.velocity.magnitude);
            }
            if(moveTime>12){State=BossState.Recover;timer=1;StopMoving();}
        }
        private void BeginWindup()
        {
            StopMoving();hitAnimation=false;State=BossState.Windup;attackOrigin=transform.position;direction=transform.forward;
            if(CurrentAttack==BossAttack.Needle){Face(victim.transform.position);timer=settings.needleWindup;Play(needleClip);}
            else if(CurrentAttack==BossAttack.Roar){timer=settings.roarWindup;Play(roarClip);}
            else
            {
                timer=1.8f;summonedThisAttack=false;Play(summonClip);
                orb=GameObject.CreatePrimitive(PrimitiveType.Sphere);orb.name="Invocação · lã Obscurus";Destroy(orb.GetComponent<Collider>());orb.GetComponent<Renderer>().sharedMaterial=darkMaterial;
                orbStart=AimPoint+transform.forward;orbEnd=transform.position+Vector3.ProjectOnPlane(arenaCenter-transform.position,Vector3.up).normalized*4;
                var trail=orb.AddComponent<TrailRenderer>();trail.time=.25f;trail.startWidth=.4f;trail.endWidth=0;trail.sharedMaterial=darkMaterial;
            }
        }
        private void Face(Vector3 point){var d=Vector3.ProjectOnPlane(point-transform.position,Vector3.up);if(d.sqrMagnitude>.01f)transform.rotation=Quaternion.LookRotation(d);}
        private void AnimateSummon()
        {
            float p=Mathf.Clamp01(1-timer/1.8f);
            if(appearance)appearance.transform.localPosition=visualRest+Vector3.up*Mathf.Sin(Mathf.Clamp01(p/.5f)*Mathf.PI)*.7f;
            if(orb){float t=Mathf.Clamp01((p-.2f)/.7f);orb.transform.position=Vector3.Lerp(orbStart,orbEnd,t)+Vector3.up*Mathf.Sin(t*Mathf.PI)*2;orb.transform.localScale=Vector3.one*.7f;}
        }
        private void ExecuteAttack()
        {
            State=BossState.Attack;ClearWarnings();
            if(CurrentAttack==BossAttack.Summon){if(!summonedThisAttack){summonedThisAttack=true;SpawnMinions();}if(orb)Destroy(orb);if(appearance)appearance.transform.localPosition=visualRest;timer=1.5f;return;}
            if(CurrentAttack==BossAttack.Needle && !hitAnimation){hitAnimation=true;actor?.CrossFadeInFixedTime("Hit",.04f);}
            Play(impactClip);BossEncounterVisuals.Burst(CurrentAttack==BossAttack.Roar?attackOrigin+Vector3.up:attackOrigin+direction*4,new Color(1,.25f,.1f),effectMaterial,CurrentAttack==BossAttack.Roar?65:25,4);
            var hits=All.OfType<PartyTarget>().Where(t=>t && t.IsAlive && InAttack(t.transform.position) && (CurrentAttack==BossAttack.Roar || CombatQueries.Visible(transform,t,AimPoint))).Distinct().ToArray();
            PartyDamageBatch.Apply(hits,new AttackImpact(attackId,CurrentAttack==BossAttack.Roar?settings.roarDamage:1,transform,attackOrigin));
            if(!PartySession.Team.Any(id=>PartySession.Member(id).Available)){FailEncounter();return;}
            timer=CurrentAttack==BossAttack.Roar?settings.roarRecovery:settings.needleRecovery;State=BossState.Recover;
        }
        private void SpawnMinions()
        {
            summoned.RemoveAll(e=>!e || !e.IsAlive);int targetCount=Mathf.Min(settings.summonLimit,3+Phase-1);
            int rangedCount=summoned.Count(e=>e.ranged);int desiredRanged=Phase==3?2:1;
            for(int attempt=0;attempt<45 && summoned.Count<targetCount;attempt++)
            {
                float a=attempt*2.39996f;Vector3 p=orbEnd+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*(2+attempt%3);
                if(Flat(p-arenaCenter)>settings.arenaRadius-2 || !NavMesh.SamplePosition(p,out var nav,1.5f,PartyController.NavigationFilter) || Physics.OverlapCapsule(nav.position+Vector3.up*.35f,nav.position+Vector3.up*1.05f,.3f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Any(c=>c.GetComponentInParent<CombatTarget>()))continue;
                var container=new GameObject("Preparação de invocado");container.SetActive(false);var go=Instantiate(enemyPrefab,nav.position,Quaternion.identity,container.transform);go.SetActive(false);go.transform.SetParent(null,true);Destroy(container);go.name="Obscurus invocado";
                var enemy=go.GetComponent<EnemyBrain>();enemy.home=nav.position;enemy.arena=new Bounds(arenaCenter,new Vector3(46,20,46));enemy.circularArena=true;enemy.arenaRadius=settings.arenaRadius-1;enemy.respawnEnabled=false;enemy.ranged=rangedCount<desiredRanged;enemy.projectileMaterial=darkMaterial;
                if(enemy.ranged)rangedCount++;go.SetActive(true);summoned.Add(enemy);BossEncounterVisuals.Burst(nav.position+Vector3.up*.4f,new Color(.4f,.1f,.65f),effectMaterial,20,2);
            }
        }
        private void DrawNeedle()
        {
            if(!telegraph)return;telegraph.enabled=true;telegraph.loop=true;telegraph.positionCount=4;
            Vector3 r=Vector3.Cross(Vector3.up,direction)*settings.needleWidth*.5f,o=attackOrigin+Vector3.up*.055f;
            telegraph.SetPositions(new[]{o-r,o+r,o+r+direction*settings.needleLength,o-r+direction*settings.needleLength});
        }
        private bool InAttack(Vector3 point)
        {
            Vector3 delta=Vector3.ProjectOnPlane(point-attackOrigin,Vector3.up);
            if(CurrentAttack==BossAttack.Roar)return delta.magnitude<=settings.roarRadius;
            float forward=Vector3.Dot(delta,direction);return forward>=0 && forward<=settings.needleLength && Mathf.Abs(Vector3.Dot(delta,Vector3.Cross(Vector3.up,direction)))<=settings.needleWidth*.5f;
        }
        public bool Threatens(Vector3 point)=>IsAlive && State==BossState.Windup && CurrentAttack!=BossAttack.Summon && InAttack(point);
        public bool TryEscape(Vector3 point,out Vector3 safe)
        {
            safe=point;if(!Threatens(point))return false;
            Vector3 delta=Vector3.ProjectOnPlane(point-attackOrigin,Vector3.up);
            Vector3 escape=CurrentAttack==BossAttack.Roar?attackOrigin+(delta.sqrMagnitude>.01f?delta.normalized:Vector3.back)*(settings.roarRadius+1):point+Vector3.Cross(Vector3.up,direction)*(Vector3.Dot(delta,Vector3.Cross(Vector3.up,direction))>=0?1:-1)*(settings.needleWidth*.5f+1);
            if(NavMesh.SamplePosition(escape,out var hit,1.5f,PartyController.NavigationFilter) && !Threatens(hit.position) && Flat(hit.position-arenaCenter)<settings.arenaRadius-1){safe=hit.position;return true;}return false;
        }
        public bool ReceiveBomb(int id,Vector3 center,float radius)
        {
            if(!IsAlive || EncounterFailed || !PartySession.Team.Any(member=>PartySession.Member(member).Available) || bombs.Contains(id) || Flat(transform.position-center)>radius+1.15f)return false;
            bombs.Add(id);BellsRemaining--;StopMoving();ClearWarnings();if(orb)Destroy(orb);if(appearance)appearance.transform.localPosition=visualRest;
            if(bells && bells.childCount>BellsRemaining)bells.GetChild(BellsRemaining).gameObject.SetActive(false);
            BossEncounterVisuals.Burst(AimPoint,new Color(1,.8f,.15f),effectMaterial,35,4);
            if(IsAlive){actor?.CrossFadeInFixedTime("Idle",.12f);State=BossState.Stunned;timer=settings.bombRecovery;return true;}
            State=BossState.Defeated;Liberate();ClearSummons();dispenser?.DisableEncounter();CampaignScene.Instance?.BossDefeated();return true;
        }
        public override bool ReceiveHit(AttackImpact impact)=>false;
        public void Stun(){} // Old serialized ring references remain harmless.
        private void ClearWarnings(){if(telegraph)telegraph.enabled=false;if(inner)inner.enabled=false;}
        private void StopMoving(){if(agent && agent.enabled && agent.isOnNavMesh){agent.isStopped=true;agent.ResetPath();}if(appearance)appearance.GetComponent<Animator>()?.SetFloat("Speed",0);}
        private void Play(AudioClip clip){if(voice && clip)voice.PlayOneShot(clip,.85f);}
        private void UpdateStatus(){if(status){status.text=IsAlive?"O DESFIADOR · "+BellsRemaining+" GUIZOS\nPuxe as alavancas com lã":"Guardião liberto · Os três guizos estão livres";status.transform.position=transform.position+Vector3.up*6;if(Camera.main)status.transform.rotation=Camera.main.transform.rotation;}}
        private void Liberate(){StopMoving();ClearWarnings();if(bells)bells.gameObject.SetActive(false);if(ring)ring.enabled=false;if(entranceGate)entranceGate.gameObject.SetActive(false);var friendly=PartyController.Instance?.Character("grao");if(friendly && appearance){appearance.palette=friendly.palette;appearance.personality=null;appearance.Apply();}}
        private void ClearSummons(){foreach(var e in summoned)if(e)Destroy(e.gameObject);summoned.Clear();foreach(var p in FindObjectsByType<DarkYarnProjectile>())Destroy(p.gameObject);}
        private void FailEncounter(){EncounterFailed=true;StopMoving();ClearWarnings();if(orb)Destroy(orb);if(appearance)appearance.transform.localPosition=visualRest;dispenser?.DisableEncounter();ClearSummons();}
        private void OnDestroy(){ClearSummons();if(orb)Destroy(orb);if(runtimeNavigation)Destroy(runtimeNavigation);}
    }
}
