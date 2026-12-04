using HoAndTheBells.Player;
using HoAndTheBells.NPC;
using UnityEngine;
using UnityEngine.UI;

namespace HoAndTheBells.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PlayerCrosshair : MaskableGraphic
    {
        [SerializeField] private AdventurePlayerInput input;
        [SerializeField] private DialogueCameraRig dialogue;
        [SerializeField] private VoidCameraRig recovery;
        [SerializeField] private bool showCrosshair = true;
        [SerializeField, Min(1)] private float diameter = 5;
        private CanvasGroup visibility;
        public bool Visible {get;private set;}
        protected override void OnEnable() { base.OnEnable();visibility=GetComponent<CanvasGroup>();if(!visibility)visibility=gameObject.AddComponent<CanvasGroup>();visibility.blocksRaycasts=false; GamePreferences.Changed+=ApplyPreferences; ApplyPreferences(); }
        protected override void OnDisable() { GamePreferences.Changed-=ApplyPreferences; base.OnDisable(); }
        private void ApplyPreferences() { color=GamePreferences.Crosshair; SetVerticesDirty(); }
        public void SetAppearance(bool visible, Color tint, float size)
        {
            showCrosshair = visible; color = tint; diameter = Mathf.Max(1, size);
            SetVerticesDirty();
        }
        private void LateUpdate()
        {
            Visible = !(!showCrosshair || input == null || !input.HasControl || Time.timeScale <= 0 ||
                (dialogue != null && dialogue.VisualVisible) || (recovery != null && recovery.Active));
            visibility.alpha=Visible?1:0;canvasRenderer.cull=false;
            if (rectTransform.sizeDelta != Vector2.one * (diameter+3))
                rectTransform.sizeDelta = Vector2.one * (diameter+3);
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var rect = rectTransform.rect;
            DrawDisc(vh,rect.center,diameter*.5f+1.4f,new Color(0,0,0,.85f));
            DrawDisc(vh,rect.center,diameter*.5f,color);
        }
        private void DrawDisc(VertexHelper vh,Vector2 center,float radius,Color tint)
        {
            int start=vh.currentVertCount;
            vh.AddVert(center, tint, Vector2.zero);
            const int segments = 24;
            for (int i = 0; i <= segments; i++)
            {
                float angle = i * 2 * Mathf.PI / segments;
                vh.AddVert(center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius, tint, Vector2.zero);
                if (i > 0) vh.AddTriangle(start, start+i, start+i+1);
            }
        }
    }
}
