using UnityEngine;
using UnityEngine.UI;

namespace HoAndTheBells.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class HueStripGraphic : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;
            for(int i=0;i<6;i++)
            {
                int n=vh.currentVertCount;float a=i/6f,b=(i+1)/6f;
                vh.AddVert(new Vector2(r.xMin+r.width*a,r.yMin),Color.HSVToRGB(a,1,1),Vector2.zero);
                vh.AddVert(new Vector2(r.xMin+r.width*b,r.yMin),Color.HSVToRGB(b,1,1),Vector2.zero);
                vh.AddVert(new Vector2(r.xMin+r.width*b,r.yMax),Color.HSVToRGB(b,1,1),Vector2.zero);
                vh.AddVert(new Vector2(r.xMin+r.width*a,r.yMax),Color.HSVToRGB(a,1,1),Vector2.zero);
                vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
            }
        }
    }
}
