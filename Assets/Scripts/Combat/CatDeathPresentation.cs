using System.Collections.Generic;
using System.Linq;
using HoAndTheBells.NPC;
using HoAndTheBells.Party;
using UnityEngine;
using UnityEngine.Rendering;

namespace HoAndTheBells.Combat
{
    // A visual-only actor survives removal or reuse of the living gameplay actor.
    public sealed class CatDeathPresentation : MonoBehaviour
    {
        private static readonly Dictionary<(CatAppearance,string),CatDeathPresentation> active=new Dictionary<(CatAppearance,string),CatDeathPresentation>();
        public Animator Animator {get;private set;}
        public float Duration {get;private set;}
        public float Elapsed=>Time.time-started;
        private CatAppearance source;
        private string characterId;
        private ParticleSystem particles;
        private Vector3 originalScale;
        private float started;
        private bool particlesPlayed;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()=>active.Clear();
        public static CatDeathPresentation Play(CatAppearance source,string characterId=null,ParticleSystem particles=null)
        {
            if(!source)return null;
            var key=(source,characterId??"");
            if(active.TryGetValue(key,out var previous) && previous)return previous;
            var originalAnimator=source.GetComponent<Animator>();
            if(!originalAnimator || !originalAnimator.HasState(0,Animator.StringToHash("Die")))return null;
            var visual=Instantiate(source.gameObject,source.transform.position,source.transform.rotation);
            visual.name="Morte — "+(characterId??source.name);visual.transform.localScale=source.transform.lossyScale;
            // Keep the cloned skeleton/Animator, but no appearance, equipment or locomotion writers.
            foreach(var behaviour in visual.GetComponentsInChildren<MonoBehaviour>(true)){behaviour.enabled=false;Destroy(behaviour);}
            foreach(var collider in visual.GetComponentsInChildren<Collider>(true))Destroy(collider);
            foreach(var renderer in visual.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                renderer.forceRenderingOff=false;renderer.shadowCastingMode=ShadowCastingMode.On;
                renderer.SetPropertyBlock(null);renderer.updateWhenOffscreen=true;
            }
            visual.SetActive(true);
            var presentation=visual.AddComponent<CatDeathPresentation>();
            presentation.source=source;presentation.characterId=characterId;presentation.particles=particles;
            presentation.originalScale=visual.transform.localScale;presentation.started=Time.time;
            presentation.Animator=visual.GetComponent<Animator>();
            var animator=presentation.Animator;animator.enabled=true;animator.applyRootMotion=false;
            animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;animator.speed=1;animator.Rebind();
            animator.Play("Die",0,0);animator.Update(0);
            var clip=animator.runtimeAnimatorController.animationClips.First(c=>c.name=="Die");
            presentation.Duration=clip.length;active[key]=presentation;return presentation;
        }
        private void Update()
        {
            if(!string.IsNullOrEmpty(characterId) && PartySession.Member(characterId).Available)
            {Destroy(gameObject);return;}
            float disappearAt=Duration+.3f;
            if(Elapsed<disappearAt)return;
            if(!particlesPlayed){particlesPlayed=true;if(particles)particles.Play();}
            transform.localScale=originalScale*(1-Mathf.Clamp01((Elapsed-disappearAt)/.2f));
            if(Elapsed>=disappearAt+.2f)Destroy(gameObject);
        }
        private void OnDestroy()
        {
            var key=(source,characterId??"");
            if(active.TryGetValue(key,out var current) && current==this)active.Remove(key);
        }
    }
}
