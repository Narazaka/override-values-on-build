using UnityEditor;
using UnityEngine;

namespace Narazaka.VRChat.OverrideValuesOnBuild.Editor
{
    static class AvatarPathReferenceField
    {
        /// <summary>
        /// パスから解決した対象も表示するObjectField。対象を選び直すと直接参照を書き換え、記録済みのパスを破棄する。
        /// </summary>
        public static void ObjectField(Rect rect, SerializedProperty directProperty, SerializedProperty referenceProperty, System.Type type, Transform avatarRoot)
        {
            var label = EditorGUI.BeginProperty(rect, new GUIContent(directProperty.displayName), directProperty);
            var reference = Read(referenceProperty);
            if (!AvatarPathReferenceResolver.TryResolve(avatarRoot, directProperty.objectReferenceValue, reference, out var value))
            {
                label = new GUIContent($"{label.text} (Unresolved)", $"Not found: {reference}");
            }
            EditorGUI.BeginChangeCheck();
            var allowSceneObjects = !EditorUtility.IsPersistent(directProperty.serializedObject.targetObject);
            var newValue = EditorGUI.ObjectField(rect, label, value, type, allowSceneObjects);
            if (EditorGUI.EndChangeCheck())
            {
                directProperty.objectReferenceValue = newValue;
                Clear(referenceProperty);
            }
            EditorGUI.EndProperty();
        }

        public static AvatarPathReference Read(SerializedProperty referenceProperty)
        {
            return new AvatarPathReference
            {
                path = referenceProperty.FindPropertyRelative(nameof(AvatarPathReference.path)).stringValue,
                script = referenceProperty.FindPropertyRelative(nameof(AvatarPathReference.script)).objectReferenceValue,
                typeName = referenceProperty.FindPropertyRelative(nameof(AvatarPathReference.typeName)).stringValue,
                index = referenceProperty.FindPropertyRelative(nameof(AvatarPathReference.index)).intValue,
            };
        }

        public static void Clear(SerializedProperty referenceProperty)
        {
            referenceProperty.FindPropertyRelative(nameof(AvatarPathReference.path)).stringValue = "";
            referenceProperty.FindPropertyRelative(nameof(AvatarPathReference.script)).objectReferenceValue = null;
            referenceProperty.FindPropertyRelative(nameof(AvatarPathReference.typeName)).stringValue = "";
            referenceProperty.FindPropertyRelative(nameof(AvatarPathReference.index)).intValue = 0;
        }
    }
}
