using System;

namespace Narazaka.VRChat.OverrideValuesOnBuild
{
    [Serializable]
    public class OverrideTarget
    {
        /// <summary>Componentならそれ自身、GameObjectならその下にあるtargetTypeのコンポーネント全てを指す</summary>
        public UnityEngine.Object target;
        public AvatarPathReference targetReference = new AvatarPathReference();
    }
}
