using System;
using UnityEngine;

namespace HoAndTheBells.Combat
{
    public static class CombatQueries
    {
        public static CombatTarget First(Ray ray,float range,float radius,Transform owner,CombatFaction faction,bool enemiesOnly=false)
        {
            var hits=radius>0?Physics.SphereCastAll(ray,radius,range,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore):
                Physics.RaycastAll(ray,range,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));
            foreach(var hit in hits)
            {
                if(owner && hit.transform.IsChildOf(owner))continue;
                var target=hit.collider.GetComponentInParent<CombatTarget>();
                if(target && target.Faction==faction)continue;
                if(!target || !target.IsAlive)return null;
                if(enemiesOnly && target.Faction!=CombatFaction.Enemy && (!target.CanBePulled || !target.AcceptsPullHit(hit.collider)))return null;
                return target;
            }
            return null;
        }
        public static bool Visible(Transform owner,CombatTarget target,Vector3 origin)
        {
            if(!target)return false;
            var delta=target.AimPoint-origin;
            foreach(var hit in Physics.RaycastAll(origin,delta.normalized,delta.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            {
                if(owner && hit.transform.IsChildOf(owner))continue;
                var other=hit.collider.GetComponentInParent<CombatTarget>();
                if(other==target || other && other.Faction==CombatFaction.Party)continue;
                return false;
            }
            return true;
        }
    }
}
