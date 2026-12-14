using System.Collections.Generic;
using Balatruc.Core.Items;
using Balatruc.Data;
using UnityEditor;

namespace Balatruc.EditorTools
{
    /// <summary>
    /// Inspector de los objetos: solo enseña los campos que cuentan para su tipo (la barra de carga, solo en los
    /// activos; el tipo de recarga, solo con 1 parte; los segundos, solo por tiempo) y una nota sobre el tipo.
    /// </summary>
    [CustomEditor(typeof(ItemDefinition))]
    [CanEditMultipleObjects]
    public sealed class ItemDefinitionEditor : Editor
    {
        private static readonly string[] KindNotes =
        {
            "Pasivo: se queda toda la expedición y se ve bajo el activo (si está activado en Opciones). " +
            "Sus efectos se aplican al conseguirlo. Mientras lo tengas, no vuelve a salir en las pools.",
            "Activo: va al recuadro del HUD y se usa con Q (o el gatillo derecho) cuando la barra está llena. " +
            "Solo cabe uno: cambiarlo pide confirmación y el anterior se pierde en la expedición.",
            "Instantáneo: se aplica al cogerlo y desaparece (como las monedas de Isaac). No sale en el HUD y puede volver a salir.",
            "Acompañante: interviene dentro del duelo las veces por duelo indicadas, y se recupera en el siguiente. " +
            "Si es de un solo uso, se marcha tras intervenir. Solo cabe uno: cambiarlo pide confirmación y el anterior se pierde en la expedición."
        };

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            var kind = serializedObject.FindProperty("kind");
            var singleUse = serializedObject.FindProperty("singleUse");
            var charges = serializedObject.FindProperty("charges");
            var recharge = serializedObject.FindProperty("recharge");

            bool mixedKind = kind.hasMultipleDifferentValues;
            bool active = mixedKind || kind.enumValueIndex == (int)ItemKind.Active;
            bool companion = mixedKind || kind.enumValueIndex == (int)ItemKind.Companion;
            bool manyUses = singleUse.hasMultipleDifferentValues || !singleUse.boolValue;
            bool bar = active && manyUses;
            bool onePart = bar && (charges.hasMultipleDifferentValues || charges.intValue == 1);
            bool byTime = onePart && (recharge.hasMultipleDifferentValues || recharge.enumValueIndex == (int)RechargeMode.Time);

            var hidden = new List<string> { "m_Script" };
            if (!active && !companion) hidden.Add("singleUse");
            if (!(companion && manyUses)) hidden.Add("usesPerDuel");
            if (!bar) hidden.Add("charges");
            if (!onePart) hidden.Add("recharge");
            if (!byTime) hidden.Add("rechargeSeconds");

            using (new EditorGUI.DisabledScope(true))
                EditorGUILayout.PropertyField(serializedObject.FindProperty("m_Script"));
            DrawPropertiesExcluding(serializedObject, hidden.ToArray());

            if (!mixedKind && kind.enumValueIndex >= 0 && kind.enumValueIndex < KindNotes.Length)
                EditorGUILayout.HelpBox(KindNotes[kind.enumValueIndex], MessageType.None);
            if (bar && !onePart && !charges.hasMultipleDifferentValues)
                EditorGUILayout.HelpBox($"{charges.intValue} partes: se recarga ganando duelos (1 por rival normal, 2 por guardián o jefe).", MessageType.None);

            serializedObject.ApplyModifiedProperties();
        }
    }
}
