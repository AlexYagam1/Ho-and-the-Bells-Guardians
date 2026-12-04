using System.Linq;
using HoAndTheBells.Audio;
using HoAndTheBells.Combat;
using HoAndTheBells.NPC;
using HoAndTheBells.Movement;
using HoAndTheBells.Player;
using UnityEngine;
using UnityEngine.AI;

namespace HoAndTheBells.Party
{
    public sealed class CompanionFollower : MonoBehaviour
    {
        public PartyController controller;
        public PartyCharacter character;
        public AirImpulseSettings impulses;
        public bool Flying=>flying;
        private NavMeshAgent agent;
        private CharacterController capsule;
        private CapsuleCollider body;
        private CatFighter fighter;
        private float vertical,repathAt,lastProgress,airTime;
        private Vector3 horizontal,lastPosition;
        private bool flying,doubleJump,usedDouble;
        private NavMeshQueryFilter Filter=>new NavMeshQueryFilter {agentTypeID=agent.agentTypeID,areaMask=agent.areaMask};
        private float Gravity=>impulses?Mathf.Max(.1f,impulses.gravity):20;
        private float JumpHeight=>impulses?impulses.jumpHeight:1.2f;
        private float JumpSpeed=>Mathf.Sqrt(2*Gravity*JumpHeight);
        private float SecondSpeed=>Mathf.Sqrt(2*Gravity*(impulses?impulses.doubleJumpHeight:.35f));
        private float ForwardSpeed=>impulses?impulses.npcForwardSpeed:6.5f;
        public void Configure(PartyController party,PartyCharacter data)
        {
            controller=party;character=data;
            agent=GetComponent<NavMeshAgent>();capsule=GetComponent<CharacterController>();body=GetComponent<CapsuleCollider>();fighter=GetComponent<CatFighter>();
            var appearance=GetComponentInChildren<CatAppearance>(true);data.Apply(appearance);
            fighter.appearance=appearance;fighter.faction=CombatFaction.Party;
            var target=GetComponent<PartyTarget>();if(!target)target=gameObject.AddComponent<PartyTarget>();target.controller=party;target.characterId=data.id;
            capsule.enabled=false;if(body)body.enabled=true;
            agent.autoTraverseOffMeshLink=false;agent.speed=4;agent.acceleration=18;agent.stoppingDistance=.5f;
            if(NavMesh.SamplePosition(transform.position,out var nav,2,Filter)){agent.enabled=true;agent.Warp(nav.position);}
            lastPosition=transform.position;lastProgress=Time.time;
        }
        private void Update()
        {
            if(!controller || !character || Time.timeScale<=0)return;
            if(!PartySession.Member(character.id).Available){Stop();return;}
            if(controller.GetComponent<AdventurePlayerInput>().SlingshotActive)
            {if(flying)Fly(Time.deltaTime);else Stop();lastProgress=Time.time;return;}
            if(controller.Busy){Stop();return;}
            if(flying){Fly(Time.deltaTime);return;}
            var boss=FindAnyObjectByType<DesfiadorBoss>();
            if(boss && boss.Threatens(transform.position))
            {
                fighter.Cancel();lastProgress=Time.time;
                if(agent.enabled && agent.isOnNavMesh && boss.TryEscape(transform.position,out var escape))
                {agent.isStopped=false;agent.speed=ForwardSpeed;agent.SetDestination(escape);Animate(agent.velocity.magnitude,false);}
                return;
            }
            float separation=Vector3.Distance(transform.position,controller.transform.position);
            if((separation>25 || Time.time-lastProgress>4) && PartyController.TryPlaceNear(controller.transform.position,out var safe))
            {Teleport(safe);return;}
            if((transform.position-lastPosition).sqrMagnitude>.04f){lastPosition=transform.position;lastProgress=Time.time;}
            var victim=CombatTarget.All.Where(t=>t && t.IsAlive && t.ReceivesBasicDamage && t.Faction==CombatFaction.Enemy &&
                Vector3.Distance(t.transform.position,transform.position)<7 && Vector3.Distance(t.transform.position,controller.transform.position)<10 && (!boss || !boss.Threatens(t.transform.position)))
                .OrderBy(t=>(t.transform.position-transform.position).sqrMagnitude).FirstOrDefault();
            if(PartyController.SafeAt(transform.position))victim=null;
            Vector3 destination;
            if(victim)
            {
                destination=victim.transform.position;
                if(Vector3.Distance(transform.position,destination)<=fighter.Reach && CombatQueries.Visible(transform,victim,transform.position+Vector3.up*.9f))
                {
                    Stop();Face(destination);fighter.TryAttack(victim);lastProgress=Time.time;return;
                }
            }
            else
            {
                int index=System.Array.IndexOf(PartySession.Team,character.id);
                destination=controller.transform.TransformPoint(new Vector3(index%2==0?-2:2,0,-2.5f-index*.25f));
                if(boss && boss.Threatens(destination))
                {if(boss.TryEscape(destination,out var outside))destination=outside;else{Stop();lastProgress=Time.time;return;}}
                if(separation<4 && Vector3.Distance(transform.position,destination)<1.5f){Stop();lastProgress=Time.time;return;}
            }
            if(!agent.enabled || !agent.isOnNavMesh)
            {TryJump(destination);return;}
            if(agent.isOnOffMeshLink){TryJump(agent.currentOffMeshLinkData.endPos);return;}
            agent.isStopped=fighter.Busy;
            if(fighter.Busy)return;
            agent.speed=separation>6?ForwardSpeed:4;
            if(Time.time>=repathAt)
            {
                repathAt=Time.time+.25f;
                if(NavMesh.SamplePosition(destination,out var nav,2,Filter))agent.SetDestination(nav.position);
            }
            if(!agent.pathPending && agent.hasPath && agent.pathStatus!=NavMeshPathStatus.PathComplete)TryJump(destination);
            if(Time.time-lastProgress>1 && separation>5)TryJump(destination);
            Animate(agent.velocity.magnitude,false);
        }
        private void Stop()
        {
            if(agent && agent.enabled && agent.isOnNavMesh)agent.isStopped=true;
            Animate(0,flying);
        }
        private void Face(Vector3 position)
        {
            var delta=Vector3.ProjectOnPlane(position-transform.position,Vector3.up);
            if(delta.sqrMagnitude>.001f)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(delta),Time.deltaTime*540);
        }
        private bool TryJump(Vector3 destination)
        {
            if(fighter.Busy || !capsule || !NavMesh.SamplePosition(destination,out var nav,2,Filter))return false;
            Vector3 flat=Vector3.ProjectOnPlane(nav.position-transform.position,Vector3.up);
            if(flat.magnitude<.6f || flat.magnitude>5.2f || nav.position.y-transform.position.y>Mathf.Max(.05f,JumpHeight-.1f))return false;
            float v=JumpSpeed;bool twice=flat.magnitude>ForwardSpeed*2*JumpSpeed/Gravity*.92f;
            float duration=FlightTime(v,nav.position.y-transform.position.y,twice);
            Vector3 velocity=flat/Mathf.Max(duration,.1f);
            if(float.IsNaN(duration) || velocity.magnitude>ForwardSpeed)return false;
            // Validate the capsule envelope, not only the feet, before committing to a gap.
            for(int i=1;i<=12;i++)
            {
                float t=duration*i/12;float y=Height(v,t,twice);
                var point=transform.position+velocity*t+Vector3.up*y;
                var hits=Physics.OverlapCapsule(point+Vector3.up*.35f,point+Vector3.up*1.1f,.24f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
                if(hits.Any(c=>!c.transform.IsChildOf(transform) && !c.GetComponentInParent<PartyTarget>()))return false;
            }
            if(agent.enabled)agent.enabled=false;if(body)body.enabled=false;capsule.enabled=true;
            flying=true;doubleJump=twice;usedDouble=false;airTime=0;vertical=v;horizontal=velocity;
            fighter.Animator.SetBool("Airborne",true);fighter.Animator.CrossFadeInFixedTime("Jump",.06f);
            GetComponent<MovementAudio>()?.PlayCue(MovementCue.Jump);Face(nav.position);return true;
        }
        private float Height(float v,float t,bool twice)
        {
            if(!twice || t<=.32f)return v*t-.5f*Gravity*t*t;
            float h=v*.32f-.5f*Gravity*.32f*.32f;float second=t-.32f;return h+SecondSpeed*second-.5f*Gravity*second*second;
        }
        private float FlightTime(float v,float height,bool twice)
        {
            if(!twice)return (v+Mathf.Sqrt(v*v-2*Gravity*height))/Gravity;
            float h=v*.32f-.5f*Gravity*.32f*.32f;return .32f+(SecondSpeed+Mathf.Sqrt(SecondSpeed*SecondSpeed+2*Gravity*(h-height)))/Gravity;
        }
        private void Fly(float dt)
        {
            airTime+=dt;
            if(doubleJump && !usedDouble && airTime>=.32f)
            {
                usedDouble=true;vertical=SecondSpeed;fighter.Animator.CrossFadeInFixedTime("DoubleJump",.06f);
                GetComponent<MovementAudio>()?.PlayCue(MovementCue.DoubleJump);GetComponent<MovementAudio>()?.PlayCue(MovementCue.Dash);
            }
            float dy=vertical*dt-.5f*Gravity*dt*dt;vertical-=Gravity*dt;
            var flags=capsule.Move(horizontal*dt+Vector3.up*dy);
            if((flags&CollisionFlags.Sides)!=0)horizontal=Vector3.zero;
            if(!fighter.Busy && vertical<0)
            {
                string fall=usedDouble?"FallDoubleJump":"FallJump";
                if(!fighter.Animator.GetCurrentAnimatorStateInfo(0).IsName(fall))fighter.Animator.CrossFadeInFixedTime(fall,.06f);
            }
            if((flags&CollisionFlags.Below)!=0 && vertical<0 && NavMesh.SamplePosition(transform.position,out var nav,.8f,Filter))
            {Teleport(nav.position);return;}
            if(airTime>4 && !controller.GetComponent<AdventurePlayerInput>().SlingshotActive && PartyController.TryPlaceNear(controller.transform.position,out var safe))Teleport(safe);
        }
        private void Teleport(Vector3 point)
        {
            capsule.enabled=false;if(agent.enabled)agent.enabled=false;transform.position=point;
            agent.enabled=true;agent.Warp(point);if(body)body.enabled=true;
            flying=false;vertical=0;horizontal=Vector3.zero;lastProgress=Time.time;lastPosition=point;Animate(0,false);
            if(!fighter.Busy)fighter.Animator.CrossFadeInFixedTime("Idle",.08f);
        }
        private void Animate(float speed,bool airborne)
        {
            if(!fighter || !fighter.Animator)return;
            fighter.Animator.SetFloat("Speed",speed);fighter.Animator.SetBool("Airborne",airborne);
        }
        public MotionSnapshot CaptureMotion()=>new MotionSnapshot {position=transform.position,rotation=transform.rotation,verticalSpeed=flying?vertical:-2,airJumpAvailable=!usedDouble,airImpulse=usedDouble,impulseDirection=horizontal.normalized};
        public void RestoreMotion(MotionSnapshot motion)
        {
            if(agent.enabled)agent.enabled=false;transform.SetPositionAndRotation(motion.position,motion.rotation);
            bool supported=Physics.Raycast(motion.position+Vector3.up*.2f,Vector3.down,.3f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            if(motion.verticalSpeed>0 || !supported)
            {
                if(body)body.enabled=false;capsule.enabled=true;flying=true;airTime=0;vertical=motion.verticalSpeed;
                usedDouble=motion.airImpulse;doubleJump=false;horizontal=motion.impulseDirection*(motion.airImpulse?(impulses?impulses.playerAirSpeed:8):4);Animate(0,true);
                if(!fighter.Busy)fighter.Animator.CrossFadeInFixedTime(motion.airImpulse?"DoubleJump":"Jump",.06f);
            }
            else if(NavMesh.SamplePosition(motion.position,out var nav,1,Filter))Teleport(nav.position);
            else {flying=true;airTime=0;vertical=-2;horizontal=Vector3.zero;if(body)body.enabled=false;capsule.enabled=true;}
        }
    }
}
