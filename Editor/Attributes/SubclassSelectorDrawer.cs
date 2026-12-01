using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SketchEngine.Editor
{
    [CustomPropertyDrawer(typeof(SubclassSelectorAttribute))]
    public sealed class SubclassSelectorDrawer : PropertyDrawer
    {
        static readonly Dictionary<Type, Type[]> s_typeCache = new();

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            if (property.propertyType != SerializedPropertyType.ManagedReference)
                return EditorGUIUtility.singleLineHeight;

            return EditorGUI.GetPropertyHeight(property, label, true);
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (property.propertyType != SerializedPropertyType.ManagedReference)
            {
                EditorGUI.LabelField(position, label.text, "[SubclassSelector] needs [SerializeReference]");
                return;
            }

            EditorGUI.BeginProperty(position, label, property);

            Rect popupRect = position;
            popupRect.height = EditorGUIUtility.singleLineHeight;
            popupRect.xMin += EditorGUIUtility.labelWidth + 2f;

            object value = property.managedReferenceValue;
            string current = value == null ? "<None>" : ObjectNames.NicifyVariableName(value.GetType().Name);

            if (EditorGUI.DropdownButton(popupRect, new GUIContent(current), FocusType.Keyboard))
                ShowMenu(property);

            if (value == null)
                EditorGUI.LabelField(position, label);
            else
                EditorGUI.PropertyField(position, property, label, true);

            EditorGUI.EndProperty();
        }

        static void ShowMenu(SerializedProperty property)
        {
            Type baseType = GetFieldType(property);
            var menu = new GenericMenu();
            string targetPath = property.propertyPath;
            SerializedObject serializedObject = property.serializedObject;

            menu.AddItem(new GUIContent("<None>"), property.managedReferenceValue == null,
                () => Assign(serializedObject, targetPath, null));

            foreach (Type type in GetConcreteTypes(baseType))
            {
                Type captured = type;
                bool on = property.managedReferenceValue?.GetType() == type;
                menu.AddItem(new GUIContent(ObjectNames.NicifyVariableName(type.Name)), on,
                    () => Assign(serializedObject, targetPath, Activator.CreateInstance(captured)));
            }

            menu.ShowAsContext();
        }

        static void Assign(SerializedObject serializedObject, string path, object value)
        {
            serializedObject.Update();
            SerializedProperty property = serializedObject.FindProperty(path);
            property.managedReferenceValue = value;
            property.isExpanded = value != null;
            serializedObject.ApplyModifiedProperties();
        }

        static Type GetFieldType(SerializedProperty property)
        {
            // managedReferenceFieldTypename = "<assembly> <full type name>"
            string[] parts = property.managedReferenceFieldTypename.Split(' ');
            return Type.GetType($"{parts[1]}, {parts[0]}");
        }

        static Type[] GetConcreteTypes(Type baseType)
        {
            if (baseType == null)
                return Array.Empty<Type>();

            if (!s_typeCache.TryGetValue(baseType, out Type[] types))
            {
                types = TypeCache.GetTypesDerivedFrom(baseType)
                    .Append(baseType)
                    .Where(t => !t.IsAbstract && !t.IsGenericTypeDefinition && !t.IsInterface
                                && !typeof(UnityEngine.Object).IsAssignableFrom(t)
                                && t.GetConstructor(Type.EmptyTypes) != null)
                    .OrderBy(t => t.Name)
                    .ToArray();
                s_typeCache[baseType] = types;
            }

            return types;
        }
    }
}
