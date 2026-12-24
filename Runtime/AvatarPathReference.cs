using System;

namespace Narazaka.VRChat.OverrideValuesOnBuild
{
    /// <summary>
    /// アバター内のGameObject/Componentを、直接参照を使わずに指すための情報。
    /// Prefabに切り出して直接参照が失われても、別のアバターで同じ場所にある対象を見つけられる。
    /// </summary>
    [Serializable]
    public class AvatarPathReference
    {
        /// <summary>アバタールートからの相対パス（空文字はアバタールート自身）</summary>
        public string path = "";
        /// <summary>対象がMonoBehaviourの場合のMonoScript。クラス名が変わっても型を追跡できる</summary>
        public UnityEngine.Object script;
        /// <summary>対象の型の完全修飾名（空文字は未記録）</summary>
        public string typeName = "";
        /// <summary>同じパスにある同じ型のものの中での順番（同じGameObjectに複数ある場合と、同名のオブジェクトが並んでいる場合がある）</summary>
        public int index;

        public bool IsRecorded => !string.IsNullOrEmpty(typeName);

        public override string ToString() => $"{(string.IsNullOrEmpty(path) ? "(Avatar Root)" : path)} ({typeName} [{index}])";
    }
}
