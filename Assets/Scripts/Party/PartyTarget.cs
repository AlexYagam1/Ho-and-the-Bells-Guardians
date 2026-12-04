using HoAndTheBells.Combat;
using HoAndTheBells.Player;
using UnityEngine;

namespace HoAndTheBells.Party
{
    public sealed class PartyTarget : CombatTarget
    {
        public PartyController controller;
        public string characterId;
        private float protectedUntil;
        private int lastAttack;
        public override CombatFaction Faction=>CombatFaction.Party;
        public override bool IsAlive=>!string.IsNullOrEmpty(characterId) && PartySession.Member(characterId).Available;
        public override bool ReceiveHit(AttackImpact impact)
        {
            if(!IsAlive || impact.id==lastAttack || Time.time<protectedUntil || PartyController.SafeAt(transform.position))return false;
            var source=impact.source?impact.source.GetComponentInParent<CombatTarget>():null;
            if(source && source.Faction!=CombatFaction.Enemy)return false;
            if(controller && controller.gameObject==gameObject)
            {
                var health=GetComponent<CatHealth>();if(!health || !health.TakeDamage(DamageCause.Common,Mathf.Max(1,Mathf.CeilToInt(impact.damage))))return false;
            }
            else PartySession.SetLives(characterId,PartySession.Member(characterId).lives-Mathf.Max(1,Mathf.CeilToInt(impact.damage)));
            lastAttack=impact.id;protectedUntil=Time.time+.7f;
            if(!IsAlive && !(controller && controller.gameObject==gameObject))
            {
                GetComponent<CatFighter>()?.Cancel();
                CatDeathPresentation.Play(GetComponent<CatFighter>()?.appearance,characterId);
                gameObject.SetActive(false);
            }
            return true;
        }
    }
}
