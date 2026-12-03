using HoAndTheBells.Combat;
using HoAndTheBells.Player;
using UnityEngine;
namespace HoAndTheBells.World
{
    public sealed class YarnAnchor : CombatTarget
    {
        public Transform landing;
        public Renderer glow;
        private MaterialPropertyBlock block;
        public override CombatFaction Faction=>CombatFaction.Neutral;
        public override bool IsAlive=>landing;
        public override bool CanBePulled=>landing;
        public override Vector3 AimPoint=>transform.position;
        public override bool ReceiveHit(AttackImpact impact)=>false;
        public override bool CanStartPull(Transform source)=>landing && source.GetComponent<YarnAnchorFlight>() && Vector3.Distance(source.position,AimPoint)<=25;
        private void Update()
        {
            if(!glow)return;if(block==null)block=new MaterialPropertyBlock();
            block.SetColor("_EmissionColor",new Color(.15f,1,.75f)*(1.5f+Mathf.Sin(Time.time*3)*.5f));glow.SetPropertyBlock(block);
        }
    }
}
