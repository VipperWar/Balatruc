using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Balatruc.Data;
using UnityEditor;
using UnityEngine;

namespace Balatruc.EditorTools
{
    /// <summary>
    /// Desplegable para elegir la clase de un campo [SerializeReference] marcado con [SubclassPicker]
    /// (p. ej., los efectos de un objeto). Lista las clases [Serializable] que implementan el tipo del campo,
    /// con el nombre de su [TypeLabel], y debajo dibuja los parámetros de la elegida.
    /// </summary>
    [CustomPropertyDrawer(typeof(SubclassPickerAttribute))]
    public sealed class SubclassPickerDrawer : PropertyDrawer
    {
        private const string NoneLabel = "(Ninguno)";
        private static readonly Dictionary<Type, Type[]> TypesByBase = new Dictionary<Type, Type[]>();

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            float height = EditorGUIUtility.singleLineHeight;
            if (property.propertyType != SerializedPropertyType.ManagedReference || !property.isExpanded) return height;

            foreach (var child in Children(property))
                height += EditorGUIUtility.standardVerticalSpacing + EditorGUI.GetPropertyHeight(child, true);
            return height;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            var line = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
            if (property.propertyType != SerializedPropertyType.ManagedReference)
            {
                EditorGUI.LabelField(line, label.text, "[SubclassPicker] solo sirve con [SerializeReference].");
                return;
            }

            EditorGUI.BeginProperty(position, label, property);

            bool hasChildren = Children(property).Any();
            var labelRect = new Rect(line.x, line.y, EditorGUIUtility.labelWidth, line.height);
            if (hasChildren) property.isExpanded = EditorGUI.Foldout(labelRect, property.isExpanded, label, true);
            else EditorGUI.LabelField(labelRect, label);

            var buttonRect = new Rect(labelRect.xMax + 2f, line.y, line.width - labelRect.width - 2f, line.height);
            var current = property.managedReferenceValue?.GetType();
            if (EditorGUI.DropdownButton(buttonRect, new GUIContent(current == null ? NoneLabel : Label(current)), FocusType.Keyboard))
                ShowMenu(buttonRect, property.Copy(), current);

            if (hasChildren && property.isExpanded)
            {
                EditorGUI.indentLevel++;
                float y = line.yMax;
                foreach (var child in Children(property))
                {
                    y += EditorGUIUtility.standardVerticalSpacing;
                    float h = EditorGUI.GetPropertyHeight(child, true);
                    EditorGUI.PropertyField(new Rect(position.x, y, position.width, h), child, true);
                    y += h;
                }
                EditorGUI.indentLevel--;
            }

            EditorGUI.EndProperty();
        }

        private void ShowMenu(Rect buttonRect, SerializedProperty property, Type current)
        {
            var menu = new GenericMenu();
            menu.AddItem(new GUIContent(NoneLabel), current == null, () => Assign(property, null));
            foreach (var type in TypesFor(BaseType()))
            {
                var chosen = type;
                menu.AddItem(new GUIContent(Label(type)), type == current, () => Assign(property, chosen));
            }
            menu.DropDown(buttonRect);
        }

        private static void Assign(SerializedProperty property, Type type)
        {
            property.serializedObject.Update();
            property.managedReferenceValue = type == null ? null : Activator.CreateInstance(type);
            property.isExpanded = true;
            property.serializedObject.ApplyModifiedProperties();
        }

        /// <summary>Tipo declarado del campo; en una lista o array, el de sus elementos.</summary>
        private Type BaseType()
        {
            var type = fieldInfo.FieldType;
            if (type.IsArray) return type.GetElementType();
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>)) return type.GetGenericArguments()[0];
            return type;
        }

        private static Type[] TypesFor(Type baseType)
        {
            if (TypesByBase.TryGetValue(baseType, out var cached)) return cached;

            var candidates = TypeCache.GetTypesDerivedFrom(baseType).AsEnumerable();
            if (!baseType.IsInterface) candidates = candidates.Append(baseType);

            var types = candidates
                .Where(t => !t.IsAbstract && !t.IsGenericType && !t.IsInterface)
                .Where(t => !typeof(UnityEngine.Object).IsAssignableFrom(t))
                .Where(t => t.IsDefined(typeof(SerializableAttribute), false))
                .Where(t => t.GetConstructor(Type.EmptyTypes) != null)
                .OrderBy(Label)
                .ToArray();
            TypesByBase[baseType] = types;
            return types;
        }

        private static string Label(Type type) =>
            type.GetCustomAttribute<TypeLabelAttribute>()?.Label ?? ObjectNames.NicifyVariableName(type.Name);

        /// <summary>Campos visibles de la clase elegida (ninguno si está vacío).</summary>
        private static IEnumerable<SerializedProperty> Children(SerializedProperty property)
        {
            var iterator = property.Copy();
            var end = property.GetEndProperty();
            if (!iterator.NextVisible(true)) yield break;

            while (!SerializedProperty.EqualContents(iterator, end))
            {
                yield return iterator.Copy();
                if (!iterator.NextVisible(false)) yield break;
            }
        }
    }
}
