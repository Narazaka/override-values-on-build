using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditorInternal;
using nadena.dev.ndmf.runtime;
using Narazaka.VRChat.OverrideValuesOnBuild.Editor.SerializedHandlers;

namespace Narazaka.VRChat.OverrideValuesOnBuild.Editor
{
    [CustomEditor(typeof(OverrideValuesOnBuild))]
    public class OverrideValuesOnBuildEditor : UnityEditor.Editor
    {
        SerializedProperty targetProperty;
        SerializedProperty targetReferenceProperty;
        SerializedProperty targetTypeProperty;
        SerializedProperty targetsProperty;
        SerializedProperty overrideValuesProperty;
        ReorderableList targetList;
        SerializedObject targetSerializedObject;

        Dictionary<string, int> overrideValuesMap;

        List<int> ToDeleteIndexes = new List<int>();

        void OnEnable()
        {
            targetProperty = serializedObject.FindProperty(nameof(OverrideValuesOnBuild.target));
            targetReferenceProperty = serializedObject.FindProperty(nameof(OverrideValuesOnBuild.targetReference));
            targetTypeProperty = serializedObject.FindProperty(nameof(OverrideValuesOnBuild.targetType));
            targetsProperty = serializedObject.FindProperty(nameof(OverrideValuesOnBuild.targets));
            overrideValuesProperty = serializedObject.FindProperty(nameof(OverrideValuesOnBuild.overrideValues));
            targetList = new ReorderableList(serializedObject, targetsProperty)
            {
                drawHeaderCallback = rect => EditorGUI.LabelField(rect, targetsProperty.displayName),
                drawElementCallback = (rect, index, isActive, isFocused) =>
                {
                    rect.height = EditorGUIUtility.singleLineHeight;
                    var element = targetsProperty.GetArrayElementAtIndex(index);
                    AvatarPathReferenceField.ObjectField(rect, element.FindPropertyRelative(nameof(OverrideTarget.target)), element.FindPropertyRelative(nameof(OverrideTarget.targetReference)), typeof(UnityEngine.Object));
                },
            };
        }

        public override void OnInspectorGUI()
        {
            serializedObject.UpdateIfRequiredOrScript();
            if (OverrideTargets.HasLegacyTarget((OverrideValuesOnBuild)target))
            {
                DisplayLegacyTarget();
            }
            else
            {
                targetList.DoLayoutList();
                if (serializedObject.hasModifiedProperties) InitializeTargetType();
            }
            var targetObject = DisplayTargetComponents();

            if (overrideValuesMap == null)
            {
                overrideValuesMap = new Dictionary<string, int>();
                for (int i = 0; i < overrideValuesProperty.arraySize; i++)
                {
                    var overrideValue = overrideValuesProperty.GetArrayElementAtIndex(i);
                    var name = overrideValue.FindPropertyRelative(nameof(OverrideValue.propertyPath)).stringValue;
                    if (!overrideValuesMap.ContainsKey(name))
                    {
                        overrideValuesMap[name] = i;
                    }
                }
            }

            if (targetObject != null)
            {
                if (targetSerializedObject == null || targetSerializedObject.targetObject != targetObject)
                {
                    targetSerializedObject = new SerializedObject(targetObject);
                }

                targetSerializedObject.UpdateIfRequiredOrScript();
                ToDeleteIndexes.Clear();
                DisplayProperties(serializedObject);
                if (ToDeleteIndexes.Count > 0)
                {
                    for (int i = ToDeleteIndexes.Count - 1; i >= 0; i--)
                    {
                        var index = ToDeleteIndexes[i];
                        if (index < overrideValuesProperty.arraySize)
                        {
                            overrideValuesProperty.DeleteArrayElementAtIndex(index);
                        }
                    }
                }
                targetSerializedObject.ApplyModifiedProperties();
            }

            EditorGUILayout.PropertyField(overrideValuesProperty, true);

            if (serializedObject.hasModifiedProperties)
            {
                overrideValuesMap = null;
            }
            serializedObject.ApplyModifiedProperties();
            // 右クリックメニューのPasteなどは直接参照だけを書き換えるので、変更の有無によらず記録を合わせる
            if (!EditorUtility.IsPersistent(target))
            {
                AvatarPathReferenceSync.Sync((OverrideValuesOnBuild)target);
            }
        }

