using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using nadena.dev.ndmf.runtime;

namespace Narazaka.VRChat.OverrideValuesOnBuild.Editor
{
    /// <summary>
    /// 直接参照からAvatarPathReferenceを記録し、オブジェクトの移動や改名に追従させる。
    /// Prefabへの切り出しは事前に検知できないので、編集中は常に最新にしておく必要がある。
    /// </summary>
    static class AvatarPathReferenceSync
    {
        [InitializeOnLoadMethod]
        static void Init()
        {
            EditorApplication.delayCall += SyncAll;
            EditorApplication.hierarchyChanged += SyncAll;
            PrefabStage.prefabStageOpened += _ => SyncAll();
        }

        static void SyncAll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            foreach (var ov in Resources.FindObjectsOfTypeAll<OverrideValuesOnBuild>())
            {
                if (!EditorUtility.IsPersistent(ov)) Sync(ov);
            }
        }

        // ヒエラルキーの変化に合わせるだけなのでUndoには記録しない（変化がUndoされれば再度同期される）
        public static void Sync(OverrideValuesOnBuild ov)
        {
            var avatarRoot = RuntimeUtil.FindAvatarInParents(ov.transform);
            using var serializedObject = new SerializedObject(ov);
            Sync(avatarRoot, serializedObject.FindProperty(nameof(OverrideValuesOnBuild.target)), serializedObject.FindProperty(nameof(OverrideValuesOnBuild.targetReference)));
            var targets = serializedObject.FindProperty(nameof(OverrideValuesOnBuild.targets));
            for (var i = 0; i < targets.arraySize; i++)
            {
                var target = targets.GetArrayElementAtIndex(i);
                Sync(avatarRoot, target.FindPropertyRelative(nameof(OverrideTarget.target)), target.FindPropertyRelative(nameof(OverrideTarget.targetReference)));
            }
            var overrideValues = serializedObject.FindProperty(nameof(OverrideValuesOnBuild.overrideValues));
            for (var i = 0; i < overrideValues.arraySize; i++)
            {
                var overrideValue = overrideValues.GetArrayElementAtIndex(i);
                Sync(avatarRoot, overrideValue.FindPropertyRelative(nameof(OverrideValue.target)), overrideValue.FindPropertyRelative(nameof(OverrideValue.targetReference)));
            }
            serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Sync(Transform avatarRoot, SerializedProperty directProperty, SerializedProperty referenceProperty)
        {
            // 直接参照が使えない間（Prefabに切り出した、別アバターへコピーしたなど）は、対象を探す唯一の手がかりなので記録を残す
            if (!AvatarPathReferenceResolver.IsInAvatar(avatarRoot, directProperty.objectReferenceValue)) return;

            // 記録は直接参照と同じ側（Prefabかインスタンス）だけに持つ。記録だけが上書きになると、Prefab側で参照を変えても古い記録が残る
            if (directProperty.isInstantiatedPrefab && !directProperty.prefabOverride) return;

            var current = (AvatarPathReference)referenceProperty.boxedValue;
            var latest = AvatarPathReferenceResolver.Create(directProperty.objectReferenceValue);
            if (current.path == latest.path && current.script == latest.script && current.typeName == latest.typeName && current.index == latest.index) return;
            referenceProperty.boxedValue = latest;
        }
    }
}
