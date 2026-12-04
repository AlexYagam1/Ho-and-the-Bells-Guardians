using UnityEngine;
using UnityEngine.UI;
namespace HoAndTheBells.UI
{
    public sealed class TributeEdgeFade:MaskableGraphic
    {
        public bool top;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;Color clear=color;clear.a=0;
            var bottom=top?clear:color;var upper=top?color:clear;
            vh.AddVert(new Vector3(r.xMin,r.yMin),bottom,Vector2.zero);vh.AddVert(new Vector3(r.xMax,r.yMin),bottom,Vector2.right);
            vh.AddVert(new Vector3(r.xMax,r.yMax),upper,Vector2.one);vh.AddVert(new Vector3(r.xMin,r.yMax),upper,Vector2.up);
            vh.AddTriangle(0,1,2);vh.AddTriangle(2,3,0);
        }
    }
}
