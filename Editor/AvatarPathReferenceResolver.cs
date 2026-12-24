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
        /// 直接参照が使えればそれを、使えなければ記録されたパスから対象を返す。
        /// </summary>
        /// <returns>パスが記録されているのに対象が見つからない場合だけfalse</returns>
        public static bool TryResolve(Transform avatarRoot, UnityEngine.Object direct, AvatarPathReference reference, out UnityEngine.Object resolved)
        {
            var isDirectUsable = direct != null && (avatarRoot == null || EditorUtility.IsPersistent(direct) || IsInAvatar(avatarRoot, direct));
            if (isDirectUsable || !reference.IsRecorded)
            {
                resolved = direct;
                return true;
            }
            resolved = Find(avatarRoot, reference);
            return resolved != null;
        }

        public static bool IsInAvatar(Transform avatarRoot, UnityEngine.Object obj)
        {
            var gameObject = GameObjectOf(obj);
            return gameObject != null && gameObject.transform.IsChildOf(avatarRoot);
        }

        /// <param name="obj">avatarRoot以下のGameObjectまたはComponent</param>
        public static AvatarPathReference Create(Transform avatarRoot, UnityEngine.Object obj)
        {
            var gameObject = GameObjectOf(obj);
            var type = obj.GetType();
            return new AvatarPathReference
            {
                path = RuntimeUtil.RelativePath(avatarRoot.gameObject, gameObject),
                script = obj is MonoBehaviour behaviour ? MonoScript.FromMonoBehaviour(behaviour) : null,
                typeName = TypeUtil.GetTypeName(type),
                index = obj is Component component ? Array.IndexOf(ComponentsOf(gameObject, type), component) : 0,
            };
        }

        static UnityEngine.Object Find(Transform avatarRoot, AvatarPathReference reference)
        {
            if (avatarRoot == null) return null;
            var type = TypeOf(reference);
            if (type == null) return null;
            var transforms = FindTransforms(avatarRoot, reference.path);
            if (type == typeof(GameObject))
            {
                return transforms.Select(t => t.gameObject).FirstOrDefault();
            }
            if (!typeof(Component).IsAssignableFrom(type)) return null;
            return transforms.Select(t => ComponentsOf(t.gameObject, type).ElementAtOrDefault(reference.index)).FirstOrDefault(c => c != null);
        }

        // 同名のオブジェクトが並んでいる場合（ダミーのArmatureなど）に対象を持つ方を選べるよう、Transform.Findと違い一致するもの全てを返す
        static IEnumerable<Transform> FindTransforms(Transform parent, string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                yield return parent;
                yield break;
            }
            foreach (Transform child in parent)
            {
                if (child.name == path)
                {
                    yield return child;
                }
                else if (path.StartsWith(child.name + "/", StringComparison.Ordinal))
                {
                    foreach (var found in FindTransforms(child, path.Substring(child.name.Length + 1)))
                    {
                        yield return found;
                    }
                }
            }
        }

        static Type TypeOf(AvatarPathReference reference)
        {
            var script = reference.script as MonoScript;
            return (script != null ? script.GetClass() : null) ?? TypeUtil.GetType(reference.typeName);
        }

        static Component[] ComponentsOf(GameObject gameObject, Type type)
        {
            // GetComponentsは派生型も返すので、順番がずれないように型を揃える
            return gameObject.GetComponents(type).Where(c => c.GetType() == type).ToArray();
        }

        static GameObject GameObjectOf(UnityEngine.Object obj)
        {
            if (obj == null) return null;
            return obj is Component component ? component.gameObject : obj as GameObject;
        }
    }
}
