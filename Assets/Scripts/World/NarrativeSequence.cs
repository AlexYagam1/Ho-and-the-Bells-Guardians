using System;
using UnityEngine;
using UnityEngine.Timeline;
namespace HoAndTheBells.World
{
    [CreateAssetMenu(menuName="Ho & Grão/Sequência narrativa")]
    public sealed class NarrativeSequence : ScriptableObject
    {
        [Serializable] public struct Line {public string speaker;[TextArea]public string text;}
        public string id,title;
        public float seconds=20;
        public Line[] lines;
        public TimelineAsset timeline;
    }
}
