using System.Linq;
using HoAndTheBells.Combat;
using HoAndTheBells.Player;
using UnityEngine;
namespace HoAndTheBells.World
{
 public sealed class YarnAnchor:CombatTarget
 {
  public Transform landing,activationCircle;public Renderer glow;public RailPuzzle[] requiredPuzzles=System.Array.Empty<RailPuzzle>();public float activationRadius=1;
  private MaterialPropertyBlock block;private LineRenderer ring;private Material material;private bool wasActivated;
  public bool Activated=>requiredPuzzles==null || requiredPuzzles.All(p=>p && p.Complete);
  public override CombatFaction Faction=>CombatFaction.Neutral;public override bool IsAlive=>landing;public override bool CanBePulled=>landing && Activated;public override Vector3 AimPoint=>transform.position;
  public bool InCircle(Transform source)
  {
   if(!activationCircle || !source)return false;var delta=source.position-activationCircle.position;var capsule=source.GetComponent<CharacterController>();float foot=source.position.y+(capsule?capsule.center.y-capsule.height*.5f:0);
   return Vector3.ProjectOnPlane(delta,Vector3.up).sqrMagnitude<=activationRadius*activationRadius && Mathf.Abs(foot-activationCircle.position.y)<.35f;
  }
  public override bool ReceiveHit(AttackImpact impact)=>false;
  public override bool CanStartPull(Transform source)=>landing && Activated && InCircle(source) && source.GetComponent<YarnAnchorFlight>() && source.GetComponent<CatFighter>() is {IsNeedle:false} && source.GetComponent<AdventurePlayerMotor>().IsGrounded;
  private void Start()
  {
   if(!activationCircle)return;var go=new GameObject("Círculo amarelo de subida");go.transform.SetParent(activationCircle,false);ring=go.AddComponent<LineRenderer>();ring.positionCount=65;ring.startWidth=ring.endWidth=.055f;
   material=new Material(Shader.Find("Universal Render Pipeline/Unlit"));material.SetColor("_BaseColor",new Color(1,.78f,.08f));ring.sharedMaterial=material;
   for(int i=0;i<=64;i++){float a=i*Mathf.PI*2/64;var point=activationCircle.position+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*activationRadius;if(SlingshotTrajectory.Ground(point+Vector3.up*.4f,1,transform,out var floor))point.y=floor.point.y;ring.SetPosition(i,point+Vector3.up*.025f);}
   wasActivated=Activated;
  }
  private void Update()
  {
   bool active=Activated;if(active && !wasActivated){FindAnyObjectByType<CampaignScene>()?.Vocalize();ActivationBurst();}wasActivated=active;
   if(material)material.SetColor("_BaseColor",active?new Color(1,.78f,.08f):new Color(.42f,.33f,.08f));
   if(!glow)return;if(block==null)block=new MaterialPropertyBlock();block.SetColor("_BaseColor",active?new Color(.1f,.85f,.6f):new Color(.1f,.17f,.13f));block.SetColor("_EmissionColor",new Color(.15f,1,.75f)*(active?1.5f+Mathf.Sin(Time.time*3)*.5f:.03f));glow.SetPropertyBlock(block);
  }
  private void ActivationBurst(){var go=new GameObject("Fios do brilho ativado");go.transform.position=transform.position;var ps=go.AddComponent<ParticleSystem>();var main=ps.main;main.loop=false;main.startLifetime=.5f;main.startSpeed=1;main.startSize=.06f;main.startColor=new Color(.1f,1,.65f);var emission=ps.emission;emission.rateOverTime=0;emission.SetBursts(new[]{new ParticleSystem.Burst(0,14)});var mat=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));go.GetComponent<ParticleSystemRenderer>().sharedMaterial=mat;ps.Play();Destroy(mat,1);Destroy(go,1);}
  private void OnDestroy(){if(material)Destroy(material);}
 }
}
