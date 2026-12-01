using UnityEngine;

namespace HoAndTheBells.NPC
{
    public sealed class CatParkourRoute : MonoBehaviour
    {
        public Transform takeoff;
        public Transform landing;
        public Collider landingSurface;
        public bool doubleJump;
        public float launchSpeed = 2.8f;
        public float secondImpulseTime = 0.32f;
        private CatNpcWander owner;

        public bool Reserve(CatNpcWander visitor)
        {
            if (owner && owner != visitor) return false;
            owner = visitor;
            return true;
        }

        public void Release(CatNpcWander visitor)
        {
            if (owner == visitor) owner = null;
        }

        private void OnDrawGizmosSelected()
        {
            if (!takeoff || !landing) return;
            Gizmos.color = doubleJump ? Color.magenta : Color.cyan;
            Gizmos.DrawLine(takeoff.position, landing.position);
            Gizmos.DrawWireSphere(takeoff.position, 0.28f);
            Gizmos.DrawWireSphere(landing.position, 0.28f);
        }
    }
}
