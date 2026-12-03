using HoAndTheBells.Combat;
using HoAndTheBells.Party;
using HoAndTheBells.Player;
using UnityEngine;

namespace HoAndTheBells.World
{
    public struct SlingshotArc
    {
        public Vector3 origin,velocity,landing;
        public float gravity,duration;
        public Vector3 Point(float t)=>origin+velocity*t-Vector3.up*(.5f*gravity*t*t);
        public Vector3 Velocity(float t)=>velocity-Vector3.up*(gravity*t);
    }
    public static class SlingshotTrajectory
    {
        public static bool Ignore(Collider collider,Transform owner)=>!collider || collider.isTrigger ||
            collider.transform.IsChildOf(owner) || collider.GetComponentInParent<PartyTarget>();
        public static bool Ground(Vector3 origin,float distance,Transform owner,out RaycastHit floor)
        {
            floor=default;float nearest=float.PositiveInfinity;
            foreach(var hit in Physics.RaycastAll(origin,Vector3.down,distance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            {
                if(Ignore(hit.collider,owner) || hit.collider.GetComponentInParent<CombatTarget>() || hit.distance>=nearest)continue;
                floor=hit;nearest=hit.distance;
            }
            return nearest<float.PositiveInfinity;
        }
        public static bool ClearAt(Vector3 root,CharacterController capsule)
        {
            Ends(root,capsule,out var bottom,out var top);
            foreach(var hit in Physics.OverlapCapsule(bottom,top,capsule.radius,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                if(!Ignore(hit,capsule.transform))return false;
            return true;
        }
        private static void Ends(Vector3 root,CharacterController capsule,out Vector3 bottom,out Vector3 top)
        {
            var center=root+capsule.center;
            bottom=center+Vector3.down*(capsule.height*.5f-capsule.radius)+Vector3.up*.04f;
            top=center+Vector3.up*(capsule.height*.5f-capsule.radius);
        }
        public static bool ClearSegment(Vector3 start,Vector3 end,CharacterController capsule)
        {
            var delta=end-start;if(delta.sqrMagnitude<.000001f)return true;
            Ends(start,capsule,out var bottom,out var top);
            foreach(var hit in Physics.CapsuleCastAll(bottom,top,capsule.radius*.98f,delta.normalized,delta.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                if(!Ignore(hit.collider,capsule.transform))return false;
            return true;
        }
        public static bool InSector(SlingshotSite site,Vector3 point)
        {
            var delta=Vector3.ProjectOnPlane(point-site.launch.position,Vector3.up);var settings=site.settings;
            return delta.magnitude>=settings.minRange-.01f && delta.magnitude<=settings.maxRange+.01f &&
                Vector3.Angle(site.transform.forward,delta)<=settings.coneAngle*.5f+.01f;
        }
        public static bool SafeLanding(Vector3 point,CharacterController capsule,out Vector3 root)
        {
            root=point;
            if(!Ground(point+Vector3.up*.6f,1.2f,capsule.transform,out var center) || center.rigidbody || Vector3.Angle(center.normal,Vector3.up)>capsule.slopeLimit)return false;
            var island=capsule.GetComponent<PlayerSafeGround>()?.Island;
            if(!island || !island.Supports(center.collider))return false;
            root=center.point-Vector3.up*(capsule.center.y-capsule.height*.5f)+Vector3.up*.025f;
            if(!ClearAt(root,capsule))return false;
            for(int i=0;i<8;i++)
            {
                float angle=i*Mathf.PI/4;var offset=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*(capsule.radius+.45f);
                if(!Ground(center.point+offset+Vector3.up*.6f,1.2f,capsule.transform,out var support) || support.rigidbody ||
                    !island.Supports(support.collider) || Vector3.Angle(support.normal,Vector3.up)>capsule.slopeLimit || Mathf.Abs(support.point.y-center.point.y)>.18f)return false;
            }
            return true;
        }
        public static SlingshotArc Calculate(Vector3 origin,Vector3 landing,float gravity,SlingshotSettings settings)
        {
            float distance=Vector3.ProjectOnPlane(landing-origin,Vector3.up).magnitude;
            float apex=Mathf.Max(origin.y,landing.y)+Mathf.Max(settings.minimumApex,distance*settings.apexPerMetre);
            float up=Mathf.Sqrt(2*gravity*(apex-origin.y));
            float time=(up+Mathf.Sqrt(up*up-2*gravity*(landing.y-origin.y)))/gravity;
            var velocity=Vector3.ProjectOnPlane(landing-origin,Vector3.up)/time+Vector3.up*up;
            return new SlingshotArc {origin=origin,landing=landing,velocity=velocity,gravity=gravity,duration=time};
        }
        public static bool TryPlan(SlingshotSite site,CharacterController capsule,Vector3 point,float gravity,out SlingshotArc arc,out string reason)
        {
            arc=default;reason="Escolha um ponto dentro do setor de "+site.settings.minRange.ToString("0")+"–"+site.settings.maxRange.ToString("0")+" m";
            if(!InSector(site,point))return false;
            reason="Escolha chão firme, livre e longe das bordas";
            if(!SafeLanding(point,capsule,out var landing))return false;
            arc=Calculate(capsule.transform.position,landing,gravity,site.settings);reason="Trajetória bloqueada";
            int steps=Mathf.Max(48,Mathf.CeilToInt((arc.velocity.magnitude*arc.duration+.5f*gravity*arc.duration*arc.duration)/.3f));
            Vector3 previous=arc.origin;
            for(int i=1;i<=steps;i++){var next=arc.Point(arc.duration*i/steps);if(!ClearSegment(previous,next,capsule))return false;previous=next;}
            reason="Clique para se lançar · Esc ou botão direito para cancelar";return true;
        }
    }
}
