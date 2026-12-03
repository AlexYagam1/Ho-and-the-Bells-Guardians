using UnityEngine;

namespace HoAndTheBells.NPC
{
    [DefaultExecutionOrder(-60)]
    public sealed class ShowcaseCameraFollow : MonoBehaviour
    {
        public Transform target;
        public bool overview;
        private Vector3 velocity,widePosition;
        private Quaternion wideRotation;
        private readonly RaycastHit[] hits=new RaycastHit[16];
        private void Awake(){widePosition=transform.position;wideRotation=transform.rotation;}
        private void LateUpdate()
        {
            if(!target)return;
            if(overview)
            {transform.position=Vector3.SmoothDamp(transform.position,widePosition,ref velocity,.3f,100,Time.unscaledDeltaTime);transform.rotation=Quaternion.Slerp(transform.rotation,wideRotation,1-Mathf.Exp(-8*Time.unscaledDeltaTime));return;}
            Vector3 focus=target.position+Vector3.up*.9f,desired=focus+new Vector3(3,3,-7);
            Vector3 ray=desired-focus;float distance=ray.magnitude;
            int count=Physics.SphereCastNonAlloc(focus,.15f,ray.normalized,hits,distance,~0,QueryTriggerInteraction.Ignore);
            for(int i=0;i<count;i++)
                if(!hits[i].collider.transform.IsChildOf(target) && hits[i].collider.GetComponent<Renderer>())distance=Mathf.Min(distance,Mathf.Max(1.8f,hits[i].distance-.2f));
            desired=focus+ray.normalized*distance;
            transform.position=Vector3.SmoothDamp(transform.position,desired,ref velocity,.2f,100,Time.unscaledDeltaTime);
            transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(focus-transform.position),1-Mathf.Exp(-12*Time.unscaledDeltaTime));
        }
    }
}
