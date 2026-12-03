using System.Collections.Generic;
using System.Linq;
using HoAndTheBells.NPC;
using UnityEngine;

namespace HoAndTheBells.Player
{
    // Follow an actual skinned tip vertex, including bending controlled by both grip bones.
    public sealed class NeedleTipAnchor : MonoBehaviour
    {
        private CatAppearance appearance;
        private SkinnedMeshRenderer needle;
        private Mesh baked;
        private readonly List<Vector3> vertices=new List<Vector3>();
        private int vertex=-1;
        public void Configure(CatAppearance value)
        {
            if(appearance)appearance.VisualChanged-=Invalidate;
            appearance=value;if(appearance)appearance.VisualChanged+=Invalidate;Invalidate();
            if(!baked)baked=new Mesh {name="Amostra da ponta da agulha"};
        }
        private void Invalidate(){needle=null;vertex=-1;}
        public bool TryGet(out Vector3 point)
        {
            point=default;if(!appearance || !appearance.needle)return false;
            if(!needle)needle=appearance.GetComponentsInChildren<SkinnedMeshRenderer>().FirstOrDefault(r=>r.name=="Agulha");
            if(!needle)return false;
            needle.BakeMesh(baked);baked.GetVertices(vertices);if(vertices.Count==0)return false;
            if(vertex<0)
            {
                var upper=needle.bones.First(b=>b.name=="Agulha_Grip.R");var lower=needle.bones.First(b=>b.name=="Agulha_Grip.L");
                var axis=(upper.position-lower.position).normalized;float maximum=float.NegativeInfinity;
                for(int i=0;i<vertices.Count;i++){float d=Vector3.Dot(needle.transform.TransformPoint(vertices[i]),axis);if(d>maximum){maximum=d;vertex=i;}}
            }
            point=needle.transform.TransformPoint(vertices[vertex]);return true;
        }
        private void OnDestroy(){if(appearance)appearance.VisualChanged-=Invalidate;if(baked)Destroy(baked);}
    }
}
