using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HoAndTheBells.World;
using HoAndTheBells.Player;
using HoAndTheBells.NPC;
using HoAndTheBells.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace HoAndTheBells.Editor
{
    public sealed class IslandPortalValidation
    {
        public static string Result { get; private set; } = "Not started";
        private readonly Stack<IEnumerator> routines = new Stack<IEnumerator>();
        private readonly List<string> checks = new List<string>();
        private IslandPortalController portal;
        private AdventurePlayerMotor motor;
        private CatHealth health;
        public static void Begin()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Play Mode required");
            var runner = new IslandPortalValidation();
            Result = "Running"; runner.routines.Push(runner.Run());
            EditorApplication.update += runner.Tick;
        }
        private void Tick()
        {
            try
            {
                if (!Application.isPlaying) throw new Exception("Play Mode ended");
                if (routines.Count > 0)
                {
                    var current = routines.Peek();
                    if (!current.MoveNext()) routines.Pop();
                    else if (current.Current is IEnumerator nested) routines.Push(nested);
                }
                if (routines.Count > 0) return;
                Result = string.Join("\n", checks);
            }
            catch (Exception error) { Result = string.Join("\n", checks) + "\nFAIL: " + error.Message; }
            EditorApplication.update -= Tick;
        }
        private void Bind()
        {
            portal = Object.FindAnyObjectByType<IslandPortalController>();
            motor = Object.FindAnyObjectByType<AdventurePlayerMotor>(); health = motor.GetComponent<CatHealth>();
        }
        private void Check(bool condition, string name)
        {
            if (!condition) throw new Exception(name);
            checks.Add("PASS: " + name);
        }
        private IEnumerator Until(Func<bool> condition, float timeout = 15)
        {
            float deadline = Time.realtimeSinceStartup + timeout;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > deadline) throw new Exception("Timeout while waiting for portal state");
                yield return null;
            }
        }
        private IEnumerator Delay(float seconds)
        { float deadline = Time.time + seconds; while (Time.time < deadline) yield return null; }
        private void Approach()
        {
            motor.ResetToPose(portal.Site.entrance.position, portal.Site.transform.rotation);
            for (int i = 0; i < 30; i++) motor.Simulate(Vector2.zero, false, false, 1f / 60);
        }
        private IEnumerator WaitForScene(string path)
        {
            yield return Until(() => SceneManager.GetActiveScene().path == path && Object.FindAnyObjectByType<IslandPortalController>() != null);
            yield return Delay(.1f); Bind(); yield return Until(() => !portal.Active); yield return Delay(.2f);
        }
        private IEnumerator Run()
        {
            EditorApplication.isPaused = false; Time.timeScale = 1;
            if (SceneManager.GetActiveScene().path != IslandTravel.TestScene)
            { IslandTravel.Load(IslandTravel.TestScene); yield return WaitForScene(IslandTravel.TestScene); }
            Bind();
            var destinations = portal.Catalog.destinations;
            HoAndTheBells.Party.PartySession.HealAll();
            Check(destinations.Length == 6 && destinations.Count(d => d.unlocked) == 2, "Six destinations, only Base and Test unlocked");
            Check(destinations[0].CanTravel && destinations[1].CanTravel, "Both live destinations are available in build");
            Approach(); var before = motor.transform.position;
            Check(portal.Begin(), "Interaction starts third-person entry");
            Check(motor.GetComponent<AdventurePlayerInput>().PortalActive, "Portal owns gameplay input during entry");
            Object.FindAnyObjectByType<PauseMenuController>().Pause();
            Check(!Object.FindAnyObjectByType<PauseMenuController>().IsPaused, "Pause cannot steal input from portal");
            yield return Until(() => portal.Selecting);
            Check(Vector3.Distance(motor.transform.position, portal.Site.inside.position) < .5f, "Cat walks into portal opening");
            portal.Select(-1);
            Check(portal.Selected == 5, "Carousel wraps left from Base to Final");
            var final = portal.Site.relics[5].GetComponentsInChildren<Renderer>();
            Check(final.Length == 3 && final.All(r => r.sharedMaterial.color.maxColorComponent < .04f), "Final relic is three black cubes");
            Check(!portal.Confirm(), "Locked final island rejects travel");
            portal.Select(1); Check(portal.Selected == 0, "Carousel wraps right to Base");
            portal.Cancel();
            Check(!portal.Active && !motor.GetComponent<AdventurePlayerInput>().PortalActive && Vector3.Distance(before,motor.transform.position)<.2f,
                "Cancel restores the outside pose and releases portal lock");
            yield return Delay(.4f);
            Approach(); Check(portal.Begin(), "Portal can reopen after cancellation");
            yield return Until(() => portal.Selecting);
            health.TakeDamage(); Check(health.Current == 6, "Player has six lives before travel");
            Check(portal.Confirm(), "Travel from Test to Base accepted");
            yield return WaitForScene(IslandTravel.BaseScene);
            Check(health.Current == 6, "Portal arrival preserves the controlled cat's six lives");
            var safe = motor.GetComponent<PlayerSafeGround>();
            Check(safe.IsSafe(motor.transform.position,safe.Island), "Base arrival stands on safe ground");
            Check(GameObject.Find("GreatTree") != null && GameObject.Find("Elevated Village").transform.childCount == 18, "Authored tree and six-house village are present");
            var cats = Object.FindObjectsByType<CatNpcWander>();
            Check(cats.Length == 4 && cats.All(c=>c.GetComponent<NavMeshAgent>().isOnNavMesh), "Four base cats are on their NavMesh");
            var filter = new NavMeshQueryFilter { agentTypeID=cats[0].GetComponent<NavMeshAgent>().agentTypeID,areaMask=NavMesh.AllAreas };
            var path = new NavMeshPath();
            bool connected = NavMesh.SamplePosition(portal.Site.arrival.position,out var start,4,filter) &&
                NavMesh.SamplePosition(GameObject.Find("Village Walk 0").transform.position,out var end,4,filter) &&
                NavMesh.CalculatePath(start.position,end.position,filter,path) && path.status==NavMeshPathStatus.PathComplete;
            Check(connected,"Complete walking route connects tree portal and elevated village");
            Approach(); Check(portal.Begin(), "Base tree interaction begins");
            yield return Delay(.2f); portal.Cancel();
            Check(!portal.Active && !portal.Selecting,"Entry animation can be cancelled before the menu");
            Approach(); Check(portal.Begin(),"Tree portal reopens after early cancel");
            yield return Until(()=>portal.Selecting);
            Check(Vector3.Distance(motor.transform.position,portal.Site.inside.position)<.5f,"Tree opening fits the player capsule");
            Check(portal.Selected==1 && portal.Confirm(),"Base offers return to Test");
            yield return WaitForScene(IslandTravel.TestScene);
            Check(health.Current==6 && motor.GetComponent<PlayerSafeGround>().Island!=null,"Return to Test preserves six lives and island context");
            health.TakeDamage();var pause=Object.FindAnyObjectByType<PauseMenuController>();pause.Pause();pause.ReturnToBase();
            yield return WaitForScene(IslandTravel.BaseScene);
            Check(health.Current==5,"Pause return reaches the real base and preserves lives");
            var recovery=motor.GetComponent<PlayerVoidRecovery>();
            motor.ResetToPose(new Vector3(160,-33,80),Quaternion.identity);
            yield return Until(()=>recovery.Active);yield return Until(()=>!recovery.Active);
            Check(health.Current==4,"Base void removes one life after a scene change");
            safe=motor.GetComponent<PlayerSafeGround>();
            Check(safe.IsSafe(motor.transform.position,safe.Island),"Void returns safely on the imported island");
            var actor=Object.FindObjectsByType<CatDialogueActor>().First(c=>c.CanTalk);
            motor.ResetToPose(actor.transform.position+Vector3.right*1.5f+Vector3.up*.3f,Quaternion.identity);
            for(int i=0;i<100;i++)motor.Simulate(Vector2.zero,false,false,1f/60);
            var dialogue=Object.FindAnyObjectByType<CatDialogueController>();
            var originalProgress=dialogue.Progress;
            try
            {
                typeof(CatDialogueController).GetProperty("Progress").SetValue(dialogue,new DialogueProgress("Temp/PresentationValidation/portal-dialogue.json"));
                Check(dialogue.Begin(actor),"Base NPC dialogue remains available");dialogue.Skip();
            }
            finally { typeof(CatDialogueController).GetProperty("Progress").SetValue(dialogue,originalProgress); }
            yield return Until(()=>!dialogue.HasConversation);
            Check(!motor.GetComponent<AdventurePlayerInput>().DialogueActive,"Dialogue returns control after portal travel");
        }
    }
}
