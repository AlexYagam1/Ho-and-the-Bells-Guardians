using System;
using System.IO;
using System.Linq;
using HoAndTheBells.NPC;
using HoAndTheBells.Player;
using HoAndTheBells.UI;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;

void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
var dialogue = UnityEngine.Object.FindAnyObjectByType<CatDialogueController>();
var player = UnityEngine.Object.FindAnyObjectByType<AdventurePlayerMotor>();
var input = player.GetComponent<AdventurePlayerInput>();
var pause = UnityEngine.Object.FindAnyObjectByType<PauseMenuController>();
var rig = UnityEngine.Object.FindAnyObjectByType<DialogueCameraRig>();
Check(dialogue != null, "Dialogue must be installed in playing SampleScene.");
dialogue.Abort();
pause.Resume();
string path = Path.GetFullPath("Temp/DialogueValidation/conversation-" + Guid.NewGuid().ToString("N") + ".json");
var progress = new DialogueProgress(path);
typeof(CatDialogueController).GetProperty("Progress").SetValue(dialogue, progress);
var actor = UnityEngine.Object.FindObjectsByType<CatDialogueActor>().First(c => c.Personality.CatId == "cat-0");
var air = actor.GetComponent<CatNpcAirTraversal>();
if (air.Active) air.CancelTraversal();
Check(actor.GetComponent<NavMeshAgent>().Warp(new Vector3(-3, 0, -4)), "NPC warp failed.");
void Settle()
{
    player.ResetToPose(new Vector3(-3, .05f, -6), Quaternion.identity);
    for (int i = 0; i < 20; i++) player.Simulate(Vector2.zero, false, false, .02f);
    Check(player.IsGrounded, "Player must be grounded for interaction.");
}
Settle();
Check(!rig.VisualVisible && dialogue.Begin(actor), "Conversation did not begin.");
Check(actor.IsTalking && rig.VisualVisible && input.DialogueActive && !input.HasControl,
    "Conversation must stop NPC/player and reveal the dialogue-only body.");
Check(dialogue.View.CurrentText.Contains(actor.Personality.Instructions[0].lines[0]), "Mandatory first line missing.");
var first = dialogue.View.CurrentText;
pause.Pause();
dialogue.Advance();
Check(dialogue.View.CurrentText == first, "Paused dialogue advanced.");
pause.Resume();
Check(input.DialogueActive && !input.HasControl && Cursor.visible, "Pause resume leaked gameplay control.");
dialogue.Advance();
Check(dialogue.View.CurrentText.Contains(actor.Personality.Instructions[0].lines[1]), "Required lines not ordered.");
Check(!progress.IsComplete("cat-0", "introduction"), "Partial dialogue must not be saved as complete.");
pause.Pause(); pause.ReturnToBase();
Check(!dialogue.HasConversation && !rig.VisualVisible && !input.DialogueActive &&
    !progress.IsComplete("cat-0", "introduction"), "Return to base incorrectly completed dialogue.");
Settle();
Check(dialogue.Begin(actor), "Cannot restart interrupted instruction.");
Check(dialogue.View.CurrentText == first, "Interrupted instruction must restart from first line.");
dialogue.Advance(); dialogue.Advance();
Check(new DialogueProgress(path).IsComplete("cat-0", "introduction"), "Completed instruction did not persist.");
dialogue.Abort();
Check(dialogue.Begin(actor), "Random dialogue failed.");
Check(actor.Personality.RandomLines.Any(l => dialogue.View.CurrentText.EndsWith(l)), "Random phrase did not follow required block.");
var random = dialogue.View.CurrentText;
dialogue.Advance(); dialogue.Abort();
Check(dialogue.Begin(actor) && dialogue.View.CurrentText != random, "Immediate random repetition.");
dialogue.Abort();
Check(!dialogue.UnlockInstruction("cat-0", "missing") && dialogue.UnlockInstruction("cat-0", "next-instruction"),
    "Instruction unlock contract failed.");
Check(dialogue.Begin(actor) && dialogue.View.CurrentText.Contains("nova orientação"), "Unlocked instruction must precede random lines.");
ExecuteEvents.Execute(dialogue.View.SkipButton.gameObject,
    new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler);
Check(new DialogueProgress(path).IsComplete("cat-0", "next-instruction"), "Skip did not complete required block.");
dialogue.Abort();
// Leave a fresh required conversation for the visual and pause/menu-transition checks.
string visualPath = path + ".visual";
typeof(CatDialogueController).GetProperty("Progress").SetValue(dialogue, new DialogueProgress(visualPath));
Settle();
Check(dialogue.Begin(actor), "Visual conversation setup failed.");
UnityEditor.SessionState.SetString("DialogueValidation.Path", visualPath);
return "PASS: required order, partial abort/base reset, pause/resume control ownership, completion/reload, nonrepeating random, future instruction priority, clickable skip. Isolated progress: " + path;
