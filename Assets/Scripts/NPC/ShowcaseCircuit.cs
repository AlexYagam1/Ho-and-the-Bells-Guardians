using HoAndTheBells.Movement;
using UnityEngine;

namespace HoAndTheBells.NPC
{
    public sealed class ShowcaseCircuit : MonoBehaviour
    {
        public Transform routeRoot;
        public Vector3[] points;
        public int[] modes;
        public AirImpulseSettings impulses;
        public Animator animator;
        public string Phase { get; private set; }="Idle";
        public int Loops { get; private set; }
        public int SingleLandings { get; private set; }
        public int DoubleLandings { get; private set; }
        public event System.Action<HoAndTheBells.Audio.MovementCue> MovementSound;
        private CharacterController capsule;
        private int leg;
        private float elapsed,vertical,horizontal,idle=1.5f;
        private bool flying,second;
        private Vector3 direction;
        private void Awake() => capsule=GetComponent<CharacterController>();
        private void Play(string state)
        {
            if(Phase==state)return;Phase=state;animator.SetBool("Airborne",flying);
            animator.SetFloat("Speed",state=="Run"?2.8f:state=="Walk"?1.2f:0);
            animator.CrossFadeInFixedTime(state,.08f);
        }
        private void Update()
        {
            if(Time.timeScale<=0 || points==null || points.Length==0 || !animator)return;
            float dt=Time.deltaTime;
            if(idle>0) { idle-=dt;Play("Idle");capsule.Move(Vector3.down*2*dt);return; }
            Vector3 target=routeRoot.TransformPoint(points[leg]);
            if(flying)
            {
                elapsed+=dt;
                if(modes[leg]==3 && !second && elapsed>=.32f)
                {second=true;vertical=impulses.VerticalLaunch(impulses.doubleJumpHeight);Play("DoubleJump");MovementSound?.Invoke(HoAndTheBells.Audio.MovementCue.DoubleJump);MovementSound?.Invoke(HoAndTheBells.Audio.MovementCue.Dash);}
                float dy=vertical*dt-.5f*impulses.gravity*dt*dt;vertical-=impulses.gravity*dt;
                if(vertical<=0)Play(second?"FallDoubleJump":"FallJump");
                var flags=capsule.Move(direction*horizontal*dt+Vector3.up*dy);
                if((flags&CollisionFlags.Below)!=0 && vertical<0)
                {
                    if(second)DoubleLandings++;else SingleLandings++;
                    flying=false;animator.SetBool("Airborne",false);Next();
                }
                else if(elapsed>8)Recover();
                return;
            }
            Vector3 flat=Vector3.ProjectOnPlane(target-transform.position,Vector3.up);
            if(modes[leg]>=2)
            {
                flying=true;second=false;elapsed=0;direction=flat.normalized;
                vertical=impulses.VerticalLaunch(impulses.jumpHeight);
                float rise=transform.position.y-target.y;
                float duration=(vertical+Mathf.Sqrt(vertical*vertical+2*impulses.gravity*rise))/impulses.gravity;
                if(modes[leg]==3)
                {
                    float h=vertical*.32f-.5f*impulses.gravity*.32f*.32f+rise;
                    float v=impulses.VerticalLaunch(impulses.doubleJumpHeight);
                    duration=.32f+(v+Mathf.Sqrt(v*v+2*impulses.gravity*h))/impulses.gravity;
                }
                horizontal=flat.magnitude/Mathf.Max(.1f,duration);transform.rotation=Quaternion.LookRotation(direction);
                Play("Jump");MovementSound?.Invoke(HoAndTheBells.Audio.MovementCue.Jump);return;
            }
            if(flat.magnitude<.15f && Mathf.Abs(target.y-transform.position.y)<.45f) { Next();return; }
            Vector3 move=flat.normalized;transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(move),300*dt);
            float speed=modes[leg]==1?2.8f:1.2f;Play(modes[leg]==1?"Run":"Walk");
            capsule.Move(move*Mathf.Min(speed*dt,flat.magnitude)+Vector3.down*2*dt);
            elapsed+=dt;if(elapsed>30)Recover();
        }
        private void Next()
        { leg=(leg+1)%points.Length;elapsed=0;if(leg==0){Loops++;idle=1.5f;} }
        private void Recover()
        {
            flying=false;capsule.enabled=false;transform.position=routeRoot.TransformPoint(points[points.Length-1]);
            capsule.enabled=true;leg=0;elapsed=0;idle=1.5f;animator.SetBool("Airborne",false);
        }
    }
}
