using HoAndTheBells.Party;
using UnityEngine;
namespace HoAndTheBells.Combat
{
    public sealed class DarkYarnProjectile : MonoBehaviour
    {
        private Transform source;
        private Vector3 velocity;
        private float age;
        private int id;
        public static void Fire(CombatTarget owner,Vector3 position,Vector3 direction,Material material)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Sphere);go.name="Novelo Obscurus";Destroy(go.GetComponent<Collider>());
            go.transform.position=position;go.transform.localScale=Vector3.one*.24f;
            if(material)go.GetComponent<Renderer>().sharedMaterial=material;
            var p=go.AddComponent<DarkYarnProjectile>();p.source=owner.transform;p.velocity=direction*10;p.id=go.GetEntityId().GetHashCode();
            var trail=go.AddComponent<TrailRenderer>();trail.time=.18f;trail.startWidth=.15f;trail.endWidth=0;trail.sharedMaterial=material;
        }
        private void Update()
        {
            if(Time.timeScale<=0 || HoAndTheBells.World.CampaignScene.Instance?.Sequencing==true)return;age+=Time.deltaTime;if(age>4 || !source){Destroy(gameObject);return;}
            var delta=velocity*Time.deltaTime;
            var hits=Physics.SphereCastAll(transform.position,.12f,delta.normalized,delta.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));
            foreach(var hit in hits)
            {
                if(hit.transform.IsChildOf(source) || hit.transform.IsChildOf(transform))continue;
                var target=hit.collider.GetComponentInParent<CombatTarget>();
                if(target && target.Faction==CombatFaction.Enemy)continue;
                if(target && target.Faction==CombatFaction.Party && !PartyController.SafeAt(target.transform.position))target.ReceiveHit(new AttackImpact(id,1,source,hit.point));
                Destroy(gameObject);return;
            }
            transform.position+=delta;transform.Rotate(120*Time.deltaTime,80*Time.deltaTime,0);
        }
    }
}
