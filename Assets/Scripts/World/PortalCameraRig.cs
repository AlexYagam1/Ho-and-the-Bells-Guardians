using Unity.Cinemachine;
using UnityEngine;

namespace HoAndTheBells.World
{
    [DefaultExecutionOrder(-35)]
    public sealed class PortalCameraRig : MonoBehaviour
    {
        [SerializeField] private CinemachineCamera portalCamera;
        [SerializeField] private GameObject playerVisual;
        [SerializeField] private Transform player;
        [SerializeField] private IslandPortalSite site;
        [SerializeField, Min(.01f)] private float blendSeconds = .45f;
        private CinemachineBrain brain;
        private CinemachineBlendDefinition previousBlend;
        private Animator animator;
        private bool selecting;
        public bool Active { get; private set; }
        private void Awake()
        {
            brain = Camera.main.GetComponent<CinemachineBrain>();
            animator = playerVisual.GetComponent<Animator>();
            portalCamera.enabled = false;
        }
        public void Begin()
        {
            previousBlend = brain.DefaultBlend;
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, blendSeconds);
            Active = true; selecting = false;
            playerVisual.SetActive(true);
            animator.SetFloat("Speed", 1);
            animator.CrossFadeInFixedTime("Walk", .12f);
            Position(); portalCamera.Priority = 150; portalCamera.enabled = true;
        }
        public void ShowSelection()
        {
            selecting = true;
            animator.SetFloat("Speed", 0); animator.CrossFadeInFixedTime("Idle", .12f);
        }
        private void LateUpdate() { if (Active && Time.timeScale > 0) Position(); }
        private void Position()
        {
            var focus = selecting ? site.selectionFocus.position : player.position + Vector3.up * .85f;
            var position = selecting ? site.selectionCamera.position : player.position + player.rotation * new Vector3(1.3f, 2.1f, -3.3f);
            if (!selecting)
            {
                var delta = position - focus; float distance = delta.magnitude;
                foreach (var hit in Physics.SphereCastAll(focus, .18f, delta.normalized, distance,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    if (!hit.transform.IsChildOf(player)) distance = Mathf.Min(distance, Mathf.Max(.15f, hit.distance - .08f));
                position = focus + delta.normalized * distance;
            }
            portalCamera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(focus - position));
        }
        public void End()
        {
            if (!Active) return;
            Active = false;
            if (portalCamera != null) portalCamera.enabled = false;
            if (animator != null) { animator.SetFloat("Speed", 0); animator.Play("Idle"); }
            if (playerVisual != null) playerVisual.SetActive(false);
            if (brain != null) brain.DefaultBlend = previousBlend;
        }
        private void OnDisable() => End();
    }
}
