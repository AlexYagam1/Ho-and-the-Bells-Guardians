using HoAndTheBells.UI;
using UnityEngine;

namespace HoAndTheBells.Player
{
    [DefaultExecutionOrder(-75)]
    public sealed class PlayerCameraMotion : MonoBehaviour
    {
        public Transform offsetTarget;
        private AdventurePlayerInput input;
        private AdventurePlayerMotor motor;
        private CharacterController capsule;
        private float phase;
        private Vector3 offset;
        public bool Sprinting { get; private set; }
        public Vector3 CurrentOffset => offset;
        private void Awake()
        {
            input=GetComponent<AdventurePlayerInput>(); motor=GetComponent<AdventurePlayerMotor>();
            capsule=GetComponent<CharacterController>();
        }
        private void LateUpdate()
        {
            if (!offsetTarget || !input || !motor) return;
            bool firstPerson=input.HasControl && !input.RecoveryActive && Time.timeScale>0;
            float speed=Vector3.ProjectOnPlane(capsule.velocity,Vector3.up).magnitude;
            Simulate(Time.deltaTime,speed,firstPerson,motor.IsGrounded,input.Sprint,motor.IsSliding);
        }
        public void Simulate(float deltaTime,float horizontalSpeed,bool firstPerson,bool grounded,bool sprint,bool sliding=false)
        {
            bool moving=firstPerson && grounded && !sliding && horizontalSpeed>.2f;
            Sprinting=moving && sprint && horizontalSpeed>4.2f;
            var target=Vector3.zero;
            if (moving && GamePreferences.Bobbing)
            {
                phase+=deltaTime*(Sprinting?2.8f:2f)*Mathf.PI*2;
                float amplitude=(Sprinting ? .025f : .015f)*GamePreferences.Intensity;
                target=new Vector3(Mathf.Sin(phase*.5f)*amplitude*.45f,Mathf.Sin(phase)*amplitude,0);
            }
            if (!firstPerson) { phase=0; offset=Vector3.zero; }
            else offset=Vector3.Lerp(offset,target,1-Mathf.Exp(-16*deltaTime));
            if(offsetTarget)offsetTarget.localPosition=offset;
        }
        public void ResetMotion() { phase=0;offset=Vector3.zero;Sprinting=false;if(offsetTarget)offsetTarget.localPosition=Vector3.zero; }
        private void OnDisable() => ResetMotion();
    }
}
