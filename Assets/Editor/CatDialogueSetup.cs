using System.Linq;
using HoAndTheBells.NPC;
using HoAndTheBells.Player;
using HoAndTheBells.UI;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace HoAndTheBells.Editor
{
    public static class CatDialogueSetup
    {
        public static void AttachPersonality(GameObject root, int index)
        {
            const string directory = "Assets/Settings/CatPersonalities";
            if (!AssetDatabase.IsValidFolder(directory)) AssetDatabase.CreateFolder("Assets/Settings", "CatPersonalities");
            string path = directory + "/Cat" + index + ".asset";
            var data = AssetDatabase.LoadAssetAtPath<CatPersonality>(path);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<CatPersonality>();
                AssetDatabase.CreateAsset(data, path);
                var fields = new SerializedObject(data);
                fields.FindProperty("catId").stringValue = "cat-" + index;
                fields.FindProperty("displayName").stringValue = new[] {
                    "Gato de cauda fina", "Gato de cauda grossa", "Gato gordinho", "Gato de cauda reta" }[index];
                var blocks = fields.FindProperty("instructions"); blocks.arraySize = 2;
                SetBlock(blocks.GetArrayElementAtIndex(0), "introduction", true,
                    "Olá! É bom ver você por aqui.", "Explore com calma. Quando quiser conversar de novo, estarei por perto.");
                SetBlock(blocks.GetArrayElementAtIndex(1), "next-instruction", false,
                    "Tenho uma nova orientação para você. Esta frase pode ser editada na minha personalidade.");
                var random = fields.FindProperty("randomLines"); random.arraySize = 3;
                string[][] phrases = {
                    new[] {"Um bom passeio sempre melhora meu dia.", "Você também gosta de explorar?", "O sol está ótimo para uma pausa."},
                    new[] {"Ainda quero conhecer cada cantinho daqui.", "Aquelas escadas são um bom exercício.", "Às vezes é bom só observar."},
                    new[] {"Depois do passeio, eu mereço descansar.", "Devagar também se chega longe.", "Será que tem um lanche na minha mochila?"},
                    new[] {"Sempre encontro um caminho diferente.", "Adoro sentir o vento por aqui.", "Vamos nos encontrar em outra aventura!"} };
                for (int i = 0; i < 3; i++) random.GetArrayElementAtIndex(i).stringValue = phrases[index][i];
                fields.ApplyModifiedPropertiesWithoutUndo();
            }
            var actor = root.GetComponent<CatDialogueActor>() ?? root.AddComponent<CatDialogueActor>();
            var actorFields = new SerializedObject(actor);
            actorFields.FindProperty("personality").objectReferenceValue = data;
            actorFields.ApplyModifiedPropertiesWithoutUndo();
        }
        private static void SetBlock(SerializedProperty block, string id, bool initial, params string[] lines)
        {
            block.FindPropertyRelative("id").stringValue = id;
            block.FindPropertyRelative("initiallyAvailable").boolValue = initial;
            var items = block.FindPropertyRelative("lines"); items.arraySize = lines.Length;
            for (int i = 0; i < lines.Length; i++) items.GetArrayElementAtIndex(i).stringValue = lines[i];
        }

        [MenuItem("Ho & Grão/Instalar diálogos dos gatos")]
        public static void Install()
        {
            if (EditorApplication.isPlaying) throw new System.InvalidOperationException("Saia do Play Mode.");
            var player = Object.FindAnyObjectByType<AdventurePlayerMotor>();
            if (player == null) throw new System.InvalidOperationException("Abra uma cena com jogador.");
            if (Object.FindAnyObjectByType<CatDialogueController>() != null)
                throw new System.InvalidOperationException("Diálogos já instalados. Edite os componentes existentes.");
            for (int i = 0; i < CatNpcAssets.Models.Length; i++)
            {
                string path = "Assets/Prefabs/Cats/" + CatNpcAssets.Models[i] + ".prefab";
                var prefab = PrefabUtility.LoadPrefabContents(path);
                try { AttachPersonality(prefab, i); PrefabUtility.SaveAsPrefabAsset(prefab, path); }
                finally { PrefabUtility.UnloadPrefabContents(prefab); }
            }
            var root = new GameObject("Cat Dialogue");
            var coordinator = root.AddComponent<CatDialogueController>();
            var rig = root.AddComponent<DialogueCameraRig>();
            var virtualCamera = new GameObject("Conversation Cinemachine").AddComponent<CinemachineCamera>();
            virtualCamera.transform.SetParent(root.transform, false);
            virtualCamera.Lens.FieldOfView = 55;
            virtualCamera.Lens.NearClipPlane = .05f;
            virtualCamera.Lens.FarClipPlane = 300;
            virtualCamera.enabled = false;
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(CatNpcAssets.ModelPath));
            PrefabUtility.UnpackPrefabInstance(visual, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            visual.name = "Dialogue Only Player Cat";
            visual.transform.SetParent(player.transform, false);
            visual.transform.localScale = Vector3.one * CatNpcAssets.ModelScale;
            var capsule = player.GetComponent<CharacterController>();
            visual.transform.localPosition = new Vector3(0, capsule.center.y - capsule.height * .5f - .003f, 0);
            var npc = Object.FindObjectsByType<CatNpcWander>().First(c => c.name.Contains(CatNpcAssets.Models[0]));
            foreach (var renderer in visual.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                bool body = renderer.name.StartsWith("G.Calda");
                renderer.gameObject.SetActive(body ? renderer.name == CatNpcAssets.Models[0] : !renderer.name.EndsWith(".001"));
                var source = npc.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(r => r.name == renderer.name);
                if (source != null) renderer.sharedMaterials = source.sharedMaterials;
            }
            var animator = visual.GetComponent<Animator>();
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animations/Cats/CatLocomotion.controller");
            animator.applyRootMotion = false;
            visual.SetActive(false);
            var ui = new GameObject("Cat Dialogue Canvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CatDialogueView));
            ui.transform.SetParent(root.transform, false);
            ui.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            ui.GetComponent<Canvas>().sortingOrder = 50;
            var scaler = ui.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            Assign(rig, ("dialogueCamera", virtualCamera), ("playerVisual", visual));
            Assign(coordinator, ("player", player), ("cameraRig", rig), ("view", ui.GetComponent<CatDialogueView>()));
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = root;
        }
        private static void Assign(Object target, params (string name, Object value)[] fields)
        {
            var serialized = new SerializedObject(target);
            foreach (var field in fields) serialized.FindProperty(field.name).objectReferenceValue = field.value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
