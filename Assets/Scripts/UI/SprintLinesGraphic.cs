using HoAndTheBells.Player;
using UnityEngine;
using UnityEngine.UI;

namespace HoAndTheBells.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SprintLinesGraphic : MaskableGraphic
    {
        public PlayerCameraMotion motion;
        private float opacity;
        private void Update()
        {
            float goal=motion && motion.Sprinting && GamePreferences.SpeedLines && !SettingsMenu.IsOpen ? .3f : 0;
            opacity=Mathf.MoveTowards(opacity,goal,Time.unscaledDeltaTime*2);
            canvasRenderer.cull=opacity<=0;
            if(opacity>0 || goal>0)SetVerticesDirty(); else canvasRenderer.cull=true;
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); canvasRenderer.cull=opacity<=0;
            if(opacity<=0)return;
            var rect=rectTransform.rect;
            for(int i=0;i<24;i++)
            {
                float angle=i*Mathf.PI*2/24+.025f*Mathf.Sin(Time.time*.8f+i);
                var direction=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                float distance=Mathf.Min(rect.width*.51f/Mathf.Max(.001f,Mathf.Abs(direction.x)),rect.height*.51f/Mathf.Max(.001f,Mathf.Abs(direction.y)));
                var edge=direction*distance;
                float length=.17f+.05f*Mathf.Sin(Time.time*3+i*7);
                var start=edge*(1-length);var normal=new Vector2(-direction.y,direction.x)*5f;
                int n=vh.currentVertCount;
                var tint=new Color(.85f,.95f,1,opacity*(.5f+.5f*Mathf.Sin(i*3.2f)*Mathf.Sin(i*3.2f)));
                vh.AddVert(start-normal,tint,Vector2.zero);vh.AddVert(start+normal,tint,Vector2.zero);
                vh.AddVert(edge+normal,tint,Vector2.zero);vh.AddVert(edge-normal,tint,Vector2.zero);
                vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
            }
        }
    }
}
