using UnityEngine;
namespace HoAndTheBells.World
{
    [CreateAssetMenu(menuName="Ho & Grão/Joia")]
    public sealed class GemDefinition : ScriptableObject
    {
        public string id,displayName;
        public Color color=Color.white;
        public GameObject model;
    }
}
