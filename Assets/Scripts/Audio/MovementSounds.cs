using UnityEngine;
using UnityEngine.Audio;

namespace HoAndTheBells.Audio
{
    public enum MovementCue { Jump, DoubleJump, Dash }

    [CreateAssetMenu(menuName="Ho & Grão/Sons de movimento")]
    public sealed class MovementSounds : ScriptableObject
    {
        public AudioClip[] jump,doubleJump,dash;
        public AudioMixerGroup output;
        public AudioClip[] Clips(MovementCue cue)=>cue==MovementCue.Jump?jump:cue==MovementCue.DoubleJump?doubleJump:dash;
    }
}
