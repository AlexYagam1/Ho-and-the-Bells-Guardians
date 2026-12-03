using UnityEngine;
namespace HoAndTheBells.World
{
    public sealed class CampaignPropMotion : MonoBehaviour
    {
        public float turn=20,bob=.08f;
        private Vector3 origin;
        private void Awake()=>origin=transform.localPosition;
        private void Update(){transform.Rotate(Vector3.up,turn*Time.deltaTime,Space.Self);transform.localPosition=origin+Vector3.up*(Mathf.Sin(Time.time*1.8f)*bob);}
    }
}
