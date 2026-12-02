using UnityEngine;

namespace HoAndTheBells.UI
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class HudSafeArea : MonoBehaviour
    {
        private Rect lastRect;
        private Vector2 lastSize;
        private void Update()
        {
            var size = new Vector2(Screen.width, Screen.height);
            var safe = Screen.safeArea;
            if (size == lastSize && safe == lastRect) return;
            lastSize = size; lastRect = safe;
            var rect = (RectTransform)transform;
            rect.anchorMin = safe.position / size;
            rect.anchorMax = (safe.position + safe.size) / size;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
