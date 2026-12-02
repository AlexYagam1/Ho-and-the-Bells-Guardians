using System.Collections.Generic;
using UnityEngine;

namespace HoAndTheBells.Player
{
    [RequireComponent(typeof(AdventurePlayerMotor), typeof(PlayerTraversalProbe))]
    public sealed class PlayerSafeGround : MonoBehaviour
    {
        [SerializeField] private VoidIsland initialIsland;
        [SerializeField, Min(0)] private float edgeMargin = .45f;
        [SerializeField, Min(.02f)] private float sampleInterval = .15f;
        [SerializeField, Min(1)] private int historyCapacity = 64;
        private readonly List<Sample> history = new List<Sample>();
        private AdventurePlayerMotor motor;
        private PlayerTraversalProbe probe;
        private CharacterController capsule;
        private VoidIsland[] islands;
        private float nextSample;
        private Vector3 lastGrounded;
        private bool wasGrounded;
        public VoidIsland Island { get; private set; }
        public Vector3 FallOrigin { get; private set; }
        public int SampleCount => history.Count;
        private struct Sample { public Pose Pose; public VoidIsland Island; }

        private void Awake()
        {
            motor = GetComponent<AdventurePlayerMotor>();
            probe = GetComponent<PlayerTraversalProbe>();
            capsule = GetComponent<CharacterController>();
            islands = FindObjectsByType<VoidIsland>();
            Island = initialIsland;
            lastGrounded = FallOrigin = transform.position;
        }

        public void TrackGround()
        {
            if (!motor.IsGrounded)
            {
                if (wasGrounded) FallOrigin = lastGrounded;
                wasGrounded = false;
                return;
            }
            wasGrounded = true;
            lastGrounded = transform.position;
            if (GroundAt(probe.Feet, out var hit))
                foreach (var island in islands)
                    if (island.Supports(hit.collider)) { Island = island; break; }
            if (Time.time < nextSample || Island == null) return;
            nextSample = Time.time + sampleInterval;
            if (!IsSafe(transform.position, Island)) return;
            if (history.Count > 0 && history[history.Count - 1].Island == Island &&
                Vector3.Distance(history[history.Count - 1].Pose.position, transform.position) < .25f) return;
            history.Add(new Sample { Island = Island, Pose = new Pose(transform.position, transform.rotation) });
            if (history.Count > historyCapacity) history.RemoveAt(0);
        }

        private bool GroundAt(Vector3 feet, out RaycastHit nearest)
        {
            nearest = default;
            float distance = float.PositiveInfinity;
            foreach (var hit in Physics.RaycastAll(feet + Vector3.up * .22f, Vector3.down, .45f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform.IsChildOf(transform) || hit.distance >= distance) continue;
                nearest = hit; distance = hit.distance;
            }
            return distance < float.PositiveInfinity;
        }

        public bool IsSafe(Vector3 position, VoidIsland island)
        {
            if (island == null || !probe.ClearAt(position)) return false;
            var feet = probe.Feet + position - transform.position;
            if (!GroundAt(feet, out var center) || !ValidSupport(center, island)) return false;
            // Test beyond the capsule footprint: a center ray alone accepts the lip of a cliff.
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI / 4;
                var offset = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * (probe.Radius + edgeMargin);
                if (!GroundAt(feet + offset, out var hit) || !ValidSupport(hit, island) ||
                    Mathf.Abs(hit.point.y - center.point.y) > .18f) return false;
            }
            return true;
        }

        private bool ValidSupport(RaycastHit hit, VoidIsland island) => hit.rigidbody == null &&
            island.Supports(hit.collider) && Vector3.Angle(hit.normal, Vector3.up) <= capsule.slopeLimit;

        public bool TryGetReturnPose(out Pose pose)
        {
            pose = default;
            float best = float.PositiveInfinity;
            for (int i = history.Count - 1; i >= 0; i--)
            {
                var sample = history[i];
                float distance = (sample.Pose.position - FallOrigin).sqrMagnitude;
                if (sample.Island != Island || distance >= best || !IsSafe(sample.Pose.position, Island)) continue;
                pose = sample.Pose; best = distance;
            }
            if (best < float.PositiveInfinity) return true;
            if (Island == null || Island.Spawn == null) return false;
            pose = new Pose(Island.Spawn.position, Island.Spawn.rotation);
            return IsSafe(pose.position, Island);
        }

        public void ResetHistory()
        {
            history.Clear(); wasGrounded = false; nextSample = 0;
            lastGrounded = FallOrigin = transform.position;
            TrackGround();
        }
    }
}
