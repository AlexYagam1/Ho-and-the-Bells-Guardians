using System.Collections;
using HoAndTheBells.Player;
using HoAndTheBells.NPC;
using HoAndTheBells.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace HoAndTheBells.World
{
    [DefaultExecutionOrder(-170)]
    public sealed class IslandPortalController : MonoBehaviour
    {
        [SerializeField] private AdventurePlayerMotor player;
        [SerializeField] private IslandPortalSite site;
        [SerializeField] private PortalCameraRig cameraRig;
        [SerializeField] private IslandPortalView view;
        [SerializeField] private IslandDestinations catalog;
        [SerializeField, Min(.1f)] private float entrySeconds = 1.3f;
        [SerializeField, Min(.01f)] private float fadeSeconds = .45f;
        private AdventurePlayerInput input;
        private CharacterController capsule;
        private CatDialogueController dialogue;
        private Pose startPose;
        private int selected;
        private bool loading, initialized;
        public bool Active { get; private set; }
        public bool Selecting { get; private set; }
        public int Selected => selected;
        public IslandDestinations Catalog => catalog;
        public IslandPortalSite Site => site;
        private void Awake()
        {
            input = player.GetComponent<AdventurePlayerInput>();
            capsule = player.GetComponent<CharacterController>();
            dialogue = FindAnyObjectByType<CatDialogueController>();
            view.Fade = IslandTravel.IsArriving ? 1 : 0;
        }
        private void Start()
        {
            view.Initialize(Select, () => Confirm(), Cancel);
            initialized = true; site.ShowRelic(-1);
            if (IslandTravel.IsArriving) StartCoroutine(Arrive());
        }
        private IEnumerator Arrive()
        {
            Active = true; input.SetPortalActive(true);
            player.ResetToPose(site.arrival.position, site.arrival.rotation);
            startPose = new Pose(site.arrival.position, site.arrival.rotation);
            player.GetComponent<CatHealth>().RestoreLives(IslandTravel.ConsumeArrival());
            player.GetComponent<PlayerSafeGround>().ResetHistory();
            yield return Fade(1, 0);
            Active = false; input.SetPortalActive(false);
        }
        private void Update()
        {
            if (!initialized || Time.timeScale <= 0 || loading) return;
            if (Active)
            {
                if (Application.isFocused && Keyboard.current?.escapeKey.wasPressedThisFrame == true) Cancel();
                if (!Selecting) return;
                if (Application.isFocused && Keyboard.current != null)
                {
                    if (Keyboard.current.leftArrowKey.wasPressedThisFrame) Select(-1);
                    if (Keyboard.current.rightArrowKey.wasPressedThisFrame) Select(1);
                    if (Keyboard.current.enterKey.wasPressedThisFrame) Confirm();
                }
                return;
            }
            bool near = input.HasControl && !input.RecoveryActive && !input.DialogueActive && player.IsGrounded && site.IsNear(player.transform.position) && AimQuery.IsAimedAt(site,site.interactionDistance+1,player.transform);
            view.SetPrompt(near);
            if (near && Keyboard.current?.eKey.wasPressedThisFrame == true) Begin();
        }
        public bool Begin()
        {
            if (input.CampaignActive || Active || !player.IsGrounded || input.RecoveryActive || input.DialogueActive || Time.timeScale <= 0 || !site.IsNear(player.transform.position)) return false;
            Active = true; startPose = new Pose(player.transform.position, player.transform.rotation);
            dialogue?.Abort(); input.SetPortalActive(true); view.SetPrompt(false);
            cameraRig.Begin(); StartCoroutine(Enter()); return true;
        }
        private IEnumerator Enter()
        {
            var from = player.transform.position;
            var facing = Quaternion.LookRotation(Vector3.ProjectOnPlane(site.inside.position - from, Vector3.up));
            for (float t = 0; t < entrySeconds; t += Time.deltaTime)
            {
                var target = Vector3.Lerp(from, site.inside.position, Mathf.SmoothStep(0, 1, t / entrySeconds));
                capsule.Move(target - player.transform.position);
                player.transform.rotation = Quaternion.Slerp(startPose.rotation, facing, Mathf.Clamp01(t / .35f));
                yield return null;
            }
            capsule.Move(site.inside.position - player.transform.position);
            if (Vector3.Distance(player.transform.position, site.inside.position) > .5f) { Cancel(); yield break; }
            cameraRig.ShowSelection();
            yield return new WaitForSeconds(.5f);
            Selecting = true; input.SetPortalActive(true, true);
            selected = System.Array.FindIndex(catalog.destinations, d => d.Visible && d.IsUnlocked && d.scenePath != SceneManager.GetActiveScene().path);
            if (selected < 0) selected = 0;
            Present();
        }
        public void Select(int direction)
        {
            if (!Selecting || loading) return;
            for(int i=0;i<catalog.destinations.Length;i++){selected = (selected + direction + catalog.destinations.Length) % catalog.destinations.Length;if(catalog.destinations[selected].Visible)break;}
            Present();
        }
        private void Present()
        {
            site.ShowRelic(selected);
            var destination = catalog.destinations[selected];
            view.Show(destination, destination.scenePath == SceneManager.GetActiveScene().path);
        }
        public bool Confirm()
        {
            if (!Selecting || loading) return false;
            var destination = catalog.destinations[selected];
            if (!destination.CanTravel || destination.scenePath == SceneManager.GetActiveScene().path) return false;
            loading = true; Selecting = false; view.Hide();
            StartCoroutine(Travel(destination.scenePath)); return true;
        }
        private IEnumerator Travel(string path)
        {
            yield return Fade(0, 1);
            IslandTravel.Load(path,player.GetComponent<CatHealth>().Current);
        }
        private IEnumerator Fade(float from, float to)
        {
            for (float t = 0; t < fadeSeconds; t += Time.deltaTime)
            { view.Fade = Mathf.Lerp(from, to, t / fadeSeconds); yield return null; }
            view.Fade = to;
        }
        public void Cancel()
        {
            if (!Active || loading) return;
            StopAllCoroutines();
            if (cameraRig != null) cameraRig.End();
            if (player != null) player.ResetToPose(startPose.position, startPose.rotation);
            if (view != null) { view.Hide(); view.Fade = 0; }
            if (site != null) site.ShowRelic(-1);
            Active = Selecting = false;
            if (input != null) input.SetPortalActive(false);
        }
        private void OnDisable()
        {
            StopAllCoroutines();
            if (cameraRig != null) cameraRig.End();
            if (input != null) input.SetPortalActive(false);
            Active = Selecting = false;
        }
    }
}
