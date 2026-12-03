using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HoAndTheBells.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class HsvPickerGraphic : MaskableGraphic,IPointerDownHandler,IDragHandler
    {
        public float Hue,Saturation=0,Value=1;
        public Selectable nextControl;
        public event Action<Color> Picked;
        public Color SelectedColor => Color.HSVToRGB(Hue,Saturation,Value);
        public void SetColor(Color c) { Color.RGBToHSV(c,out Hue,out Saturation,out Value);SetVerticesDirty(); }
        public void OnPointerDown(PointerEventData e) { EventSystem.current.SetSelectedGameObject(gameObject);OnDrag(e); }
        public void OnDrag(PointerEventData e)
        {
            if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,e.position,e.pressEventCamera,out var p))return;
            var r=rectTransform.rect;Saturation=Mathf.Clamp01((p.x-r.xMin)/r.width);Value=Mathf.Clamp01((p.y-r.yMin)/r.height);
            Picked?.Invoke(SelectedColor);SetVerticesDirty();
        }
        private void Update()
        {
            if(EventSystem.current?.currentSelectedGameObject!=gameObject)return;
            var k=Keyboard.current;var pad=Gamepad.current;
            if((k?.tabKey.wasPressedThisFrame==true || pad?.rightShoulder.wasPressedThisFrame==true) && nextControl){EventSystem.current.SetSelectedGameObject(nextControl.gameObject);return;}
            float x=(k?.rightArrowKey.wasPressedThisFrame==true || pad?.dpad.right.wasPressedThisFrame==true?1:0)-(k?.leftArrowKey.wasPressedThisFrame==true || pad?.dpad.left.wasPressedThisFrame==true?1:0);
            float y=(k?.upArrowKey.wasPressedThisFrame==true || pad?.dpad.up.wasPressedThisFrame==true?1:0)-(k?.downArrowKey.wasPressedThisFrame==true || pad?.dpad.down.wasPressedThisFrame==true?1:0);
            if(x==0 && y==0)return;
            Saturation=Mathf.Clamp01(Saturation+x*.025f);Value=Mathf.Clamp01(Value+y*.025f);Picked?.Invoke(SelectedColor);SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;
            for(int y=0;y<12;y++)for(int x=0;x<12;x++)
            {
                int n=vh.currentVertCount;
                foreach(var d in new[]{new Vector2(x,y),new Vector2(x+1,y),new Vector2(x+1,y+1),new Vector2(x,y+1)})
                {var t=d/12;vh.AddVert(r.min+Vector2.Scale(t,r.size),Color.HSVToRGB(Hue,t.x,t.y),Vector2.zero);}
                vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
            }
            Vector2 center=r.min+Vector2.Scale(new Vector2(Saturation,Value),r.size);
            for(int i=0;i<4;i++)
            {
                float a=i*Mathf.PI*.5f;var tangent=new Vector2(Mathf.Cos(a),Mathf.Sin(a));var normal=new Vector2(-tangent.y,tangent.x);
                int n=vh.currentVertCount;var p=center+tangent*9;
                vh.AddVert(p+normal*9,Color.white,Vector2.zero);vh.AddVert(p-normal*9,Color.white,Vector2.zero);
                vh.AddVert(p-normal*9-tangent*2,Color.white,Vector2.zero);vh.AddVert(p+normal*9-tangent*2,Color.white,Vector2.zero);
                vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
            }
        }
    }
}
