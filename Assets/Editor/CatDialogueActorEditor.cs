using HoAndTheBells.NPC;
using UnityEditor;

namespace HoAndTheBells.Editor
{
    [CustomEditor(typeof(CatDialogueActor))]
    public sealed class CatDialogueActorEditor : UnityEditor.Editor
    {
        private UnityEditor.Editor personalityEditor;
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var actor = (CatDialogueActor)target;
            if (actor.Personality == null) return;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Personalidade — nome e falas", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Edite o nome e as frases abaixo. Preserve os IDs permanentes para manter o progresso salvo.", MessageType.Info);
            CreateCachedEditor(actor.Personality, null, ref personalityEditor);
            personalityEditor.OnInspectorGUI();
        }
        private void OnDisable()
        {
            if (personalityEditor != null) DestroyImmediate(personalityEditor);
        }
    }
}
