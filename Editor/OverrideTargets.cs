using System;
using System.Linq;
using UnityEngine;

namespace Narazaka.VRChat.OverrideValuesOnBuild.Editor
{
    static class OverrideTargets
    {
        public static bool HasLegacyTarget(OverrideValuesOnBuild ov) => ov.target != null || ov.targetReference.IsRecorded;

        /// <returns>指定されている対象（Noneのものは除く）</returns>
        public static OverrideTarget[] Of(OverrideValuesOnBuild ov)
        {
            if (HasLegacyTarget(ov)) return new[] { new OverrideTarget { target = ov.target, targetReference = ov.targetReference } };
            return ov.targets.Where(t => t.target != null || t.targetReference.IsRecorded).ToArray();
        }

        public static TypeReference TypeReferenceOf(OverrideValuesOnBuild ov) => HasLegacyTarget(ov) ? ov.targetReference : ov.targetType;

        /// <returns>上書きするコンポーネントの型。未設定か、プロジェクトに無い型ならnull</returns>
        public static Type TypeOf(OverrideValuesOnBuild ov)
        {
            return ov.target != null ? ov.target.GetType() : AvatarPathReferenceResolver.TypeOf(TypeReferenceOf(ov));
        }

        public static bool IsGameObject(OverrideTarget target)
        {
            return target.target is GameObject || AvatarPathReferenceResolver.TypeOf(target.targetReference) == typeof(GameObject);
        }

        /// <returns>targetが指す全ての型のコンポーネント。avatarRootがある場合、その外のものは決して含まない</returns>
        public static Component[] ComponentsOf(Transform avatarRoot, OverrideTarget target)
        {
            var resolved = AvatarPathReferenceResolver.Resolve(avatarRoot, target.target, target.targetReference);
            if (avatarRoot != null && !AvatarPathReferenceResolver.IsInAvatar(avatarRoot, resolved)) return new Component[0];
            var components = resolved is GameObject gameObject ? gameObject.GetComponentsInChildren<Component>(true) : new[] { resolved as Component };
            return components.Where(c => c != null).ToArray();
        }

        public static string Describe(OverrideTarget target)
        {
            return target.targetReference.IsRecorded ? target.targetReference.ToString() : target.target.ToString();
        }
    }
}
