using UnityEngine;
namespace HoAndTheBells.World
{
    public sealed class GemPortalRelic : MonoBehaviour
    {
        public string gemId;
        private Renderer[] renderers;
        private MaterialPropertyBlock block;
        private bool initialized,owned;
        private void Awake(){renderers=GetComponentsInChildren<Renderer>();block=new MaterialPropertyBlock();}
        private void Update()
        {
            bool next=GemProgress.Has(gemId);
            if(!initialized || next!=owned)
            {
                initialized=true;owned=next;
                foreach(var renderer in renderers)for(int i=0;i<renderer.sharedMaterials.Length;i++)
                {
                    var material=renderer.sharedMaterials[i];block.Clear();block.SetColor("_BaseColor",owned?material.GetColor("_BaseColor"):new Color(.07f,.08f,.1f));
                    block.SetColor("_EmissionColor",owned?material.GetColor("_EmissionColor"):Color.black);renderer.SetPropertyBlock(block,i);
                }
            }
            transform.Rotate(Vector3.up,35*Time.deltaTime,Space.World);
        }
    }
}
