using UnityEngine.UI;
namespace HoAndTheBells.Combat
{
    // Compatibility for older scenes/prefabs; attacks now use the world-space arc.
    public sealed class AttackTrailGraphic : MaskableGraphic
    {
        public CatFighter fighter;
        protected override void OnEnable(){base.OnEnable();enabled=false;canvasRenderer.Clear();}
        protected override void OnPopulateMesh(VertexHelper vh)=>vh.Clear();
    }
}
