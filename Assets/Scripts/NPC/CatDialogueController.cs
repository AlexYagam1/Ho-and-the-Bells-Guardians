using System;
using System.Linq;
using HoAndTheBells.Player;
using HoAndTheBells.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
namespace HoAndTheBells.NPC
{
    [DefaultExecutionOrder(-160)]
    public sealed class CatDialogueController : MonoBehaviour
    {
        [SerializeField] private AdventurePlayerMotor player;
        [SerializeField] private DialogueCameraRig cameraRig;
        [SerializeField] private CatDialogueView view;
        [SerializeField, Min(.1f), InspectorName("Distância máxima de interação")]
        private float interactionDistance = 3.5f;
        [SerializeField, Min(0)] private float tagFullDistance = 3f;
        [SerializeField, Min(.1f)] private float tagHiddenDistance = 10f;
        private CatDialogueActor[] cats;
        private AdventurePlayerInput input;
        private PauseMenuController pause;
        private Camera output;
        private CatPersonality.Instruction block;
        private string[] lines;
        private int lineIndex;
        private readonly System.Collections.Generic.Dictionary<string, int> lastRandom = new System.Collections.Generic.Dictionary<string, int>();
        public CatDialogueActor ActiveActor { get; private set; }
        public DialogueProgress Progress { get; private set; }
        public bool HasConversation => ActiveActor != null || (cameraRig != null && cameraRig.IsReturning);
        public CatDialogueView View => view;
        public event Action<string, string, bool> DialogueCompleted;
        private void Start()
        {
            input = player.GetComponent<AdventurePlayerInput>();
            pause = FindAnyObjectByType<PauseMenuController>();
            output = Camera.main;
            cats = FindObjectsByType<CatDialogueActor>(FindObjectsInactive.Include);
            Progress = new DialogueProgress();
            view.Initialize(Skip);
        }
        private void Update()
        {
            if (Progress == null) return;
            if (input.CampaignActive || input.RecoveryActive || input.PortalActive) { view.SetPrompt(null); return; }
            bool paused = pause != null && pause.IsPaused;
            view.SetDialoguePaused(paused);
            if (paused || Time.timeScale <= 0) return;
            if (ActiveActor != null)
            {
                if (!ActiveActor.CanTalk) { Abort(); return; }
                ActiveActor.Face(player.transform.position, Time.deltaTime);
                var facing = Vector3.ProjectOnPlane(ActiveActor.transform.position - player.transform.position, Vector3.up);
                if (facing.sqrMagnitude > .001f)
                    player.transform.rotation = Quaternion.RotateTowards(player.transform.rotation, Quaternion.LookRotation(facing), 360 * Time.deltaTime);
                bool click=Mouse.current?.leftButton.wasPressedThisFrame==true && !PointerOverButton();
                if (Application.isFocused && (Keyboard.current?.eKey.wasPressedThisFrame == true || click)) Advance();
                return;
            }
            if (cameraRig.IsReturning) return;
            if (input.DialogueActive) input.SetDialogueActive(false);
            if (!Application.isFocused) { view.SetPrompt(null); return; }
            var candidate = input.HasControl && player.IsGrounded ? FindTarget() : null;
            view.SetPrompt(candidate != null ? candidate.Personality.DisplayName : null);
            if (candidate != null && Keyboard.current?.eKey.wasPressedThisFrame == true) Begin(candidate);
        }
        private void LateUpdate()
        {
            if (cats == null) return;
            foreach (var cat in cats)
            {
                if (cat == null) continue;
                var screen = output.WorldToScreenPoint(cat.HeadPosition);
                float alpha = 0;
                if (cat.isActiveAndEnabled && cat != ActiveActor && screen.z > 0 && Visible(cat, output.transform.position))
                    alpha = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(tagHiddenDistance, tagFullDistance,
                        Vector3.Distance(player.transform.position, cat.transform.position)));
                view.PresentTag(cat, screen, (input.CampaignActive || input.RecruitmentActive)?0:alpha);
            }
            if (ActiveActor != null) view.PositionBubble(output.WorldToScreenPoint(ActiveActor.HeadPosition));
        }
        public CatDialogueActor FindTarget()
        {
            var cat=AimQuery.Interaction(output,interactionDistance,player.transform) as CatDialogueActor;
            return cat && cat.CanTalk?cat:null;
        }
        private bool Visible(CatDialogueActor cat, Vector3 origin)
        {
            var delta = cat.HeadPosition - origin;
            foreach (var hit in Physics.RaycastAll(origin, delta.normalized, delta.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (!hit.transform.IsChildOf(player.transform) && !hit.transform.IsChildOf(cat.transform)) return false;
            return true;
        }
        private static bool PointerOverButton()
        {
            if(!EventSystem.current || Mouse.current==null)return false;
            var hits=new System.Collections.Generic.List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=Mouse.current.position.ReadValue()},hits);
            return hits.Any(hit=>hit.gameObject.GetComponentInParent<UnityEngine.UI.Button>());
        }
        public bool Begin(CatDialogueActor cat)
        {
            if (input.CampaignActive || input.RecoveryActive || input.PortalActive || HasConversation || cat == null || !cat.CanTalk || !player.IsGrounded || (pause != null && pause.IsPaused)) return false;
            var data = cat.Personality;
            var mentor=cat.GetComponent<HoAndTheBells.World.TutorialMentor>();
            var reward=cat.GetComponent<RubyNpcReward>();
            block = mentor?mentor.Instruction:reward && reward.Pending?reward.Instruction:data.Instructions.FirstOrDefault(b => b != null && !string.IsNullOrEmpty(b.id) &&
                (b.initiallyAvailable || Progress.IsUnlocked(data.CatId, b.id)) && !Progress.IsComplete(data.CatId, b.id) &&
                b.lines.Any(l => !string.IsNullOrWhiteSpace(l)));
            if (block != null) lines = block.lines.Where(l => !string.IsNullOrWhiteSpace(l)).ToArray();
            else
            {
                var available = data.RandomLines.Where(l => !string.IsNullOrWhiteSpace(l)).ToArray();
                if (available.Length == 0) return false;
                int index = UnityEngine.Random.Range(0, available.Length);
                if (available.Length > 1 && lastRandom.TryGetValue(data.CatId, out var previous) && previous == index)
                    index = (index + UnityEngine.Random.Range(1, available.Length)) % available.Length;
                lastRandom[data.CatId] = index;
                lines = new[] { available[index] };
            }
            ActiveActor = cat; lineIndex = 0;
            input.SetDialogueActive(true);
            cat.BeginConversation();
            cameraRig.Begin(player.transform, cat.transform);
            view.ShowLine(data.DisplayName, lines[0]);
            if(mentor)HoAndTheBells.World.CampaignScene.Instance?.Vocalize();
            EventSystem.current.SetSelectedGameObject(view.SkipButton.gameObject);
            return true;
        }
        public void Advance()
        {
            if (ActiveActor == null || (pause != null && pause.IsPaused)) return;
            if (++lineIndex < lines.Length) view.ShowLine(ActiveActor.Personality.DisplayName, lines[lineIndex]);
            else Complete(false);
        }
        public void Skip()
        {
            if (ActiveActor != null && (pause == null || !pause.IsPaused)) Complete(true);
        }
        private void Complete(bool skipped)
        {
            string catId = ActiveActor.Personality.CatId, blockId = block?.id;
            if (block != null) Progress.Complete(catId, blockId);
            End(false);
            if (blockId != null) DialogueCompleted?.Invoke(catId, blockId, skipped);
        }
        public bool UnlockInstruction(string catId, string blockId)
        {
            var cat = cats.FirstOrDefault(c => c != null && c.Personality.CatId == catId);
            if (cat == null || !cat.Personality.Instructions.Any(b => b != null && b.id == blockId)) return false;
            Progress.Unlock(catId, blockId);
            return true;
        }
        public void Abort() => End(true);
        private void End(bool immediate)
        {
            if (ActiveActor != null) ActiveActor.EndConversation();
            ActiveActor = null; block = null; lines = null;
            if (view != null) view.HideDialogue();
            if (cameraRig != null) cameraRig.Exit(immediate);
            if (immediate && input != null) input.SetDialogueActive(false);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }
        private void OnDisable() { if (Progress != null) End(true); }
    }
}
