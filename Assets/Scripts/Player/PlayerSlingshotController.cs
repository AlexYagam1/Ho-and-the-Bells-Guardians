using System.Collections.Generic;
using HoAndTheBells.Combat;
using HoAndTheBells.Party;
using HoAndTheBells.UI;
using HoAndTheBells.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HoAndTheBells.Player
{
    [DefaultExecutionOrder(-180)]
    public sealed class PlayerSlingshotController : MonoBehaviour
    {
        public event System.Action<SlingshotSite> Landed;
        private SlingshotSite landedSite;
        public enum Stage {Idle,Preparing,Selecting,Flying,Falling,Returning}
        public Stage Phase {get;private set;}
        public bool Active=>Phase!=Stage.Idle;
        public bool Selecting=>Phase==Stage.Preparing || Phase==Stage.Selecting;
        public bool TargetValid {get;private set;}
        public Vector3 TargetPoint {get;private set;}
        public SlingshotArc Preview {get;private set;}
        public SlingshotSite Site {get;private set;}
        private AdventurePlayerInput input;
        private AdventurePlayerMotor motor;
        private CharacterController capsule;
        private CatFighter fighter;
        private CatHealth health;
        private PartyController party;
        private NeedleTipAnchor tip;
        private SlingshotCameraRig cameraRig;
        private SlingshotGuides guides;
        private Canvas canvas;
        private Text label;
        private Vector3 originalPosition,prepareFrom,flightVelocity;
        private Quaternion originalRotation;
        private float phaseTime,flightTime,previewAt,stepOffset;
        private int enteredFrame;
        private bool hasPoint;
        private string reason;
        private readonly List<Collider> ignored=new List<Collider>();
        private void Start()
        {
            input=GetComponent<AdventurePlayerInput>();motor=GetComponent<AdventurePlayerMotor>();capsule=GetComponent<CharacterController>();
            fighter=GetComponent<CatFighter>();health=GetComponent<CatHealth>();party=GetComponent<PartyController>();
            if(!GetComponent<FlightYarnTrail>())gameObject.AddComponent<FlightYarnTrail>();
            tip=gameObject.AddComponent<NeedleTipAnchor>();tip.Configure(party.appearance);
            cameraRig=gameObject.AddComponent<SlingshotCameraRig>();
            var root=new GameObject("Guias do estilingue");guides=root.AddComponent<SlingshotGuides>();root.SetActive(false);
            canvas=GameUi.Canvas("Interação com estilingue",65);
            label=GameUi.Label("",canvas.transform,new Vector2(.18f,.06f),new Vector2(.82f,.17f),24);label.alignment=TextAnchor.MiddleCenter;
        }
        private void Update()
        {
            if(!input || !health)return;
            if(Active && (!Site || input.SceneTransitionActive || health.Current<=0)){Abort();return;}
            if(Time.timeScale<=0)return;
            if(!Active)
            {
                var site=input.HasControl && !party.Busy && fighter.IsNeedle && motor.IsGrounded?
                    AimQuery.Interaction(Camera.main,2.5f,transform) as SlingshotSite:null;
                label.text=site?"Botão direito — puxar a corda com a agulha":"";
                if(site && Mouse.current?.rightButton.wasPressedThisFrame==true)TryBegin(site);
                return;
            }
            phaseTime+=Time.deltaTime;
            if(Selecting && enteredFrame!=Time.frameCount && Application.isFocused && Mouse.current?.rightButton.wasPressedThisFrame==true){CancelSelection();return;}
            switch(Phase)
            {
                case Stage.Preparing:Prepare();break;
                case Stage.Selecting:
                    if(Time.unscaledTime>=previewAt){previewAt=Time.unscaledTime+.08f;PreviewMouse();}
                    if(hasPoint && TargetValid && Application.isFocused && Mouse.current?.leftButton.wasPressedThisFrame==true && !OverButton())TryLaunch(TargetPoint);
                    break;
                case Stage.Flying:case Stage.Falling:AdvanceFlight(Time.deltaTime);break;
                case Stage.Returning:if(phaseTime>=Site.settings.returnSeconds)Finish();break;
            }
        }
        public bool TryBegin(SlingshotSite site)
        {
            if(Active || !site || site.User || party.Busy || !fighter.IsNeedle || !motor.IsGrounded || health.Current<=0 || SettingsMenu.IsOpen ||
                !AimQuery.IsAimedAt(site,site.settings.interactionRange,transform))return false;
            if(!SlingshotTrajectory.ClearAt(site.launch.position,capsule) || !SlingshotTrajectory.ClearSegment(transform.position,site.approach.position,capsule) ||
                !SlingshotTrajectory.ClearSegment(site.approach.position,site.launch.position,capsule))return false;
            Site=site;originalPosition=prepareFrom=transform.position;originalRotation=transform.rotation;
            stepOffset=capsule.stepOffset;
            GetComponent<PlayerCombatController>()?.Cancel();motor.ClearExternalMotion();
            IgnoreCompanions(true);input.SetSlingshotActive(true,true);enteredFrame=Time.frameCount;SetPhase(Stage.Preparing);
            cameraRig.Begin(site);site.Attach(this);guides.Show(site,transform);label.text="Puxando a corda… · Esc para cancelar";Animate("Idle");return true;
        }
        private void Prepare()
        {
            float t=Mathf.Clamp01(phaseTime/Site.settings.prepareSeconds);
            var destination=t<.45f?Vector3.Lerp(prepareFrom,Site.approach.position,Mathf.SmoothStep(0,1,t/.45f)):
                Vector3.Lerp(Site.approach.position,Site.launch.position,Mathf.SmoothStep(0,1,(t-.45f)/.55f));
            capsule.Move(destination-transform.position);transform.rotation=Quaternion.Slerp(originalRotation,Site.transform.rotation,Mathf.SmoothStep(0,1,t));
            if(t>=1){SetPhase(Stage.Selecting);PreviewMouse();}
        }
        private void PreviewMouse()
        {
            hasPoint=false;TargetValid=false;reason="Escolha um destino no setor tracejado · Esc para cancelar";
            if(Mouse.current!=null)
            {
                var ray=Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());float distance=float.PositiveInfinity;
                foreach(var hit in Physics.RaycastAll(ray,300,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                    if(!SlingshotTrajectory.Ignore(hit.collider,transform) && hit.distance<distance){distance=hit.distance;TargetPoint=hit.point;hasPoint=true;}
            }
            var arc=default(SlingshotArc);
            if(hasPoint)
            {
                TargetValid=SlingshotTrajectory.TryPlan(Site,capsule,TargetPoint,motor.ScriptedGravity,out arc,out reason);
                if(arc.duration<=0)arc=SlingshotTrajectory.Calculate(transform.position,TargetPoint,motor.ScriptedGravity,Site.settings);
            }
            Preview=arc;guides.Aim(TargetPoint,arc,TargetValid,hasPoint);label.text=reason;
            label.color=TargetValid?new Color(.3f,1,.95f):GameUi.Cream;
        }
        public bool TryLaunch(Vector3 point)
        {
            if(Phase!=Stage.Selecting || Time.timeScale<=0 || SettingsMenu.IsOpen ||
                !SlingshotTrajectory.TryPlan(Site,capsule,point,motor.ScriptedGravity,out var arc,out reason))return false;
            Preview=arc;TargetPoint=arc.landing;TargetValid=true;flightTime=0;flightVelocity=arc.velocity;
            capsule.stepOffset=0;SetPhase(Stage.Flying);Site.Release();guides.Hide();label.text="";input.SetSlingshotActive(true,false);cameraRig.Fly();Animate("Jump");
            GetComponent<HoAndTheBells.Audio.MovementAudio>()?.PlayCue(HoAndTheBells.Audio.MovementCue.Jump);return true;
        }
        private void AdvanceFlight(float dt)
        {
            float remaining=dt;
            while(remaining>0 && (Phase==Stage.Flying || Phase==Stage.Falling))
            {
                float step=Mathf.Min(.015f,remaining);remaining-=step;
                var before=transform.position;Vector3 destination;
                if(Phase==Stage.Flying)
                {
                    flightTime=Mathf.Min(flightTime+step,Preview.duration);flightVelocity=Preview.Velocity(flightTime);
                    destination=Preview.Point(flightTime);
                }
                else {destination=before+flightVelocity*step-Vector3.up*(motor.ScriptedGravity*step*step*.5f);flightVelocity-=Vector3.up*(motor.ScriptedGravity*step);}
                var flags=capsule.Move(destination-before);
                if((flags&CollisionFlags.Below)!=0 && flightVelocity.y<=0){if(Phase==Stage.Flying && Vector3.Distance(transform.position,Preview.landing)<1.5f)landedSite=Site;BeginReturn();break;}
                if(Phase==Stage.Flying && ((transform.position-destination).sqrMagnitude>.0064f || flightTime>=Preview.duration))
                {SetPhase(Stage.Falling);flightVelocity=new Vector3(0,Mathf.Min(0,flightVelocity.y),0);}
                if((flags&CollisionFlags.Above)!=0)flightVelocity.y=Mathf.Min(0,flightVelocity.y);
                if((flags&CollisionFlags.Sides)!=0)flightVelocity=new Vector3(0,flightVelocity.y,0);
            }
            if(Phase==Stage.Flying || Phase==Stage.Falling)Animate(flightVelocity.y>0?"Jump":"FallDoubleJump");
            var island=GetComponent<PlayerSafeGround>()?.Island;
            if(island && transform.position.y<island.VoidHeight)Abort();
        }
        public bool TryCancelSelection(){if(!Selecting)return false;CancelSelection();return true;}
        private void CancelSelection()
        {
            Site.Release();guides.Hide();
            var point=SlingshotTrajectory.ClearAt(originalPosition,capsule)?originalPosition:Site.approach.position;
            if(SlingshotTrajectory.ClearAt(point,capsule)){capsule.enabled=false;transform.SetPositionAndRotation(point,originalRotation);capsule.enabled=true;Physics.SyncTransforms();}
            BeginReturn();
        }
        private void BeginReturn()
        {
            SetPhase(Stage.Returning);cameraRig.Exit();input.SetSlingshotActive(true,false);label.text="";Animate("Idle");
            motor.ClearExternalMotion();GetComponent<PlayerSafeGround>()?.ResetHistory();
        }
        private void Finish()
        {
            foreach(var follower in party.Followers.Values)
                if(follower && Vector3.Distance(follower.transform.position,transform.position)>7 && PartyController.TryPlaceNear(transform.position,out var safe))
                    follower.RestoreMotion(new MotionSnapshot {position=safe,rotation=transform.rotation,verticalSpeed=-2,airJumpAvailable=true});
            cameraRig.Finish();capsule.stepOffset=stepOffset;IgnoreCompanions(false);motor.ClearExternalMotion();input.SetSlingshotActive(false);Site=null;SetPhase(Stage.Idle);if(landedSite){var completed=landedSite;landedSite=null;Landed?.Invoke(completed);}
        }
        public void Abort()
        {
            landedSite=null;if(!Active)return;
            if(Site)Site.Release();if(guides)guides.Hide();if(label)label.text="";
            if(cameraRig)cameraRig.Finish();capsule.stepOffset=stepOffset;IgnoreCompanions(false);motor.ClearExternalMotion();
            input.SetSlingshotActive(false);Site=null;SetPhase(Stage.Idle);
        }
        public bool TryGetNeedleTip(out Vector3 point)=>tip.TryGet(out point);
        private void SetPhase(Stage value){Phase=value;phaseTime=0;}
        private void Animate(string state)
        {
            var animator=fighter.Animator;if(!animator)return;
            animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;animator.SetFloat("Speed",0);animator.SetBool("Airborne",state!="Idle");
            if(!animator.GetCurrentAnimatorStateInfo(0).IsName(state))animator.CrossFadeInFixedTime(state,.07f);
        }
        private void IgnoreCompanions(bool ignore)
        {
            if(ignore)
            {
                foreach(var target in CombatTarget.All)if(target && target.Faction==CombatFaction.Party && target.transform!=transform)
                    foreach(var collider in target.GetComponentsInChildren<Collider>()){Physics.IgnoreCollision(capsule,collider,true);ignored.Add(collider);}
            }
            else {foreach(var collider in ignored)if(collider)Physics.IgnoreCollision(capsule,collider,false);ignored.Clear();}
        }
        private static bool OverButton()
        {
            if(!EventSystem.current || Mouse.current==null)return false;
            var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=Mouse.current.position.ReadValue()},hits);
            return hits.Exists(h=>h.gameObject.GetComponentInParent<Selectable>());
        }
        private void OnDisable()=>Abort();
        private void OnDestroy(){if(guides)Destroy(guides.gameObject);if(canvas)Destroy(canvas.gameObject);}
    }
}
