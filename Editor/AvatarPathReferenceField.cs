using System.Linq;
using UnityEditor;
using UnityEngine;
using nadena.dev.ndmf.runtime;

namespace Narazaka.VRChat.OverrideValuesOnBuild.Editor
{
    static class AvatarPathReferenceField
    {
        /// <summary>
        /// パスから解決した対象も表示するObjectField。
        /// </summary>
        /// <returns>表示中の対象</returns>
        public static Object ObjectField(Rect rect, SerializedProperty directProperty, SerializedProperty referenceProperty, System.Type type)
        {
            var owner = (Component)directProperty.serializedObject.targetObject;
            var reference = (AvatarPathReference)referenceProperty.boxedValue;
            var value = AvatarPathReferenceResolver.Resolve(RuntimeUtil.FindAvatarInParents(owner.transform), directProperty.objectReferenceValue, reference);
            // 同じrectで入れ子にすると、Prefabの上書きのApply/Revertが両方にまとめて効く
            EditorGUI.BeginProperty(rect, null, referenceProperty);
            var label = EditorGUI.BeginProperty(rect, null, directProperty);
            if (value == null && reference.IsRecorded)
            {
                var name = reference.path == "" ? "Avatar Root" : reference.path.Split('/').Last();
                label = new GUIContent($"{label.text} (Unresolved: {name})", $"Not found: {reference}");
            }
            EditorGUI.BeginChangeCheck();
            value = EditorGUI.ObjectField(rect, label, value, type, allowSceneObjects: !EditorUtility.IsPersistent(owner));
            if (EditorGUI.EndChangeCheck())
            {
                Set(directProperty, referenceProperty, value);
            }
            EditorGUI.EndProperty();
            EditorGUI.EndProperty();
            return value;
        }

        /// <summary>
        /// 直接参照と記録を一緒に書き換える。別々に書くとUndoで片方だけが戻ってしまう。
        /// </summary>
        public static void Set(SerializedProperty directProperty, SerializedProperty referenceProperty, Object value)
        {
            directProperty.objectReferenceValue = value;
            referenceProperty.boxedValue = AvatarPathReferenceResolver.Create(value);
        }
    }
}
