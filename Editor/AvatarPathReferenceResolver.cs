using System;
using System.Collections.Generic;
using System.Linq;
using nadena.dev.ndmf.runtime;
using UnityEditor;
using UnityEngine;

namespace Narazaka.VRChat.OverrideValuesOnBuild.Editor
{
    static class AvatarPathReferenceResolver
    {
        /// <summary>
        /// 直接参照が使えればそれを、使えなければ記録されたパスから探した対象を返す。
        /// </summary>
        /// <returns>nullの場合、referenceが記録済みなら対象が見つからないこと、未記録なら元々Noneであることを表す</returns>
        public static UnityEngine.Object Resolve(Transform avatarRoot, UnityEngine.Object direct, AvatarPathReference reference)
        {
            var isDirectUsable = direct != null && (avatarRoot == null || EditorUtility.IsPersistent(direct) || IsInAvatar(avatarRoot, direct));
            return isDirectUsable || !reference.IsRecorded ? direct : Find(avatarRoot, reference);
        }

        public static bool IsInAvatar(Transform avatarRoot, UnityEngine.Object obj)
        {
            var gameObject = GameObjectOf(obj);
            return avatarRoot != null && gameObject != null && gameObject.transform.IsChildOf(avatarRoot);
        }

        /// <summary>
        /// 対象が、それ自身の属するアバターの中でどこにあるかを記録する。
        /// </summary>
        /// <returns>アバター内のGameObjectかComponentでなければ未記録の値</returns>
        public static AvatarPathReference Create(UnityEngine.Object obj)
        {
            var gameObject = GameObjectOf(obj);
            var avatarRoot = gameObject == null ? null : RuntimeUtil.FindAvatarInParents(gameObject.transform);
            if (avatarRoot == null) return new AvatarPathReference();
            var path = RuntimeUtil.RelativePath(avatarRoot.gameObject, gameObject);
            var type = CreateTypeReference(obj);
            return new AvatarPathReference
            {
                path = path,
                script = type.script,
                typeName = type.typeName,
                index = Candidates(avatarRoot, path, obj.GetType()).ToList().IndexOf(obj),
            };
        }

        public static TypeReference CreateTypeReference(UnityEngine.Object obj)
        {
            return new TypeReference
            {
                script = obj is MonoBehaviour behaviour ? MonoScript.FromMonoBehaviour(behaviour) : null,
                typeName = TypeUtil.GetTypeName(obj.GetType()),
            };
        }

        static UnityEngine.Object Find(Transform avatarRoot, AvatarPathReference reference)
        {
            return avatarRoot == null ? null : Candidates(avatarRoot, reference.path, TypeOf(reference)).ElementAtOrDefault(reference.index);
        }

        // pathとtypeが同じものは複数ありうる（同名の兄弟など）。CreateとFindが同じ並びを使うことで、indexから必ず元の対象に戻れる
        static IEnumerable<UnityEngine.Object> Candidates(Transform avatarRoot, string path, Type type)
        {
            var gameObjects = TransformsAt(avatarRoot, path).Select(t => t.gameObject);
            if (type == typeof(GameObject)) return gameObjects;
            if (!typeof(Component).IsAssignableFrom(type)) return Enumerable.Empty<UnityEngine.Object>();
            // GetComponentsは派生型も返す
            return gameObjects.SelectMany(g => g.GetComponents(type)).Where(c => c.GetType() == type);
        }

        // RuntimeUtil.RelativePathがpathになるTransformを全て返す
        static IEnumerable<Transform> TransformsAt(Transform avatarRoot, string path)
        {
            return path == "" ? DescendantsAt(avatarRoot, path).Prepend(avatarRoot) : DescendantsAt(avatarRoot, path);
        }

        static IEnumerable<Transform> DescendantsAt(Transform parent, string path)
        {
            foreach (Transform child in parent)
            {
                if (child.name == path) yield return child;
                if (!path.StartsWith(child.name + "/", StringComparison.Ordinal)) continue;
                foreach (var descendant in DescendantsAt(child, path.Substring(child.name.Length + 1)))
                {
                    yield return descendant;
                }
            }
        }

        public static Type TypeOf(TypeReference reference)
        {
            if (!reference.IsRecorded) return null;
            var script = reference.script as MonoScript;
            return (script != null ? script.GetClass() : null) ?? TypeUtil.GetType(reference.typeName);
        }

        static GameObject GameObjectOf(UnityEngine.Object obj)
        {
            if (obj == null) return null;
            return obj is Component component ? component.gameObject : obj as GameObject;
        }
    }
}
