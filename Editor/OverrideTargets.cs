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

        public static TypeReference TypeReferenceOf(OverrideValuesOnBuild ov)
        {
            if (!HasLegacyTarget(ov)) return ov.targetType;
            if (ov.target != null) return AvatarPathReferenceResolver.CreateTypeReference(ov.target);
            return new TypeReference { script = ov.targetReference.script, typeName = ov.targetReference.typeName };
        }

        /// <returns>上書きするコンポーネントの型。未設定か、プロジェクトに無い型ならnull</returns>
        public static Type TypeOf(OverrideValuesOnBuild ov) => AvatarPathReferenceResolver.TypeOf(TypeReferenceOf(ov));

        /// <returns>avatarRootがある場合、その外のものは決して返さない</returns>
        public static UnityEngine.Object Resolve(Transform avatarRoot, OverrideTarget target)
        {
            var resolved = AvatarPathReferenceResolver.Resolve(avatarRoot, target.target, target.targetReference);
            return avatarRoot == null || AvatarPathReferenceResolver.IsInAvatar(avatarRoot, resolved) ? resolved : null;
        }

        /// <returns>Resolveした対象が指す、全ての型のコンポーネント</returns>
        public static Component[] ComponentsOf(UnityEngine.Object resolved)
        {
            var components = resolved is GameObject gameObject ? gameObject.GetComponentsInChildren<Component>(true) : new[] { resolved as Component };
            return components.Where(c => c != null).ToArray();
        }

        public static string Describe(OverrideTarget target)
        {
            return target.targetReference.IsRecorded ? target.targetReference.ToString() : target.target.ToString();
        }
    }
}
