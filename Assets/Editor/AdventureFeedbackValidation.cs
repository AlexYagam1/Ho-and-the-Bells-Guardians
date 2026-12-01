using System;
using HoAndTheBells.Player;
using Unity.Cinemachine;
using UnityEngine;

namespace HoAndTheBells.Editor
{
    public static class AdventureFeedbackValidation
    {
        // Runtime-only visual fixture. Leaving Play Mode restores the real player.
        public static string PrepareAuraPreview(float maximum, float reserve)
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Play Mode required.");
            var player=GameObject.Find("Adventure Player");
            var motor=player.GetComponent<AdventurePlayerMotor>();
            var input=player.GetComponent<AdventurePlayerInput>();
            var look=player.GetComponent<AdventurePlayerLook>();
            var feedback=player.GetComponent<PlayerStaminaFeedback>();
            var stamina=player.GetComponent<PlayerStamina>();
            var cc=player.GetComponent<CharacterController>();
            motor.enabled=input.enabled=look.enabled=feedback.enabled=false;
            motor.SendMessage("OnDisable");
            cc.enabled=false; player.transform.SetPositionAndRotation(new Vector3(1,0.05f,-8),Quaternion.identity); cc.enabled=true;
            Physics.SyncTransforms(); cc.Move(Vector3.down*0.001f);
            for(int i=0;i<40;i++) motor.Simulate(Vector2.zero,false,false,1f/60);
            stamina.SetMaximumStamina(maximum); stamina.Restore(maximum);
            cc.enabled=false; player.transform.SetPositionAndRotation(new Vector3(8,1.8f,-4),Quaternion.identity); cc.enabled=true;
            Physics.SyncTransforms(); cc.Move(Vector3.down*0.001f);
            motor.Simulate(Vector2.up,false,false,1f/60);
            if(motor.State!=AdventurePlayerMotor.MovementState.Climbing) throw new Exception("Preview failed to engage wall");
            stamina.Restore(maximum); stamina.Consume(maximum-reserve);
            look.ApplyLook(new Vector2(-600,0));
            feedback.AdvanceVisuals(0.3f);
            return "Preview: maximum="+maximum+", current="+stamina.Current+", extent="+player.GetComponentInChildren<StaminaAuraGraphic>().Coverage;
        }

