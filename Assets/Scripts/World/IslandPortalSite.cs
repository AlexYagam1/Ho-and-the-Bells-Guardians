using UnityEngine;

namespace HoAndTheBells.World
{
    public sealed class IslandPortalSite : MonoBehaviour
    {
        public Transform entrance, inside, arrival, selectionCamera, selectionFocus;
        public GameObject[] relics = new GameObject[0];
        public float interactionDistance = 3;
        public bool IsNear(Vector3 position) => Vector3.Distance(position, entrance.position) <= interactionDistance;
        public void ShowRelic(int index)
        {
            for (int i = 0; i < relics.Length; i++) if (relics[i] != null) relics[i].SetActive(i == index);
        }
    }
}
