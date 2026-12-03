using UnityEngine;

namespace HoAndTheBells.Player
{
    public static class AimQuery
    {
        private static readonly RaycastHit[] Hits=new RaycastHit[96];
        public static Component Interaction(Camera camera,float distance,Transform owner)
        {
            if(!camera)return null;
            var ray=camera.ViewportPointToRay(new Vector3(.5f,.5f));
            int count=Physics.RaycastNonAlloc(ray,Hits,distance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide);
            float nearest=float.PositiveInfinity;Component target=null;
            for(int i=0;i<count;i++)
            {
                var hit=Hits[i];if(!hit.collider || hit.transform.IsChildOf(owner) || hit.distance>=nearest)continue;
                var surface=hit.collider.GetComponent<AimInteractionSurface>();
                if(hit.collider.isTrigger && !surface)continue;
                nearest=hit.distance;target=surface?surface.target:null;
            }
            return target;
        }
        public static bool IsAimedAt(Component target,float distance,Transform owner)=>target && Interaction(Camera.main,distance,owner)==target;
    }
}
