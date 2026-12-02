using System;
using HoAndTheBells.World;
using HoAndTheBells.Player;
using HoAndTheBells.NPC;
using HoAndTheBells.UI;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace HoAndTheBells.Editor
{
    public static class IslandPortalSetup
    {
        public static IslandDestinations Catalog()
        {
            const string path = "Assets/Settings/IslandDestinations.asset";
            var catalog = AssetDatabase.LoadAssetAtPath<IslandDestinations>(path);
            if (catalog != null) return catalog;
            catalog = ScriptableObject.CreateInstance<IslandDestinations>();
            catalog.destinations = new[] {
                Entry("base", "Ilha Base", IslandTravel.BaseScene, true, new Color(.15f,.85f,.65f)),
                Entry("test", "Zona de Testes", IslandTravel.TestScene, true, new Color(1,.6f,.1f)),
                Entry("island1", "Ilha 1", "", false, Color.black),
                Entry("island2", "Ilha 2", "", false, Color.black),
                Entry("island3", "Ilha 3", "", false, Color.black),
                Entry("final", "Ilha Final", "", false, Color.black) };
            catalog.destinations[5].relicCubes = 3;
            catalog.destinations[5].lockedMessage = "Reúna os três guizos das outras ilhas";
            AssetDatabase.CreateAsset(catalog, path); return catalog;
        }
        private static IslandDestinations.Destination Entry(string id, string label, string scene, bool unlocked, Color color) =>
            new IslandDestinations.Destination { id = id, displayName = label, scenePath = scene, unlocked = unlocked, relicColor = color };

        public static IslandPortalSite Build(Transform anchor, bool testFrame)
        {
            var root = new GameObject("Island Portal");
            root.transform.SetPositionAndRotation(anchor.position, anchor.rotation);
            var site = root.AddComponent<IslandPortalSite>();
            site.entrance = Marker(root.transform, "Entrance", new Vector3(0, -.16f, -2.7f));
            site.inside = Marker(root.transform, "Inside Tree", new Vector3(0, -.16f, .15f));
            site.arrival = Marker(root.transform, "Portal Arrival", new Vector3(0, -.16f, -5));
            if (!testFrame) site.arrival.localPosition = new Vector3(0, -.16f, -11);
            site.arrival.localRotation = Quaternion.Euler(0, 180, 0);
            site.selectionFocus = Marker(root.transform, "Relic Focus", new Vector3(-3.4f, 1.6f, -1));
            site.selectionCamera = Marker(root.transform, "Selection Camera", new Vector3(-1.9f, 2.8f, -7.5f));
            if (testFrame) site.selectionCamera.localPosition = new Vector3(-1.9f, 2.8f, -5.5f);
            if (testFrame)
            {
                Cube("Portal Left Post", root.transform, new Vector3(-1.4f, 1.5f, 0), new Vector3(.3f,3,.4f), new Color(.18f,.1f,.04f), true);
                Cube("Portal Right Post", root.transform, new Vector3(1.4f, 1.5f, 0), new Vector3(.3f,3,.4f), new Color(.18f,.1f,.04f), true);
                Cube("Portal Beam", root.transform, new Vector3(0, 3, 0), new Vector3(3.1f,.35f,.45f), new Color(.18f,.1f,.04f), true);
            }
            var disk = GameObject.CreatePrimitive(PrimitiveType.Sphere); disk.name = "Portal Surface";
            disk.transform.SetParent(root.transform, false); disk.transform.localPosition = new Vector3(0, 1.2f, .1f);
            disk.transform.localScale = new Vector3(1.8f, 2.4f, .06f);
            Object.DestroyImmediate(disk.GetComponent<Collider>());
            disk.GetComponent<Renderer>().sharedMaterial = Paint("Portal Blue", new Color(.08f,.5f,.8f));
            var catalog = Catalog(); site.relics = new GameObject[catalog.destinations.Length];
            for (int i = 0; i < site.relics.Length; i++)
            {
                var destination = catalog.destinations[i];
                var relic = new GameObject("Relic " + destination.id); relic.transform.SetParent(root.transform, false);
                relic.transform.localPosition = site.selectionFocus.localPosition;
                int count = destination.relicCubes;
                for (int j = 0; j < count; j++)
                {
                    var offset = count == 1 ? Vector3.zero : j == 2 ? new Vector3(0,.48f,0) : new Vector3(j == 0 ? -.48f : .48f,-.32f,0);
                    Cube("Relic Cube " + j, relic.transform, offset, Vector3.one * (count == 1 ? .85f : .6f),
                        destination.unlocked ? destination.relicColor : new Color(.012f,.015f,.018f), false);
                }
                site.relics[i] = relic; relic.SetActive(false);
            }
            var player = Object.FindAnyObjectByType<AdventurePlayerMotor>();
            var dialogue = Object.FindAnyObjectByType<DialogueCameraRig>();
            var virtualCamera = new GameObject("Portal Cinemachine").AddComponent<CinemachineCamera>();
            virtualCamera.transform.SetParent(root.transform, false);
            virtualCamera.Lens.FieldOfView = 55; virtualCamera.Lens.NearClipPlane = .05f; virtualCamera.Lens.FarClipPlane = 500;
            virtualCamera.enabled = false;
            var rig = root.AddComponent<PortalCameraRig>();
            var visual = new SerializedObject(dialogue).FindProperty("playerVisual").objectReferenceValue;
            Assign(rig, ("portalCamera", virtualCamera), ("playerVisual", visual), ("player", player.transform), ("site", site));
            var view = View(root.transform);
            var controller = root.AddComponent<IslandPortalController>();
            Assign(controller, ("player", player), ("site", site), ("cameraRig", rig), ("view", view), ("catalog", catalog));
            EditorUtility.SetDirty(site);
            return site;
        }
        private static IslandPortalView View(Transform parent)
        {
            var root = Node("Island Portal Canvas", null);
            var canvas = root.gameObject.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 90;
            var scaler = root.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920,1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            root.gameObject.AddComponent<GraphicRaycaster>();
            var view = root.gameObject.AddComponent<IslandPortalView>();
            var safe = Node("Safe Area", root); safe.gameObject.AddComponent<HudSafeArea>();
            var prompt = Label("Interact", safe, "E · Entrar no portal", 30);
            var pr = prompt.rectTransform; pr.anchorMin = pr.anchorMax = new Vector2(.5f,0);
            pr.sizeDelta = new Vector2(650,60); pr.anchoredPosition = new Vector2(0,110);
            var panel = Node("Destination Carousel", safe);
            panel.anchorMin = panel.anchorMax = new Vector2(.5f,0); panel.sizeDelta = new Vector2(760,270);
            panel.pivot = new Vector2(.5f,0); panel.anchoredPosition = new Vector2(0,50);
            panel.gameObject.AddComponent<Image>().color = new Color(.025f,.065f,.06f,.94f);
            var name = Label("Destination", panel, "Ilha Base", 36); Place(name.rectTransform, new Vector2(0,80),new Vector2(570,60));
            var status = Label("Availability", panel, "Destino liberado", 24); Place(status.rectTransform,new Vector2(0,25),new Vector2(700,45));
            var prev = Button(panel,"<",new Vector2(-325,80),new Vector2(70,65));
            var next = Button(panel,">",new Vector2(325,80),new Vector2(70,65));
            var travel = Button(panel,"Viajar",new Vector2(-115,-50),new Vector2(205,58));
            var close = Button(panel,"Voltar",new Vector2(115,-50),new Vector2(205,58));
            var hint = Label("Controls",panel,"Setas · escolher    Enter · viajar    Esc · voltar",20);
            Place(hint.rectTransform,new Vector2(0,-108),new Vector2(710,32));
            var black = Node("Travel Fade",root); black.gameObject.AddComponent<Image>().color=Color.black;
            black.GetComponent<Image>().raycastTarget=false;
            var fade=black.gameObject.AddComponent<CanvasGroup>(); fade.alpha=0; fade.blocksRaycasts=false; fade.interactable=false;
            Assign(view,("prompt",prompt),("destinationName",name),("availability",status),("selectionPanel",panel.gameObject),
                ("previous",prev),("next",next),("travel",travel),("close",close),("fade",fade));
            panel.gameObject.SetActive(false); prompt.gameObject.SetActive(false);
            return view;
        }
        public static Transform Marker(Transform parent,string name,Vector3 position)
        { var marker=new GameObject(name).transform; marker.SetParent(parent,false);marker.localPosition=position;return marker; }
        private static void Cube(string name,Transform parent,Vector3 position,Vector3 size,Color color,bool solid)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(parent,false);
            go.transform.localPosition=position;go.transform.localScale=size;
            go.GetComponent<Renderer>().sharedMaterial=Paint(name.Contains("Relic")?"Relic "+color.ToString():name,color);
            if(!solid)Object.DestroyImmediate(go.GetComponent<Collider>());
        }
        public static Material Paint(string name,Color color)
        {
            BaseIslandImport.Folder("Assets/Materials/World/Portal");
            string path="Assets/Materials/World/Portal/"+name.Replace('/','_')+".mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(material==null){material=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(material,path);}
            material.color=color;material.SetFloat("_Smoothness",.15f);return material;
        }
        private static RectTransform Node(string name,Transform parent)
        {var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rect.SetParent(parent,false);rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;return rect;}
        private static Text Label(string name,Transform parent,string value,int size)
        {var text=Node(name,parent).gameObject.AddComponent<Text>();text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");text.text=value;text.fontSize=size;text.alignment=TextAnchor.MiddleCenter;text.color=new Color32(249,235,196,255);text.raycastTarget=false;return text;}
        private static void Place(RectTransform rect,Vector2 position,Vector2 size)
        {rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);rect.anchoredPosition=position;rect.sizeDelta=size;}
        private static Button Button(Transform parent,string text,Vector2 position,Vector2 size)
        {
            var rect=Node(text,parent);Place(rect,position,size);var image=rect.gameObject.AddComponent<Image>();image.color=new Color(.13f,.28f,.23f);
            var button=rect.gameObject.AddComponent<Button>();button.targetGraphic=image;
            Label("Label",rect,text,28);return button;
        }
        public static void Assign(Object target,params(string name,Object value)[] fields)
        {var data=new SerializedObject(target);foreach(var field in fields)data.FindProperty(field.name).objectReferenceValue=field.value;data.ApplyModifiedPropertiesWithoutUndo();}
    }
}
