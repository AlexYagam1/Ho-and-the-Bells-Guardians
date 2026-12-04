using Unity.Cinemachine;
using UnityEngine;

namespace HoAndTheBells.NPC
{
    [DefaultExecutionOrder(-50)]
    public sealed class DialogueCameraRig : MonoBehaviour
    {
        [SerializeField] private CinemachineCamera dialogueCamera;
        [SerializeField] private GameObject playerVisual;
        [SerializeField] private Vector3 shoulderOffset = new Vector3(1.3f, 2.1f, -2.4f);
        [SerializeField, Min(.01f)] private float blendSeconds = .35f;
        [SerializeField] private LayerMask obstructionMask = Physics.DefaultRaycastLayers;
        private CinemachineBrain brain;
        private CinemachineBlendDefinition originalBlend;
        private Transform player, npc;
        private float returnTime;
        private bool active;
        public bool IsReturning => active && returnTime > 0;
        public bool VisualVisible => active;
        public GameObject PlayerVisual => playerVisual;

        private void Awake()
        {
            brain = Camera.main.GetComponent<CinemachineBrain>();
            dialogueCamera.enabled = false;
            playerVisual.SetActive(false);
        }
        public void Begin(Transform speaker, Transform listener)
        {
            player = speaker; npc = listener;
            originalBlend = brain.DefaultBlend;
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, blendSeconds);
            active = true; returnTime = 0;
            PositionCamera();
            playerVisual.SetActive(true);
            dialogueCamera.Priority = 100;
            dialogueCamera.enabled = true;
        }
        public void Exit(bool immediately)
        {
            if (!active) return;
            if (!brain || !dialogueCamera) { Finish(); return; }
            if (immediately)
                brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0);
            dialogueCamera.enabled = false;
            if (immediately)
            {
                var previousUpdate = brain.UpdateMethod;
                brain.UpdateMethod = CinemachineBrain.UpdateMethods.ManualUpdate;
                brain.ManualUpdate();
                brain.UpdateMethod = previousUpdate;
                Finish();
            }
            else returnTime = blendSeconds + .05f;
        }
        private void LateUpdate()
        {
            if (!active || Time.timeScale <= 0) return;
            if (IsReturning)
            {
                returnTime -= Time.deltaTime;
                if (returnTime <= 0) Finish();
            }
            else if (player != null && npc != null) PositionCamera();
        }
        private void PositionCamera()
        {
            var actor=npc.GetComponent<CatDialogueActor>();
            float extra=actor?Mathf.Max(0,actor.HeadPosition.y-npc.position.y-1.5f):0;
            var focus = (player.position + npc.position) * .5f + Vector3.up * (1.05f+extra*.55f);
            var direction = Vector3.ProjectOnPlane(npc.position - player.position, Vector3.up).normalized;
            if (direction.sqrMagnitude < .1f) direction = player.forward;
            var desired = player.position + Quaternion.LookRotation(direction) * (shoulderOffset+new Vector3(0,extra*.4f,-extra*.7f));
            var delta = desired - focus;
            float distance = delta.magnitude;
            foreach (var hit in Physics.SphereCastAll(focus, .18f, delta.normalized, distance,
                obstructionMask, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform.IsChildOf(player) || hit.transform.IsChildOf(npc)) continue;
                distance = Mathf.Min(distance, Mathf.Max(.1f, hit.distance - .08f));
            }
            var position = focus + delta.normalized * distance;
            dialogueCamera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(focus - position));
        }
        private void Finish()
        {
            active = false; returnTime = 0;
            if (playerVisual != null) playerVisual.SetActive(false);
            if (brain != null) brain.DefaultBlend = originalBlend;
        }
        private void OnDisable()
        {
            if (dialogueCamera != null) dialogueCamera.enabled = false;
            if (active) Finish();
        }
    }
}
