using System;
using System.Collections.Generic;
using System.Reflection;
using HoAndTheBells.Player;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace HoAndTheBells.Editor
{
    public static class AdventurePlayerValidation
    {
        public static string Run()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Run in Play Mode.");
            var report = new List<string>();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player/AdventurePlayer.prefab");
            var go = UnityEngine.Object.Instantiate(prefab);
            go.name = "Temporary Controller Validation";
            var motor = go.GetComponent<AdventurePlayerMotor>();
            var input = go.GetComponent<AdventurePlayerInput>();
            var look = go.GetComponent<AdventurePlayerLook>();
            var cc = go.GetComponent<CharacterController>();
            motor.enabled = input.enabled = look.enabled = false;
            foreach (var camera in go.GetComponentsInChildren<Unity.Cinemachine.CinemachineCamera>()) camera.enabled = false;
            void Check(bool condition, string label)
            {
                if (!condition) throw new Exception("FAIL: " + label);
                report.Add("PASS: " + label);
            }
            void Reset(Vector3 position)
            {
                motor.SendMessage("OnDisable");
                cc.enabled = false; go.transform.SetPositionAndRotation(position, Quaternion.identity); cc.enabled = true;
                Physics.SyncTransforms();
                for (int i=0;i<10;i++) motor.Simulate(Vector2.zero,false,false,1f/60f);
            }
            try
            {
                foreach (int fps in new[] {30,60,120})
                {
                    Reset(new Vector3(1,0.05f,-8));
                    var start = go.transform.position;
                    for (int i=0;i<fps;i++) motor.Simulate(Vector2.up,false,false,1f/fps);
                    Check(Mathf.Abs(go.transform.position.z-start.z-4f)<0.03f, "walk 4 m at " + fps + " Hz");
                    Reset(new Vector3(1,0.05f,-8)); start = go.transform.position;
                    for (int i=0;i<fps;i++) motor.Simulate(Vector2.up,true,false,1f/fps);
                    Check(Mathf.Abs(go.transform.position.z-start.z-6.5f)<0.03f, "sprint 6.5 m at " + fps + " Hz");
                    Reset(new Vector3(1,0.05f,-8)); start = go.transform.position;
                    for (int i=0;i<fps;i++) motor.Simulate(Vector2.one,false,false,1f/fps);
                    var delta = go.transform.position-start; delta.y=0;
                    Check(Mathf.Abs(delta.magnitude-4f)<0.03f,"normalized diagonal at " + fps + " Hz");
                    Reset(new Vector3(1,0.05f,-8)); start=go.transform.position;
                    float singleApex=start.y;
                    for(int i=0;i<fps;i++)
                    {
                        motor.Simulate(Vector2.zero,false,i==0,1f/fps);
                        singleApex=Mathf.Max(singleApex,go.transform.position.y);
                    }
                    Check(Mathf.Abs(singleApex-start.y-1.2f)<0.05f && motor.IsGrounded && !motor.IsSliding,
                        "ordinary jump keeps 1.2 m height without slide at " + fps + " Hz");
                    Reset(new Vector3(1,0.05f,-8)); start=go.transform.position;
                    float highest=start.y, slideDistance=0;
                    bool sawSlide=false;
                    for (int i=0;i<fps*2;i++)
                    {
                        bool sliding=motor.IsSliding;
                        var before=go.transform.position;
                        var command=i>=fps/4 && !motor.IsGrounded ? Vector2.up : Vector2.zero;
                        motor.Simulate(command,false,i==0 || i==fps/4,1f/fps);
                        highest=Mathf.Max(highest,go.transform.position.y);
                        if(sliding) {slideDistance+=go.transform.position.z-before.z; sawSlide=true;}
                    }
                    Check(highest-start.y>1.25f && highest-start.y<1.65f && motor.IsGrounded,
                        "double jump gives small extra lift and lands at " + fps + " Hz");
                    Check(go.transform.position.z-start.z>3.5f,"forward input moves during double jump at " + fps + " Hz");
                    Check(sawSlide && Mathf.Abs(slideDistance-0.7f)<0.035f && !motor.IsSliding,
                        "landing slide decays over 0.35 s and covers 0.7 m at " + fps + " Hz");
                    var baseline=go.transform.position;
                    Reset(new Vector3(1,0.05f,-8));
                    for(int i=0;i<fps*2;i++)
                        motor.Simulate(i>=fps/4 && !motor.IsGrounded ? Vector2.up : Vector2.zero,
                            false,i==0 || i==fps/4 || i==fps/2,1f/fps);
                    Check(Vector3.Distance(go.transform.position,baseline)<0.015f,
                        "third airborne press does not add an impulse at " + fps + " Hz");
                    Reset(new Vector3(1,0.05f,-8));
                    start=go.transform.position;
                    for(int i=0;i<fps*2;i++) motor.Simulate(Vector2.zero,false,i==0 || i==fps/4,1f/fps);
                    Check(Vector2.Distance(new Vector2(start.x,start.z),new Vector2(go.transform.position.x,go.transform.position.z))<0.01f,
                        "vertical double jump and landing do not invent a forward dash at " + fps + " Hz");
                    Reset(new Vector3(1,0.05f,-8));
                    motor.Simulate(Vector2.zero,false,true,1f/fps);
                    for(int i=0;i<fps/4;i++) motor.Simulate(Vector2.zero,false,false,1f/fps);
                    motor.Simulate(Vector2.right,true,true,1f/fps);
                    Check(motor.IsAirImpulsing && !motor.AirJumpAvailable,"single available airborne impulse at " + fps + " Hz");
                    go.transform.rotation=Quaternion.Euler(0,90,0); start=go.transform.position;
                    motor.Simulate(Vector2.right,true,false,1f/fps);
                    var impulseDelta=go.transform.position-start;
                    Check(Mathf.Abs(impulseDelta.x)<0.01f && Mathf.Abs(impulseDelta.z+8f/fps)<0.015f,
                        "air direction follows current yaw and right input without adding sprint at " + fps + " Hz");
                    start=go.transform.position;
                    motor.Simulate(Vector2.down,false,false,1f/fps);
                    impulseDelta=go.transform.position-start;
                    Check(Mathf.Abs(impulseDelta.x+8f/fps)<0.015f && Mathf.Abs(impulseDelta.z)<0.01f,
                        "changing WASD changes airborne direction at " + fps + " Hz");
                    start=go.transform.position;
                    motor.Simulate(Vector2.zero,true,false,1f/fps);
                    impulseDelta=go.transform.position-start; impulseDelta.y=0;
                    Check(impulseDelta.magnitude<0.01f,"releasing input stops airborne horizontal motion at " + fps + " Hz");
                    start=go.transform.position;
                    motor.Simulate(Vector2.one,true,false,1f/fps);
                    impulseDelta=go.transform.position-start; impulseDelta.y=0;
                    Check(Mathf.Abs(impulseDelta.magnitude-8f/fps)<0.015f,"air diagonal is normalized at " + fps + " Hz");
                    motor.SetControlEnabled(false);
                    Check(!motor.IsAirImpulsing && !motor.IsSliding,"control lock clears impulse at " + fps + " Hz");
                    Reset(new Vector3(1,0.05f,-8));
                    for(int i=0;i<fps && !motor.IsSliding;i++)
                        motor.Simulate(i>=fps/4 ? Vector2.up : Vector2.zero,false,i==0 || i==fps/4,1f/fps);
                    Check(motor.IsSliding,"double jump reaches steerable landing slide at " + fps + " Hz");
                    start=go.transform.position; motor.Simulate(Vector2.right,false,false,1f/fps);
                    impulseDelta=go.transform.position-start;
                    Check(impulseDelta.x>0.01f && Mathf.Abs(impulseDelta.z)<0.01f,"input steers landing slide at " + fps + " Hz");
                    start=go.transform.position; motor.Simulate(Vector2.zero,false,false,1f/fps);
                    impulseDelta=go.transform.position-start;
                    Check(impulseDelta.x>0.01f && Mathf.Abs(impulseDelta.z)<0.01f,"slide keeps last direction when input is released at " + fps + " Hz");
                    Reset(new Vector3(1,0.05f,-8));
                    go.transform.rotation=Quaternion.identity;
                    for(int i=0;i<fps;i++) look.ApplyLook(new Vector2(600f/fps,0));
                    Check(Mathf.Abs(Mathf.DeltaAngle(go.transform.eulerAngles.y,72f))<0.05f,"mouse displacement independent of " + fps + " Hz");
                }
                Reset(new Vector3(10,0.05f,-8));
                for(int i=0;i<120;i++) motor.Simulate(Vector2.right,true,false,1f/60);
                Check(go.transform.position.x<11.5f,"wall blocks controller");
                Reset(new Vector3(10,0.05f,-8)); go.transform.rotation=Quaternion.Euler(0,90,0);
                for(int i=0;i<120;i++) motor.Simulate(i>=15 && !motor.IsGrounded ? Vector2.up : Vector2.zero,false,i==0 || i==15,1f/60);
                Check(go.transform.position.x<11.5f && !motor.IsAirImpulsing && !motor.IsSliding,
                    "wall interrupts input-directed air motion without tunnelling or residual slide");
                Reset(new Vector3(-5,0.05f,-4)); float ceilingMax=go.transform.position.y;
                for(int i=0;i<120;i++) {motor.Simulate(Vector2.zero,false,i==0,1f/60);ceilingMax=Mathf.Max(ceilingMax,go.transform.position.y);}
                Check(ceilingMax<2.2f-(cc.center.y+cc.height/2f)+0.06f && motor.IsGrounded,"ceiling cancels upward velocity and player lands");
                Reset(new Vector3(-5,0.05f,-0.5f));
                for(int i=0;i<75;i++) motor.Simulate(Vector2.up,false,false,1f/60);
                Check(go.GetComponent<PlayerTraversalProbe>().Feet.y>1.1f,"climbs 0.25 m steps");
                Reset(new Vector3(5,0.05f,-1));
                for(int i=0;i<100;i++) motor.Simulate(Vector2.up,false,false,1f/60);
                Check(go.transform.position.y>1.2f,"climbs 15 degree ramp");
                for(int i=0;i<75;i++) motor.Simulate(Vector2.right,false,false,1f/60);
                Check(go.transform.position.y<0.1f && motor.IsGrounded,"falls from landing and regains ground");
                look.ApplyLook(new Vector2(0,100000));
                Check(Mathf.Abs(Mathf.DeltaAngle(look.EyeTarget.localEulerAngles.x,-80f))<0.01f,"pitch clamped at -80");
                look.ApplyLook(new Vector2(0,-200000));
                Check(Mathf.Abs(Mathf.DeltaAngle(look.EyeTarget.localEulerAngles.x,80f))<0.01f,"pitch clamped at +80");
                motor.SetControlEnabled(false);
                Check(!input.HasControl && input.Move==Vector2.zero && Cursor.lockState==CursorLockMode.None,"public control lock releases cursor and clears intent");
                return string.Join("\n",report);
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }

        public static string RunInput()
        {
            if (!Application.isPlaying || !Application.isFocused) throw new InvalidOperationException("Focus the playing Editor first.");
            var originalKeyboard=Keyboard.current; var originalMouse=Mouse.current;
            var keyboard=InputSystem.AddDevice<Keyboard>(); var mouse=InputSystem.AddDevice<Mouse>();
            var input=UnityEngine.Object.FindAnyObjectByType<AdventurePlayerInput>();
            var update=typeof(AdventurePlayerInput).GetMethod("Update",BindingFlags.NonPublic|BindingFlags.Instance);
            void Tick(KeyboardState keys, MouseState pointer)
            {
                InputSystem.QueueStateEvent(keyboard,keys); InputSystem.QueueStateEvent(mouse,pointer);
                InputSystem.Update(); update.Invoke(input,null);
            }
            void Check(bool ok,string label) {if(!ok) throw new Exception("FAIL: "+label);}
            try
            {
                input.SetControlEnabled(true);
                Tick(new KeyboardState(Key.W,Key.D,Key.LeftShift,Key.Space),new MouseState {delta=new Vector2(20,-10)});
                Check(Mathf.Abs(input.Move.magnitude-1)<0.001f && input.Sprint && input.JumpPressed && input.Look.x==20,"direct device polling");
                Tick(new KeyboardState(Key.W,Key.Space),new MouseState());
                Check(!input.JumpPressed,"holding jump does not repeat the press edge");
                input.SetRecoveryActive(true, true);
                Tick(new KeyboardState(Key.W),new MouseState());
                Check(!input.HasControl && input.Move==Vector2.zero,"respawn still blocks movement before blinking");
                input.SetRecoveryActive(true, false, true);
                Tick(new KeyboardState(Key.W,Key.LeftShift),new MouseState {delta=new Vector2(12,0)});
                Check(input.HasControl && input.Move.y==1 && input.Sprint && input.Look.x==12,
                    "blinking accepts movement and camera input");
                input.SetControlEnabled(false);
                Tick(new KeyboardState(Key.W),new MouseState());
                Check(!input.HasControl && input.Move==Vector2.zero,"pause lock overrides blinking movement");
                input.SetControlEnabled(true); input.SetRecoveryActive(false);
                Tick(new KeyboardState(Key.Escape),new MouseState());
                Check(!input.HasControl && input.Move==Vector2.zero && Cursor.visible,"Escape releases controls");
                Tick(new KeyboardState(),new MouseState());
                Tick(new KeyboardState(),new MouseState().WithButton(MouseButton.Left));
                Check(input.HasControl && input.Look==Vector2.zero,"click recaptures without mouse jump");
                input.SendMessage("OnApplicationFocus",false);
                Check(!input.HasControl && input.Move==Vector2.zero,"focus loss clears intent");
                input.SetControlEnabled(false);
                Tick(new KeyboardState(Key.W),new MouseState().WithButton(MouseButton.Left));
                Check(!input.HasControl && input.Move==Vector2.zero,"menu control lock cannot be bypassed by click");
                var removed = new List<InputDevice>();
                foreach (var device in InputSystem.devices)
                    if (device is Keyboard || device is Mouse) removed.Add(device);
                try
                {
                    foreach(var device in removed) InputSystem.RemoveDevice(device);
                    input.SetControlEnabled(true);
                    update.Invoke(input,null);
                    Check(Keyboard.current==null && Mouse.current==null && !input.HasControl && input.Move==Vector2.zero,"missing devices clear intent without exceptions");
                }
                finally { foreach(var device in removed) InputSystem.AddDevice(device); }
                return "PASS: Keyboard.current / Mouse.current, sprint, jump edge and hold, diagonal, Escape, click recapture, focus loss, external control lock, missing devices";
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard); InputSystem.RemoveDevice(mouse);
                originalKeyboard?.MakeCurrent(); originalMouse?.MakeCurrent(); input.SetRecoveryActive(false); input.SetControlEnabled(true);
            }
        }
    }
}
