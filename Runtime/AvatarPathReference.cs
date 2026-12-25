using System;

namespace Narazaka.VRChat.OverrideValuesOnBuild
{
    /// <summary>
    /// アバター内のGameObject/Componentを、直接参照を使わずに指すための情報。
    /// Prefabに切り出して直接参照が失われても、別のアバターで同じ場所にある対象を見つけられる。
    /// </summary>
    [Serializable]
    public class AvatarPathReference : TypeReference
    {
        /// <summary>アバタールートからの相対パス（空文字はアバタールート自身）</summary>
        public string path = "";
        /// <summary>同じパスにある同じ型のものの中での順番（同じGameObjectに複数ある場合と、同名のオブジェクトが並んでいる場合がある）</summary>
        public int index;

        public override string ToString() => $"{(string.IsNullOrEmpty(path) ? "(Avatar Root)" : path)} ({typeName} [{index}])";
    }
}
