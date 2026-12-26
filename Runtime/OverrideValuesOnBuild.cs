using System.Runtime.CompilerServices;
using UnityEngine;
using VRC.SDKBase;

[assembly: InternalsVisibleTo("Narazaka.VRChat.OverrideValuesOnBuild.Editor")]

namespace Narazaka.VRChat.OverrideValuesOnBuild
{
    [AddComponentMenu("OverrideValuesOnBuild")]
    public class OverrideValuesOnBuild : MonoBehaviour, IEditorOnly
    {
        /// <summary>0.4.0-beta.0までの保存形式。設定されていればtargetsより優先する</summary>
        [SerializeField] public Component target;
        [SerializeField] public AvatarPathReference targetReference = new AvatarPathReference();
        /// <summary>targetsのうち上書きする型。違う型のものは上書きしない</summary>
        [SerializeField] public TypeReference targetType = new TypeReference();
        [SerializeField] public OverrideTarget[] targets = { new OverrideTarget() };
        [SerializeField] public OverrideValue[] overrideValues = new OverrideValue[0];
    }
}
