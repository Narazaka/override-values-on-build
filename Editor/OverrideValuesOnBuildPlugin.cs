using nadena.dev.ndmf;
using UnityEditor;
using UnityEngine;
using Narazaka.VRChat.OverrideValuesOnBuild.Editor.SerializedHandlers;

[assembly: ExportsPlugin(typeof(Narazaka.VRChat.OverrideValuesOnBuild.Editor.OverrideValuesOnBuildPlugin))]

namespace Narazaka.VRChat.OverrideValuesOnBuild.Editor
{

    class OverrideValuesOnBuildPlugin : Plugin<OverrideValuesOnBuildPlugin>
    {
        public override string QualifiedName => "net.narazaka.vrchat.override-values-on-build";

        protected override void Configure()
        {
            InPhase(BuildPhase.Resolving)
                .BeforePlugin("com.github.kurotu.vrc-quest-tools")
                .Run(ResolveReferencesPass.Instance);

            InPhase(BuildPhase.Resolving)
                .WaitFor(ResolveReferencesPass.Instance) // AfterPassはNDMFの不具合で前後が逆になる（1.15.4で確認）
                .AfterPlugin("com.github.kurotu.vrc-quest-tools") // Platform GameObject/Component Remover
                .BeforePlugin("nadena.dev.modular-avatar")
                .BeforePlugin("net.narazaka.vrchat.breast_pb_adjuster")
                .BeforePlugin("net.narazaka.vrchat.animator-layer-filter")
                .BeforePlugin("net.narazaka.vrchat.ma-sync-parameter-sequence-by-id")
                .BeforePlugin("net.narazaka.vrchat.add-material-slots")
                .BeforePlugin("dev.hai-vr.prefabulous.vrc.ReplaceAnimators")
                .BeforePlugin("com.anatawa12.avatar-optimizer")
                .BeforePlugin("HhotateA.AvatarModifyTools.MagicalDresserInventorySystem.ModularAvatarExtension.MagicalDresserInventoryModularAvatarProcessor")
                .BeforePlugin("org.kb10uy.zatools")
                .Run(DisplayName, Run);
        }

        void Run(BuildContext ctx)
        {
            var ovs = ctx.AvatarRootObject.GetComponentsInChildren<OverrideValuesOnBuild>(true);
            foreach (var ov in ovs)
            {
                RunComponent(ov);
                UnityEngine.Object.DestroyImmediate(ov);
            }

        }

        void RunComponent(OverrideValuesOnBuild ov)
        {
            if (!ov.isActiveAndEnabled)
            {
                return;
            }
            if (ov.overrideValues == null || ov.overrideValues.Length == 0)
            {
                return;
            }
            if (ov.target == null)
            {
                return;
            }
            var so = new SerializedObject(ov.target);
            so.Update();
            foreach (var overrideValue in ov.overrideValues)
            {
                var property = so.FindProperty(overrideValue.propertyPath);
                if (property == null) continue;
                if (overrideValue.propertyType == (int)SerializedPropertyType.ObjectReference && string.IsNullOrEmpty(overrideValue.value))
                {
                    // 見つからなかったか、VQTに削除された。Noneで潰さず元の値を残す
                    if (overrideValue.target == null && overrideValue.targetReference.IsRecorded) continue;
                    property.objectReferenceValue = overrideValue.target;
                }
                else
                {
                    SerializedValueAccessor.SetValue(property, SerializedJsonValue.Deserialize((SerializedPropertyType)System.Enum.ToObject(typeof(SerializedPropertyType), overrideValue.propertyType), overrideValue.value));
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
