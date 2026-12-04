using HoAndTheBells.NPC;
using UnityEngine;

namespace HoAndTheBells.Party
{
    [CreateAssetMenu(menuName="Ho & Grão/Integrante da party")]
    public sealed class PartyCharacter : ScriptableObject
    {
        public string id,displayName;
        [Range(0,3)] public int model;
        public CatPalette palette;
        public bool needle;
        public string TypeLabel=>TypeName(needle);
        public static string TypeName(bool needle,bool plural=false)=>needle?(plural?"Tricoteiros":"Tricoteiro"):(plural?"Utilitários":"Utilitário");
        public Sprite portrait;
        [Min(0)] public int contractPrice;
        public void Apply(CatAppearance appearance)
        {
            appearance.personality=null;appearance.model=model;appearance.palette=palette;appearance.needle=needle;
            appearance.Apply();
        }
    }
}
