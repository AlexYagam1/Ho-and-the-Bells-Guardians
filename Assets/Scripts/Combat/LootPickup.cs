using HoAndTheBells.Party;
using UnityEngine;

namespace HoAndTheBells.Combat
{
    public sealed class LootPickup : MonoBehaviour
    {
        public bool heart;
        public CombatSettings settings;
        public float lifetime=60;
        private Vector3 origin;
        private float born;
        private bool collected;
        private void Start(){origin=transform.position;born=Time.time;}
        private void Update()
        {
            if(Time.timeScale<=0 || collected)return;
            transform.position=origin+Vector3.up*(Mathf.Sin((Time.time-born)*3)*.12f);
            transform.Rotate(0,70*Time.deltaTime,0,Space.World);
            if(Time.time-born>=lifetime){Destroy(gameObject);return;}
            var player=PartyController.Instance;
            if(player && Vector3.Distance(player.transform.position+Vector3.up*.6f,transform.position)<1.2f)Collect();
        }
        public bool Collect()
        {
            if(collected)return false;collected=true;
            if(heart)PartySession.CollectHeart();else PartySession.AddCoin();
            var sound=GetComponent<AudioSource>();
            if(sound && settings && settings.pickupClip){sound.outputAudioMixerGroup=settings.audioOutput;sound.PlayOneShot(settings.pickupClip,.65f);}
            foreach(var renderer in GetComponentsInChildren<Renderer>())renderer.enabled=false;
            Destroy(gameObject,1);return true;
        }
    }
}
