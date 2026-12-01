using System.IO;
using HoAndTheBells.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class MainMenuSetup
{
    public const string ScenePath = "Assets/Scenes/MainMenu.unity";
    private static readonly Color Cream = new Color32(249, 235, 196, 255);
    private static readonly Color Gold = new Color32(224, 181, 98, 255);
    private static readonly Color Ink = new Color32(24, 65, 49, 255);
    private static Font font;

    [MenuItem("Ho & Grão/Criar menu inicial")]
    public static void Create()
    {
        if (EditorApplication.isPlaying) throw new System.InvalidOperationException("Saia do Play Mode.");
        if (File.Exists(ScenePath)) throw new System.InvalidOperationException("O menu já existe. Edite a cena existente.");
        // Preserve unsaved gameplay changes before switching scenes.
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var background = CreateBackground();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var camera = new GameObject("Menu Camera").AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color32(130, 202, 235, 255);
        camera.cullingMask = 0;
        camera.tag = "MainCamera";
        camera.gameObject.AddComponent<AudioListener>();
        var canvas = new GameObject("Main Menu Canvas", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600, 1000);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        var backdrop = Node("Background Image - replace texture here", canvas.transform);
        var image = backdrop.gameObject.AddComponent<RawImage>();
        image.texture = background;
        image.raycastTarget = false;
        var fit = backdrop.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fit.aspectRatio = (float)background.width / background.height;
        var shade = Node("Background Shade", canvas.transform).gameObject.AddComponent<Image>();
        shade.color = new Color(1f, .96f, .78f, .03f);
        shade.raycastTarget = false;
        var safe = Node("Safe Area", canvas.transform);
        var title = Label("Title", safe, "Ho & Grão", 112, Ink);
        Place(title.rectTransform, new Vector2(.5f, .80f), new Vector2(1200, 145));
        title.fontStyle = FontStyle.Bold;
        var titleShadow = title.gameObject.AddComponent<Shadow>();
        titleShadow.effectColor = new Color(1f, 1f, .9f, .35f);
        titleShadow.effectDistance = new Vector2(2, -2);
        var sub = Label("Subtitle", safe, "e os guardiões dos guizos", 36, Ink);
        Place(sub.rectTransform, new Vector2(.5f, .70f), new Vector2(1200, 60));
        var rule = Node("Title Divider", safe).gameObject.AddComponent<Image>();
        rule.color = Ink;
        rule.raycastTarget = false;
        Place(rule.rectTransform, new Vector2(.5f, .65f), new Vector2(100, 2));
        var main = Panel("Main Actions", safe);
        var modes = Panel("Mode Selection", safe);
        var controller = canvas.AddComponent<MainMenuController>();
        var play = Button("Jogar", main, controller.ShowModes, true);
        Button("Opções · em breve", main, null, false);
        Button("Créditos · em breve", main, null, false);
        Button("Sair", main, controller.Quit, true);
        var heading = Label("Mode Heading", modes, "ESCOLHA O MODO", 25, Ink);
        heading.gameObject.AddComponent<LayoutElement>().preferredHeight = 40;
        var test = Button("Modo teste", modes, controller.PlayTest, true);
        Button("Modo normal · em breve", modes, null, false);
        Button("Voltar", modes, controller.ShowMain, true);
        var status = Label("Status", safe, "Uma aventura está prestes a começar.", 23, Ink);
        Place(status.rectTransform, new Vector2(.5f, .15f), new Vector2(1200, 48));
        var footer = Label("Navigation Hint", safe,
            "Mouse ou direcional para navegar  •  Enter / A para selecionar  •  Esc / B para voltar", 19,
            Ink);
        Place(footer.rectTransform, new Vector2(.5f, .055f), new Vector2(1400, 40));
        var serialized = new SerializedObject(controller);
        Assign(serialized, "mainPanel", main.gameObject);
        Assign(serialized, "modePanel", modes.gameObject);
        Assign(serialized, "playButton", play);
        Assign(serialized, "testButton", test);
        Assign(serialized, "statusText", status);
        Assign(serialized, "safeArea", safe);
        serialized.ApplyModifiedPropertiesWithoutUndo();
        modes.gameObject.SetActive(false);
        var events = new GameObject("Menu EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        events.GetComponent<EventSystem>().firstSelectedGameObject = play.gameObject;
        EditorSceneManager.SaveScene(scene, ScenePath);
        var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>
            { new EditorBuildSettingsScene(ScenePath, true) };
        foreach (var entry in EditorBuildSettings.scenes)
            if (entry.path != ScenePath) scenes.Add(entry);
        EditorBuildSettings.scenes = scenes.ToArray();
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = canvas;
    }

    [MenuItem("Ho & Grão/Aplicar cenário diurno ao menu")]
    public static void ApplyDaytimeTheme()
    {
        if (EditorApplication.isPlaying) throw new System.InvalidOperationException("Saia do Play Mode.");
        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath) throw new System.InvalidOperationException("Abra a cena MainMenu.");
        var menu = Object.FindAnyObjectByType<MainMenuController>();
        if (menu == null) throw new System.InvalidOperationException("Menu não encontrado na cena.");
        var background = CreateBackground(true);
        foreach (var raw in menu.GetComponentsInChildren<RawImage>(true)) raw.texture = background;
        foreach (var text in menu.GetComponentsInChildren<Text>(true))
        {
            if (text.name == "Label") continue;
            text.color = Ink;
            if (text.TryGetComponent<Shadow>(out var shadow))
            {
                shadow.effectColor = new Color(1f, 1f, .9f, .35f);
                shadow.effectDistance = new Vector2(2, -2);
            }
        }
        foreach (var image in menu.GetComponentsInChildren<Image>(true))
        {
            if (image.name == "Background Shade") image.color = new Color(1f, .96f, .78f, .03f);
            if (image.name == "Title Divider") image.color = Ink;
        }
        Camera.main.backgroundColor = new Color32(130, 202, 235, 255);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    private static void Assign(SerializedObject target, string name, Object value) =>
        target.FindProperty(name).objectReferenceValue = value;

    private static RectTransform Node(string name, Transform parent)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    private static void Place(RectTransform rect, Vector2 anchor, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.sizeDelta = size;
        rect.anchoredPosition = Vector2.zero;
    }

    private static Text Label(string name, Transform parent, string value, int size, Color color)
    {
        var label = Node(name, parent).gameObject.AddComponent<Text>();
        label.font = font;
        label.text = value;
        label.fontSize = size;
        label.color = color;
        label.alignment = TextAnchor.MiddleCenter;
        label.raycastTarget = false;
        return label;
    }

    private static RectTransform Panel(string name, Transform parent)
    {
        var panel = Node(name, parent);
        Place(panel, new Vector2(.5f, .425f), new Vector2(480, 350));
        var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 14;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        return panel;
    }

    private static Button Button(string text, Transform parent, UnityAction action, bool enabled)
    {
        var rect = Node(text, parent);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = Color.white;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.normalColor = new Color32(33, 65, 61, 245);
        colors.highlightedColor = new Color32(72, 106, 82, 255);
        colors.selectedColor = new Color32(86, 111, 80, 255);
        colors.pressedColor = new Color32(130, 115, 66, 255);
        colors.disabledColor = new Color32(34, 48, 46, 175);
        button.colors = colors;
        button.interactable = enabled;
        var outline = rect.gameObject.AddComponent<Outline>();
        outline.effectColor = enabled ? new Color(.78f, .65f, .36f, .75f) : new Color(1, 1, 1, .12f);
        outline.effectDistance = new Vector2(1, -1);
        rect.gameObject.AddComponent<LayoutElement>().preferredHeight = 70;
        Label("Label", rect, text, 29, enabled ? Cream : new Color(.52f, .58f, .54f));
        if (action != null) UnityEventTools.AddPersistentListener(button.onClick, action);
        return button;
    }

    private static Texture2D CreateBackground(bool overwrite = false)
    {
        const string path = "Assets/Art/UI/MenuBackground.png";
        Directory.CreateDirectory("Assets/Art/UI");
        if (overwrite || !File.Exists(path))
        {
            const int width = 1600, height = 1000;
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float u = (float)x / width, v = (float)y / height;
                var color = Color.Lerp(new Color32(220, 241, 222, 255), new Color32(112, 194, 233, 255), v);
                float sun = Vector2.Distance(new Vector2(u * 1.6f, v), new Vector2(1.32f, .81f));
                color = Color.Lerp(color, new Color32(255, 235, 169, 255), .3f * Mathf.Exp(-sun * 10));
                if (sun < .058f) color = new Color32(255, 224, 127, 255);
                for (int cloud = 0; cloud < 4; cloud++)
                {
                    float cx = cloud % 2 == 0 ? .12f : .89f;
                    float cy = cloud < 2 ? .68f : .94f;
                    float dx = (u - cx) / .095f, dy = (v - cy) / .022f;
                    float puff = Mathf.Pow((u - cx + .02f) / .036f, 2) +
                        Mathf.Pow((v - cy - .02f) / .033f, 2);
                    float edge = Mathf.Min(dx * dx + dy * dy, puff);
                    color = Color.Lerp(color, new Color32(251, 252, 233, 255), Mathf.Clamp01((1 - edge) * 6) * .82f);
                }
                if (v < .29f + .065f * Mathf.Sin(u * 12 + 1)) color = new Color32(166, 203, 129, 255);
                if (v < .19f + .07f * Mathf.Sin(u * 9 - 1)) color = new Color32(145, 187, 104, 255);
                if (v < .07f + .055f * Mathf.Sin(u * 13 + 2)) color = new Color32(132, 178, 93, 255);
                // Edge trees keep the center quiet for the title and controls.
                for (int tree = 0; tree < 8; tree++)
                {
                    float tx = tree < 4 ? .025f + tree * .055f : .81f + (tree - 4) * .06f;
                    float top = .39f + .14f * Mathf.Sin(tree * 3 + 1);
                    if (v < top && v > .04f && Mathf.Abs(u - tx) < (top - v) * .14f + .003f)
                        color = new Color32(57, 117, 77, 255);
                }
                pixels[y * width + x] = color;
            }
            texture.SetPixels(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
        }
        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Default;
        importer.mipmapEnabled = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.maxTextureSize = 2048;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
}
