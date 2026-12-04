using UnityEngine;
namespace HoAndTheBells.Combat
{
 public sealed class CatCombatJuice:MonoBehaviour
 {
  private CatFighter fighter;private LineRenderer slash;private Material material;
  private void Start()
  {
   fighter=GetComponent<CatFighter>();var go=new GameObject("Arco do tricoteiro");go.transform.SetParent(transform,false);slash=go.AddComponent<LineRenderer>();slash.enabled=false;slash.positionCount=24;slash.startWidth=.12f;slash.endWidth=.012f;slash.numCapVertices=3;
   material=new Material(Shader.Find("Universal Render Pipeline/Unlit"));material.SetColor("_BaseColor",new Color(.55f,.95f,1));slash.sharedMaterial=material;
  }
  private void LateUpdate()
  {
   if(!fighter || !slash)return;float center=fighter.settings?fighter.settings.hitMoment:.45f;float t=(fighter.Progress-center+.13f)/.24f;slash.enabled=fighter.Busy && fighter.IsNeedle && t>=0 && t<=1;if(!slash.enabled)return;
   var forward=fighter.AttackDirection.normalized;var right=Vector3.Cross(Vector3.up,forward).normalized;if(right.sqrMagnitude<.1f)right=transform.right;var up=Vector3.Cross(forward,right).normalized;
   float reach=Mathf.Min(1.6f,fighter.Reach*.65f);var origin=transform.position+Vector3.up*.95f;
   for(int i=0;i<24;i++){float a=Mathf.Lerp(65,-65,Mathf.Clamp01((float)i/23*.65f+t*.35f))*Mathf.Deg2Rad;slash.SetPosition(i,origin+right*Mathf.Sin(a)*reach+forward*Mathf.Cos(a)*reach+up*Mathf.Sin(a)*.12f);}
   slash.widthMultiplier=Mathf.Sin(t*Mathf.PI);
  }
  private void OnDisable(){if(slash)slash.enabled=false;}
  private void OnDestroy(){if(material)Destroy(material);}
 }
}
