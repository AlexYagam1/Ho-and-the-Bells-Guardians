using UnityEngine;
using UnityEngine.UI;
namespace HoAndTheBells.UI
{
    // Conform ink to the authored folds instead of hiding the paper beneath a flat panel.
    public sealed class BookInkSurface : BaseMeshEffect
    {
        public MeshCollider surface;
        public override void ModifyMesh(VertexHelper vertices)
        {
            if(!IsActive() || !surface)return;
            var vertex=new UIVertex();
            for(int i=0;i<vertices.currentVertCount;i++)
            {
                vertices.PopulateUIVertex(ref vertex,i);var world=transform.TransformPoint(vertex.position);
                if(surface.Raycast(new Ray(world+Vector3.up*5,Vector3.down),out var hit,10))
                    vertex.position=transform.InverseTransformPoint(hit.point+Vector3.up*.012f);
                vertices.SetUIVertex(vertex,i);
            }
        }
    }
}
