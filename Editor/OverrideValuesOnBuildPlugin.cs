using nadena.dev.ndmf;
using UnityEditor;
using UnityEngine;
using Narazaka.VRChat.OverrideValuesOnBuild.Editor.SerializedHandlers;
using System.Collections.Generic;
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
            // コンポーネントの指定で適用した値。GameObjectの指定に必ず勝つように、GameObjectの指定の後で適用し直す
            var appliedByComponent = new List<(Component component, List<OverrideValue> overrideValues)>();
            foreach (var ov in ovs)
            {
                RunComponent(ctx, ov, appliedByComponent);
                UnityEngine.Object.DestroyImmediate(ov);
            }

        }

        void RunComponent(BuildContext ctx, OverrideValuesOnBuild ov, List<(Component component, List<OverrideValue> overrideValues)> appliedByComponent)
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
            var targets = OverrideTargets.Of(ov);
            if (targets.Length == 0)
            {
                return;
            }
            var type = OverrideTargets.TypeOf(ov);
            if (type == null)
            {
                Debug.LogWarning($"[OverrideValuesOnBuild] {ov.name}: skipped because component type is unknown: {OverrideTargets.TypeReferenceOf(ov)}");
                return;
            }
            var overrideValues = ResolveObjects(ctx.AvatarRootTransform, ov);
            foreach (var target in targets)
            {
                var resolved = OverrideTargets.Resolve(ctx.AvatarRootTransform, target);
                var components = OverrideTargets.ComponentsOf(resolved).Where(c => c.GetType() == type).ToArray();
                if (components.Length == 0)
                {
                    Debug.LogWarning($"[OverrideValuesOnBuild] {ov.name}: skipped because no {type.Name} found: {OverrideTargets.Describe(target)}");
                }
                foreach (var component in components)
                {
                    Apply(component, overrideValues);
                    if (resolved is GameObject)
                    {
                        foreach (var applied in appliedByComponent.Where(a => a.component == component))
                        {
                            Apply(component, applied.overrideValues);
                        }
                    }
                    else
                    {
                        appliedByComponent.Add((component, overrideValues));
                    }
                }
            }
        }

        static List<OverrideValue> ResolveObjects(Transform avatarRoot, OverrideValuesOnBuild ov)
        {
            var overrideValues = new List<OverrideValue>();
            foreach (var overrideValue in ov.overrideValues)
            {
                if (IsObjectReference(overrideValue))
                {
                    overrideValue.target = AvatarPathReferenceResolver.Resolve(avatarRoot, overrideValue.target, overrideValue.targetReference);
                    if (overrideValue.target == null && overrideValue.targetReference.IsRecorded)
                    {
                        Debug.LogWarning($"[OverrideValuesOnBuild] {ov.name}: skipped {overrideValue.propertyPath} because object not found: {overrideValue.targetReference}");
                        continue;
                    }
                }
                overrideValues.Add(overrideValue);
            }
            return overrideValues;
        }

        static void Apply(Component component, List<OverrideValue> overrideValues)
        {
            var so = new SerializedObject(component);
            foreach (var overrideValue in overrideValues)
            {
                var property = so.FindProperty(overrideValue.propertyPath);
                if (property == null) continue;
                if (IsObjectReference(overrideValue))
                {
                    property.objectReferenceValue = overrideValue.target;
                }
                else
                {
                    try
                    {
                        SerializedValueAccessor.SetValue(property, SerializedJsonValue.Deserialize((SerializedPropertyType)System.Enum.ToObject(typeof(SerializedPropertyType), overrideValue.propertyType), overrideValue.value));
                    }
                    catch (System.Exception e)
                    {
                        Debug.LogWarning($"[OverrideValuesOnBuild] {component.name}: skipped {overrideValue.propertyPath} because value is invalid: {overrideValue.value} ({e.Message})");
                    }
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static bool IsObjectReference(OverrideValue overrideValue)
        {
            return overrideValue.propertyType == (int)SerializedPropertyType.ObjectReference && string.IsNullOrEmpty(overrideValue.value);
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
