using HoAndTheBells.Party;
using UnityEngine;

namespace HoAndTheBells.Combat
{
    public sealed class BreakableBarrel : CombatTarget
    {
        public string persistentId;
        public CombatSettings settings;
        public GameObject heartPrefab,coinPrefab;
        public int Hits {get;private set;}
        public override CombatFaction Faction=>CombatFaction.Neutral;
        public override bool IsAlive=>Hits<3;
        public override Vector3 AimPoint=>transform.position+Vector3.up*.5f;
        private int lastAttack;
        private float brokenAt;
        private Vector3 size;
        private void Start()
        {if(!string.IsNullOrEmpty(persistentId) && PartySession.BrokenBarrels.Contains(persistentId))gameObject.SetActive(false);}
        public override bool ReceiveHit(AttackImpact impact)
        {
            if(!IsAlive || impact.id==lastAttack)return false;
            lastAttack=impact.id;Hits++;
            if(Hits<3)return true;
            brokenAt=Time.time;size=transform.localScale;
            if(!string.IsNullOrEmpty(persistentId))PartySession.BrokenBarrels.Add(persistentId);
            var sound=GetComponent<AudioSource>();if(sound && settings && settings.breakClip){sound.outputAudioMixerGroup=settings.audioOutput;sound.PlayOneShot(settings.breakClip,.8f);}
            float roll=Random.value;
            var prefab=roll<.25f?heartPrefab:roll<.75f?coinPrefab:null;
            if(prefab)Instantiate(prefab,transform.position+Vector3.up*.65f,Quaternion.identity);
            foreach(var collider in GetComponentsInChildren<Collider>())collider.enabled=false;
            Destroy(gameObject,1);return true;
        }
        private void Update()
        {if(!IsAlive)transform.localScale=size*(1-Mathf.Clamp01((Time.time-brokenAt)/.15f));}
    }
}
