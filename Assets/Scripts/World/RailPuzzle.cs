using System;
using HoAndTheBells.Combat;
using UnityEngine;
namespace HoAndTheBells.World
{
    public sealed class RailPuzzle : CombatTarget
    {
        public Transform movingBone,handle;
        public Collider gripCollider;
        public BoxCollider movingCollider;
        public Renderer visual;
        public TextMesh label;
        public CombatSettings sounds;
        public AudioSource voice;
        public float travel=3.716814f,hitStep=.6f,pullSpeed=3;
        public bool Complete {get;private set;}
        public float Distance {get;private set;}
        public float Progress=>travel>0?Distance/travel:1;
        public event Action<RailPuzzle> Solved;
        public event Action<RailPuzzle,float> Pulled;
        public override CombatFaction Faction=>CombatFaction.Neutral;
        public override bool IsAlive=>!Complete;
        public override bool CanBePulled=>!Complete;
        public override Vector3 AimPoint=>handle.position;
        private Vector3 restBone;
        private int lastAttack;
        private bool pulling;
        private MaterialPropertyBlock tint;
        private void Awake()
        {
            foreach(var animator in GetComponentsInChildren<Animator>())animator.enabled=false;
            restBone=movingBone.localPosition;tint=new MaterialPropertyBlock();ApplyPose();
        }
        public override bool AcceptsPullHit(Collider hit)=>hit==gripCollider;
        public override bool CanStartPull(Transform source)
        {
            if(!CanBePulled || !source)return false;
            var to=Vector3.ProjectOnPlane(source.position-handle.position,Vector3.up);
            return Vector3.Dot(to,transform.forward)>.1f && Vector3.Dot(to.normalized,transform.forward)>=.5f;
        }
        public override void BeginPull()=>pulling=!Complete;
        public override void EndPull()=>pulling=false;
        public override void PullTowards(Vector3 destination,float dt)
        {
            if(!pulling || Complete)return;
            float forward=Vector3.Dot(destination-handle.position,transform.forward);
            float before=Distance;
            if(forward>0)Advance(Mathf.Min(pullSpeed*dt,forward));
            if(Distance>before)Pulled?.Invoke(this,Distance-before);
        }
        public override bool ReceiveHit(AttackImpact impact)
        {
            if(Complete || lastAttack==impact.id || !impact.source)return false;
            var attacker=impact.source.GetComponentInParent<CombatTarget>();if(attacker && attacker.Faction!=CombatFaction.Party)return false;
            var towards=Vector3.ProjectOnPlane(handle.position-impact.source.position,Vector3.up);
            if(Vector3.Dot(towards,transform.forward)<=.1f || Vector3.Dot(towards.normalized,transform.forward)<.5f ||
                Vector3.Dot(impact.source.forward,transform.forward)<.5f)return false;
            lastAttack=impact.id;return Advance(hitStep);
        }
        private bool Advance(float amount)
        {
            float next=Mathf.Min(travel,Distance+Mathf.Max(0,amount));if(next<=Distance)return false;
            var displacement=transform.forward*(next-Distance);var bounds=movingCollider.bounds;
            foreach(var collider in Physics.OverlapBox(bounds.center+displacement,bounds.extents*.94f,Quaternion.identity,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            {
                if(collider.transform.IsChildOf(transform) || collider.bounds.max.y<=transform.position.y+.28f)continue;
                return false;
            }
            Distance=next;ApplyPose();
            if(Distance>=travel-.001f)
            {
                Complete=true;pulling=false;visual.GetPropertyBlock(tint);tint.SetColor("_BaseColor",new Color(.3f,1,.55f));visual.SetPropertyBlock(tint);
                if(voice && sounds)voice.PlayOneShot(sounds.pickupClip,.7f);Solved?.Invoke(this);
            }
            return true;
        }
        public void ResetForPractice()
        {
            Distance=0;Complete=false;pulling=false;lastAttack=0;if(visual)visual.SetPropertyBlock(null);ApplyPose();
        }
        private void ApplyPose(){movingBone.localPosition=restBone+movingBone.parent.InverseTransformVector(transform.forward*Distance);Physics.SyncTransforms();}
        private void LateUpdate()
        {
            if(label){label.text=Complete?"CONCLUÍDO":"Puxe o prendedor ou bata por trás\n"+Mathf.RoundToInt(Progress*100)+"%";label.color=Complete?new Color(.3f,1,.55f):Color.white;if(Camera.main)label.transform.rotation=Camera.main.transform.rotation;}
        }
    }
}
