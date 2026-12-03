using UnityEngine;
using UnityEngine.UI;

namespace HoAndTheBells.Combat
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class AttackTrailGraphic : MaskableGraphic
    {
        public CatFighter fighter;
        private void Update()
        {canvasRenderer.cull=!fighter || !fighter.Busy || Time.timeScale<=0;SetVerticesDirty();}
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();if(!fighter || !fighter.Busy)return;
            float progress=fighter.Progress;
            float alpha=Mathf.Sin(Mathf.PI*Mathf.InverseLerp(.15f,.72f,progress));
            if(progress<.15f || progress>.72f)return;
            var rect=rectTransform.rect;float center=rect.height*.06f;
            const int count=18;
            for(int i=0;i<count;i++)
            {
                float t=(float)i/(count-1),angle=Mathf.Lerp(-2.7f,-.35f,t)+progress*.4f;
                Vector2 outer=new Vector2(Mathf.Cos(angle)*rect.width*.39f,Mathf.Sin(angle)*rect.height*.36f+center);
                Vector2 inner=outer*.94f;
                Color tint=new Color(.9f,.97f,1,alpha*.28f*Mathf.Sin(t*Mathf.PI));int index=vh.currentVertCount;
                vh.AddVert(outer,tint,Vector2.zero);vh.AddVert(inner,tint,Vector2.zero);
                if(i>0){vh.AddTriangle(index-2,index-1,index);vh.AddTriangle(index,index-1,index+1);}
            }
        }
    }
}
