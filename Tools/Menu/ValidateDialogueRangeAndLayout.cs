using System;
using System.Linq;
using System.Reflection;
using HoAndTheBells.NPC;
using HoAndTheBells.Player;
using HoAndTheBells.UI;
using UnityEngine;
using UnityEngine.AI;

void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
var dialogue = UnityEngine.Object.FindAnyObjectByType<CatDialogueController>();
var pause = UnityEngine.Object.FindAnyObjectByType<PauseMenuController>();
dialogue.Abort(); pause.Resume();
var player = UnityEngine.Object.FindAnyObjectByType<AdventurePlayerMotor>();
var actor = UnityEngine.Object.FindObjectsByType<CatDialogueActor>().First(c => c.Personality.CatId == "cat-0");
if (actor.GetComponent<CatNpcAirTraversal>().Active) actor.GetComponent<CatNpcAirTraversal>().CancelTraversal();
Check(actor.GetComponent<NavMeshAgent>().Warp(new Vector3(-3, 0, -4)), "NPC warp failed.");
var field = typeof(CatDialogueController).GetField("cats", BindingFlags.Instance | BindingFlags.NonPublic);
var original = field.GetValue(dialogue);
field.SetValue(dialogue, new[] { actor });
try
{
    foreach (float distance in new[] { .3f, .6f, 1f, 2f, 3.45f, 3.6f, 5f })
    {
        player.ResetToPose(new Vector3(-3, .05f, -4 - distance), Quaternion.identity);
        for (int i = 0; i < 20; i++) player.Simulate(Vector2.zero, false, false, .02f);
        var eye = player.GetComponent<AdventurePlayerLook>().EyeTarget;
        // Keep a level camera: the previous head-angle filter failed close to the cat.
        Camera.main.transform.SetPositionAndRotation(eye.position, Quaternion.identity);
        Check((dialogue.FindTarget() == actor) == (distance < 3.5f), "Incorrect interaction at " + distance + " m.");
    }
    player.ResetToPose(new Vector3(-3, .05f, -6), Quaternion.identity);
    for (int i = 0; i < 20; i++) player.Simulate(Vector2.zero, false, false, .02f);
    Camera.main.transform.SetPositionAndRotation(player.GetComponent<AdventurePlayerLook>().EyeTarget.position, Quaternion.Euler(0, 90, 0));
    Check(dialogue.FindTarget() == actor, "Proximity must not require a precise head aim.");
    Check(dialogue.Begin(actor), "Cannot begin nearby conversation.");
    Canvas.ForceUpdateCanvases();
    var view = dialogue.View;
    var header = (RectTransform)view.transform.Find("Current Speaker");
    var label = header.GetComponentInChildren<UnityEngine.UI.Text>();
    var tail = view.GetComponentInChildren<SpeechTailGraphic>().rectTransform;
    var skip = view.SkipButton.GetComponent<RectTransform>();
    Check(header.gameObject.activeSelf && header.anchorMin == Vector2.up && header.pivot == Vector2.up &&
        header.anchoredPosition.x >= 24 && header.anchoredPosition.y <= -24, "Speaker name must be anchored top left.");
    Check(label.text == actor.Personality.DisplayName && !view.CurrentText.Contains(actor.Personality.DisplayName),
        "Speaker name should be separate from speech text.");
    Check(skip.anchoredPosition.x - skip.rect.width * .5f > tail.anchoredPosition.x + tail.rect.width * .5f &&
        Mathf.Abs(skip.anchoredPosition.y - tail.anchoredPosition.y) < 30, "Skip must sit beside the V tail.");
    dialogue.Abort();
    Check(!header.gameObject.activeSelf, "Speaker name must disappear when dialogue ends.");
    return "PASS: continuous proximity at 0.3/0.6/1/2/3.45 m, reject 3.6/5 m, no head aim, top-left speaker, skip beside tail, header cleanup.";
}
finally { field.SetValue(dialogue, original); }
