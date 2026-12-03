using System.Collections;
using HoAndTheBells.NPC;
using HoAndTheBells.UI;
using Unity.Cinemachine;
using UnityEngine;

namespace HoAndTheBells.Player
{
    [DefaultExecutionOrder(-60)]
    [RequireComponent(typeof(CatHealth), typeof(PlayerSafeGround), typeof(VoidCameraRig))]
    public sealed class PlayerVoidRecovery : MonoBehaviour
    {
        [SerializeField] private PlayerDamageHud hud;
        [SerializeField] private CanvasGroup blackFade;
        [SerializeField] private ContinueMenuController continueMenu;
        [SerializeField, Min(.01f)] private float fallingSeconds = .8f;
        [SerializeField, Min(.01f)] private float fadeSeconds = .45f;
        [SerializeField, Min(.01f)] private float blinkingSeconds = 2;
        [SerializeField, Min(.05f)] private float blinkInterval = .15f;
        private CatHealth health;
        private AdventurePlayerInput input;
        private AdventurePlayerMotor motor;
        private PlayerSafeGround ground;
        private VoidCameraRig rig;
        private CatDialogueController dialogue;
        private CinemachineCamera firstPerson;
        public bool Active { get; private set; }
        public bool ContinueShowing => continueMenu != null && continueMenu.Showing;
        public string Phase { get; private set; } = "Gameplay";
        public Pose LastReturnPose { get; private set; }

        private void Awake()
        {
            health = GetComponent<CatHealth>(); input = GetComponent<AdventurePlayerInput>();
            motor = GetComponent<AdventurePlayerMotor>(); ground = GetComponent<PlayerSafeGround>();
            rig = GetComponent<VoidCameraRig>();
            dialogue = FindAnyObjectByType<CatDialogueController>();
            firstPerson = GetComponentInChildren<CinemachineCamera>();
            blackFade.alpha = 0;
        }
        private void OnEnable() => GetComponent<CatHealth>().Damaged += OnDamage;
        private void OnDisable()
        {
            if (health != null) health.Damaged -= OnDamage;
            CancelRecovery();
        }
        private void Update()
        {
            if (Active || input.SceneTransitionActive || Time.timeScale <= 0 || (GetComponent<HoAndTheBells.Party.PartyController>()?.Busy??false)) return;
            ground.TrackGround();
            if (ground.Island != null && transform.position.y < ground.Island.VoidHeight)
                StartCoroutine(Recover());
        }
        private void OnDamage(CatDamage damage)
        {
            if (damage.Cause == DamageCause.Void) return;
            hud.Present(damage);
            if (damage.After == 0)
            {
                var party=GetComponent<HoAndTheBells.Party.PartyController>();
                if(party && party.HandleControlledDefeat())return;
                BeginRecovery(true);
                StartCoroutine(CommonDefeat());
            }
        }
        private void BeginRecovery(bool suspend)
        {
            Active = true;
            dialogue?.Abort();
            input.SetRecoveryActive(true, suspend);
            health.RecoveryProtected = true;
        }
        private IEnumerator Recover()
        {
            int before = health.Current;
            if (!health.TakeDamage(DamageCause.Void)) yield break;
            var party=GetComponent<HoAndTheBells.Party.PartyController>();
            if(health.Current==0 && party && party.HandleControlledDefeat())yield break;
            BeginRecovery(false);
            Phase = "Falling"; rig.BeginFall(fallingSeconds);
            yield return Wait(fallingSeconds);
            Phase = "FadeOut";
            yield return Fade(0, 1);
            input.SetRecoveryActive(true, true);
            if (!ground.TryGetReturnPose(out var pose))
            {
                // Never put the capsule into a now-blocked or removed return surface.
                Phase = "NoSafeGround";
                rig.Cancel(); blackFade.alpha = 0;
                hud.Present(new CatDamage(before, health.Current, DamageCause.Void));
                while (hud.IsAnimating) yield return null;
                continueMenu.Open();
                yield break;
            }
            LastReturnPose = pose;
            var delta = pose.position - transform.position;
            motor.ResetToPose(pose.position, pose.rotation);
            if (firstPerson != null) firstPerson.OnTargetObjectWarped(GetComponent<AdventurePlayerLook>().EyeTarget, delta);
            rig.ShowRecovery(); rig.SetGray(true);
            Phase = "FadeIn";
            yield return Fade(1, 0);
            hud.Present(new CatDamage(before, health.Current, DamageCause.Void));
            Phase = "Blinking";
            // Keep recovery protection and interaction locks while allowing third-person gameplay.
            input.SetRecoveryActive(true, health.Current == 0, health.Current > 0);
            for (float t = 0; t < blinkingSeconds; t += Time.deltaTime)
            {
                rig.SetGray(Mathf.FloorToInt(t / blinkInterval) % 2 == 0);
                yield return null;
            }
            rig.SetGray(false);
            if (health.Current == 0)
            {
                while (hud.IsAnimating) yield return null;
                Phase = "Continue"; continueMenu.Open();
                yield break;
            }
            Phase = "Returning"; rig.ReturnToFirstPerson();
            while (rig.Active) yield return null;
            Finish();
        }
        private IEnumerator CommonDefeat()
        {
            Phase = "Defeated";
            while (hud.IsAnimating) yield return null;
            Phase = "Continue"; continueMenu.Open();
        }
        private IEnumerator Wait(float seconds)
        {
            for (float t = 0; t < seconds; t += Time.deltaTime) yield return null;
        }
        private IEnumerator Fade(float from, float to)
        {
            for (float t = 0; t < fadeSeconds; t += Time.deltaTime)
            { blackFade.alpha = Mathf.Lerp(from, to, t / fadeSeconds); yield return null; }
            blackFade.alpha = to;
        }
        private void Finish()
        {
            Active = false; Phase = "Gameplay";
            health.RecoveryProtected = false;
            input.SetRecoveryActive(false);
        }
        public void CancelRecovery()
        {
            StopAllCoroutines();
            if (rig != null) rig.Cancel();
            if (hud != null) hud.Clear();
            if (blackFade != null) blackFade.alpha = 0;
            if (health != null) health.RecoveryProtected = false;
            Active = false; Phase = "Gameplay";
            if (input != null) input.SetRecoveryActive(false);
            if (ground != null) ground.ResetHistory();
        }
    }
}
