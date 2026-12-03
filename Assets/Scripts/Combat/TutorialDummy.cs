using UnityEngine;
namespace HoAndTheBells.Combat
{
    public sealed class TutorialDummy : CombatTarget
    {
        private float wobble;
        private int last;
        public override CombatFaction Faction=>CombatFaction.Neutral;
        public override bool IsAlive=>true;
        public override bool ReceiveHit(AttackImpact impact){if(last==impact.id)return false;last=impact.id;wobble=.5f;return true;}
        private void Update(){wobble=Mathf.Max(0,wobble-Time.deltaTime);transform.localRotation=Quaternion.Euler(0,0,Mathf.Sin(wobble*35)*wobble*20);}
    }
}
