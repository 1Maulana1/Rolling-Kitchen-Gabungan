using System;
using UnityEditor;
using UnityEngine;

namespace RollingKitchenParhan.Data.Editor
{
    /// <summary>Shows a dropdown of registered IDs next to the ID text field.</summary>
    [CustomPropertyDrawer(typeof(GameIdAttribute))]
    public class GameIdDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            var asset = property.serializedObject.targetObject as GameDataAsset;
            if (asset == null || property.propertyType != SerializedPropertyType.String || property.hasMultipleDifferentValues)
            {
                EditorGUI.PropertyField(position, property, label);
                return;
            }

            string[] ids = GameIds.AllOf(asset.Category);
            string[] options = new string[ids.Length + 1];
            options[0] = "(pick ID)";
            Array.Copy(ids, 0, options, 1, ids.Length);
            int current = Array.IndexOf(ids, property.stringValue) + 1;

            EditorGUI.BeginProperty(position, label, property);
            Rect field = EditorGUI.PrefixLabel(position, label);
            int indent = EditorGUI.indentLevel;
            EditorGUI.indentLevel = 0;

            var textRect = new Rect(field.x, field.y, field.width * 0.6f, field.height);
            var popupRect = new Rect(textRect.xMax + 2, field.y, field.width - textRect.width - 2, field.height);

            Color old = GUI.color;
            if (current == 0) GUI.color = new Color(1f, 0.75f, 0.4f);
            property.stringValue = EditorGUI.TextField(textRect, property.stringValue);
            GUI.color = old;

            int picked = EditorGUI.Popup(popupRect, current, options);
            if (picked != current && picked > 0) property.stringValue = ids[picked - 1];

            EditorGUI.indentLevel = indent;
            EditorGUI.EndProperty();
        }
    }
}
