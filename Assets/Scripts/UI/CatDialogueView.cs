using System.Collections.Generic;
using HoAndTheBells.NPC;
using UnityEngine;
using UnityEngine.UI;

namespace HoAndTheBells.UI
{
    public sealed class CatDialogueView : MonoBehaviour
    {
        private class Tag { public RectTransform rect; public CanvasGroup group; public Text label; }
        private readonly Dictionary<CatDialogueActor, Tag> tags = new Dictionary<CatDialogueActor, Tag>();
        private RectTransform root, bubble, speakerBox;
        private Text speech, hint, speakerName;
        private Button skip;
        private Font font;
        private readonly Color background = new Color32(39, 39, 39, 240);
        public bool BubbleVisible => bubble != null && bubble.gameObject.activeSelf;
        public string CurrentText => speech != null ? speech.text : "";
        public Button SkipButton => skip;

        public void Initialize(UnityEngine.Events.UnityAction onSkip)
        {
            if (root != null) return;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            root = GetComponent<RectTransform>();
            foreach (var actor in FindObjectsByType<CatDialogueActor>(FindObjectsInactive.Include)) Register(actor);
            speakerBox = Box("Current Speaker", root, new Vector2(420, 58));
            speakerBox.anchorMin = speakerBox.anchorMax = Vector2.up;
            speakerBox.pivot = Vector2.up;
            speakerBox.anchoredPosition = new Vector2(24, -24);
            speakerBox.GetComponent<Image>().raycastTarget = false;
            speakerName = Text("Speaker Name", speakerBox, "", 28);
            speakerName.alignment = TextAnchor.MiddleLeft;
            speakerName.rectTransform.offsetMin = new Vector2(18, 10);
            speakerName.rectTransform.offsetMax = new Vector2(-18, -10);
            speakerBox.gameObject.SetActive(false);
            bubble = Box("Speech Bubble", root, new Vector2(560, 180));
            speech = Text("Speech", bubble, "", 28);
            speech.rectTransform.offsetMin = new Vector2(22, 18);
            speech.rectTransform.offsetMax = new Vector2(-22, -18);
            var tail = Node("Speech Tail", bubble, new Vector2(30, 22));
            tail.anchorMin = tail.anchorMax = new Vector2(.5f, 0);
            tail.anchoredPosition = new Vector2(0, -10);
            tail.gameObject.AddComponent<SpeechTailGraphic>().color = background;
            var buttonRect = Box("Pular diálogo", bubble, new Vector2(230, 44));
            buttonRect.anchorMin = buttonRect.anchorMax = new Vector2(.5f, 0);
            buttonRect.anchoredPosition = new Vector2(154, -28);
            skip = buttonRect.gameObject.AddComponent<Button>();
            skip.targetGraphic = buttonRect.GetComponent<Image>();
            skip.onClick.AddListener(onSkip);
            Text("Label", buttonRect, "Pular diálogo", 24);
            var continueHint = Text("Continue Hint", bubble, "E — continuar", 21);
            continueHint.rectTransform.anchorMin = continueHint.rectTransform.anchorMax = new Vector2(.5f, 0);
            continueHint.rectTransform.sizeDelta = new Vector2(300, 30);
            continueHint.rectTransform.anchoredPosition = new Vector2(0, -79);
            bubble.gameObject.SetActive(false);
            var hintBox = Box("Interaction Prompt", root, new Vector2(440, 48));
            hintBox.anchorMin = hintBox.anchorMax = new Vector2(.5f, .3f);
            hintBox.anchoredPosition = Vector2.zero;
            hint = Text("Prompt", hintBox, "", 25);
            hintBox.gameObject.SetActive(false);
        }
        public void Register(CatDialogueActor actor)
        {
            if (tags.ContainsKey(actor) || actor.Personality == null) return;
            var tag = Box("Name - " + actor.name, root, new Vector2(350, 50));
            tag.GetComponent<Image>().raycastTarget = false;
            var label = Text("Name", tag, actor.Personality.DisplayName, 25);
            tags.Add(actor, new Tag {rect = tag, group = tag.gameObject.AddComponent<CanvasGroup>(), label = label});
        }
        public void PresentTag(CatDialogueActor actor, Vector3 screenPoint, float alpha)
        {
            if (!tags.TryGetValue(actor, out var tag)) return;
            tag.group.alpha = alpha;
            if (alpha <= 0) return;
            tag.label.text = actor.Personality.DisplayName;
            tag.rect.sizeDelta = new Vector2(Mathf.Clamp(tag.label.preferredWidth + 36, 130, 450), 50);
            tag.rect.anchoredPosition = Local(screenPoint) + Vector2.up * 30;
        }
        public void ShowLine(string speaker, string line)
        {
            speakerName.text = speaker;
            speakerBox.gameObject.SetActive(true);
            speech.text = line;
            speech.supportRichText = false;
            float width = Mathf.Min(560, root.rect.width - 60);
            bubble.sizeDelta = new Vector2(width, 300);
            bubble.sizeDelta = new Vector2(width, Mathf.Max(105, speech.preferredHeight + 40));
            bubble.gameObject.SetActive(true);
            SetPrompt(null);
        }
        public void PositionBubble(Vector3 screenPoint)
        {
            var safe = Screen.safeArea;
            speakerBox.anchoredPosition = new Vector2(24 + safe.xMin / Screen.width * root.rect.width,
                -24 - (Screen.height - safe.yMax) / Screen.height * root.rect.height);
            speakerBox.sizeDelta = new Vector2(Mathf.Clamp(speakerName.preferredWidth + 36, 180,
                Mathf.Min(600, root.rect.width - 48)), 58);
            var p = Local(screenPoint);
            p.y += bubble.rect.height * .5f + 125;
            float half = bubble.rect.width * .5f;
            p.x = Mathf.Clamp(p.x, root.rect.xMin + half + 24, root.rect.xMax - half - 24);
            p.y = Mathf.Clamp(p.y, root.rect.yMin + bubble.rect.height * .5f + 125,
                Mathf.Max(root.rect.yMin + bubble.rect.height * .5f + 125, root.rect.yMax - bubble.rect.height * .5f - 24));
            bubble.anchoredPosition = p;
        }
        public void SetPrompt(string name)
        {
            hint.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(name));
            hint.text = "E — conversar com " + name;
        }
        public void SetDialoguePaused(bool paused)
        {
            if (bubble.gameObject.activeSelf) skip.interactable = !paused;
        }
        public void HideDialogue()
        {
            bubble.gameObject.SetActive(false);
            speakerBox.gameObject.SetActive(false);
            SetPrompt(null);
        }
        private Vector2 Local(Vector3 screenPoint)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screenPoint, null, out var local);
            return local;
        }
        private RectTransform Node(string name, Transform parent, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.sizeDelta = size;
            return rect;
        }
        private RectTransform Box(string name, Transform parent, Vector2 size)
        {
            var rect = Node(name, parent, size);
            rect.gameObject.AddComponent<Image>().color = background;
            return rect;
        }
        private Text Text(string name, Transform parent, string value, int size)
        {
            var rect = Node(name, parent, Vector2.zero);
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var text = rect.gameObject.AddComponent<Text>();
            text.font = font; text.fontSize = size; text.text = value;
            text.color = Color.white; text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false; text.supportRichText = false;
            return text;
        }
    }
}
