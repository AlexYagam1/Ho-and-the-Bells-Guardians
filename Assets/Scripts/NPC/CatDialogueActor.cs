using UnityEngine;
using UnityEngine.AI;

namespace HoAndTheBells.NPC
{
    [RequireComponent(typeof(CatNpcWander), typeof(NavMeshAgent))]
    public sealed class CatDialogueActor : MonoBehaviour
    {
        [SerializeField] private CatPersonality personality;
        [SerializeField] private Vector3 headOffset = new Vector3(0, 1.5f, 0);
        private NavMeshAgent agent;
        private CatNpcWander wander;
        private Animator animator;
        private bool wasStopped, wasRotating;
        private float beganAt;
        public CatPersonality Personality => personality;
        public bool IsTalking { get; private set; }
        public Vector3 HeadPosition => transform.TransformPoint(headOffset);
        public bool CanTalk => isActiveAndEnabled && personality != null && wander.enabled && agent != null &&
            agent.enabled && agent.isOnNavMesh && !(GetComponent<CatNpcAirTraversal>()?.Active ?? false);

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            wander = GetComponent<CatNpcWander>();
            animator = GetComponentInChildren<Animator>();
        }
        public void BeginConversation()
        {
            beganAt = Time.time;
            wasStopped = agent.isStopped; wasRotating = agent.updateRotation;
            agent.isStopped = true; agent.updateRotation = false;
            IsTalking = true;
            if (animator != null) animator.SetFloat("Speed", 0f);
        }
        public void Face(Vector3 playerPosition, float deltaTime)
        {
            var direction = Vector3.ProjectOnPlane(playerPosition - transform.position, Vector3.up);
            if (direction.sqrMagnitude > .001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), 360f * deltaTime);
        }
        public void EndConversation()
        {
            if (!IsTalking) return;
            IsTalking = false;
            wander.ShiftDialogueTimers(Time.time - beganAt);
            if (agent != null && agent.enabled && agent.isOnNavMesh)
            { agent.isStopped = wasStopped; agent.updateRotation = wasRotating; }
        }
        private void OnDisable() => EndConversation();
    }
}
