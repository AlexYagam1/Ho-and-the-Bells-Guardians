using System.Collections.Generic;
using System.Linq;
using HoAndTheBells.World;
using UnityEngine;
namespace HoAndTheBells.Combat
{
    public sealed class BossBombDispenser : MonoBehaviour
    {
        public enum DispenserState { Ready, Opening, Dropping, Fuse, Reloading, Disabled }
        public DesfiadorBoss boss;
        public Transform hatch, barrel;
        public Material effectMaterial;
        public AudioClip releaseClip, fuseClip, explosionClip, readyClip;
        public UnityEngine.Audio.AudioMixerGroup gameplay;
        public DispenserState State {get;private set;}
        public bool Ready=>State==DispenserState.Ready && boss && boss.IsAlive && !boss.EncounterFailed;
        public float Remaining {get;private set;}
        private float fallSpeed;
        private int serial;
        private Vector3 storedPosition, hatchPosition;
        private Renderer[] barrelRenderers;
        private Color[] barrelColors;
        private AudioSource audioSource;
        private readonly HashSet<int> exploded=new HashSet<int>();
        private void Start()
        {
            storedPosition=barrel.position;hatchPosition=hatch.localPosition;
            barrelRenderers=barrel.GetComponentsInChildren<Renderer>();
            barrelColors=barrelRenderers.Select(r=>r.sharedMaterial && r.sharedMaterial.HasProperty("_BaseColor")?r.sharedMaterial.GetColor("_BaseColor"):Color.white).ToArray();
            audioSource=gameObject.AddComponent<AudioSource>();audioSource.outputAudioMixerGroup=gameplay;audioSource.spatialBlend=.65f;audioSource.maxDistance=65;
            ResetEncounter();
        }
        public void ResetEncounter()
        {
            State=boss && boss.IsAlive?DispenserState.Ready:DispenserState.Disabled;Remaining=0;fallSpeed=0;
            if(barrel){barrel.position=storedPosition;barrel.gameObject.SetActive(State!=DispenserState.Disabled);Tint(Color.white);}
            if(hatch){hatch.localRotation=Quaternion.identity;hatch.localPosition=hatchPosition;}
            if(audioSource)audioSource.Stop();
        }
        public bool Activate()
        {
            if(!Ready || Time.timeScale<=0 || CampaignScene.Instance?.Sequencing==true)return false;
            State=DispenserState.Opening;Remaining=.45f;serial++;Play(releaseClip);return true;
        }
        private void Update()
        {
            if(!boss || !boss.IsAlive || boss.EncounterFailed){DisableEncounter();return;}
            if(Time.timeScale<=0 || CampaignScene.Instance?.Sequencing==true)return;
            float dt=Time.deltaTime;Remaining=Mathf.Max(0,Remaining-dt);
            if(State==DispenserState.Opening)
            {
                hatch.localRotation=Quaternion.Euler(0,0,Mathf.Lerp(0,85,1-Mathf.Clamp01(Remaining/.45f)));
                if(Remaining<=0){State=DispenserState.Dropping;fallSpeed=0;}
            }
            else if(State==DispenserState.Dropping)
            {
                fallSpeed+=20*dt;barrel.position=Vector3.MoveTowards(barrel.position,boss.arenaCenter+Vector3.up*.03f,fallSpeed*dt);
                if(barrel.position.y<=boss.arenaCenter.y+.04f){State=DispenserState.Fuse;Remaining=boss.settings.fuseSeconds;Play(fuseClip);}
            }
            else if(State==DispenserState.Fuse)
            {
                float progress=1-Mathf.Clamp01(Remaining/boss.settings.fuseSeconds);
                float pulse=Mathf.Sin((progress*progress*18+progress*8)*Mathf.PI)>.1f?1:0;
                Tint(Color.Lerp(Color.white,new Color(4,.2f,.04f),pulse));
                if(Remaining<=0)Explode();
            }
            else if(State==DispenserState.Reloading)
            {
                hatch.localRotation=Quaternion.RotateTowards(hatch.localRotation,Quaternion.identity,dt*160);
                if(Remaining<=0){State=DispenserState.Ready;barrel.position=storedPosition;barrel.gameObject.SetActive(true);Tint(Color.white);Play(readyClip);}
            }
        }
        private void Explode()
        {
            if(!exploded.Add(serial))return;
            Vector3 center=boss.arenaCenter;
            State=DispenserState.Reloading;Remaining=boss.settings.reloadSeconds;barrel.gameObject.SetActive(false);
            Play(explosionClip);BossEncounterVisuals.Burst(center+Vector3.up*.5f,new Color(1,.57f,.12f),effectMaterial,85,7);
            int id=AttackIds.Next();
            foreach(var enemy in CombatTarget.All.OfType<EnemyBrain>().Where(e=>e && e.IsAlive).ToArray())
                if(Vector3.Distance(enemy.AimPoint,center+Vector3.up*.8f)<=boss.settings.blastRadius)
                    enemy.ReceiveHit(new AttackImpact(id,boss.settings.minionDamage,transform,enemy.AimPoint));
            boss.ReceiveBomb(id,center,boss.settings.blastRadius);
        }
        public void DisableEncounter()
        {
            if(State==DispenserState.Disabled)return;bool preserveExplosion=State==DispenserState.Reloading;State=DispenserState.Disabled;
            if(barrel)barrel.gameObject.SetActive(false);if(audioSource && !preserveExplosion)audioSource.Stop();
        }
        private void Play(AudioClip clip){if(clip && audioSource)audioSource.PlayOneShot(clip,.8f);}
        private void Tint(Color color)
        {
            if(barrelRenderers==null)return;var block=new MaterialPropertyBlock();
            for(int i=0;i<barrelRenderers.Length;i++)if(barrelRenderers[i]){block.SetColor("_BaseColor",barrelColors[i]*color);barrelRenderers[i].SetPropertyBlock(block);}
        }
    }
    internal static class AttackIds
    {
        private static int value=1100000000;
        public static int Next()=>++value;
    }
}
