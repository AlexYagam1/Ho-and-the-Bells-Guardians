using UnityEngine;
namespace HoAndTheBells.Party
{
 public sealed class SafeBoundary:MonoBehaviour
 {
  public Renderer wall;private MaterialPropertyBlock block;private float pulse;
  public void Pulse(){pulse=1;}
  private void Update(){pulse=Mathf.MoveTowards(pulse,0,Time.deltaTime*.8f);if(!wall)return;if(block==null)block=new MaterialPropertyBlock();block.SetFloat("_Pulse",pulse);wall.SetPropertyBlock(block);}
 }
}