        void DisplayLegacyTarget()
        {
            AvatarPathReferenceField.ObjectField(EditorGUILayout.GetControlRect(), targetProperty, targetReferenceProperty, typeof(Component));
            EditorGUILayout.PropertyField(targetReferenceProperty, true);
            if (GUILayout.Button("Use Multiple Targets")) MigrateLegacyTarget();
        }

        void MigrateLegacyTarget()
        {
            var ov = (OverrideValuesOnBuild)target;
            targetTypeProperty.boxedValue = ov.target != null
                ? AvatarPathReferenceResolver.CreateTypeReference(ov.target)
                : new TypeReference { script = ov.targetReference.script, typeName = ov.targetReference.typeName };
            targetsProperty.arraySize = 1;
            targetsProperty.GetArrayElementAtIndex(0).boxedValue = OverrideTargets.Of(ov)[0];
            AvatarPathReferenceField.Set(targetProperty, targetReferenceProperty, null);
        }

        /// <summary>
        /// 型が未設定なら、最初に入れたコンポーネントの型にする。
        /// 上書きする値はその型のものなので、以後は選び直さない限り変えない。
        /// </summary>
        void InitializeTargetType()
        {
            if (((TypeReference)targetTypeProperty.boxedValue).IsRecorded) return;
            var component = Enumerable.Range(0, targetsProperty.arraySize)
                .Select(i => targetsProperty.GetArrayElementAtIndex(i).FindPropertyRelative(nameof(OverrideTarget.target)).objectReferenceValue as Component)
                .FirstOrDefault(c => c != null);
            if (component != null) targetTypeProperty.boxedValue = AvatarPathReferenceResolver.CreateTypeReference(component);
        }

        void DisplayTargetType(Type type, IEnumerable<Component> components)
        {
            var choices = components.GroupBy(c => c.GetType()).OrderBy(g => g.Key.Name)
                .Select(g => (name: $"{g.Key.Name} ({g.Count()})", component: g.First())).ToList();
            var current = choices.FindIndex(c => c.component.GetType() == type);
            if (current < 0)
            {
                current = 0;
                choices.Insert(0, (type != null ? type.Name : targetTypeProperty.boxedValue.ToString(), null));
            }

            var rect = EditorGUILayout.GetControlRect();
            var label = EditorGUI.BeginProperty(rect, null, targetTypeProperty);
            var selected = EditorGUI.Popup(rect, label, current, choices.Select(c => new GUIContent(c.name)).ToArray());
            EditorGUI.EndProperty();
            if (selected != current) targetTypeProperty.boxedValue = AvatarPathReferenceResolver.CreateTypeReference(choices[selected].component);
        }

        /// <returns>プロパティ一覧に値を表示するコンポーネント</returns>
        Component DisplayTargetComponents()
        {
            var ov = (OverrideValuesOnBuild)target;
            var avatarRoot = RuntimeUtil.FindAvatarInParents(ov.transform);
            var targets = OverrideTargets.Of(ov).Select(t => (target: t, components: OverrideTargets.ComponentsOf(avatarRoot, t))).ToArray();
            if (targets.Length == 0) return null;

            var type = OverrideTargets.TypeOf(ov);
            var allComponents = targets.SelectMany(t => t.components).Distinct().ToArray();
            if (!OverrideTargets.HasLegacyTarget(ov)) DisplayTargetType(type, allComponents);

            var missings = targets.Where(t => t.components.All(c => c.GetType() != type)).Select(t => OverrideTargets.Describe(t.target)).ToArray();
            if (type == null)
            {
                var typeReference = OverrideTargets.TypeReferenceOf(ov);
                EditorGUILayout.HelpBox(typeReference.IsRecorded ? $"Component type is unknown: {typeReference}" : "Select the type of components to override.", MessageType.Warning);
            }
            else if (avatarRoot != null)
            {
                foreach (var missing in missings)
                {
                    EditorGUILayout.HelpBox($"No {type.Name} found: {missing}", MessageType.Warning);
                }
            }
            else if (missings.Length > 0)
            {
                EditorGUILayout.HelpBox("Targets are looked up when this is placed in an avatar.", MessageType.Info);
            }

            var components = allComponents.Where(c => c.GetType() == type).ToArray();
            if (components.Length <= 1) return components.FirstOrDefault();
            var displayedIndex = Math.Max(0, Array.IndexOf(components, targetSerializedObject?.targetObject));
            return components[EditorGUILayout.Popup("Show Values Of", displayedIndex, components.Select((c, i) => $"{i + 1}: {c.name}").ToArray())];
        }

