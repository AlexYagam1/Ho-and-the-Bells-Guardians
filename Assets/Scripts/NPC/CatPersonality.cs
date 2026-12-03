using System;
using UnityEngine;

namespace HoAndTheBells.NPC
{
    [CreateAssetMenu(menuName = "Ho & Grão/Personalidade de gato")]
    public sealed class CatPersonality : ScriptableObject
    {
        [Serializable]
        public class Instruction
        {
            [InspectorName("ID permanente")] public string id;
            [InspectorName("Disponível desde o início")] public bool initiallyAvailable;
            [InspectorName("Frases em ordem"), TextArea(2, 5)] public string[] lines = Array.Empty<string>();
        }

        [SerializeField, Tooltip("Identidade permanente do save. Não altere ao renomear o gato.")]
        private string catId;
        [SerializeField, InspectorName("Nome do gato")] private string displayName;
        [SerializeField, InspectorName("Paleta do gato")] private CatPalette palette;
        public CatPalette Palette => palette;
        [SerializeField, InspectorName("Instruções obrigatórias")] private Instruction[] instructions = Array.Empty<Instruction>();
        [SerializeField, InspectorName("Frases aleatórias"), TextArea(2, 5)] private string[] randomLines = Array.Empty<string>();
        public string CatId => catId;
        public string DisplayName => displayName;
        public Instruction[] Instructions => instructions;
        public string[] RandomLines => randomLines;

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(catId)) catId = Guid.NewGuid().ToString("N");
            foreach (var block in instructions)
                if (block != null && string.IsNullOrWhiteSpace(block.id)) block.id = Guid.NewGuid().ToString("N");
        }
    }
}
