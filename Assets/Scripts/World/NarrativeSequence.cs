using System;
using UnityEngine;
using UnityEngine.Timeline;
namespace HoAndTheBells.World
{
    [CreateAssetMenu(menuName="Ho & Grão/Sequência narrativa")]
    public sealed class NarrativeSequence : ScriptableObject
    {
        [Serializable] public struct Line
        {
            public string speaker;
            [Tooltip("Ator da cena. Vazio preserva a associação antiga pelo nome do falante.")]
            public string actorId;
            public string ActorKey=>string.IsNullOrEmpty(actorId)?speaker:actorId;
            [TextArea]public string text;
        }
        public string id,title;
        public float seconds=20;
        public Line[] lines;
        public TimelineAsset timeline;
    }
}
