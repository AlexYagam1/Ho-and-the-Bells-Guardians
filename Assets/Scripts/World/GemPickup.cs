using HoAndTheBells.Party;
using UnityEngine;
namespace HoAndTheBells.World
{
    public sealed class GemPickup : MonoBehaviour
    {
        public GemDefinition gem;
        public Transform visual;
        public TextMesh collectedLabel;
        private Vector3 rest;
        private bool collected;
        private void Start(){rest=visual.localPosition;UpdateOwned();}
        private void UpdateOwned()
        {
            collected=GemProgress.Has(gem.id);visual.gameObject.SetActive(!collected);
            if(collectedLabel)collectedLabel.gameObject.SetActive(collected);
        }
        private void Update()
        {
            if(!collected)
            {
                visual.Rotate(Vector3.up,55*Time.deltaTime,Space.World);visual.localPosition=rest+Vector3.up*(Mathf.Sin(Time.time*2)*.12f);
                var p=PartyController.Instance;
                if(p && p.GetComponent<HoAndTheBells.Player.CatHealth>().Current>0 && Vector3.Distance(p.transform.position,transform.position)<2)
                    Collect();
            }
            if(collectedLabel && collectedLabel.gameObject.activeSelf && Camera.main)collectedLabel.transform.rotation=Camera.main.transform.rotation;
        }
        public bool Collect(){if(collected || !gem)return false;bool granted=GemProgress.Grant(gem.id);UpdateOwned();return granted;}
    }
}
