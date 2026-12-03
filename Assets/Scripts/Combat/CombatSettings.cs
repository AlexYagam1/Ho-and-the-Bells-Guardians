using UnityEngine;

namespace HoAndTheBells.Combat
{
    [CreateAssetMenu(menuName="Ho & Grão/Combate")]
    public sealed class CombatSettings : ScriptableObject
    {
        public float bagDamage=1.5f,bagReach=1.6f,needleDamage=1,needleReach=2.8f;
        public float hitMoment=.45f,yarnMinRange=2,yarnMaxRange=25,yarnChargeSeconds=2,yarnCooldown=1;
        public AudioClip attackClip,impactClip,yarnClip,breakClip,pickupClip;
        public UnityEngine.Audio.AudioMixerGroup audioOutput;
    }
}
