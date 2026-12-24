using UnityEditor;
using UnityEditor.SceneManagement;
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
            EditorApplication.delayCall += SyncCurrentStage;
            EditorApplication.hierarchyChanged += SyncCurrentStage;
            Undo.undoRedoPerformed += SyncCurrentStage;
            PrefabStage.prefabStageOpened += stage => Sync(stage.FindComponentsOfType<OverrideValuesOnBuild>());
        }

        static void SyncCurrentStage()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Sync(StageUtility.GetCurrentStageHandle().FindComponentsOfType<OverrideValuesOnBuild>());
        }

        static void Sync(OverrideValuesOnBuild[] ovs)
        {
            foreach (var ov in ovs)
            {
                Sync(ov);
            }
        }

        // 直接参照から常に計算し直せる値なので、Undoには記録しない
        public static void Sync(OverrideValuesOnBuild ov)
        {
            var avatarRoot = RuntimeUtil.FindAvatarInParents(ov.transform);
            if (avatarRoot == null) return;

            var changed = Update(avatarRoot, ov.target, ref ov.targetReference);
            foreach (var overrideValue in ov.overrideValues)
            {
                changed |= Update(avatarRoot, overrideValue.target, ref overrideValue.targetReference);
            }
            if (!changed) return;

            EditorUtility.SetDirty(ov);
            PrefabUtility.RecordPrefabInstancePropertyModifications(ov);
        }

        static bool Update(UnityEngine.Transform avatarRoot, UnityEngine.Object direct, ref AvatarPathReference reference)
        {
            if (!AvatarPathReferenceResolver.IsInAvatar(avatarRoot, direct)) return false;
            var latest = AvatarPathReferenceResolver.Create(avatarRoot, direct);
            if (reference.path == latest.path && reference.script == latest.script && reference.typeName == latest.typeName && reference.index == latest.index) return false;
            reference = latest;
            return true;
        }
    }
}
