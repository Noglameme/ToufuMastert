using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;

namespace Tofu.EditorTools
{
    /// <summary>
    /// OpenXR 手柄 profile 检查 / 一键补开。
    /// 「VR 里侧键、扳机全都没反应」最常见的原因就是运行时的头显手柄
    /// 在 Standalone 的 OpenXR 设置里没有勾选对应的 Interaction Profile。
    /// 菜单：豆腐仙人/工具/OpenXR：列出手柄 profile
    ///       豆腐仙人/工具/OpenXR：补开常用手柄 profile
    /// </summary>
    public static class TofuOpenXRProfiles
    {
        [MenuItem("豆腐仙人/工具/OpenXR：列出手柄 profile")]
        public static void List()
        {
            var sb = new StringBuilder();
            foreach (var g in new[] { BuildTargetGroup.Standalone, BuildTargetGroup.Android })
            {
                var s = OpenXRSettings.GetSettingsForBuildTargetGroup(g);
                sb.AppendLine("==== " + g + (s == null ? "（没有设置）" : "") + " ====");
                if (s == null) continue;
                foreach (var f in s.GetFeatures<OpenXRFeature>())
                {
                    if (f == null) continue;
                    string n = f.GetType().Name;
                    if (n.IndexOf("Controller", System.StringComparison.OrdinalIgnoreCase) < 0
                        && n.IndexOf("Profile", System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                    // f.enabled 在 OpenXR loader 还活着时会恒为 false（源码 OpenXRFeature.cs:54
                    // get => m_enabled && (OpenXRLoaderBase.Instance == null || !failedInitialization)）
                    // 所以这里同时读序列化字段 m_enabled，那才是真正存进资产、决定构建的值。
                    var so = new SerializedObject(f);
                    var p = so.FindProperty("m_enabled");
                    bool raw = p != null && p.boolValue;
                    sb.AppendLine("  " + (raw ? "[✓]" : "[ ]") + " " + n
                                  + "  存档=" + raw + " 运行时=" + f.enabled + "  (" + f.name + ")");
                }
            }
            Debug.Log("[OpenXR] 手柄 profile 清单\n" + sb);
        }

        [MenuItem("豆腐仙人/工具/OpenXR：补开常用手柄 profile")]
        public static void EnableCommon()
        {
            // 这些 profile 覆盖 SteamVR（Vive / Index / 通用）、Oculus / Meta Quest、WMR
            string[] want =
            {
                "OculusTouchControllerProfile",
                "MetaQuestTouchPlusControllerProfile",
                "MetaQuestTouchProControllerProfile",
                "ValveIndexControllerProfile",
                "HTCViveControllerProfile",
                "KHRSimpleControllerProfile",
                "MicrosoftMotionControllerProfile",
                "PICO4ControllerProfile",
                "PICONeo3ControllerProfile",
                "EyeGazeInteraction",
            };

            int changed = 0;
            var s = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Standalone);
            if (s == null) { Debug.LogError("[OpenXR] 找不到 Standalone 的 OpenXR 设置"); return; }

            foreach (var f in s.GetFeatures<OpenXRFeature>())
            {
                if (f == null) continue;
                string n = f.GetType().Name;
                if (n == "EyeGazeInteraction") continue;   // 眼动不是手柄，跳过
                if (System.Array.IndexOf(want, n) < 0) continue;
                // 直接写序列化字段 m_enabled：f.enabled 的 setter 在 OpenXR loader 还活着时会被拦下
                var so = new SerializedObject(f);
                var p = so.FindProperty("m_enabled");
                if (p == null) { Debug.LogWarning("[OpenXR] 找不到 m_enabled 字段：" + n); continue; }
                if (p.boolValue) { Debug.Log("[OpenXR] 已开：" + n); continue; }
                p.boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(f);
                Debug.Log("[OpenXR] 补开：" + n);
                changed++;
            }

            EditorUtility.SetDirty(s);
            AssetDatabase.SaveAssets();
            Debug.Log("[OpenXR] 本次补开 " + changed + " 个 profile。改动已写入 Assets/XR/Settings/OpenXR Package Settings.asset");
        }
    }
}
