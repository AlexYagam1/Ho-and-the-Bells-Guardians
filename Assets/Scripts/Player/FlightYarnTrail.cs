using HoAndTheBells.Party;
using UnityEngine;
namespace HoAndTheBells.Player
{
 public sealed class FlightYarnTrail:MonoBehaviour
 {
  private TrailRenderer trail;private Material material;private bool emitting;
  private void Start()
  {
   var go=new GameObject("Rastro de lã nas costas");go.transform.SetParent(transform,false);trail=go.AddComponent<TrailRenderer>();trail.time=.28f;trail.startWidth=.2f;trail.endWidth=0;trail.minVertexDistance=.04f;trail.emitting=false;
   material=new Material(Shader.Find("Universal Render Pipeline/Unlit"));material.SetColor("_BaseColor",new Color(.3f,.85f,1));trail.sharedMaterial=material;
  }
  private void LateUpdate()
  {
   if(!trail)return;var sling=GetComponent<PlayerSlingshotController>();bool flying=sling && (sling.Phase==PlayerSlingshotController.Stage.Flying || sling.Phase==PlayerSlingshotController.Stage.Falling);
   if(flying && !emitting)trail.Clear();trail.emitting=flying;
   trail.transform.position=transform.position+Vector3.up*.8f-transform.forward*.22f;emitting=flying;
  }
  private void OnDisable(){if(trail){trail.emitting=false;trail.Clear();}emitting=false;}
  private void OnDestroy(){if(material)Destroy(material);}
 }
}
