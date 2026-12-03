using UnityEngine;

namespace HoAndTheBells.NPC
{
    [CreateAssetMenu(menuName = "Ho & Grão/Paleta de gato")]
    public sealed class CatPalette : ScriptableObject
    {
        public string paletteId;
        public string displayName;
        public Material[] bodies = new Material[4];
        public Material[] backpacks = new Material[2];
        public Material[] straps = new Material[2];
        public Material needle;
    }
}
