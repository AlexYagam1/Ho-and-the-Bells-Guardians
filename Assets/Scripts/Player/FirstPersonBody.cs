using System.Collections.Generic;
using HoAndTheBells.NPC;
using HoAndTheBells.Audio;
using UnityEngine;
using UnityEngine.Rendering;

namespace HoAndTheBells.Player
{
    [DefaultExecutionOrder(1000)]
    public sealed class FirstPersonBody : MonoBehaviour
    {
        public CatAppearance appearance;
        public Mesh[] backpackMeshes,needleMeshes;
        private readonly List<SkinnedMeshRenderer> originals=new List<SkinnedMeshRenderer>();
        private readonly List<SkinnedMeshRenderer> copies=new List<SkinnedMeshRenderer>();
        private AdventurePlayerInput input;
        private AdventurePlayerMotor motor;
        private DialogueCameraRig dialogue;
        private VoidCameraRig recovery;
        private Animator animator;
        private CatHealth health;
        private bool rebuilding,deathHidden;
        public bool ShowingFirstPerson {get;private set;}
        public int VisibleCopies=>copies.FindAll(c=>c && c.enabled).Count;
        private void Start()
        {
            input=GetComponent<AdventurePlayerInput>();motor=GetComponent<AdventurePlayerMotor>();
            health=GetComponent<CatHealth>();
            dialogue=FindAnyObjectByType<DialogueCameraRig>();recovery=GetComponent<VoidCameraRig>();
            if(!appearance)return;appearance.VisualChanged+=Rebuild;
            motor.MovementSound+=OnImpulse;Rebuild();
        }
        public void Rebuild()
        {
            if(!appearance || rebuilding)return;rebuilding=true;
            foreach(var copy in copies)if(copy)Destroy(copy.gameObject);
            originals.Clear();copies.Clear();animator=appearance.GetComponent<Animator>();
            foreach(var source in appearance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if(!source.gameObject.activeSelf)continue;
                if(deathHidden)source.forceRenderingOff=false;
                Mesh mesh=source.sharedMesh;
                if(source.name.StartsWith("G.Calda"))
                {
                    var meshes=appearance.needle?needleMeshes:backpackMeshes;
                    if(meshes==null || meshes.Length<=appearance.model || !meshes[appearance.model])continue;
                    mesh=meshes[appearance.model];
                }
                var node=new GameObject("First Person — "+source.name);node.transform.SetParent(transform,false);
                var copy=node.AddComponent<SkinnedMeshRenderer>();copy.sharedMesh=mesh;copy.bones=source.bones;copy.rootBone=source.rootBone;
                copy.sharedMaterials=source.sharedMaterials;copy.localBounds=source.localBounds;copy.shadowCastingMode=ShadowCastingMode.Off;
                copy.updateWhenOffscreen=false;copy.enabled=false;originals.Add(source);copies.Add(copy);
            }
            rebuilding=false;deathHidden=false;
        }
        private void OnImpulse(MovementCue cue)
        {
            if(!animator || !ShowingFirstPerson || cue==MovementCue.Dash)return;
            if(GetComponent<HoAndTheBells.Combat.CatFighter>()?.Busy??false)return;
            animator.SetBool("Airborne",true);animator.CrossFadeInFixedTime(cue==MovementCue.Jump?"Jump":"DoubleJump",.06f);
        }
        private void LateUpdate()
        {
            if(!appearance || !input)return;
            bool dead=health && health.Current<=0;
            if(dead!=deathHidden){foreach(var renderer in originals)if(renderer)renderer.forceRenderingOff=dead;deathHidden=dead;}
            if(dead){ShowingFirstPerson=false;foreach(var copy in copies)if(copy)copy.enabled=false;return;}
            if(!appearance.gameObject.activeSelf)appearance.gameObject.SetActive(true);
            bool first=!input.SlingshotActive && !input.DialogueActive && !input.RecoveryActive && !input.PortalActive && !input.RecruitmentActive && !input.ShowcaseActive &&
                !(dialogue && dialogue.VisualVisible) && !(recovery && recovery.Active);
            ShowingFirstPerson=first;
            if(animator)animator.cullingMode=first?AnimatorCullingMode.AlwaysAnimate:AnimatorCullingMode.CullUpdateTransforms;
            for(int i=0;i<copies.Count;i++)
            {
                var source=originals[i];var copy=copies[i];if(!source || !copy)continue;
                source.shadowCastingMode=first?ShadowCastingMode.ShadowsOnly:ShadowCastingMode.On;
                copy.enabled=first && source.gameObject.activeInHierarchy;
                copy.transform.SetPositionAndRotation(source.transform.position,source.transform.rotation);copy.transform.localScale=source.transform.lossyScale;
            }
            if(!first || Time.timeScale<=0 || !animator || (GetComponent<HoAndTheBells.Combat.CatFighter>()?.Busy??false))return;
            animator.SetFloat("Speed",Vector3.ProjectOnPlane(GetComponent<CharacterController>().velocity,Vector3.up).magnitude,.1f,Time.deltaTime);
            animator.SetBool("Airborne",!motor.IsGrounded);
            var state=animator.GetCurrentAnimatorStateInfo(0);
            if(motor.IsGrounded)
            {
                if(state.IsName("Jump") || state.IsName("DoubleJump") || state.IsName("FallJump") || state.IsName("FallDoubleJump"))animator.CrossFadeInFixedTime("Idle",.08f);
            }
            else
            {
                bool second=motor.IsAirImpulsing;bool falling=motor.CaptureMotion().verticalSpeed<0;
                string wanted=falling?(second?"FallDoubleJump":"FallJump"):(second?"DoubleJump":"Jump");
                if(!state.IsName(wanted) && !(animator.IsInTransition(0) && animator.GetNextAnimatorStateInfo(0).IsName(wanted)))animator.CrossFadeInFixedTime(wanted,.06f);
            }
        }
        private void OnDestroy()
        {
            if(appearance)appearance.VisualChanged-=Rebuild;if(motor)motor.MovementSound-=OnImpulse;
            foreach(var copy in copies)if(copy)Destroy(copy.gameObject);
        }
    }
}
