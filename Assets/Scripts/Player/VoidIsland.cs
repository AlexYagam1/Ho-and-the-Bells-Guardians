using UnityEngine;

namespace HoAndTheBells.Player
{
    public sealed class VoidIsland : MonoBehaviour
    {
        [SerializeField] private float voidHeight = -5f;
        [SerializeField] private Transform spawn;
        [SerializeField] private Collider[] surfaces = new Collider[0];
        public float VoidHeight => voidHeight;
        public Transform Spawn => spawn;
        public bool Supports(Collider surface) => System.Array.IndexOf(surfaces, surface) >= 0;

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1, .15f, .1f, .7f);
            var center = spawn != null ? spawn.position : transform.position;
            center.y = voidHeight;
            Gizmos.DrawWireCube(center, new Vector3(40, .05f, 40));
        }
    }
}
