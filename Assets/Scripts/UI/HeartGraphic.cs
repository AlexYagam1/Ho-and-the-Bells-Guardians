using UnityEngine;
using UnityEngine.UI;

namespace HoAndTheBells.UI
{
    // Two independently animated halves share a sampled heart outline; no texture import is needed.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class HeartGraphic : MaskableGraphic
    {
        [SerializeField] private bool rightHalf;
        [SerializeField, Min(0)] private float outlineWidth = 2f;
        [SerializeField] private Color outlineColor = Color.black;
        public bool RightHalf { get => rightHalf; set { rightHalf = value; SetVerticesDirty(); } }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var rect = rectTransform.rect;
            const int steps = 24;
            // A triangle fan per half keeps the dividing seam vertical, including the top notch.
            Vector2 center = new Vector2(0, -.13f);
            for (int i = 0; i < steps; i++)
            {
                float a = i * Mathf.PI / steps, b = (i + 1) * Mathf.PI / steps;
                Add(vh, center, rect); Add(vh, Point(a), rect); Add(vh, Point(b), rect);
                int start = i * 3;
                vh.AddTriangle(start, start + 1, start + 2);
            }
            DrawOutline(vh, rect, steps);
        }
        private void DrawOutline(VertexHelper vh, Rect rect, int steps)
        {
            if (outlineWidth <= 0) return;
            var border = outlineColor;
            border.a *= color.a;
            for (int i = 0; i < steps; i++)
            {
                var from = Position(Point(i * Mathf.PI / steps), rect);
                var to = Position(Point((i + 1) * Mathf.PI / steps), rect);
                var fromOffset = OutlineOffset(i, rect, steps);
                var toOffset = OutlineOffset(i + 1, rect, steps);
                int start = vh.currentVertCount;
                vh.AddVert(from - fromOffset, border, Vector2.zero);
                vh.AddVert(from + fromOffset, border, Vector2.zero);
                vh.AddVert(to + toOffset, border, Vector2.zero);
                vh.AddVert(to - toOffset, border, Vector2.zero);
                vh.AddTriangle(start, start + 1, start + 2);
                vh.AddTriangle(start, start + 2, start + 3);
            }
        }
        private Vector2 OutlineOffset(int index, Rect rect, int steps)
        {
            var point = Position(Point(index * Mathf.PI / steps), rect);
            var previous = Position(Point(Mathf.Max(0, index - 1) * Mathf.PI / steps), rect);
            var next = Position(Point(Mathf.Min(steps, index + 1) * Mathf.PI / steps), rect);
            var incoming = index == 0 ? (next - point).normalized : (point - previous).normalized;
            var outgoing = index == steps ? incoming : (next - point).normalized;
            var normal = new Vector2(-incoming.y, incoming.x);
            var miter = (normal + new Vector2(-outgoing.y, outgoing.x)).normalized;
            // Join the sampled contour without a line down the intact heart's center seam.
            return miter * (outlineWidth * .5f / Mathf.Max(.25f, Vector2.Dot(miter, normal)));
        }
        private static Vector2 Position(Vector2 point, Rect rect) =>
            rect.center + Vector2.Scale(point, rect.size);
        private Vector2 Point(float t)
        {
            float s = Mathf.Sin(t);
            float x = 16 * s * s * s / 34;
            float y = (13 * Mathf.Cos(t) - 5 * Mathf.Cos(2 * t) - 2 * Mathf.Cos(3 * t) - Mathf.Cos(4 * t) + 2) / 34;
            return new Vector2(rightHalf ? x : -x, y);
        }
        private void Add(VertexHelper vh, Vector2 point, Rect rect) =>
            vh.AddVert(new Vector3(rect.center.x + point.x * rect.width, rect.center.y + point.y * rect.height), color, Vector2.zero);
    }
}