        public static void Run(GameObject player, GameObject environment, Vector3 basePosition,
            Action<Vector3> Reset, Action<string,Action> Test)
        {
            var motor=player.GetComponent<AdventurePlayerMotor>();
            var stamina=player.GetComponent<PlayerStamina>();
            var feedback=player.GetComponent<PlayerStaminaFeedback>();
            var aura=player.GetComponentInChildren<StaminaAuraGraphic>();
            void Check(bool condition,string label) { if(!condition) throw new Exception(label); }
            GameObject Box(string name,Vector3 center,Vector3 size,bool climbable=false)
            {
                var box=GameObject.CreatePrimitive(PrimitiveType.Cube); box.name=name;
                box.transform.SetParent(environment.transform);
                box.transform.position=basePosition+center; box.transform.localScale=size;
                if(climbable) box.AddComponent<ClimbableSurface>();
                Physics.SyncTransforms(); return box;
            }
            Test("feedback pulse, recovery persistence and control cancellation",()=>
            {
                var wall=Box("Feedback wall",new Vector3(0,5,0),new Vector3(6,10,0.5f),true);
                try
                {
                    Reset(new Vector3(0,2,-0.8f)); feedback.enabled=true;
                    motor.Simulate(Vector2.up,false,false,1f/60);
                    feedback.AdvanceVisuals(0.15f);
                    Check(aura.color.a>0.3f,"green appears on engage");
                    stamina.Consume(stamina.Current-10);
                    float minimum=1,maximum=0;
                    for(int i=0;i<40;i++)
                    {
                        feedback.AdvanceVisuals(0.02f);
                        minimum=Mathf.Min(minimum,aura.color.a); maximum=Mathf.Max(maximum,aura.color.a);
                    }
                    Check(maximum-minimum>0.1f,"red opacity pulses");
                    var noise=player.GetComponentInChildren<CinemachineBasicMultiChannelPerlin>();
                    Check(noise.AmplitudeGain>0 && noise.NoiseProfile.PositionNoise.Length==0,"rotation-only fatigue noise");
                    stamina.Consume(stamina.Current-0.01f);
                    var position=player.transform.position;
                    motor.Simulate(Vector2.zero,false,false,1f/60);
                    feedback.AdvanceVisuals(0.01f);
                    Check(stamina.Current==0 && motor.State==AdventurePlayerMotor.MovementState.Locomotion && player.transform.position.y<position.y && aura.color.a>0 && aura.Coverage>=StaminaAuraGraphic.EmptyCoverage,"red bottom edge persists on fall");
                    feedback.AdvanceVisuals(0.35f);
                    Check(aura.color.a>0 && noise.AmplitudeGain==0,"aura persists through recovery while camera shake fades");
                    stamina.Restore(1f); feedback.AdvanceVisuals(0.05f);
                    Check(aura.color.a>0 && aura.Coverage>=StaminaAuraGraphic.EmptyCoverage,"aura remains while reserve recovers");
                    stamina.Restore(stamina.Maximum); feedback.AdvanceVisuals(0.2f);
                    Check(aura.color.a==0,"aura fades after reserve is full");
                    Reset(new Vector3(0,2,-0.8f)); motor.Simulate(Vector2.up,false,false,1f/60);
                    motor.Simulate(Vector2.up,false,false,1f/60,false,false);
                    feedback.ClearFeedback();
                    Check(motor.State==AdventurePlayerMotor.MovementState.Locomotion && aura.color.a==0,"loss of control detaches and clears visual");
                }
                finally { feedback.enabled=false; UnityEngine.Object.DestroyImmediate(wall); Physics.SyncTransforms(); }
            });
            Test("capacity, colors, coverage, pause and no bar",()=>
            {
                Reset(new Vector3(-5,0.05f,-10));
                foreach(float capacity in new[]{100f,150f,200f,250f})
                {
                    float previousReserve=stamina.Current;
                    stamina.SetMaximumStamina(capacity); Check(stamina.Current==previousReserve,"maximum increase does not refill");
                    stamina.Restore(capacity-stamina.Current);
                    feedback.AdvanceVisuals(0.25f);
                    Check(Mathf.Abs(aura.Coverage-Mathf.Clamp01(stamina.Current/200f))<0.001f,"reserve coverage "+capacity);
                }
                stamina.Restore(150); Check(feedback.EvaluateColor(stamina.Current)==Color.white,"250 white");
                Check(feedback.EvaluateColor(200)==Color.white && feedback.EvaluateColor(199)!=Color.white,"white threshold absolute");
                Color at100=feedback.EvaluateColor(100); stamina.SetMaximumStamina(150);
                Check(stamina.Current==150 && feedback.EvaluateColor(100)==at100,"decrease clamps, colors ignore maximum");
                Check(feedback.EvaluateColor(15).r>0.9f && feedback.EvaluateColor(15).g<0.1f,"critical red");
                Check(feedback.EvaluateColor(50).r>0.9f && feedback.EvaluateColor(50).g>0.2f,"orange");
                feedback.AdvanceVisuals(0.25f); float coverage=aura.Coverage;
                stamina.Consume(100); feedback.AdvanceVisuals(0.1f);
                Check(aura.Coverage<coverage,"consumption shrinks coverage toward the bottom");
                Check(StaminaAuraGraphic.EdgeAlpha(new Vector2(0.5f,0.5f),1)==0,"center transparent");
                Check(StaminaAuraGraphic.EdgeAlpha(new Vector2(0,0.75f),0.5f)==0,"upper half absent at 100");
                Check(StaminaAuraGraphic.EdgeAlpha(new Vector2(0.5f,1),1)>0.9f,"top border at 200");
                Check(StaminaAuraGraphic.EdgeAlpha(new Vector2(0.5f,0),StaminaAuraGraphic.EmptyCoverage)>0,"minimum bottom edge visible at zero");
                float reserve=stamina.Current; stamina.TickRecovery(true,0); feedback.AdvanceVisuals(0);
                Check(stamina.Current==reserve,"pause freezes progress");
                Check(player.GetComponentsInChildren<UnityEngine.UI.Slider>(true).Length==0,"no bar");
                bool invalid=false; try{stamina.SetMaximumStamina(float.NaN);}catch(ArgumentOutOfRangeException){invalid=true;}
                Check(invalid,"invalid maximum rejected");
            });
        }
    }
}
