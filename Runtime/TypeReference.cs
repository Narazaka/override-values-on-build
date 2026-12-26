using System;

namespace Narazaka.VRChat.OverrideValuesOnBuild
{
    /// <summary>GameObjectかComponentの型</summary>
    [Serializable]
    public class TypeReference
    {
        /// <summary>MonoBehaviourの場合のMonoScript。クラス名が変わっても型を追跡できる</summary>
        public UnityEngine.Object script;
        /// <summary>完全修飾名（空文字は未記録）</summary>
        public string typeName = "";

        public bool IsRecorded => !string.IsNullOrEmpty(typeName);

        public override string ToString() => IsRecorded ? typeName : "None";
    }
}
