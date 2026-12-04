using System.Collections.Generic;
using System.Linq;
using HoAndTheBells.NPC;
using HoAndTheBells.Party;
using UnityEngine;
using UnityEngine.AI;
namespace HoAndTheBells.World
{
 [DefaultExecutionOrder(500)]
 public sealed class NarrativeStaging:MonoBehaviour
 {
  public Transform workshop,departureSite,gemSite,templeSite,celebration;
  public Transform overview,puzzleView;
  public NarrativeActorMark[] templeActors=System.Array.Empty<NarrativeActorMark>();
  private readonly Dictionary<Renderer,bool> hidden=new Dictionary<Renderer,bool>();
  private readonly Dictionary<NavMeshAgent,bool> stopped=new Dictionary<NavMeshAgent,bool>();
  private readonly Dictionary<Behaviour,bool> behaviours=new Dictionary<Behaviour,bool>();
  private readonly Dictionary<Transform,Pose> poses=new Dictionary<Transform,Pose>();
  private readonly Dictionary<Transform,Vector3> starts=new Dictionary<Transform,Vector3>();
  private readonly Dictionary<GameObject,bool> actorActive=new Dictionary<GameObject,bool>();
  private readonly Dictionary<CatAppearance,(CatPalette palette,CatPersonality personality)> colors=new Dictionary<CatAppearance,(CatPalette,CatPersonality)>();
  private Pose stagePose;private bool stageStored;
  private bool active;private GameObject emeraldDisplay;private Material emeraldParticleMaterial;
  private Transform focus,stage;private NarrativeSequence sequence;private float hop,elapsed;private string speaker;
  public void Begin(NarrativeSequence s,Transform actors)
  {
   if(active)End();active=true;sequence=s;stage=actors;
   foreach(var boundary in FindObjectsByType<SafeBoundary>())if(boundary.wall){hidden[boundary.wall]=boundary.wall.forceRenderingOff;boundary.wall.forceRenderingOff=true;}
   foreach(var gem in FindObjectsByType<GemPickup>())if(gem.collectedLabel){var r=gem.collectedLabel.GetComponent<Renderer>();hidden[r]=r.forceRenderingOff;r.forceRenderingOff=true;}focus=s.id=="opening"?workshop:s.id.Contains("departure")?departureSite:(s.id.Contains("sapphire") || s.id=="emerald")?gemSite:s.id.Contains("ending")?celebration:templeSite;
   if(!focus)focus=actors?actors:transform;elapsed=0;
   foreach(var actor in FindObjectsByType<CatNpcWander>())if(Vector3.Distance(actor.transform.position,focus.position)<24)
   {
    behaviours[actor]=actor.enabled;actor.enabled=false;var agent=actor.GetComponent<NavMeshAgent>();if(agent && agent.enabled && agent.isOnNavMesh){stopped[agent]=agent.isStopped;agent.isStopped=true;}
    foreach(var r in actor.GetComponentsInChildren<Renderer>()){hidden[r]=r.forceRenderingOff;r.forceRenderingOff=true;}
   }
   foreach(var boss in FindObjectsByType<HoAndTheBells.Combat.DesfiadorBoss>()){foreach(var r in boss.GetComponentsInChildren<Renderer>()){hidden[r]=r.forceRenderingOff;r.forceRenderingOff=true;}if(boss.status){var label=boss.status.GetComponent<Renderer>();if(label){hidden[label]=label.forceRenderingOff;label.forceRenderingOff=true;}}}
   var p=PartyController.Instance;if(p){foreach(var r in p.appearance.GetComponentsInChildren<Renderer>()){hidden[r]=r.forceRenderingOff;r.forceRenderingOff=true;}foreach(var f in p.Followers.Values)if(f)foreach(var r in f.GetComponentsInChildren<Renderer>()){hidden[r]=r.forceRenderingOff;r.forceRenderingOff=true;}}
   if(s.id=="emerald"){var gem=FindObjectsByType<GemPickup>().FirstOrDefault(g=>g.gem && g.gem.id=="emerald");if(gem && gem.gem.model){emeraldDisplay=Instantiate(gem.gem.model);emeraldDisplay.transform.position=focus.position+focus.forward*1.2f+Vector3.up*1.6f;emeraldDisplay.AddComponent<CampaignPropMotion>();var light=emeraldDisplay.AddComponent<Light>();light.color=new Color(.1f,1,.5f);light.range=4;light.intensity=1.2f;var spark=new GameObject("Fios da esmeralda");spark.transform.SetParent(emeraldDisplay.transform,false);var ps=spark.AddComponent<ParticleSystem>();var main=ps.main;main.startLifetime=1;main.startSpeed=.3f;main.startSize=.045f;main.startColor=new Color(.2f,1,.55f);var emission=ps.emission;emission.rateOverTime=8;emeraldParticleMaterial=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));spark.GetComponent<ParticleSystemRenderer>().sharedMaterial=emeraldParticleMaterial;}}
   if(stage)
   {
    stagePose=new Pose(stage.position,stage.rotation);stageStored=true;
    foreach(var a in stage.GetComponentsInChildren<CatAppearance>(true)){actorActive[a.gameObject]=a.gameObject.activeSelf;a.gameObject.SetActive(sequence.lines.Any(l=>l.ActorKey==a.name || (l.ActorKey=="Morador" && a.name=="Seu Bento")));}
    stage.SetPositionAndRotation(focus.position,focus.rotation);
    foreach(var r in stage.GetComponentsInChildren<Renderer>(true)){if(r.name.Contains("Tecido") || r.name.Contains("Franja") || r.name.Contains("Novelo")){var block=new MaterialPropertyBlock();if(s.id=="ending")block.SetColor("_BaseColor",new Color(1,.68f,.1f));r.SetPropertyBlock(block);}if(r.name.Contains("Tecido") || r.name.Contains("Franja") || r.name.Contains("Novelo") || r.name.Contains("Mesa") || r.name.Contains("Pé da mesa"))r.gameObject.SetActive(s.id=="opening" || s.id=="ending");}var actorsList=stage.GetComponentsInChildren<CatAppearance>(true).Where(a=>a.gameObject.activeSelf).ToArray();starts.Clear();
    bool templeScene=s.id=="boss-intro" || s.id=="temple-victory";
    foreach(var actor in actorsList)
    {
     var a=actor.transform;poses[a]=new Pose(a.localPosition,a.localRotation);
     var mark=templeScene?templeActors.FirstOrDefault(m=>m && m.actorId==actor.name):null;
     if(mark)a.SetPositionAndRotation(mark.transform.position,mark.transform.rotation);
     else
     {
      int i=System.Array.IndexOf(actorsList,actor);float angle=(-55+i*110f/Mathf.Max(1,actorsList.Length-1))*Mathf.Deg2Rad;
      a.localPosition=new Vector3(Mathf.Sin(angle)*1.5f,0,Mathf.Cos(angle)*.7f);if(a.name=="Desfiador")a.localPosition=new Vector3(0,0,3.5f);
      if(templeScene)a.position=new Vector3(a.position.x,focus.position.y+.02f,a.position.z);
      else if(SlingshotTrajectory.Ground(a.position+Vector3.up*25,60,p?p.transform:transform,out var floor))a.position=new Vector3(a.position.x,floor.point.y+.02f,a.position.z);
     }
     if(actor.name=="Desfiador" && (s.id=="ending" || s.id=="temple-victory"))
     {
      var identity=CampaignScene.Instance?.redeemedBoss;if(identity){colors[actor]=(actor.palette,actor.personality);actor.VisualChanged+=PutRedeemedWeaponsAway;actor.personality=identity;actor.Apply();}
     }
     starts[a]=a.localPosition;
    }
   }
  }
  public void Speak(string name){speaker=name=="Morador"?"Seu Bento":name;hop=.38f;}
  private void PutRedeemedWeaponsAway()
  {
   foreach(var actor in colors.Keys)if(actor)foreach(var r in actor.GetComponentsInChildren<SkinnedMeshRenderer>(true))if(r.name=="Agulha")r.gameObject.SetActive(false);
  }
  public void Frame(Transform camera,float normalized)
  {
   if(!focus)return;elapsed+=Time.deltaTime;hop=Mathf.Max(0,hop-Time.deltaTime);bool intro=sequence.id=="opening" || sequence.id.Contains("boss");
   if(intro && normalized<.16f && overview){camera.position=Vector3.Lerp(overview.position,focus.TransformPoint(new Vector3(-3,3,-6)),Mathf.SmoothStep(0,1,normalized/.16f));camera.LookAt(Vector3.Lerp(overview.position+overview.forward*20,focus.position+Vector3.up,normalized/.16f));}
   else if(sequence.id.Contains("boss") && normalized<.28f)
   {camera.position=Vector3.Lerp(new Vector3(9,8,-13),new Vector3(6,10,-10),(normalized-.16f)/.12f);camera.LookAt(new Vector3(0,11,0));}
   else if(sequence.id.Contains("boss") && normalized<.38f)
   {var lever=FindObjectsByType<HoAndTheBells.Combat.BossPullLever>().OrderBy(l=>l.transform.position.z).FirstOrDefault();if(lever){camera.position=lever.AimPoint+Vector3.up*1.3f+(Vector3.zero-lever.transform.position).normalized*5;camera.LookAt(lever.AimPoint);}else camera.LookAt(focus.position);}
   else
   {
    float sign=sequence.id.Contains("sapphire")?-1:1;var angle=Mathf.Lerp(-.3f,.35f,normalized)*sign;
    float distance=sequence.id.Contains("ending")?8:sequence.id.Contains("boss")?9:5;
    camera.position=focus.TransformPoint(new Vector3(Mathf.Sin(angle)*distance,sequence.id.Contains("boss")?3.3f:sequence.id=="ending"?2.7f:sequence.id.Contains("departure")?2.5f:1.8f,-Mathf.Cos(angle)*distance));camera.LookAt(focus.position+Vector3.up*(sequence.id.Contains("boss")?2.3f:sequence.id=="ending"?1.8f:.95f));
   }
   if(!stage)return;var actors=stage.GetComponentsInChildren<CatAppearance>(true).Where(a=>a.gameObject.activeSelf).ToArray();
   var speaking=actors.FirstOrDefault(a=>a.name==speaker);
   for(int i=0;i<actors.Length;i++)
   {
    var actor=actors[i].transform;var target=speaking && speaking!=actors[i]?speaking.transform.position:focus.position+focus.forward*.1f;
    var direction=Vector3.ProjectOnPlane(target-actor.position,Vector3.up);if(direction.sqrMagnitude>.01f)actor.rotation=Quaternion.Slerp(actor.rotation,Quaternion.LookRotation(direction),Time.deltaTime*5);
    actor.localPosition=starts[actor]+Vector3.up*(actors[i].name==speaker?Mathf.Sin((1-hop/.38f)*Mathf.PI)*.16f:0);
   }
  }
  private void LateUpdate()
  {
   if(!active)return;
   var p=PartyController.Instance;if(!p)return;
   void Hide(Renderer r){if(!hidden.ContainsKey(r))hidden[r]=r.forceRenderingOff;r.forceRenderingOff=true;}
   foreach(var r in p.GetComponentsInChildren<Renderer>())Hide(r);foreach(var f in p.Followers.Values)if(f)foreach(var r in f.GetComponentsInChildren<Renderer>())Hide(r);
  }
  public void End()
  {
   active=false;if(emeraldDisplay)Destroy(emeraldDisplay);if(emeraldParticleMaterial)Destroy(emeraldParticleMaterial);
   foreach(var a in poses)if(a.Key){a.Key.localPosition=a.Value.position;a.Key.localRotation=a.Value.rotation;}poses.Clear();starts.Clear();
   foreach(var a in colors)if(a.Key){a.Key.VisualChanged-=PutRedeemedWeaponsAway;a.Key.palette=a.Value.palette;a.Key.personality=a.Value.personality;a.Key.Apply();}colors.Clear();
   foreach(var a in actorActive)if(a.Key)a.Key.SetActive(a.Value);actorActive.Clear();
   if(stageStored && stage)stage.SetPositionAndRotation(stagePose.position,stagePose.rotation);stageStored=false;
   foreach(var r in hidden)if(r.Key)r.Key.forceRenderingOff=r.Value;hidden.Clear();
   foreach(var a in stopped)if(a.Key && a.Key.enabled && a.Key.isOnNavMesh)a.Key.isStopped=a.Value;stopped.Clear();
   foreach(var b in behaviours)if(b.Key)b.Key.enabled=b.Value;behaviours.Clear();
  }
  private void OnDestroy()=>End();
 }
}
