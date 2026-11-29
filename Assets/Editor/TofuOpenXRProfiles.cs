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
                    sb.AppendLine("  " + (f.enabled ? "[✓]" : "[ ]") + " " + n + "  (" + f.name + ")");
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
                if (f.enabled) { Debug.Log("[OpenXR] 已开：" + n); continue; }
                f.enabled = true;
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
