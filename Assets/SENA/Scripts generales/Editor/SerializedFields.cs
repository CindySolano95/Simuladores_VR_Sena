using System;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Sena.EditorTools
{
    public static class SerializedFields
    {
        /// <summary>Asigna un campo serializado privado por su nombre.</summary>
        public static void Set(Object target, string field, object value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field) ?? throw new ArgumentException($"{target.GetType().Name}.{field} no existe");
            if (value is Array array)
            {
                property.arraySize = array.Length;
                for (int i = 0; i < array.Length; i++) Assign(property.GetArrayElementAtIndex(i), array.GetValue(i));
            }
            else Assign(property, value);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Assign(SerializedProperty property, object value)
        {
            switch (value)
            {
                case null: property.objectReferenceValue = null; break;
                case Object reference: property.objectReferenceValue = reference; break;
                case string text: property.stringValue = text; break;
                case bool flag: property.boolValue = flag; break;
                case int number when property.propertyType == SerializedPropertyType.Float: property.floatValue = number; break;
                case int number: property.intValue = number; break;
                case float number: property.floatValue = number; break;
                case Vector3 vector: property.vector3Value = vector; break;
                default: property.boxedValue = value; break;
            }
        }
    }
}
