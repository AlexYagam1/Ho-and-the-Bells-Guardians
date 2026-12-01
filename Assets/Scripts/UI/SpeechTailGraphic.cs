using UnityEngine;
using UnityEngine.UI;

namespace HoAndTheBells.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SpeechTailGraphic : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            vh.AddVert(new Vector3(r.xMin, r.yMax), color, Vector2.zero);
            vh.AddVert(new Vector3(r.xMax, r.yMax), color, Vector2.zero);
            vh.AddVert(new Vector3(r.center.x, r.yMin), color, Vector2.zero);
            vh.AddTriangle(0, 1, 2);
        }
    }
}
