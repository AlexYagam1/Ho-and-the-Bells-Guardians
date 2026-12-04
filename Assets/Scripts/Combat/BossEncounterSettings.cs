using UnityEngine;
namespace HoAndTheBells.Combat
{
    [CreateAssetMenu(menuName="Ho & Grão/Coliseu do Desfiador")]
    public sealed class BossEncounterSettings : ScriptableObject
    {
        [Min(1)] public float arenaRadius=24, speed=3.5f;
        [Min(.1f)] public float needleWindup=1.5f, needleLength=8, needleWidth=3, needleRecovery=1.5f;
        [Min(.1f)] public float roarWindup=5, roarRadius=11, roarRecovery=2;
        [Min(1)] public int roarDamage=2, summonLimit=5;
        [Min(.1f)] public float fuseSeconds=1.5f, blastRadius=7, reloadSeconds=12, bombRecovery=2.5f;
        public float minionDamage=6;
    }
}
