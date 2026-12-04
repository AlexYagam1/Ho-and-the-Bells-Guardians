using System;
using System.Linq;
using HoAndTheBells.NPC;
using UnityEngine;

namespace HoAndTheBells.Combat
{
    public sealed class CatFighter : MonoBehaviour
    {
        public CombatSettings settings;
        public CatAppearance appearance;
        public CombatFaction faction=CombatFaction.Party;
        public float damageOverride=-1,reachOverride=-1,minimumInterval;
        public AudioSource voice;
        public Animator Animator=>appearance?appearance.GetComponent<Animator>():null;
        private void Awake(){if(!GetComponent<CatCombatJuice>())gameObject.AddComponent<CatCombatJuice>();}
        public Vector3 AttackDirection=>useRay?attackRay.direction:transform.forward;
        public bool IsNeedle=>appearance && appearance.needle;
        public bool Busy {get;private set;}
        public float Damage=>damageOverride>=0?damageOverride:IsNeedle?settings.needleDamage:settings.bagDamage;
        public float Reach=>reachOverride>=0?reachOverride:IsNeedle?settings.needleReach:settings.bagReach;
        public float Progress=>Busy?Mathf.Clamp01(elapsed/duration):0;
        public int AttacksStarted {get;private set;}
        public int HitsLanded {get;private set;}
        public event Action AttackStarted;
        public event Action<CombatTarget> HitLanded;
        private static int serial;
        private int attackId;
        private float elapsed,duration,nextAttack;
        private bool impacted,useRay;
        private Ray attackRay;
        private Vector3 rayOriginOffset;
        private CombatTarget target;

        public bool TryAttack(CombatTarget victim=null)
        {
            if(victim && (victim.Faction==faction || !victim.IsAlive || Vector3.Distance(transform.position,victim.transform.position)>Reach+.2f))return false;
            if(!Begin())return false;target=victim;useRay=false;return true;
        }
        public bool TryAttack(Ray ray)
        {if(!Begin())return false;target=null;attackRay=ray;rayOriginOffset=ray.origin-transform.position;useRay=true;return true;}
        private bool Begin()
        {
            if(!settings || !Animator || Busy || Time.time<nextAttack || Time.timeScale<=0)return false;
            var self=GetComponent<CombatTarget>();if(self && !self.IsAlive)return false;
            if(!Animator.HasState(0,UnityEngine.Animator.StringToHash("Hit")))return false;
            var clip=Animator.runtimeAnimatorController.animationClips.FirstOrDefault(c=>c.name=="Hit");
            duration=clip?Mathf.Max(.1f,clip.length):.95f;
            elapsed=0;impacted=false;Busy=true;attackId=++serial;AttacksStarted++;
            nextAttack=Time.time+Mathf.Max(duration,minimumInterval);
            Animator.speed=1;Animator.CrossFadeInFixedTime("Hit",.06f);
            Sound(settings.attackClip,.65f);AttackStarted?.Invoke();return true;
        }
        private void Update()=>Simulate(Time.deltaTime);
        public void Simulate(float deltaTime)
        {
            if(!Busy || Time.timeScale<=0 || deltaTime<=0)return;
            elapsed+=deltaTime;
            if(!impacted && elapsed>=duration*settings.hitMoment){impacted=true;ResolveHit();}
            if(elapsed>=duration)Finish();
        }
        private void ResolveHit()
        {
            CombatTarget victim=null;
            if(useRay)
            {
                // Keep the clicked direction, but move the origin with the actor during the wind-up.
                var ray=new Ray(transform.position+rayOriginOffset,attackRay.direction);
                victim=CombatQueries.First(ray,Reach,.22f,transform,faction);
            }
            else if(target && target.IsAlive && Vector3.Distance(transform.position,target.transform.position)<=Reach+.2f &&
                Vector3.Dot(transform.forward,Vector3.ProjectOnPlane(target.transform.position-transform.position,Vector3.up).normalized)>.3f &&
                CombatQueries.Visible(transform,target,transform.position+Vector3.up*.9f))victim=target;
            if(!victim || victim.Faction==faction)return;
            if(victim.ReceiveHit(new AttackImpact(attackId,Damage,transform,victim.AimPoint)))
            {HitsLanded++;Sound(settings.impactClip,.7f);HitLanded?.Invoke(victim);}
        }
        private void Finish()
        {
            Busy=false;
            if(!Animator || !Animator.isActiveAndEnabled)return;
            if(Animator.GetCurrentAnimatorStateInfo(0).IsName("Hit") || Animator.IsInTransition(0) && Animator.GetNextAnimatorStateInfo(0).IsName("Hit"))
                Animator.CrossFadeInFixedTime(Animator.GetBool("Airborne")?"FallJump":Animator.GetFloat("Speed")>1.7f?"Run":Animator.GetFloat("Speed")>.1f?"Walk":"Idle",.1f);
        }
        public void Cancel(){if(Busy)Finish();target=null;impacted=true;}
        public void Sound(AudioClip clip,float gain)
        {
            if(!clip || !voice)return;
            voice.outputAudioMixerGroup=settings.audioOutput;voice.PlayOneShot(clip,gain);
        }
        private void OnDisable()=>Cancel();
    }
}
