using UnityEngine;
using UnityEngine.EventSystems;
namespace HoAndTheBells.Party
{
 public sealed class PartyPoster:MonoBehaviour,IBeginDragHandler,IDragHandler,IEndDragHandler,IDropHandler
 {
  public RecruitmentMenu menu;public int slot;public string id;
  public void OnBeginDrag(PointerEventData e){if(menu && !string.IsNullOrEmpty(id))menu.BeginPosterDrag(this,e);}
  public void OnDrag(PointerEventData e){if(menu)menu.MovePosterDrag(e);}
  public void OnEndDrag(PointerEventData e){if(menu)menu.EndPosterDrag();}
  public void OnDrop(PointerEventData e)
  {
   var source=e.pointerDrag?e.pointerDrag.GetComponent<PartyPoster>():null;
   if(!source || source.menu!=menu || string.IsNullOrEmpty(source.id))return;
   string dragged=source.id;menu.EndPosterDrag();
   if(slot>=0)menu.Assign(slot,dragged);else menu.Reserve(dragged);
  }
 }
}
