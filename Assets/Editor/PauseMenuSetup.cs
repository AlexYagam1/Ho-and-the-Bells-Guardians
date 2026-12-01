using HoAndTheBells.Player;
using HoAndTheBells.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public static class PauseMenuSetup
{
    [MenuItem("Ho & Grão/Adicionar menu de pausa à cena")]
    public static void Create()
    {
        if (EditorApplication.isPlaying) throw new System.InvalidOperationException("Saia do Play Mode.");
        var player = Object.FindAnyObjectByType<AdventurePlayerMotor>();
        if (player == null) throw new System.InvalidOperationException("A cena precisa de um jogador.");
        if (Object.FindAnyObjectByType<PauseMenuController>() != null)
            throw new System.InvalidOperationException("Esta cena já tem menu de pausa.");
        var root = new GameObject("Pause Menu Canvas", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600, 1000);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        var controller = root.AddComponent<PauseMenuController>();
        var overlay = Node("Pause Overlay", root.transform);
        var shade = overlay.gameObject.AddComponent<Image>();
        shade.color = new Color(.025f, .08f, .065f, .83f);
        var center = Node("Pause Content", overlay);
        center.anchorMin = center.anchorMax = new Vector2(.5f, .5f);
        center.sizeDelta = new Vector2(560, 600);
        var layout = center.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 18;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        Label("Title", center, "Pausado", 64, 100);
        var resume = Button("Continuar", center, controller.Resume, true);
        Button("Configurações · em breve", center, null, false);
        Button("Voltar para base", center, controller.ReturnToBase, true);
        Button("Menu inicial", center, controller.ReturnToMenu, true);
        var status = Label("Status", center, "Esc para continuar a aventura", 23, 60);
        var serialized = new SerializedObject(controller);
        serialized.FindProperty("player").objectReferenceValue = player;
        serialized.FindProperty("pausePanel").objectReferenceValue = overlay.gameObject;
        serialized.FindProperty("resumeButton").objectReferenceValue = resume;
        serialized.FindProperty("statusText").objectReferenceValue = status;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        overlay.gameObject.SetActive(false);
        if (Object.FindAnyObjectByType<EventSystem>() == null)
        {
            var events = new GameObject("Gameplay EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = root;
    }

    private static RectTransform Node(string name, Transform parent)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    private static Text Label(string name, Transform parent, string text, int size, float height)
    {
        var label = Node(name, parent).gameObject.AddComponent<Text>();
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = size;
        label.text = text;
        label.color = new Color32(249, 235, 196, 255);
        label.alignment = TextAnchor.MiddleCenter;
        label.raycastTarget = false;
        label.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
        return label;
    }

    private static Button Button(string text, Transform parent, UnityAction action, bool enabled)
    {
        var rect = Node(text, parent);
        var image = rect.gameObject.AddComponent<Image>();
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.normalColor = new Color32(33, 65, 61, 255);
        colors.highlightedColor = new Color32(72, 106, 82, 255);
        colors.selectedColor = new Color32(86, 111, 80, 255);
        colors.pressedColor = new Color32(130, 115, 66, 255);
        colors.disabledColor = new Color32(34, 48, 46, 255);
        button.colors = colors;
        button.interactable = enabled;
        var outline = rect.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(.78f, .65f, .36f, enabled ? .75f : .15f);
        outline.effectDistance = new Vector2(1, -1);
        rect.gameObject.AddComponent<LayoutElement>().preferredHeight = 70;
        var label = Label("Label", rect, text, 29, 0);
        if (!enabled) label.color = new Color(.52f, .58f, .54f);
        if (action != null) UnityEventTools.AddPersistentListener(button.onClick, action);
        return button;
    }
}
