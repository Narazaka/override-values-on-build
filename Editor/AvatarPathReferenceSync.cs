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
            var changed = Update(avatarRoot, ov.target, ref ov.targetReference);
            foreach (var overrideValue in ov.overrideValues)
            {
                changed |= Update(avatarRoot, overrideValue.target, ref overrideValue.targetReference);
            }
            if (!changed) return;

            EditorUtility.SetDirty(ov);
            PrefabUtility.RecordPrefabInstancePropertyModifications(ov);
        }

        static bool Update(Transform avatarRoot, Object direct, ref AvatarPathReference reference)
        {
            var latest = AvatarPathReferenceResolver.Create(avatarRoot, direct);
            // 直接参照が使えない間は、対象を探す唯一の手がかりなので記録を残す
            if (!latest.IsRecorded) return false;
            if (reference.path == latest.path && reference.script == latest.script && reference.typeName == latest.typeName && reference.index == latest.index) return false;
            reference = latest;
            return true;
        }
    }
}
