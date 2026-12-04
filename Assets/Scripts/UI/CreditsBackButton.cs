using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
namespace HoAndTheBells.UI
{
    public sealed class CreditsBackButton:Button
    {
        public override void OnSubmit(BaseEventData eventData)
        {
            // Space pauses the tribute; Enter/gamepad submit still activates Back.
            if(Keyboard.current?.spaceKey.isPressed==true)return;
            base.OnSubmit(eventData);
        }
    }
}
