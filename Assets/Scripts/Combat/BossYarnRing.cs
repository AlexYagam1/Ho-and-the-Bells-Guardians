using UnityEngine;
namespace HoAndTheBells.Combat
{
    public sealed class BossYarnRing : CombatTarget
    {
        public DesfiadorBoss boss;
        public override CombatFaction Faction=>CombatFaction.Enemy;
        public override bool IsAlive=>boss && boss.IsAlive;
        public override bool CanBePulled=>boss && boss.VulnerableRing;
        public override Vector3 AimPoint=>transform.position;
        public override bool ReceiveHit(AttackImpact hit)=>boss && boss.ReceiveHit(hit);
        public override void BeginPull()=>boss.Stun();
    }
}
