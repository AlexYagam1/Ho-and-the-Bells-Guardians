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
        protected override void OnEnable() { base.OnEnable(); GamePreferences.Changed+=ApplyPreferences; ApplyPreferences(); }
        protected override void OnDisable() { GamePreferences.Changed-=ApplyPreferences; base.OnDisable(); }
        private void ApplyPreferences() { color=GamePreferences.Crosshair; SetVerticesDirty(); }
        public void SetAppearance(bool visible, Color tint, float size)
        {
            showCrosshair = visible; color = tint; diameter = Mathf.Max(1, size);
            SetVerticesDirty();
        }
        private void Update()
        {
            canvasRenderer.cull = !showCrosshair || input == null || !input.HasControl || Time.timeScale <= 0 ||
                (dialogue != null && dialogue.VisualVisible) || (recovery != null && recovery.Active);
            if (rectTransform.sizeDelta != Vector2.one * diameter)
                rectTransform.sizeDelta = Vector2.one * diameter;
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var rect = rectTransform.rect;
            vh.AddVert(rect.center, color, Vector2.zero);
            const int segments = 24;
            for (int i = 0; i <= segments; i++)
            {
                float angle = i * 2 * Mathf.PI / segments;
                vh.AddVert(rect.center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * rect.width * .5f, color, Vector2.zero);
                if (i > 0) vh.AddTriangle(0, i, i + 1);
            }
        }
    }
}
