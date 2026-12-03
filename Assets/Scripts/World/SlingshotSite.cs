using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HoAndTheBells.World
{
    [DefaultExecutionOrder(1200)]
    public sealed class SlingshotSite : MonoBehaviour
    {
        public static readonly HashSet<SlingshotSite> All=new HashSet<SlingshotSite>();
        public SlingshotSettings settings;
        public MeshFilter rope;
        public Transform approach,launch,interaction;
        public HoAndTheBells.Player.PlayerSlingshotController User {get;private set;}
        public Vector3 RopeCenter {get;private set;}
        public Vector3 AttachmentPoint=>rope.transform.TransformPoint(middleIndices.Aggregate(Vector3.zero,(sum,i)=>sum+deformed[i])/middleIndices.Length);
        private int[] middleIndices;
        private Mesh mesh;
        private Vector3[] rest,deformed;
        private float halfWidth,returnWeight;
        private Vector3 lastOffset;
        private void Awake()
        {
            mesh=Instantiate(rope.sharedMesh);mesh.name="Corda deformável do estilingue";mesh.MarkDynamic();rope.sharedMesh=mesh;
            rest=mesh.vertices;deformed=new Vector3[rest.Length];
            float center=(rest.Min(v=>v.x)+rest.Max(v=>v.x))*.5f;halfWidth=(rest.Max(v=>v.x)-rest.Min(v=>v.x))*.5f;
            var middle=rest.Where(v=>Mathf.Abs(v.x-center)<halfWidth*.08f).ToArray();
            RopeCenter=middle.Length>0?middle.Aggregate(Vector3.zero,(sum,v)=>sum+v)/middle.Length:mesh.bounds.center;
            middleIndices=Enumerable.Range(0,rest.Length).Where(i=>Mathf.Abs(rest[i].x-center)<halfWidth*.08f).ToArray();
        }
        private void OnEnable()=>All.Add(this);
        private void OnDisable(){All.Remove(this);if(User)User.Abort();}
        public void Attach(HoAndTheBells.Player.PlayerSlingshotController user){User=user;returnWeight=1;}
        public void Release(){User=null;returnWeight=1;}
        private void LateUpdate()
        {
            if(!mesh)return;
            if(User && User.TryGetNeedleTip(out var tip)){lastOffset=rope.transform.InverseTransformPoint(tip)-RopeCenter;returnWeight=1;}
            else returnWeight=Mathf.MoveTowards(returnWeight,0,Time.deltaTime*5);
            var offset=lastOffset*Mathf.SmoothStep(0,1,returnWeight);
            for(int i=0;i<rest.Length;i++)
            {
                float weight=Mathf.Pow(Mathf.Clamp01((1-Mathf.Abs(rest[i].x-RopeCenter.x)/halfWidth)/.92f),1.5f);
                deformed[i]=rest[i]+offset*weight;
            }
            mesh.vertices=deformed;mesh.RecalculateBounds();mesh.RecalculateNormals();
        }
        private void OnDestroy(){All.Remove(this);if(mesh)Destroy(mesh);}
    }
}
