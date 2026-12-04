using HoAndTheBells.Party;
using UnityEngine;
namespace HoAndTheBells.Combat
{
 public sealed class BreakableBarrel:CombatTarget
 {
  public string persistentId;public CombatSettings settings;public GameObject heartPrefab,coinPrefab;
  [Range(0,1)]public float criticalChance=.2f;public float wobbleDegrees=8,wobbleSeconds=.2f;
  public int Hits{get;private set;}public int Resistance{get;private set;}=3;public bool LastHitCritical{get;private set;}
  public override CombatFaction Faction=>CombatFaction.Neutral;public override bool IsAlive=>Resistance>0;public override Vector3 AimPoint=>transform.position+Vector3.up*.5f;
  private int lastAttack;private float brokenAt,wobbleAt=-10;private Transform visual;private Vector3 visualScale,visualPosition,size,axis;private Quaternion rotation;
  private void Start(){if(!string.IsNullOrEmpty(persistentId) && PartySession.BrokenBarrels.Contains(persistentId))gameObject.SetActive(false);PrepareVisual();}
  private void PrepareVisual(){if(visual)return;if(transform.childCount==0)return;visual=transform.GetChild(0);visualScale=visual.localScale;visualPosition=visual.localPosition;rotation=visual.localRotation;}
  public override bool ReceiveHit(AttackImpact impact)
  {
   if(!IsAlive || impact.id==lastAttack)return false;PrepareVisual();lastAttack=impact.id;Hits++;LastHitCritical=Random.value<criticalChance;Resistance=Mathf.Max(0,Resistance-(LastHitCritical?2:1));wobbleAt=Time.time;
   var direction=impact.source?Vector3.ProjectOnPlane(transform.position-impact.source.position,Vector3.up).normalized:transform.forward;axis=transform.InverseTransformDirection(Vector3.Cross(Vector3.up,direction));
   var sound=GetComponent<AudioSource>();if(sound && settings && settings.impactClip)sound.PlayOneShot(settings.impactClip,LastHitCritical?.8f:.5f);Splinters(LastHitCritical?12:6);
   if(IsAlive)return true;brokenAt=Time.time;size=transform.localScale;if(!string.IsNullOrEmpty(persistentId))PartySession.BrokenBarrels.Add(persistentId);
   if(sound && settings && settings.breakClip){sound.outputAudioMixerGroup=settings.audioOutput;sound.PlayOneShot(settings.breakClip,.8f);}Splinters(18);
   float roll=Random.value;var prefab=roll<.25f?heartPrefab:roll<.75f?coinPrefab:null;if(prefab)Instantiate(prefab,transform.position+Vector3.up*.65f,Quaternion.identity);
   foreach(var c in GetComponentsInChildren<Collider>())c.enabled=false;Destroy(gameObject,1);return true;
  }
  private void Splinters(int count)
  {
   var go=new GameObject("Lascas do barril");go.transform.position=AimPoint;var particles=go.AddComponent<ParticleSystem>();var main=particles.main;main.loop=false;main.startLifetime=.35f;main.startSpeed=2;main.startSize=.07f;main.startColor=LastHitCritical?new Color(.9f,.65f,.25f):new Color(.55f,.3f,.12f);main.simulationSpace=ParticleSystemSimulationSpace.World;main.gravityModifier=1;
   var mat=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));go.GetComponent<ParticleSystemRenderer>().sharedMaterial=mat;Destroy(mat,1);
   var emission=particles.emission;emission.rateOverTime=0;emission.SetBursts(new[]{new ParticleSystem.Burst(0,(short)count)});particles.Play();Destroy(go,1);
  }
  private void Update()
  {
   if(!IsAlive){transform.localScale=size*(1-Mathf.Clamp01((Time.time-brokenAt)/.15f));return;}
   if(!visual)return;float t=Mathf.Clamp01((Time.time-wobbleAt)/Mathf.Max(.01f,wobbleSeconds));float kick=Mathf.Sin(t*Mathf.PI*3)*(1-t)*(LastHitCritical?1.4f:1);
   visual.localRotation=rotation*Quaternion.AngleAxis(kick*wobbleDegrees,axis);visual.localPosition=visualPosition;visual.localScale=Vector3.Scale(visualScale,new Vector3(1+Mathf.Abs(kick)*.045f,1-Mathf.Abs(kick)*.06f,1+Mathf.Abs(kick)*.045f));
  }
 }
}
