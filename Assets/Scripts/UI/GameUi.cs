using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace HoAndTheBells.UI
{
    public static class GameUi
    {
        public static readonly Color Ink=new Color32(26,43,53,255), Cream=new Color32(245,237,213,255);
        public static RectTransform Node(string name,Transform parent,Vector2 min,Vector2 max)
        {
            var node=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            node.SetParent(parent,false);node.anchorMin=min;node.anchorMax=max;node.offsetMin=node.offsetMax=Vector2.zero;
            return node;
        }
        public static RectTransform Panel(string name,Transform parent,Vector2 min,Vector2 max,Color color)
        {var rect=Node(name,parent,min,max);rect.gameObject.AddComponent<UnityEngine.UI.Image>().color=color;return rect;}
        public static Text Label(string text,Transform parent,Vector2 min,Vector2 max,int size=25)
        {
            var label=Node(text,parent,min,max).gameObject.AddComponent<Text>();
            label.text=text;label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");label.fontSize=size;
            label.color=Cream;label.alignment=TextAnchor.MiddleLeft;label.raycastTarget=false;
            label.horizontalOverflow=HorizontalWrapMode.Wrap;return label;
        }
        public static Button Button(string title,Transform parent,Vector2 min,Vector2 max,UnityAction action)
        {
            var node=Panel(title,parent,min,max,new Color32(46,81,84,255));
            var button=node.gameObject.AddComponent<Button>();button.targetGraphic=node.GetComponent<UnityEngine.UI.Image>();
            var colors=button.colors;colors.highlightedColor=new Color(.7f,1,.9f);colors.selectedColor=new Color(.8f,1,.85f);button.colors=colors;
            Label(title,node,new Vector2(.04f,0),new Vector2(.96f,1),24).alignment=TextAnchor.MiddleCenter;
            if(action!=null)button.onClick.AddListener(action);return button;
        }
        public static Toggle Toggle(string title,Transform parent,Vector2 min,Vector2 max)
        {
            var rect=Node(title,parent,min,max);var toggle=rect.gameObject.AddComponent<Toggle>();
            rect.gameObject.AddComponent<UnityEngine.UI.Image>().color=Color.clear;
            var box=Panel("Caixa",rect,new Vector2(0,.25f),new Vector2(.08f,.75f),Color.gray);
            var mark=Panel("Ativado",box,new Vector2(.15f,.15f),new Vector2(.85f,.85f),new Color(.5f,.9f,.75f));
            toggle.targetGraphic=box.GetComponent<UnityEngine.UI.Image>();toggle.graphic=mark.GetComponent<UnityEngine.UI.Image>();
            Label(title,rect,new Vector2(.12f,0),Vector2.one);return toggle;
        }
        public static Slider Slider(string name,Transform parent,Vector2 min,Vector2 max)
        {
            var rect=Node(name,parent,min,max);var slider=rect.gameObject.AddComponent<Slider>();
            Panel("Trilho",rect,new Vector2(0,.35f),new Vector2(1,.65f),new Color(.35f,.46f,.5f));
            var area=Node("Cursor",rect,new Vector2(.015f,.35f),new Vector2(.985f,.65f));
            var handle=Panel("Handle",area,Vector2.zero,new Vector2(0,1),Cream);handle.sizeDelta=new Vector2(18,0);
            handle.sizeDelta=new Vector2(18,10);
            slider.handleRect=handle;slider.targetGraphic=handle.GetComponent<UnityEngine.UI.Image>();
            slider.direction=UnityEngine.UI.Slider.Direction.LeftToRight;return slider;
        }
        public static InputField Input(string name,Transform parent,Vector2 min,Vector2 max)
        {
            var rect=Panel(name,parent,min,max,new Color(.14f,.22f,.27f));
            var field=rect.gameObject.AddComponent<InputField>();
            field.textComponent=Label("",rect,new Vector2(.06f,.05f),new Vector2(.95f,.95f),24);
            field.targetGraphic=rect.GetComponent<UnityEngine.UI.Image>();return field;
        }
        public static Canvas Canvas(string name,int order)
        {
            var obj=new GameObject(name,typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            var canvas=obj.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=order;
            var scaler=obj.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1920,1080);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            return canvas;
        }
    }
}
