using HoAndTheBells.World;
using HoAndTheBells.Party;
using HoAndTheBells.Combat;
using UnityEngine;
namespace HoAndTheBells.Player
{
 public struct AnchorLiftPlan
 {
  public Vector3 origin,riseEnd,entryEnd,landing;public float upSeconds,entrySeconds,fallSeconds,gravity;
  public float duration=>upSeconds+entrySeconds+fallSeconds;
  public Vector3 Point(float time)
  {if(time<upSeconds)return Vector3.Lerp(origin,riseEnd,time/upSeconds);time-=upSeconds;if(time<entrySeconds)return Vector3.Lerp(riseEnd,entryEnd,time/entrySeconds);time-=entrySeconds;return entryEnd-Vector3.up*(.5f*gravity*Mathf.Min(time,fallSeconds)*Mathf.Min(time,fallSeconds));}
  public Vector3 Velocity(float time)=>time<upSeconds?(riseEnd-origin)/upSeconds:time<upSeconds+entrySeconds?(entryEnd-riseEnd)/entrySeconds:Vector3.down*gravity*(time-upSeconds-entrySeconds);
 }
 [DefaultExecutionOrder(-110)]
 public sealed class YarnAnchorFlight:MonoBehaviour
 {
  public enum LiftState{Idle,Ascending,Entering,Descending,Falling}
  public LiftState State{get;private set;}public bool Active=>State!=LiftState.Idle;public event System.Action<YarnAnchor> Landed;
  public float riseSpeed=8,entrySpeed=6,clearance=1.2f;
  private AnchorLiftPlan plan;public AnchorLiftPlan Plan=>plan;
  private float elapsed,oldStep,cooldown,previewAt;private Vector3 velocity;private CharacterController capsule;private AdventurePlayerMotor motor;private AdventurePlayerInput input;private YarnAnchor anchor;private LineRenderer line;private LineRenderer[] guides;private Material guideMaterial;
  public bool TryPlan(YarnAnchor target,out AnchorLiftPlan result)
  {
   result=default;capsule=GetComponent<CharacterController>();motor=GetComponent<AdventurePlayerMotor>();
   if(!target || !target.CanStartPull(transform) || !SlingshotTrajectory.SafeLanding(target.landing.position,capsule,out var root))return false;
   float high=Mathf.Max(transform.position.y,root.y)+clearance;result=new AnchorLiftPlan{origin=transform.position,riseEnd=new Vector3(transform.position.x,high,transform.position.z),entryEnd=new Vector3(root.x,high,root.z),landing=root,gravity=motor.ScriptedGravity};
   result.upSeconds=Mathf.Max(.01f,(high-transform.position.y)/riseSpeed);result.entrySeconds=Mathf.Max(.01f,Vector3.Distance(result.riseEnd,result.entryEnd)/entrySpeed);result.fallSeconds=Mathf.Sqrt(2*(high-root.y)/result.gravity);
   return SlingshotTrajectory.ClearSegment(result.origin,result.riseEnd,capsule) && SlingshotTrajectory.ClearSegment(result.riseEnd,result.entryEnd,capsule) && SlingshotTrajectory.ClearSegment(result.entryEnd,result.landing,capsule);
  }
  public void PreviewAnchor(YarnAnchor target,bool rangeReady)
  {
   if(Time.unscaledTime<previewAt)return;previewAt=Time.unscaledTime+.1f;if(!TryPlan(target,out var route)){HidePreview();return;}
   if(guides==null){guideMaterial=new Material(Shader.Find("Universal Render Pipeline/Unlit"));guides=new LineRenderer[24];for(int i=0;i<guides.Length;i++){var go=new GameObject("Prévia vertical da subida");go.transform.SetParent(transform,false);var l=go.AddComponent<LineRenderer>();l.sharedMaterial=guideMaterial;l.positionCount=2;l.startWidth=l.endWidth=.035f;guides[i]=l;}}
   var color=rangeReady?new Color(.1f,1,.7f):new Color(1,.7f,.2f);guideMaterial.SetColor("_BaseColor",color);for(int i=0;i<guides.Length;i++){var l=guides[i];l.enabled=true;l.SetPosition(0,route.Point(route.duration*i/guides.Length));l.SetPosition(1,route.Point(route.duration*(i+.6f)/guides.Length));}
  }
  public void HidePreview(){if(guides!=null)foreach(var g in guides)if(g)g.enabled=false;}
  public bool Launch(YarnAnchor target)
  {
   if(Active || Time.time<cooldown || !TryPlan(target,out plan))return false;HidePreview();input=GetComponent<AdventurePlayerInput>();anchor=target;elapsed=0;oldStep=capsule.stepOffset;capsule.stepOffset=0;State=LiftState.Ascending;input.SetSlingshotActive(true);motor.ClearExternalMotion();
   var go=new GameObject("Linha de subida");line=go.AddComponent<LineRenderer>();line.sharedMaterial=GetComponent<YarnAbility>()?.line?.sharedMaterial;line.startWidth=line.endWidth=.035f;line.positionCount=2;return true;
  }
  private void Update()
  {
   if(!Active)return;if(!anchor || GetComponent<CatHealth>().Current<=0 || input.SceneTransitionActive || input.RecoveryActive){Abort();return;}if(Time.timeScale<=0)return;
   float remaining=Time.deltaTime;while(remaining>0 && Active)
   {
    float dt=Mathf.Min(.012f,remaining);remaining-=dt;elapsed+=dt;bool falling=State==LiftState.Falling;var goal=falling?transform.position+velocity*dt-Vector3.up*(motor.ScriptedGravity*dt*dt*.5f):plan.Point(elapsed);velocity=falling?velocity-Vector3.up*motor.ScriptedGravity*dt:plan.Velocity(elapsed);
    var flags=capsule.Move(goal-transform.position);
    if((flags&CollisionFlags.Below)!=0 && velocity.y<=0){var target=anchor;bool success=Vector3.Distance(transform.position,plan.landing)<1;Abort();if(success)Landed?.Invoke(target);break;}
    if((flags&(CollisionFlags.Sides|CollisionFlags.Above))!=0 || Vector3.Distance(goal,transform.position)>.08f || elapsed>=plan.duration){State=LiftState.Falling;velocity=Vector3.down*Mathf.Max(0,-velocity.y);}
    else if(!falling)State=elapsed<plan.upSeconds?LiftState.Ascending:elapsed<plan.upSeconds+plan.entrySeconds?LiftState.Entering:LiftState.Descending;
   }
   if(line && anchor){line.SetPosition(0,transform.position+Vector3.up);line.SetPosition(1,anchor.transform.position);}var island=GetComponent<PlayerSafeGround>()?.Island;if(island && transform.position.y<island.VoidHeight)Abort();
  }
  public void Abort()
  {
   if(!Active)return;State=LiftState.Idle;cooldown=Time.time+1;capsule.stepOffset=oldStep;motor.ClearExternalMotion();input.SetSlingshotActive(false);if(line)Destroy(line.gameObject);GetComponent<PlayerSafeGround>()?.ResetHistory();
   var party=GetComponent<PartyController>();if(party)foreach(var f in party.Followers.Values)if(f && Vector3.Distance(f.transform.position,transform.position)>7 && PartyController.TryPlaceNear(transform.position,out var point))f.RestoreMotion(new MotionSnapshot{position=point,rotation=f.transform.rotation,verticalSpeed=-2,airJumpAvailable=true});
  }
  private void OnDisable()=>Abort();private void OnDestroy(){if(guideMaterial)Destroy(guideMaterial);}
 }
}
