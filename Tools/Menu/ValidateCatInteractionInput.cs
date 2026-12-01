using System;
using System.Linq;
using System.Reflection;
using HoAndTheBells.NPC;
using HoAndTheBells.Player;
using HoAndTheBells.UI;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
var dialogue = UnityEngine.Object.FindAnyObjectByType<CatDialogueController>();
dialogue.Abort();
var player = UnityEngine.Object.FindAnyObjectByType<AdventurePlayerMotor>();
var input = player.GetComponent<AdventurePlayerInput>();
var pause = UnityEngine.Object.FindAnyObjectByType<PauseMenuController>();
pause.Resume();
var actor = UnityEngine.Object.FindObjectsByType<CatDialogueActor>().First(a => a.Personality.CatId == "cat-0");
if (actor.GetComponent<CatNpcAirTraversal>().Active) actor.GetComponent<CatNpcAirTraversal>().CancelTraversal();
actor.GetComponent<NavMeshAgent>().Warp(new Vector3(-3, 0, -4));
var flags = BindingFlags.NonPublic | BindingFlags.Instance;
void Place(float distance)
{
    player.ResetToPose(new Vector3(-3, .05f, -4 - distance), Quaternion.identity);
    for (int i = 0; i < 20; i++) player.Simulate(Vector2.zero, false, false, .02f);
    var eye = player.GetComponent<AdventurePlayerLook>().EyeTarget;
    Camera.main.transform.SetPositionAndRotation(eye.position, Quaternion.LookRotation(actor.HeadPosition - eye.position));
    typeof(CatDialogueController).GetMethod("LateUpdate", flags).Invoke(dialogue, null);
}
var group = dialogue.View.transform.Find("Name - " + actor.name).GetComponent<CanvasGroup>();
Place(2); Check(group.alpha > .99f, "Near tag should be fully visible.");
Place(6); Check(group.alpha > .05f && group.alpha < .95f, "Intermediate tag should fade by distance.");
Place(11); Check(group.alpha == 0, "Far tag must be invisible.");
Place(2);
var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
try
{
    wall.transform.position = new Vector3(-3, 1.4f, -5);
    wall.transform.localScale = new Vector3(1, 1, .1f);
    Physics.SyncTransforms();
    typeof(CatDialogueController).GetMethod("LateUpdate", flags).Invoke(dialogue, null);
    Check(group.alpha == 0 && dialogue.FindTarget() != actor, "Wall must hide tag and prevent interaction.");
}
finally { UnityEngine.Object.DestroyImmediate(wall); Physics.SyncTransforms(); }
var originalKeyboard = Keyboard.current; var originalMouse = Mouse.current;
var keyboard = InputSystem.AddDevice<Keyboard>(); var mouse = InputSystem.AddDevice<Mouse>();
try
{
    UnityEditor.EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Focus();
    InputSystem.Update();
    input.SetControlEnabled(true);
    Check(Application.isFocused && dialogue.FindTarget() == actor, "Aim target/focus not ready.");
    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
    InputSystem.QueueStateEvent(mouse, new MouseState());
    InputSystem.Update();
    typeof(AdventurePlayerInput).GetMethod("Update", flags).Invoke(input, null);
    typeof(CatDialogueController).GetMethod("Update", flags).Invoke(dialogue, null);
    Check(dialogue.ActiveActor == actor, "E did not start targeted conversation.");
    typeof(CatDialogueController).GetMethod("LateUpdate", flags).Invoke(dialogue, null);
    Check(group.alpha == 0 && dialogue.View.BubbleVisible, "Speech must replace name tag.");
    return "PASS: full/partial/hidden name opacity, wall occlusion, aim selection, E interaction, speech replaces name. Left conversation open.";
}
finally
{
    InputSystem.RemoveDevice(keyboard); InputSystem.RemoveDevice(mouse);
    originalKeyboard?.MakeCurrent(); originalMouse?.MakeCurrent();
}
