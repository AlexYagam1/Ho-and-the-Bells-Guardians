using UnityEngine;
using UnityEngine.Serialization;

namespace HoAndTheBells.Movement
{
    [CreateAssetMenu(menuName = "Ho and the Bells/Air Impulse Settings")]
    public sealed class AirImpulseSettings : ScriptableObject
    {
        [Min(0.1f)] public float gravity = 20f;
        [Min(0f)] public float jumpHeight = 1.2f;
        [Min(0f)] public float doubleJumpHeight = 0.35f;
        [Min(0f)] public float npcForwardSpeed = 6.5f;
        [FormerlySerializedAs("playerForwardSpeed"), Min(0f)] public float playerAirSpeed = 8f;
        [Min(0f)] public float slideSpeed = 4f;
        [Min(0.01f)] public float slideDuration = 0.35f;

        public float VerticalLaunch(float height) => Mathf.Sqrt(2f * Mathf.Max(0.1f, gravity) * Mathf.Max(0f, height));
    }
}
