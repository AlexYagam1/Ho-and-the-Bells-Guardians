using HoAndTheBells.World;
using HoAndTheBells.Party;
using HoAndTheBells.Combat;
using UnityEngine;
namespace HoAndTheBells.Player
{
    [DefaultExecutionOrder(-110)]
    public sealed class YarnAnchorFlight : MonoBehaviour
    {
        public bool Active {get;private set;}
        public event System.Action<YarnAnchor> Landed;
        private SlingshotArc arc;
        private float elapsed,oldStep,cooldown;
        private bool falling;
        private Vector3 velocity;
        private CharacterController capsule;
        private AdventurePlayerMotor motor;
        private AdventurePlayerInput input;
        private YarnAnchor anchor;
        private LineRenderer line;
        private LineRenderer[] guides;
        private Material guideMaterial;
        private SlingshotSettings trajectorySettings;
        private float previewAt;
        public bool TryPlan(YarnAnchor target,out SlingshotArc result)
        {
            result=default;capsule=GetComponent<CharacterController>();motor=GetComponent<AdventurePlayerMotor>();
            if(!target || !target.landing || !SlingshotTrajectory.SafeLanding(target.landing.position,capsule,out var root))return false;
            if(!trajectorySettings){trajectorySettings=ScriptableObject.CreateInstance<SlingshotSettings>();trajectorySettings.minimumApex=3;trajectorySettings.apexPerMetre=.25f;}
            result=SlingshotTrajectory.Calculate(transform.position,root,motor.ScriptedGravity,trajectorySettings);
            var before=result.origin;for(int i=1;i<=100;i++){var next=result.Point(result.duration*i/100);if(!SlingshotTrajectory.ClearSegment(before,next,capsule))return false;before=next;}
            return true;
        }
        public void PreviewAnchor(YarnAnchor target,bool rangeReady)
        {
            if(Time.unscaledTime<previewAt)return;previewAt=Time.unscaledTime+.1f;
            bool valid=TryPlan(target,out var preview);if(preview.duration<=0){HidePreview();return;}
            if(guides==null)
            {
                var material=GetComponent<YarnAbility>()?.line?.sharedMaterial;guideMaterial=material?new Material(material):new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                guides=new LineRenderer[20];for(int i=0;i<guides.Length;i++){var go=new GameObject("Prévia tracejada do impulso");go.transform.SetParent(transform,false);var l=go.AddComponent<LineRenderer>();l.sharedMaterial=guideMaterial;l.positionCount=2;l.startWidth=l.endWidth=.035f;guides[i]=l;}
            }
            var color=valid?(rangeReady?new Color(.1f,1,.7f):new Color(1,.7f,.2f)):new Color(1,.15f,.1f);guideMaterial.SetColor("_BaseColor",color);
            for(int i=0;i<guides.Length;i++){var l=guides[i];l.enabled=true;l.startColor=l.endColor=color;l.SetPosition(0,preview.Point(preview.duration*i/guides.Length));l.SetPosition(1,preview.Point(preview.duration*(i+.6f)/guides.Length));}
        }
        public void HidePreview(){if(guides!=null)foreach(var guide in guides)if(guide)guide.enabled=false;}
        public bool Launch(YarnAnchor target)
        {
            if(Active || Time.time<cooldown || !TryPlan(target,out arc))return false;
            HidePreview();
            input=GetComponent<AdventurePlayerInput>();anchor=target;elapsed=0;falling=false;velocity=arc.velocity;oldStep=capsule.stepOffset;capsule.stepOffset=0;
            input.SetSlingshotActive(true);motor.ClearExternalMotion();Active=true;
            var visual=new GameObject("Linha de impulso");line=visual.AddComponent<LineRenderer>();line.sharedMaterial=GetComponent<YarnAbility>()?.line?.sharedMaterial;line.startWidth=line.endWidth=.035f;line.positionCount=2;
            return true;
        }
        private void Update()
        {
            if(!Active)return;
            if(!anchor || GetComponent<CatHealth>().Current<=0 || input.SceneTransitionActive || input.RecoveryActive){Abort();return;}
            if(Time.timeScale<=0)return;
            float remaining=Time.deltaTime;
            while(remaining>0 && Active)
            {
                float dt=Mathf.Min(.012f,remaining);remaining-=dt;elapsed+=dt;
                var goal=falling?transform.position+velocity*dt-Vector3.up*(motor.ScriptedGravity*dt*dt*.5f):arc.Point(Mathf.Min(elapsed,arc.duration));
                velocity=falling?velocity-Vector3.up*motor.ScriptedGravity*dt:arc.Velocity(elapsed);
                var flags=capsule.Move(goal-transform.position);
                if((flags&CollisionFlags.Below)!=0 && velocity.y<=0){var target=anchor;bool success=Vector3.Distance(transform.position,arc.landing)<1;Abort();if(success)Landed?.Invoke(target);break;}
                if(Vector3.Distance(goal,transform.position)>.08f || elapsed>=arc.duration){falling=true;velocity=new Vector3(0,Mathf.Min(0,velocity.y),0);}
                if((flags&CollisionFlags.Above)!=0)velocity.y=Mathf.Min(0,velocity.y);
            }
            if(line){line.SetPosition(0,transform.position+Vector3.up);line.SetPosition(1,anchor.transform.position);}
            var island=GetComponent<PlayerSafeGround>()?.Island;if(island && transform.position.y<island.VoidHeight)Abort();
        }
        public void Abort()
        {
            if(!Active)return;Active=false;cooldown=Time.time+1;capsule.stepOffset=oldStep;motor.ClearExternalMotion();input.SetSlingshotActive(false);if(line)Destroy(line.gameObject);
            GetComponent<PlayerSafeGround>()?.ResetHistory();
            var party=GetComponent<PartyController>();if(party)foreach(var f in party.Followers.Values)if(f && Vector3.Distance(f.transform.position,transform.position)>7 && PartyController.TryPlaceNear(transform.position,out var p))f.RestoreMotion(new MotionSnapshot{position=p,rotation=transform.rotation,verticalSpeed=-2,airJumpAvailable=true});
        }
        private void OnDisable()=>Abort();
        private void OnDestroy(){if(trajectorySettings)Destroy(trajectorySettings);if(guideMaterial)Destroy(guideMaterial);}
    }
}
