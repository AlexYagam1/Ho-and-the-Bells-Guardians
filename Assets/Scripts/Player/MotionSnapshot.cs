using UnityEngine;

namespace HoAndTheBells.Player
{
    public struct MotionSnapshot
    {
        public Vector3 position,impulseDirection;
        public Quaternion rotation;
        public float verticalSpeed,slideRemaining;
        public bool airJumpAvailable,airImpulse;
    }
}
