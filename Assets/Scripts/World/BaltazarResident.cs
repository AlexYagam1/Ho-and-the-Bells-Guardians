using HoAndTheBells.NPC;
using UnityEngine;
namespace HoAndTheBells.World
{
    public sealed class BaltazarResident:MonoBehaviour
    {
        public GameObject resident;
        public CatAppearance appearance;
        private void OnEnable()
        {
            CampaignStore.Changed+=Refresh;
            if(appearance)appearance.VisualChanged+=PutNeedleAway;
        }
        private void Start()=>Refresh();
        public void Refresh()
        {
            bool visible=CampaignStore.Active && CampaignStore.Data.finished && !(CampaignScene.Instance?.Sequencing??false);
            if(resident && resident.activeSelf!=visible)resident.SetActive(visible);
            if(visible)PutNeedleAway();
        }
        private void PutNeedleAway()
        {
            if(!appearance)return;
            foreach(var r in appearance.GetComponentsInChildren<SkinnedMeshRenderer>(true))if(r.name=="Agulha")r.gameObject.SetActive(false);
        }
        private void OnDisable()
        {
            CampaignStore.Changed-=Refresh;
            if(appearance)appearance.VisualChanged-=PutNeedleAway;
        }
    }
}
