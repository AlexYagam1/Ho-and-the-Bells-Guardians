using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HoAndTheBells.NPC;
using HoAndTheBells.Player;
using HoAndTheBells.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace HoAndTheBells.Editor
{
    public sealed class PlayerVoidValidation
    {
        public static string Result { get; private set; } = "Not started";
        private readonly List<string> checks = new List<string>();
        private PlayerVoidRecovery recovery;
        private AdventurePlayerMotor motor;
        private CatHealth health;
        private PlayerSafeGround ground;
        private AdventurePlayerInput input;
        private PlayerDamageHud hud;
        private VoidCameraRig rig;
        private readonly Stack<IEnumerator> routines = new Stack<IEnumerator>();

        public static void Begin(bool preview = false)
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Play Mode required");
            if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name!="SampleScene")throw new InvalidOperationException("Open SampleScene before this validation; the base is covered by IslandPortalValidation.");
            var runner = new PlayerVoidValidation();
            Result = "Running";
            runner.routines.Push(preview ? runner.Preview() : runner.Run());
            EditorApplication.update += runner.Tick;
        }
        private void Tick()
        {
            try
            {
                if (!Application.isPlaying) throw new Exception("Play Mode ended during validation");
                if (routines.Count > 0)
                {
                    var routine = routines.Peek();
                    if (!routine.MoveNext()) routines.Pop();
                    else if (routine.Current is IEnumerator nested) routines.Push(nested);
                }
                if (routines.Count > 0) return;
                if (Result == "Running") Result = string.Join("\n", checks);
            }
            catch (Exception error)
            {
                Time.timeScale = 1;
                Result = string.Join("\n", checks) + "\nFAIL: " + error.Message;
            }
            EditorApplication.update -= Tick;
        }
        private void Bind()
        {
            recovery = Object.FindAnyObjectByType<PlayerVoidRecovery>();
            motor = recovery.GetComponent<AdventurePlayerMotor>(); health = recovery.GetComponent<CatHealth>();
            ground = recovery.GetComponent<PlayerSafeGround>(); input = recovery.GetComponent<AdventurePlayerInput>();
            rig = recovery.GetComponent<VoidCameraRig>(); hud = Object.FindAnyObjectByType<PlayerDamageHud>();
        }
        private void Check(bool condition, string name)
        {
            if (!condition) throw new Exception(name);
            checks.Add("PASS: " + name);
        }
        private IEnumerator Until(Func<bool> condition, float timeout = 12)
        {
            float deadline = Time.realtimeSinceStartup + timeout;
            while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
        }
        private IEnumerator Settle(Vector3 position)
        {
            if (SceneManager.GetActiveScene().path == HoAndTheBells.World.IslandTravel.BaseScene && position == new Vector3(0,.05f,-7))
                position = ground.Island.Spawn.position;
            motor.ResetToPose(position, Quaternion.identity);
            yield return Delay(.4f);
        }
        private IEnumerator Delay(float seconds, bool realtime = false)
        {
            float deadline = (realtime ? Time.realtimeSinceStartup : Time.time) + seconds;
            while ((realtime ? Time.realtimeSinceStartup : Time.time) < deadline) yield return null;
        }
        private void Fall(Vector3 position)
        {
            if (SceneManager.GetActiveScene().path == HoAndTheBells.World.IslandTravel.BaseScene)
            { position.x = Mathf.Sign(position.x) * 160; position.y = ground.Island.VoidHeight - .2f; }
            motor.ResetToPose(position, Quaternion.identity);
        }

        private IEnumerator Preview()
        {
            Bind();
            recovery.CancelRecovery(); health.RestoreAll();
            yield return Settle(new Vector3(0, .05f, -7));
            ground.ResetHistory();
            Fall(new Vector3(35, -5.2f, -7));
            yield return Until(() => recovery.Phase == "Blinking");
            yield return Delay(.35f);
            rig.SetGray(true); Time.timeScale = 0;
            Result = "Preview ready: split heart, gray cat, third person";
        }

        private IEnumerator Run()
        {
            Time.timeScale = 1; EditorApplication.isPaused = false;
            Bind(); recovery.CancelRecovery(); health.RestoreAll();
            yield return Settle(new Vector3(0, .05f, -7));
            ground.ResetHistory();
            yield return Delay(.2f);
            Check(health.Current == 7 && ground.SampleCount > 0, "Seven lives and safe ground recorded");
            Check(ground.TryGetReturnPose(out var pose) && ground.IsSafe(pose.position, ground.Island), "Safe return pose validated");
            foreach (var npc in Object.FindObjectsByType<CatNpcWander>())
            {
                var npcHealth = npc.GetComponent<CatHealth>();
                Check(npcHealth != null && npcHealth.Current == 7 && !npcHealth.TakeDamage(DamageCause.Common) &&
                    !npcHealth.TakeDamage(DamageCause.Void), "Invulnerable NPC: " + npc.name);
            }
            var obstacle = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obstacle.transform.SetPositionAndRotation(pose.position + Vector3.up * .8f, Quaternion.identity);
            Physics.SyncTransforms();
            Check(!ground.IsSafe(pose.position, ground.Island), "Blocked return pose rejected");
            Object.Destroy(obstacle); yield return null;
            Check(!ground.IsSafe(new Vector3(45, .03f, -7), ground.Island), "Unsupported return pose rejected");
            yield return Settle(new Vector3(0, 14, -7));
            yield return Until(() => motor.IsGrounded);
            Check(health.Current == 7 && !recovery.Active, "High landing causes no damage");
            health.TakeDamage(); health.TakeDamage();
            Check(health.Current == 5 && hud.IsAnimating, "Successive common damage queued");
            yield return Until(() => !hud.IsAnimating);
            Check(!hud.IsAnimating && hud.Alpha == 0, "Damage HUD fades away after queue");
            health.RestoreAll();
            var pause = Object.FindAnyObjectByType<PauseMenuController>();
            yield return Settle(new Vector3(10.5f, .05f, -7));
            var fallOrigin = motor.transform.position;
            Fall(new Vector3(35, -5.2f, -7));
            yield return Until(() => recovery.Active);
            Check(recovery.Active && health.Current == 6 && input.RecoveryActive, "Void consumes exactly one life and locks input");
            Check(!health.TakeDamage() && !health.TakeDamage(DamageCause.Void), "Recovery rejects repeated damage");
            pause.Pause();
            string phase = recovery.Phase; var position = motor.transform.position;
            yield return Delay(.25f, true);
            Check(recovery.Phase == phase && motor.transform.position == position, "Pause freezes recovery");
            pause.Resume();
            Check(input.RecoveryActive && !input.HasControl, "Resuming pause keeps recovery lock");
            yield return Until(() => recovery.Phase == "Blinking");
            Check(recovery.Phase == "Blinking" && hud.IsAnimating && rig.Active, "Respawn presents hearts in third person");
            Check(input.RecoveryAllowsMovement && !input.RecoverySuspendsMotor && health.Invulnerable,
                "Blinking enables protected third-person movement");
            var beforeMove = motor.transform.position;
            for (int i = 0; i < 12; i++) motor.Simulate(Vector2.left, false, false, 1f / 60);
            Check(Vector3.Distance(beforeMove, motor.transform.position) > .3f && rig.Active,
                "Player capsule can move while the third-person recovery camera stays active");
            pause.Pause();
            phase = recovery.Phase; position = motor.transform.position;
            yield return Delay(.25f, true);
            Check(recovery.Phase == phase && motor.transform.position == position && !input.HasControl,
                "Pause freezes the movable blinking phase");
            pause.Resume();
            Check(input.RecoveryAllowsMovement && !input.RecoverySuspendsMotor,
                "Resuming blinking preserves movement permission");
            yield return Until(() => !recovery.Active);
            Check(!recovery.Active && !rig.Active && !input.RecoveryActive && health.Current == 6, "Zoom returns to first person and unlocks");
            yield return Delay(.3f);
            Check(ground.IsSafe(recovery.LastReturnPose.position, ground.Island), "Returned to safe supported ground");
            Check(Vector3.Distance(recovery.LastReturnPose.position, fallOrigin) < 1, "Return stays near the departure edge");
            Fall(new Vector3(-35, -5.2f, -7));
            yield return Until(() => recovery.Active);
            bool changesScene = SceneManager.GetActiveScene().path != HoAndTheBells.World.IslandTravel.BaseScene;
            pause.Pause(); pause.ReturnToBase();
            if (changesScene)
            {
                yield return Until(() => Object.FindAnyObjectByType<PlayerVoidRecovery>() != recovery);
                Bind(); yield return Until(() => !recovery.GetComponent<AdventurePlayerInput>().PortalActive);
                pause = Object.FindAnyObjectByType<PauseMenuController>();
            }
            Check(!recovery.Active && !pause.IsPaused && !input.RecoveryActive && health.Current == 5,
                "Pause return cancels recovery and preserves lives");
            yield return Settle(new Vector3(0, .05f, -7));
            motor.ResetToPose(new Vector3(0, 2, -7), Quaternion.identity);
            motor.Simulate(Vector2.zero, false, false, 1f / 60);
            ground.ResetHistory();
            Check(ground.SampleCount == 0 && ground.TryGetReturnPose(out pose), "Island spawn fallback valid without history");
            yield return Settle(new Vector3(0, .05f, -7));
            // Exercise all remaining lives, alternating sides of the island.
            // Isolate the last-survivor path; automatic party succession is covered by ValidatePartyWorld.
            foreach(string id in HoAndTheBells.Party.PartySession.Team)
                if(id!=HoAndTheBells.Party.PartySession.ActiveId){var member=HoAndTheBells.Party.PartySession.Member(id);member.lives=0;member.unavailable=600;}
            while (health.Current > 0)
            {
                int before = health.Current;
                Fall(new Vector3(before % 2 == 0 ? 35 : -35, -5.2f, -7));
                yield return Until(() => health.Current < before);
                Check(health.Current == before - 1, "Single void loss " + before + " to " + health.Current);
                yield return Until(() => !recovery.Active || recovery.ContinueShowing);
            }
            Check(recovery.ContinueShowing && Time.timeScale == 0 && !input.HasControl, "Last life opens Continue and freezes gameplay");
            Check(!input.RecoveryAllowsMovement && input.RecoverySuspendsMotor, "Defeat never enables blinking movement");
            pause.Pause(); Check(!pause.IsPaused, "Pause cannot cover Continue");
            var menu = Object.FindAnyObjectByType<ContinueMenuController>();
            Check(Application.CanStreamedLevelBeLoaded(menu.BaseScene) && Application.CanStreamedLevelBeLoaded(menu.MenuScene), "Configured destinations are in build");
            menu.RestartPhase();
            yield return null;
            yield return Until(() => Object.FindAnyObjectByType<PlayerVoidRecovery>() != recovery);
            Bind();
            Check(health.Current == 7 && Time.timeScale == 1 && !AudioListener.pause, "Restart reloads phase with seven lives");
            menu = Object.FindAnyObjectByType<ContinueMenuController>();
            menu.Open(); menu.ReturnToBase();
            yield return null;
            yield return Until(() => Object.FindAnyObjectByType<PlayerVoidRecovery>() != recovery);
            Bind();
            Check(health.Current == 7 && SceneManager.GetActiveScene().path == HoAndTheBells.World.IslandTravel.BaseScene, "Base destination loads the real base with seven lives");
            menu = Object.FindAnyObjectByType<ContinueMenuController>();
            menu.Open(); menu.ReturnToMenu();
            yield return Until(() => Object.FindAnyObjectByType<MainMenuController>() != null);
            Check(Object.FindAnyObjectByType<MainMenuController>() != null && Time.timeScale == 1 && !AudioListener.pause,
                "Main menu destination restores time and audio");
        }
    }
}
