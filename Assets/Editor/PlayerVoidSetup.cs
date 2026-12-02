using System.Linq;
using HoAndTheBells.NPC;
using HoAndTheBells.Player;
using HoAndTheBells.UI;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace HoAndTheBells.Editor
{
    public static class PlayerVoidSetup
    {
        [MenuItem("Ho & Grão/Instalar void, vidas e mira")]
        public static void Install()
        {
            if (EditorApplication.isPlaying) throw new System.InvalidOperationException("Saia do Play Mode.");
            var player = Object.FindAnyObjectByType<AdventurePlayerMotor>();
            var dialogue = Object.FindAnyObjectByType<DialogueCameraRig>();
            if (player == null || dialogue == null) throw new System.InvalidOperationException("A cena precisa do jogador e dos diálogos.");
            if (Object.FindAnyObjectByType<PlayerVoidRecovery>() != null)
                throw new System.InvalidOperationException("Void já instalado. Edite os componentes existentes.");
            AddPrefabHealth("Assets/Prefabs/Player/AdventurePlayer.prefab", false);
            foreach (var model in CatNpcAssets.Models) AddPrefabHealth("Assets/Prefabs/Cats/" + model + ".prefab", true);
            var root = new GameObject("Void and Life System");
            var island = new GameObject("Test Island Void", typeof(VoidIsland)).GetComponent<VoidIsland>();
            island.transform.SetParent(root.transform, false);
            var spawn = new GameObject("Safe Island Spawn").transform;
            spawn.SetParent(island.transform, false);
            spawn.SetPositionAndRotation(player.transform.position, player.transform.rotation);
            var capsule = player.GetComponent<CharacterController>();
            var solids = Object.FindObjectsByType<Collider>().Where(c =>
                !c.isTrigger && c.attachedRigidbody == null && !c.transform.IsChildOf(player.transform) &&
                c.GetComponentInParent<CatNpcWander>() == null).ToArray();
            var floors = Physics.RaycastAll(spawn.position + Vector3.up * 2, Vector3.down, 10,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).Where(h => solids.Contains(h.collider)).OrderBy(h => h.distance).ToArray();
            if (floors.Length > 0)
            {
                float feetOffset = capsule.center.y - capsule.height * .5f;
                spawn.position = new Vector3(spawn.position.x, floors[0].point.y - feetOffset + .03f, spawn.position.z);
            }
            Assign(island, ("spawn", spawn));
            Array(island, "surfaces", solids);
            var health = player.GetComponent<CatHealth>() ?? player.gameObject.AddComponent<CatHealth>();
            var safe = player.gameObject.AddComponent<PlayerSafeGround>();
            Assign(safe, ("initialIsland", island));
            var rig = player.gameObject.AddComponent<VoidCameraRig>();
            var camera = new GameObject("Void Cinemachine").AddComponent<CinemachineCamera>();
            camera.transform.SetParent(root.transform, false);
            camera.Lens.FieldOfView = 55; camera.Lens.NearClipPlane = .05f; camera.Lens.FarClipPlane = 300;
            camera.enabled = false;
            var visual = new SerializedObject(dialogue).FindProperty("playerVisual").objectReferenceValue as GameObject;
            Assign(rig, ("recoveryCamera", camera), ("playerVisual", visual));
            var canvas = Canvas("Life HUD Canvas", root.transform, 75);
            var red = Node("Damage Flash", canvas.transform).gameObject.AddComponent<Image>();
            red.color = Color.clear; red.raycastTarget = false;
            var black = Node("Void Fade", canvas.transform).gameObject.AddComponent<Image>();
            black.color = Color.black; black.raycastTarget = false;
            var fade = black.gameObject.AddComponent<CanvasGroup>();
            fade.alpha = 0; fade.blocksRaycasts = false; fade.interactable = false;
            var safeArea = Node("Safe Area", canvas.transform);
            safeArea.gameObject.AddComponent<HudSafeArea>();
            var hearts = Node("Lives", safeArea);
            hearts.anchorMin = hearts.anchorMax = Vector2.zero; hearts.pivot = Vector2.zero;
            hearts.anchoredPosition = new Vector2(44, 44); hearts.sizeDelta = new Vector2(352, 48);
            var group = hearts.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0; group.blocksRaycasts = false; group.interactable = false;
            var left = new HeartGraphic[CatHealth.MaximumLives];
            var right = new HeartGraphic[CatHealth.MaximumLives];
            for (int i = 0; i < left.Length; i++)
            {
                left[i] = Half(hearts, i, false); right[i] = Half(hearts, i, true);
            }
            var hud = canvas.gameObject.AddComponent<PlayerDamageHud>();
            Assign(hud, ("heartsGroup", group), ("redFlash", red));
            Array(hud, "leftHalves", left); Array(hud, "rightHalves", right);
            var dot = Node("First Person Crosshair", canvas.transform);
            dot.anchorMin = dot.anchorMax = dot.pivot = new Vector2(.5f, .5f);
            dot.sizeDelta = Vector2.one * 5;
            var crosshair = dot.gameObject.AddComponent<PlayerCrosshair>();
            crosshair.color = Color.white; crosshair.raycastTarget = false;
            Assign(crosshair, ("input", player.GetComponent<AdventurePlayerInput>()), ("dialogue", dialogue), ("recovery", rig));
            var menu = BuildContinue(root.transform, player.GetComponent<AdventurePlayerInput>());
            var recovery = player.gameObject.AddComponent<PlayerVoidRecovery>();
            Assign(recovery, ("hud", hud), ("blackFade", fade), ("continueMenu", menu));
            var scene = player.gameObject.scene;
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = root;
        }

        private static void AddPrefabHealth(string path, bool immune)
        {
            var prefab = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var health = prefab.GetComponent<CatHealth>() ?? prefab.AddComponent<CatHealth>();
                var data = new SerializedObject(health);
                data.FindProperty("invulnerable").boolValue = immune;
                data.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(prefab, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
        }

        private static HeartGraphic Half(Transform parent, int index, bool right)
        {
            var node = Node("Heart " + (index + 1) + (right ? " Right" : " Left"), parent);
            node.anchorMin = node.anchorMax = Vector2.zero; node.pivot = Vector2.one * .5f;
            node.anchoredPosition = new Vector2(24 + index * 48, 24); node.sizeDelta = Vector2.one * 40;
            var half = node.gameObject.AddComponent<HeartGraphic>();
            half.RightHalf = right; half.color = new Color(.94f, .2f, .28f); half.raycastTarget = false;
            return half;
        }

        private static ContinueMenuController BuildContinue(Transform parent, AdventurePlayerInput input)
        {
            var canvas = Canvas("Continue Menu Canvas", parent, 120);
            var controller = canvas.gameObject.AddComponent<ContinueMenuController>();
            var panel = Node("Continue Overlay", canvas.transform);
            panel.gameObject.AddComponent<Image>().color = new Color(.025f, .08f, .065f, .93f);
            var safe = Node("Safe Area", panel); safe.gameObject.AddComponent<HudSafeArea>();
            var content = Node("Continue Content", safe);
            content.anchorMin = content.anchorMax = new Vector2(.5f, .5f);
            content.sizeDelta = new Vector2(620, 540);
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 20; layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandHeight = false; layout.childAlignment = TextAnchor.MiddleCenter;
            Label("Title", content, "Continuar", 64, 100);
            var restart = Button(content, "Reiniciar fase", controller.RestartPhase);
            Button(content, "Voltar à base", controller.ReturnToBase);
            Button(content, "Menu principal", controller.ReturnToMenu);
            var status = Label("Status", content, "Escolha como continuar sua aventura.", 24, 65);
            Assign(controller, ("input", input), ("panel", panel.gameObject), ("restartButton", restart), ("status", status));
            panel.gameObject.SetActive(false);
            return controller;
        }

        private static Canvas Canvas(string name, Transform parent, int order)
        {
            var node = Node(name, parent);
            var canvas = node.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = order;
            var scaler = node.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            node.gameObject.AddComponent<GraphicRaycaster>();
            return canvas;
        }
        private static RectTransform Node(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }
        private static Text Label(string name, Transform parent, string text, int size, float height)
        {
            var label = Node(name, parent).gameObject.AddComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = size; label.text = text; label.color = new Color32(249, 235, 196, 255);
            label.alignment = TextAnchor.MiddleCenter; label.raycastTarget = false;
            label.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            return label;
        }
        private static Button Button(Transform parent, string text, UnityAction action)
        {
            var node = Node(text, parent);
            var image = node.gameObject.AddComponent<Image>();
            image.color = new Color32(33, 65, 61, 255);
            var button = node.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            var colors = button.colors; colors.highlightedColor = colors.selectedColor = new Color(1.8f, 1.8f, 1.3f);
            button.colors = colors;
            node.gameObject.AddComponent<LayoutElement>().preferredHeight = 74;
            Label("Label", node, text, 30, 0);
            UnityEventTools.AddPersistentListener(button.onClick, action);
            return button;
        }
        private static void Assign(Object target, params (string name, Object value)[] fields)
        {
            var data = new SerializedObject(target);
            foreach (var field in fields) data.FindProperty(field.name).objectReferenceValue = field.value;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
        private static void Array(Object target, string name, Object[] objects)
        {
            var data = new SerializedObject(target); var array = data.FindProperty(name);
            array.arraySize = objects.Length;
            for (int i = 0; i < objects.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = objects[i];
            data.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
