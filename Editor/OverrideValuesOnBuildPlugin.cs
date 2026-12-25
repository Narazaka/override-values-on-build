using nadena.dev.ndmf;
using UnityEditor;
using UnityEngine;
using Narazaka.VRChat.OverrideValuesOnBuild.Editor.SerializedHandlers;
using System.Linq;
#if HAS_VQT
using VqtBuildTarget = KRT.VRCQuestTools.Models.BuildTarget;
#endif

[assembly: ExportsPlugin(typeof(Narazaka.VRChat.OverrideValuesOnBuild.Editor.OverrideValuesOnBuildPlugin))]

namespace Narazaka.VRChat.OverrideValuesOnBuild.Editor
{

    class OverrideValuesOnBuildPlugin : Plugin<OverrideValuesOnBuildPlugin>
    {
        public override string QualifiedName => "net.narazaka.vrchat.override-values-on-build";

        protected override void Configure()
        {
            InPhase(BuildPhase.Resolving)
                .BeforePlugin("nadena.dev.modular-avatar")
                .BeforePlugin("net.narazaka.vrchat.breast_pb_adjuster")
                .BeforePlugin("net.narazaka.vrchat.animator-layer-filter")
                .BeforePlugin("net.narazaka.vrchat.ma-sync-parameter-sequence-by-id")
                .BeforePlugin("net.narazaka.vrchat.add-material-slots")
                .BeforePlugin("dev.hai-vr.prefabulous.vrc.ReplaceAnimators")
                .BeforePlugin("com.github.kurotu.vrc-quest-tools")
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
                RunComponent(ctx, ov);
                UnityEngine.Object.DestroyImmediate(ov);
            }

        }

        void RunComponent(BuildContext ctx, OverrideValuesOnBuild ov)
        {
            if (!ov.isActiveAndEnabled)
            {
                return;
            }
            if (ov.overrideValues == null || ov.overrideValues.Length == 0)
            {
                return;
            }
#if HAS_VQT
            var isMobile = IsVqtMobileBuild(ctx.AvatarRootObject);
            var vqtGameObjectRemovers = ov.GetComponentsInParent<KRT.VRCQuestTools.Components.PlatformGameObjectRemover>();
            foreach (var vqtGameObjectRemover in vqtGameObjectRemovers)
            {
                if (isMobile ? vqtGameObjectRemover.removeOnAndroid : vqtGameObjectRemover.removeOnPC)
                {
                    return;
                }
            }
            var vqtComponentRemover = ov.GetComponent<KRT.VRCQuestTools.Components.PlatformComponentRemover>();
            if (vqtComponentRemover != null)
            {
                var setting = vqtComponentRemover.componentSettings.FirstOrDefault(s => s.component == ov);
                if (setting != null && (isMobile ? setting.removeOnAndroid : setting.removeOnPC))
                {
                    return;
                }
            }
#endif
            var target = AvatarPathReferenceResolver.Resolve(ctx.AvatarRootTransform, ov.target, ov.targetReference);
            if (!AvatarPathReferenceResolver.IsInAvatar(ctx.AvatarRootTransform, target))
            {
                if (ov.targetReference.IsRecorded)
                {
                    Debug.LogWarning($"[OverrideValuesOnBuild] {ov.name}: skipped because target not found: {ov.targetReference}");
                }
                return;
            }
            var so = new SerializedObject(target);
            so.Update();
            foreach (var overrideValue in ov.overrideValues)
            {
                var property = so.FindProperty(overrideValue.propertyPath);
                if (property == null) continue;
                if (overrideValue.propertyType == (int)SerializedPropertyType.ObjectReference && string.IsNullOrEmpty(overrideValue.value))
                {
                    var value = AvatarPathReferenceResolver.Resolve(ctx.AvatarRootTransform, overrideValue.target, overrideValue.targetReference);
                    if (value == null && overrideValue.targetReference.IsRecorded)
                    {
                        Debug.LogWarning($"[OverrideValuesOnBuild] {ov.name}: skipped {overrideValue.propertyPath} because object not found: {overrideValue.targetReference}");
                        continue;
                    }
                    property.objectReferenceValue = value;
                }
                else
                {
                    SerializedValueAccessor.SetValue(property, SerializedJsonValue.Deserialize((SerializedPropertyType)System.Enum.ToObject(typeof(SerializedPropertyType), overrideValue.propertyType), overrideValue.value));
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

#if HAS_VQT
        static bool IsVqtMobileBuild(GameObject avatarRoot)
        {
            // internalなNdmfSessionState.BuildTargetと同じ値
            var target = (VqtBuildTarget)SessionState.GetInt("KRT.VRCQuestTools.Ndmf.BuildTarget", (int)VqtBuildTarget.Auto);
            if (target == VqtBuildTarget.Auto && avatarRoot.TryGetComponent<KRT.VRCQuestTools.Components.PlatformTargetSettings>(out var settings))
            {
                target = settings.buildTarget;
            }
            return target == VqtBuildTarget.Auto
                ? EditorUserBuildSettings.activeBuildTarget is BuildTarget.Android or BuildTarget.iOS
                : target == VqtBuildTarget.Android;
        }
#endif
    }
}
