using HoAndTheBells.Party;
using HoAndTheBells.Player;
using HoAndTheBells.UI;
using UnityEngine;
using UnityEngine.EventSystems;

namespace HoAndTheBells.Combat
{
    [DefaultExecutionOrder(50)]
    public sealed class PlayerCombatController : MonoBehaviour
    {
        public CatFighter fighter;
        public YarnAbility yarn;
        public bool Busy=>(fighter && fighter.Busy) || (yarn && yarn.Busy);
        private AdventurePlayerInput input;
        private void Awake()
        {input=GetComponent<AdventurePlayerInput>();if(!fighter)fighter=GetComponent<CatFighter>();if(!yarn)yarn=GetComponent<YarnAbility>();}
        private void Update()
        {
            bool allowed=input && input.HasControl && !input.RecoveryActive && Time.timeScale>0 && !SettingsMenu.IsOpen &&
                (!PartyController.Instance || !PartyController.Instance.Busy);
            if(!allowed){Cancel();return;}
            if(EventSystem.current && EventSystem.current.IsPointerOverGameObject())return;
            if(yarn)yarn.Tick(input.SpecialHeld,input.SpecialReleased,Time.deltaTime);
            if(input.AttackPressed && (!yarn || !yarn.Busy) && fighter && Camera.main)
                fighter.TryAttack(Camera.main.ViewportPointToRay(new Vector3(.5f,.5f)));
        }
        public void Cancel(){if(fighter)fighter.Cancel();if(yarn)yarn.Cancel();}
        private void OnDisable()=>Cancel();
    }
}
