using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEditor;
using UnityEngine.XR.Interaction.Toolkit;

namespace Tofu.EditorTools
{
    /// <summary>
    /// 诊断：把 VRInputBridge 与 XRI 控制器上所有 InputActionProperty 的实际指向打到 Console。
    /// 只读，不改场景。
    /// </summary>
    public static class TofuInputDump
    {
        [MenuItem("豆腐仙人/工具/输入接线检查")]
        static void Dump()
        {
            var sb = new StringBuilder();
            sb.AppendLine("===== 输入接线检查 =====");

            var rig = Find("XR Rig");
            if (rig != null)
            {
                var br = rig.GetComponent<VRInputBridge>();
                if (br == null) sb.AppendLine("[VRInputBridge] 未找到组件");
                else
                {
                    sb.AppendLine("[VRInputBridge] 找到（XR Rig 根）");
                    DumpProp(sb, "leftGrip ", br.leftGrip);
                    DumpProp(sb, "rightGrip", br.rightGrip);
                    DumpProp(sb, "leftAct  ", br.leftAct);
                    DumpProp(sb, "rightAct ", br.rightAct);
                }
            }
            else sb.AppendLine("[XR Rig] 未找到根物体");

            DumpController(sb, rig, "Left Controller");
            DumpController(sb, rig, "Right Controller");

            var settings = InputSystem.settings;
            if (settings != null)
                sb.AppendLine(string.Format("[InputSettings] pressPoint={0} releaseThreshold={1} asset={2}",
                    settings.defaultButtonPressPoint, settings.buttonReleaseThreshold,
                    settings.name));

            Debug.Log(sb.ToString());
        }

        static void DumpController(StringBuilder sb, GameObject rig, string name)
        {
            if (rig == null) return;
            var t = FindDeep(rig.transform, name);
            if (t == null) { sb.AppendLine("[" + name + "] 未找到"); return; }
            var c = t.GetComponent<ActionBasedController>();
            if (c == null) { sb.AppendLine("[" + name + "] 无 ActionBasedController"); return; }
            sb.AppendLine("[" + name + "] ActionBasedController");
            DumpProp(sb, "  select        ", c.selectAction);
            DumpProp(sb, "  selectValue   ", c.selectActionValue);
            DumpProp(sb, "  activate      ", c.activateAction);
            DumpProp(sb, "  activateValue ", c.activateActionValue);
        }

        static void DumpProp(StringBuilder sb, string label, InputActionProperty p)
        {
            var a = p.action;
            string path = "(null)";
            string enabled = "-";
            string bindings = "-";
            if (a != null)
            {
                var map = a.actionMap;
                var asset = map != null ? map.asset : null;
                path = (asset != null ? asset.name : "(no asset)") + " / " + (map != null ? map.name : "?") + " / " + a.name;
                enabled = a.enabled.ToString();
                var parts = new System.Collections.Generic.List<string>();
                foreach (var b in a.bindings)
                {
                    if (b.isPartOfComposite) continue;
                    var s = b.action != null && b.action != a.name ? "" : "";
                    parts.Add("[" + b.path + (string.IsNullOrEmpty(b.interactions) ? "" : " int=" + b.interactions)
                              + (string.IsNullOrEmpty(b.processors) ? "" : " proc=" + b.processors) + "]");
                }
                bindings = string.Join(" ", parts.ToArray());
            }
            var r = p.reference;
            string refInfo = r == null ? "ref=null" : ("ref=" + r.name + " -> " + (r.action != null ? r.action.name : "null"));
            sb.AppendLine("  " + label + " : " + path + "  enabled=" + enabled + "  " + refInfo);
            if (bindings != "-") sb.AppendLine("      bindings: " + bindings);
        }

        static GameObject Find(string n)
        {
            var go = GameObject.Find(n);
            if (go != null) return go;
            foreach (var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                if (root.name == n) return root;
            return null;
        }

        static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform c in root)
            {
                var r = FindDeep(c, name);
                if (r != null) return r;
            }
            return null;
        }
    }
}