        void DisplayProperties(SerializedObject serializedObject)
        {
            var iterator = targetSerializedObject.GetIterator();
            var enterChildren = true;
            while (iterator.NextVisible(enterChildren))
            {
                if ("m_Script" == iterator.propertyPath)
                {
                    continue;
                }

                DisplayProperty(iterator);

                enterChildren = false;
            }
        }

        void DisplayProperty(SerializedProperty property)
        {
            if (property.propertyType == SerializedPropertyType.Generic)
            {
                property.isExpanded = EditorGUILayout.Foldout(property.isExpanded, property.displayName);
                if (!property.isExpanded) return;
                EditorGUI.indentLevel++;
                var enumerator = property.GetEnumerator();
                while (enumerator.MoveNext())
                {
                    DisplayProperty((SerializedProperty)enumerator.Current);
                }
                EditorGUI.indentLevel--;
            }
            else
            {
                var hasValue = overrideValuesMap.TryGetValue(property.propertyPath, out var overrideValueIndex);
                var heightLayout = GUILayout.Height(EditorGUI.GetPropertyHeight(property));
                var rect = EditorGUILayout.GetControlRect(heightLayout);

                rect = EditorGUI.IndentedRect(rect);
                var indentLevel = EditorGUI.indentLevel;
                EditorGUI.indentLevel = 0;

                var checkRect = rect;
                checkRect.width = 24;
                rect.xMin += checkRect.width + EditorGUIUtility.standardVerticalSpacing;
                EditorGUI.BeginChangeCheck();
                var newHasValue = EditorGUI.Toggle(checkRect, hasValue);
                if (EditorGUI.EndChangeCheck())
                {
                    if (newHasValue)
                    {
                        overrideValuesProperty.InsertArrayElementAtIndex(overrideValuesProperty.arraySize);
                        var overrideValue = overrideValuesProperty.GetArrayElementAtIndex(overrideValuesProperty.arraySize - 1);
                        overrideValue.FindPropertyRelative(nameof(OverrideValue.propertyPath)).stringValue = property.propertyPath;
                        overrideValue.FindPropertyRelative(nameof(OverrideValue.propertyType)).intValue = (int)property.propertyType;
                        overrideValue.FindPropertyRelative(nameof(OverrideValue.value)).stringValue = property.propertyType == SerializedPropertyType.ObjectReference ? "" : SerializedJsonValue.Serialize(property.propertyType, SerializedValueAccessor.GetValue(property));
                        AvatarPathReferenceField.Set(
                            overrideValue.FindPropertyRelative(nameof(OverrideValue.target)),
                            overrideValue.FindPropertyRelative(nameof(OverrideValue.targetReference)),
                            property.propertyType == SerializedPropertyType.ObjectReference ? property.objectReferenceValue : null);
                    }
                    else
                    {
                        ToDeleteIndexes.Add(overrideValueIndex);
                        return;
                    }
                }
                EditorGUI.BeginDisabledGroup(true);
                EditorGUI.PropertyField(rect, property);
                EditorGUI.EndDisabledGroup();

                EditorGUI.indentLevel = indentLevel;

                if (hasValue && newHasValue && overrideValueIndex < overrideValuesProperty.arraySize)
                {
                    rect = EditorGUILayout.GetControlRect(heightLayout);

                    rect = EditorGUI.IndentedRect(rect);
                    indentLevel = EditorGUI.indentLevel;
                    EditorGUI.indentLevel = 0;

                    rect.xMin += checkRect.width + EditorGUIUtility.standardVerticalSpacing;

                    var overrideValue = overrideValuesProperty.GetArrayElementAtIndex(overrideValueIndex);
                    var valueProperty = overrideValue.FindPropertyRelative(nameof(OverrideValue.value));
                    var targetProperty = overrideValue.FindPropertyRelative(nameof(OverrideValue.target));
                    var targetReferenceProperty = overrideValue.FindPropertyRelative(nameof(OverrideValue.targetReference));
                    if (property.propertyType == SerializedPropertyType.ObjectReference && string.IsNullOrEmpty(valueProperty.stringValue))
                    {
                        AvatarPathReferenceField.ObjectField(rect, targetProperty, targetReferenceProperty, SerializedPropertyTypeResolver.ObjectType(property, typeof(UnityEngine.Object)));
                    }
                    else
                    {
                        SerializedPropertyField.PropertyField(rect, property, valueProperty);
                    }

                    EditorGUI.indentLevel = indentLevel;
                }
            }
        }
    }
}
