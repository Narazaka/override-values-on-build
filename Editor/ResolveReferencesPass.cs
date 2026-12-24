using nadena.dev.ndmf;
using UnityEngine;

namespace Narazaka.VRChat.OverrideValuesOnBuild.Editor
{
    /// <summary>
    /// 記録されたパスから対象を探し、直接参照に入れておく。
    /// VQTがプラットフォームごとの削除をした後では、記録した順番がずれて別の対象を指すことがあるため、その前に行う。
    /// </summary>
    class ResolveReferencesPass : Pass<ResolveReferencesPass>
    {
        public override string DisplayName => "Resolve References";

        protected override void Execute(BuildContext ctx)
        {
            var avatarRoot = ctx.AvatarRootTransform;
            foreach (var ov in ctx.AvatarRootObject.GetComponentsInChildren<OverrideValuesOnBuild>(true))
            {
                if (!ov.isActiveAndEnabled) continue;
                var target = Resolve(avatarRoot, ov, "Target", ov.target, ov.targetReference);
                // アバター外のコンポーネントを書き換えてはならない
                ov.target = AvatarPathReferenceResolver.IsInAvatar(avatarRoot, target) ? target as Component : null;
                foreach (var overrideValue in ov.overrideValues)
                {
                    overrideValue.target = Resolve(avatarRoot, ov, overrideValue.propertyPath, overrideValue.target, overrideValue.targetReference);
                }
            }
        }

        static Object Resolve(Transform avatarRoot, OverrideValuesOnBuild ov, string name, Object direct, AvatarPathReference reference)
        {
            var resolved = AvatarPathReferenceResolver.Resolve(avatarRoot, direct, reference);
            if (resolved == null && reference.IsRecorded)
            {
                Debug.LogWarning($"[OverrideValuesOnBuild] {ov.name}: skipped {name} because object not found: {reference}");
            }
            return resolved;
        }
    }
}
