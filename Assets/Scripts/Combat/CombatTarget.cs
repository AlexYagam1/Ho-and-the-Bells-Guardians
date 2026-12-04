using System.Collections.Generic;
using UnityEngine;

namespace HoAndTheBells.Combat
{
    public enum CombatFaction { Party, Enemy, Neutral }
    public readonly struct AttackImpact
    {
        public readonly int id;
        public readonly float damage;
        public readonly Transform source;
        public readonly Vector3 point;
        public AttackImpact(int id,float damage,Transform source,Vector3 point)
        {this.id=id;this.damage=damage;this.source=source;this.point=point;}
    }
    public abstract class CombatTarget : MonoBehaviour
    {
        public static readonly HashSet<CombatTarget> All=new HashSet<CombatTarget>();
        public abstract CombatFaction Faction {get;}
        public abstract bool IsAlive {get;}
        public virtual Vector3 AimPoint=>transform.position+Vector3.up*.8f;
        public virtual bool ReceivesBasicDamage=>true;
        public abstract bool ReceiveHit(AttackImpact impact);
        public virtual bool CanBePulled=>false;
        public virtual bool CanStartPull(Transform source)=>CanBePulled;
        public virtual bool AcceptsPullHit(Collider hit)=>CanBePulled;
        public virtual void BeginPull() { }
        public virtual void PullTowards(Vector3 destination,float dt) { }
        public virtual void EndPull() { }
        protected virtual void OnEnable()=>All.Add(this);
        protected virtual void OnDisable()=>All.Remove(this);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistry()=>All.Clear();
    }
}
