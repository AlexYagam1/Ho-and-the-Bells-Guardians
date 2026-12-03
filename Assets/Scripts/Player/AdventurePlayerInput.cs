using UnityEngine;
using UnityEngine.InputSystem;

namespace HoAndTheBells.Player
{
    [DefaultExecutionOrder(-200)]
    public sealed class AdventurePlayerInput : MonoBehaviour
    {
        public Vector2 Move { get; private set; }
        public Vector2 Look { get; private set; }
        public bool Sprint { get; private set; }
        public bool JumpPressed { get; private set; }
        public bool DropPressed { get; private set; }
        public bool AttackPressed {get;private set;}
        public bool SpecialHeld {get;private set;}
        public bool SpecialReleased {get;private set;}
        public int PartySlotPressed {get;private set;}=-1;
        public bool RecruitmentActive {get;private set;}
        public bool PartySwitchActive {get;private set;}
        public bool SceneTransitionActive {get;private set;}
        public bool SlingshotActive {get;private set;}
        public bool CampaignActive {get;private set;}
        private bool campaignCursor;
        public void SetCampaignActive(bool active,bool cursor=false){CampaignActive=active;campaignCursor=active && cursor;Clear();if(campaignCursor)Release();else Capture();}
        private bool slingshotCursor;
        public void SetSlingshotActive(bool active,bool cursor=false){SlingshotActive=active;slingshotCursor=active && cursor;Clear();if(slingshotCursor)Release();else Capture();}
        public void SetSceneTransitionActive(){GetComponent<YarnAnchorFlight>()?.Abort();GetComponent<PlayerSlingshotController>()?.Abort();SceneTransitionActive=true;Clear();}
        public void SetRecruitmentActive(bool active) { RecruitmentActive=active;Clear();if(active)Release();else if(controlEnabled)Capture(); }
        public void SetPartySwitchActive(bool active) { PartySwitchActive=active;Clear(); }
        public bool HasControl => controlEnabled && !CampaignActive && !SlingshotActive && !SceneTransitionActive && !RecruitmentActive && !PartySwitchActive && !ShowcaseActive && !DialogueActive && (!RecoveryActive || RecoveryAllowsMovement) && !PortalActive && captured && Application.isFocused;
        public bool ShowcaseActive { get; private set; }
        public void SetShowcaseActive(bool active) { ShowcaseActive=active; Clear(); if(active)Release();else if(controlEnabled)Capture(); }
        public bool PortalActive { get; private set; }
        private bool portalCursor;
        public bool RecoveryActive { get; private set; }
        public bool RecoverySuspendsMotor { get; private set; }
        public bool RecoveryAllowsMovement { get; private set; }
        public bool DialogueActive { get; private set; }
        private bool controlEnabled = true;
        private bool captured;

        private void Start() => Capture();

        public void SetPortalActive(bool active, bool showCursor = false)
        {
            PortalActive = active; portalCursor = active && showCursor;
            Clear();
            if (portalCursor) Release(); else Capture();
        }

        public void SetRecoveryActive(bool active, bool suspendMotor = false, bool allowMovement = false)
        {
            RecoveryActive = active;
            RecoverySuspendsMotor = active && suspendMotor;
            RecoveryAllowsMovement = active && !suspendMotor && allowMovement;
            Clear();
            Capture();
        }

        public void SetDialogueActive(bool active)
        {
            DialogueActive = active;
            if (active) Release();
            else if (controlEnabled) Capture();
        }

        public void SetControlEnabled(bool enabled)
        {
            controlEnabled = enabled;
            if (!enabled) Release();
            else Capture();
        }

        private void Update()
        {
            Clear();
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if(PartySwitchActive || SceneTransitionActive)return;
            if(CampaignActive){if(campaignCursor)Release();return;}
            if(SlingshotActive){if(slingshotCursor || !controlEnabled || !Application.isFocused)Release();else Capture();return;}
            if (!Application.isFocused || !controlEnabled || RecruitmentActive || ShowcaseActive || DialogueActive || keyboard == null || mouse == null)
            {
                Release();
                return;
            }
            if (keyboard.escapeKey.wasPressedThisFrame) { Release(); return; }
            if (RecoveryActive && !RecoveryAllowsMovement) return;
            if (PortalActive) { if (portalCursor) Release(); return; }
            if (captured && Cursor.lockState != CursorLockMode.Locked) Release();
            if (!captured)
            {
                if (mouse.leftButton.wasPressedThisFrame) Capture();
                return; // Discard the recapture frame's mouse delta.
            }
            Move = Vector2.ClampMagnitude(new Vector2(
                (keyboard.dKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed ? 1 : 0),
                (keyboard.wKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed ? 1 : 0)), 1f);
            Look = mouse.delta.ReadValue();
            Sprint = keyboard.leftShiftKey.isPressed;
            JumpPressed = keyboard.spaceKey.wasPressedThisFrame;
            DropPressed = keyboard.leftCtrlKey.wasPressedThisFrame;
            AttackPressed=mouse.leftButton.wasPressedThisFrame;
            SpecialHeld=mouse.rightButton.isPressed;SpecialReleased=mouse.rightButton.wasReleasedThisFrame;
            if(keyboard.digit1Key.wasPressedThisFrame)PartySlotPressed=0;
            else if(keyboard.digit2Key.wasPressedThisFrame)PartySlotPressed=1;
            else if(keyboard.digit3Key.wasPressedThisFrame)PartySlotPressed=2;
            else if(keyboard.digit4Key.wasPressedThisFrame)PartySlotPressed=3;
        }

        private void Capture()
        {
            if (!controlEnabled || campaignCursor || slingshotCursor || RecruitmentActive || ShowcaseActive || DialogueActive || !Application.isFocused || Keyboard.current == null || Mouse.current == null) return;
            captured = true;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void Release()
        {
            captured = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Clear();
        }

        private void Clear() { Move = Look = Vector2.zero; Sprint = JumpPressed = DropPressed = AttackPressed = SpecialHeld = SpecialReleased = false;PartySlotPressed=-1; }
        private void OnApplicationFocus(bool focused) { if (!focused) Release(); }
        private void OnDisable() => Release();
    }
}
