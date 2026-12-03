using HoAndTheBells.Movement;
using UnityEngine;
using UnityEngine.AI;

namespace HoAndTheBells.NPC
{
    [RequireComponent(typeof(CharacterController), typeof(NavMeshAgent))]
    public sealed class CatNpcAirTraversal : MonoBehaviour
    {
        [SerializeField] private AirImpulseSettings settings;
        [SerializeField] private Animator animator;
        [SerializeField] private string phase;
        private CharacterController capsule;
        private NavMeshAgent agent;
        private CatParkourRoute route;
        private Vector3 direction;
        private float vertical, horizontal, elapsed, slideRemaining;
        private bool usedDouble, grounded, validLanding, blocked;
        public bool Active { get; private set; }
        public bool LastSucceeded { get; private set; }
        public int CompletedJumps { get; private set; }
        public int CompletedDoubleJumps { get; private set; }
        public int FailedTraversals { get; private set; }
        public string Phase => phase;
        public event System.Action<HoAndTheBells.Audio.MovementCue> MovementSound;

        public void Configure(AirImpulseSettings config, Animator animation)
        {
            settings = config; animator = animation;
            capsule = GetComponent<CharacterController>();
            agent = GetComponent<NavMeshAgent>();
            capsule.enabled = false;
        }

        public bool Begin(CatParkourRoute selected)
        {
            if (Active || !settings || !selected) return false;
            capsule = GetComponent<CharacterController>(); agent = GetComponent<NavMeshAgent>();
            route = selected;
            direction = Vector3.ProjectOnPlane(route.landing.position - transform.position, Vector3.up).normalized;
            transform.rotation = Quaternion.LookRotation(direction);
            agent.ResetPath(); agent.enabled = false;
            capsule.enabled = true;
            vertical = settings.VerticalLaunch(settings.jumpHeight);
            horizontal = route.launchSpeed;
            elapsed = slideRemaining = 0;
            usedDouble = grounded = validLanding = blocked = false;
            Active = true; LastSucceeded = false;
            animator.SetBool("Airborne", true);
            Play("Jump");
            MovementSound?.Invoke(HoAndTheBells.Audio.MovementCue.Jump);
            return true;
        }

        private void Update()
        {
            if (!Active) return;
            float dt = Time.deltaTime;
            elapsed += dt;
            if (grounded)
            {
                float before = slideRemaining;
                slideRemaining = Mathf.Max(0, before - dt);
                float distance = settings.slideSpeed * (before * before - slideRemaining * slideRemaining)
                    / (2 * settings.slideDuration);
                var flags = capsule.Move(direction * distance + Vector3.down * (2 * dt));
                if ((flags & CollisionFlags.Sides) != 0) slideRemaining = 0;
                if (!capsule.isGrounded) { grounded = false; vertical = -2; }
                else if (slideRemaining <= 0) TryFinish();
                return;
            }
            if (route.doubleJump && !usedDouble && elapsed >= route.secondImpulseTime)
            {
                usedDouble = true;
                vertical = settings.VerticalLaunch(settings.doubleJumpHeight);
                horizontal = settings.npcForwardSpeed;
                Play("DoubleJump");
                MovementSound?.Invoke(HoAndTheBells.Audio.MovementCue.DoubleJump);
                MovementSound?.Invoke(HoAndTheBells.Audio.MovementCue.Dash);
            }
            float dy = vertical * dt - 0.5f * settings.gravity * dt * dt;
            vertical = Mathf.Max(-50, vertical - settings.gravity * dt);
            var collision = capsule.Move(direction * (horizontal * dt) + Vector3.up * dy);
            if ((collision & CollisionFlags.Above) != 0 && vertical > 0) vertical = 0;
            if ((collision & CollisionFlags.Sides) != 0) { horizontal = 0; blocked = true; }
            if (vertical <= 0 && phase != (usedDouble ? "FallDoubleJump" : "FallJump"))
                Play(usedDouble ? "FallDoubleJump" : "FallJump");
            if ((collision & CollisionFlags.Below) != 0 && vertical < 0)
            {
                grounded = true;
                var bounds = route.landingSurface.bounds;
                var point = transform.position;
                validLanding = !blocked && point.x >= bounds.min.x && point.x <= bounds.max.x
                    && point.z >= bounds.min.z && point.z <= bounds.max.z && Mathf.Abs(point.y - bounds.max.y) < 0.12f;
                vertical = -2;
                slideRemaining = usedDouble ? settings.slideDuration : 0;
                if (usedDouble)
                {
                    animator.Play("FallDoubleJump", 0, 0.99f);
                    animator.speed = 0;
                    phase = "Slide";
                }
                if (slideRemaining <= 0) TryFinish();
            }
            if (elapsed > 8 || transform.position.y < -5)
            {
                // Explicit failed-traversal recovery, never counted as reaching the landing.
                validLanding = false;
                capsule.enabled = false;
                transform.position = route.takeoff.position;
                agent.enabled = true;
                Finish(false);
            }
        }

        private void TryFinish()
        {
            var filter = new NavMeshQueryFilter {agentTypeID = agent.agentTypeID, areaMask = agent.areaMask};
            if (NavMesh.SamplePosition(transform.position, out var hit, 0.3f, filter))
            {
                capsule.enabled = false;
                agent.enabled = true;
                // Synchronize only the collider-grounded endpoint, not the jump trajectory.
                if (agent.Warp(hit.position) && agent.isOnNavMesh) Finish(validLanding);
                else { agent.enabled = false; capsule.enabled = true; validLanding = false; }
            }
            else
            {
                validLanding = false;
                capsule.Move(direction * (0.8f * Time.deltaTime) + Vector3.down * 0.1f);
                if (!capsule.isGrounded) { grounded = false; vertical = -2; }
                if (elapsed > 8)
                {
                    capsule.enabled = false;
                    transform.position = route.takeoff.position;
                    agent.enabled = true;
                    Finish(false);
                }
            }
        }

        private void Play(string state)
        {
            phase = state;
            animator.speed = 1;
            animator.CrossFadeInFixedTime(state, 0.06f);
        }

        private void Finish(bool success)
        {
            LastSucceeded = success;
            if (success)
            {
                if (usedDouble) CompletedDoubleJumps++; else CompletedJumps++;
            }
            else FailedTraversals++;
            Active = false;
            animator.speed = 1;
            animator.SetBool("Airborne", false);
            animator.SetFloat("Speed", 0);
            animator.CrossFadeInFixedTime("Idle", 0.12f);
            phase = success ? "Landed" : "Recovered";
        }

        private void OnDisable() => CancelTraversal();

        public void CancelTraversal()
        {
            if (animator) { animator.speed = 1; animator.SetBool("Airborne", false); }
            if (capsule) capsule.enabled = false;
            if (Active)
            {
                FailedTraversals++;
                LastSucceeded = false;
                phase = "Cancelled";
                if (route && route.takeoff) transform.position = route.takeoff.position;
                if (agent) agent.enabled = true;
                if (animator) animator.CrossFadeInFixedTime("Idle", 0.12f);
            }
            Active = false;
        }
    }
}
