using System;
using UnityEngine;
using UnityEngine.Audio;
namespace HoAndTheBells.UI
{
    [CreateAssetMenu(menuName="Ho & Grão/Homenagem dos créditos")]
    public sealed class TributeCreditsDefinition:ScriptableObject
    {
        [Serializable] public struct Photo {public Sprite image;public string caption;}
        public TextAsset testimony;
        public Photo[] photos=Array.Empty<Photo>();
        public Sprite together;
        [TextArea] public string closingText="em agradecimento pelos meus dois pequenos, obrigado por jogar...";
        public AudioClip music;
        public AudioMixerGroup ambience;
        [Range(0,1)] public float musicGain=.65f;
        [Min(1)] public float scrollSeconds=90;
        [Min(.1f)] public float photoFadeSeconds=2;
        [Min(.1f)] public float finalFadeSeconds=2,finalHoldSeconds=6;
        [Range(1,1.15f)] public float finalZoom=1.06f;
        [Min(.1f)] public float messageFadeSeconds=2,messageHoldSeconds=6,transitionSeconds=.75f;
        public float FinalPhotoSeconds=>finalFadeSeconds*2+finalHoldSeconds;
        public float MessageSeconds=>messageFadeSeconds*2+messageHoldSeconds;
    }
}
