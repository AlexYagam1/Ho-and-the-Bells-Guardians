using System;
using System.Linq;
using System.Reflection;
using HoAndTheBells.Player;
using HoAndTheBells.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

void Check(bool value, string message) { if (!value) throw new Exception(message); }
var pause = UnityEngine.Object.FindAnyObjectByType<PauseMenuController>();
var player = UnityEngine.Object.FindAnyObjectByType<AdventurePlayerMotor>();
var input = player.GetComponent<AdventurePlayerInput>();
var look = player.GetComponent<AdventurePlayerLook>();
var stamina = player.GetComponent<PlayerStamina>();
Check(pause != null && Application.isPlaying, "Run in playing SampleScene.");
pause.Resume();
var originalKeyboard = Keyboard.current;
var originalMouse = Mouse.current;
var keyboard = InputSystem.AddDevice<Keyboard>();
var mouse = InputSystem.AddDevice<Mouse>();
var flags = BindingFlags.Instance | BindingFlags.NonPublic;
void Tick(KeyboardState keys, MouseState pointer)
{
    InputSystem.QueueStateEvent(keyboard, keys);
    InputSystem.QueueStateEvent(mouse, pointer);
    InputSystem.Update();
    typeof(AdventurePlayerInput).GetMethod("Update", flags).Invoke(input, null);
    typeof(PauseMenuController).GetMethod("Update", flags).Invoke(pause, null);
}
try
{
    Check(Application.isFocused, "Focus Game View before input test.");
    Time.timeScale = .75f;
    Tick(new KeyboardState(), new MouseState());
    Tick(new KeyboardState(Key.Escape), new MouseState());
    Check(pause.IsPaused && Time.timeScale == 0f && AudioListener.pause, "Escape must pause time and audio.");
    Check(!input.HasControl && Cursor.visible && Cursor.lockState == CursorLockMode.None, "Pause must release control/cursor.");
    var buttons = pause.GetComponentsInChildren<Button>(true);
    Button Find(string name) => buttons.Single(b => b.name == name);
    Canvas.ForceUpdateCanvases();
    Check(!Find("Configurações · em breve").interactable, "Settings must be disabled.");
    Check(EventSystem.current.currentSelectedGameObject == Find("Continuar").gameObject, "Resume focus missing.");
    Check(Find("Continuar").FindSelectableOnDown() == Find("Voltar para base"), "Navigation must skip settings.");
    Tick(new KeyboardState(), new MouseState { buttons = 1 });
    Check(!input.HasControl && pause.IsPaused, "Pointer click must not recapture gameplay while paused.");
    Tick(new KeyboardState(Key.Escape), new MouseState());
    Check(!pause.IsPaused && Time.timeScale == .75f && !AudioListener.pause, "Escape must restore previous simulation speed/audio.");
    Check(input.HasControl && input.Move == Vector2.zero && input.Look == Vector2.zero, "Resume must recapture without input jump.");
    Tick(new KeyboardState(), new MouseState());
    player.ResetToPose(pause.SpawnPosition + new Vector3(5, 4, 0), Quaternion.Euler(0, 90, 0));
    look.ApplyLook(new Vector2(40, 60));
    player.Simulate(Vector2.up, false, true, .1f);
    stamina.Consume(60);
    var beforeState = player.State;
    bool beforeImpulse = player.IsAirImpulsing;
    pause.Pause();
    typeof(AdventurePlayerMotor).GetMethod("Update", flags).Invoke(player, null);
    Check(player.State == beforeState && player.IsAirImpulsing == beforeImpulse, "Pause must preserve traversal state.");
    ExecuteEvents.Execute(Find("Voltar para base").gameObject,
        new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler);
    Check(Vector3.Distance(player.transform.position, pause.SpawnPosition) < .001f, "Return to base must use original spawn.");
    Check(player.State == AdventurePlayerMotor.MovementState.Locomotion && player.AirJumpAvailable &&
        !player.IsAirImpulsing && !player.IsSliding && !player.ExhaustionLocked, "Spawn must clear traversal state.");
    Check(look.EyeTarget.localRotation == Quaternion.identity && Quaternion.Angle(player.transform.rotation, Quaternion.identity) < .01f,
        "Spawn must restore facing/pitch.");
    Check(stamina.Current == stamina.Maximum && !pause.IsPaused && Time.timeScale == .75f, "Spawn must restore stamina and resume.");
    Time.timeScale = 1f;
    pause.Pause();
    pause.enabled = false;
    Check(Time.timeScale == 1f && !AudioListener.pause, "Disabling a paused menu must release global pause.");
    pause.enabled = true;
    pause.Pause();
    UnityEditor.SessionState.SetFloat("PauseValidation.Time", Time.time);
    UnityEditor.SessionState.SetVector3("PauseValidation.Player", player.transform.position);
    return "PASS: Escape open/close, input/cursor lock, focus, navigation, time/audio restoration, spawn/pitch/stamina/air-state reset, disable cleanup. Left paused for freeze check.";
}
finally
{
    InputSystem.RemoveDevice(keyboard);
    InputSystem.RemoveDevice(mouse);
    originalKeyboard?.MakeCurrent();
    originalMouse?.MakeCurrent();
}
