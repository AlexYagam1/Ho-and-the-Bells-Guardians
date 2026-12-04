using System.Collections;
using HoAndTheBells.UI;
using UnityEngine;
namespace HoAndTheBells.World
{
 public sealed class SceneCurtain:MonoBehaviour
 {
  private static SceneCurtain instance;private CanvasGroup group;
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]private static void Reset()=>instance=null;
  private static SceneCurtain Ensure()
  {
   if(instance)return instance;var root=new GameObject("Cortina de transição");DontDestroyOnLoad(root);instance=root.AddComponent<SceneCurtain>();var canvas=root.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=500;instance.group=root.AddComponent<CanvasGroup>();instance.group.blocksRaycasts=false;instance.group.alpha=0;GameUi.Panel("Preto",root.transform,Vector2.zero,Vector2.one,Color.black);return instance;
  }
  public static void Hold(){Ensure().group.alpha=1;}
  public static IEnumerator FadeOut(float seconds){var curtain=Ensure();float from=curtain.group.alpha;for(float t=0;t<seconds;t+=Time.deltaTime){curtain.group.alpha=Mathf.Lerp(from,1,t/seconds);yield return null;}curtain.group.alpha=1;}
  public static IEnumerator Reveal(float seconds){var curtain=Ensure();for(float t=0;t<seconds;t+=Time.deltaTime){curtain.group.alpha=1-Mathf.Clamp01(t/seconds);yield return null;}curtain.group.alpha=0;}
 }
}
