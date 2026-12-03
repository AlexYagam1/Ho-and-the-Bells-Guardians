using Unity.Cinemachine;
using HoAndTheBells.World;
using UnityEngine;

namespace HoAndTheBells.Player
{
    [DefaultExecutionOrder(1100)]
    public sealed class SlingshotCameraRig : MonoBehaviour
    {
        public bool Active {get;private set;}
        private CinemachineCamera camera;
        private CinemachineBrain brain;
        private CinemachineBlendDefinition previous;
        private SlingshotSite site;
        private bool flying;
        private Vector3 velocity;
        private void Awake()
        {
            brain=Camera.main.GetComponent<CinemachineBrain>();
            var node=new GameObject("Slingshot Cinemachine");node.transform.SetParent(transform,false);
            camera=node.AddComponent<CinemachineCamera>();camera.Lens.NearClipPlane=.08f;camera.Lens.FarClipPlane=400;
            camera.Priority=160;camera.enabled=false;
        }
        public void Begin(SlingshotSite target)
        {
            site=target;flying=false;Active=true;velocity=Vector3.zero;previous=brain.DefaultBlend;
            brain.DefaultBlend=new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut,.35f);
            Position(true);camera.enabled=true;
        }
        public void Fly(){flying=true;velocity=Vector3.zero;}
        public void Exit(){if(camera)camera.enabled=false;}
        public void Finish()
        {
            if(!Active)return;Exit();Active=false;
            if(brain)brain.DefaultBlend=previous;
        }
        private void LateUpdate(){if(Active && site && camera.enabled && Time.timeScale>0)Position(false);}
        private void Position(bool immediate)
        {
            var focus=flying?transform.position+Vector3.up*.85f+site.transform.forward*1.5f:
                site.launch.position+site.transform.forward*(site.settings.maxRange*.4f)+Vector3.up*.5f;
            var desired=flying?transform.position+Vector3.up*3-site.transform.forward*6:
                site.launch.position+Vector3.up*16-site.transform.forward*12;
            var pivot=transform.position+Vector3.up;
            var ray=desired-pivot;float distance=ray.magnitude;
            foreach(var hit in Physics.SphereCastAll(pivot,.18f,ray.normalized,distance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                if(!SlingshotTrajectory.Ignore(hit.collider,transform))distance=Mathf.Min(distance,Mathf.Max(.4f,hit.distance-.15f));
            desired=pivot+ray.normalized*distance;
            camera.transform.position=immediate?desired:Vector3.SmoothDamp(camera.transform.position,desired,ref velocity,.16f,Mathf.Infinity,Time.deltaTime);
            camera.transform.LookAt(focus);camera.PreviousStateIsValid=false;
            float fov=60;
            if(!flying)
            {
                float tangent=0;float aspect=(float)Screen.width/Mathf.Max(1,Screen.height);
                void Include(Vector3 point)
                {
                    var p=camera.transform.InverseTransformPoint(point);if(p.z<=.1f)return;
                    tangent=Mathf.Max(tangent,Mathf.Abs(p.y)/p.z,Mathf.Abs(p.x)/p.z/aspect);
                }
                Include(transform.position);Include(transform.position+Vector3.up*1.8f);
                for(int i=0;i<=12;i++)
                {
                    var direction=Quaternion.AngleAxis(Mathf.Lerp(-site.settings.coneAngle/2,site.settings.coneAngle/2,i/12f),Vector3.up)*site.transform.forward;
                    Include(site.launch.position+direction*site.settings.maxRange);
                }
                Include(site.launch.position+site.transform.forward*20+Vector3.up*8);
                fov=Mathf.Clamp(2*Mathf.Atan(tangent*1.1f)*Mathf.Rad2Deg,50,85);
            }
            camera.Lens.FieldOfView=immediate?fov:Mathf.Lerp(camera.Lens.FieldOfView,fov,1-Mathf.Exp(-8*Time.deltaTime));
        }
        private void OnDisable()=>Finish();
    }
}
