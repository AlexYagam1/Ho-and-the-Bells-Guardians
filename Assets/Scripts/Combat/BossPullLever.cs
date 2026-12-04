using UnityEngine;
namespace HoAndTheBells.Combat
{
    public sealed class BossPullLever : CombatTarget
    {
        public BossBombDispenser dispenser;
        public Transform handle;
        public Renderer indicator;
        private float angle;
        public override CombatFaction Faction=>CombatFaction.Neutral;
        public override bool IsAlive=>dispenser && dispenser.boss && dispenser.boss.IsAlive;
        public override bool CanBePulled=>IsAlive && dispenser.Ready;
        public override Vector3 AimPoint=>handle?handle.TransformPoint(new Vector3(0,.7f,-.1f)):transform.position;
        public override bool AcceptsPullHit(Collider hit)=>CanBePulled && handle && hit.transform.IsChildOf(handle);
        public override bool ReceiveHit(AttackImpact impact)=>false;
        public override void PullTowards(Vector3 destination,float dt)
        {
            if(CanBePulled && dispenser.Activate())angle=55;
        }
        private void Update()
        {
            if(Time.timeScale<=0 || HoAndTheBells.World.CampaignScene.Instance?.Sequencing==true)return;
            angle=Mathf.MoveTowards(angle,0,Time.deltaTime*70);
            if(handle)handle.localRotation=Quaternion.Euler(angle,0,0);
            if(indicator){var b=new MaterialPropertyBlock();b.SetColor("_BaseColor",CanBePulled?new Color(.2f,1,.8f):new Color(.8f,.35f,.08f));indicator.SetPropertyBlock(b);}
        }
    }
}
