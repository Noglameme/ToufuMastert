using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;

namespace Tofu
{
    /// <summary>
    /// 临时诊断：进 Play 后自动挂上，记录手柄按键的真实模拟量 + 设备清单。
    /// 只在数值变化时打日志，不影响玩法。查完就删。
    /// </summary>
    public class TofuInputProbe : MonoBehaviour
    {
        static TofuInputProbe s_Instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (s_Instance != null) return;
            var go = new GameObject("~TofuInputProbe");
            DontDestroyOnLoad(go);
            s_Instance = go.AddComponent<TofuInputProbe>();
        }

        InputAction m_LeftAct, m_RightAct, m_LeftSel, m_RightSel, m_LeftActVal, m_RightActVal;
        float m_t;
        bool m_deviceDumped;
        float m_lastL = -1f, m_lastR = -1f;

        void Start()
        {
            Resolve();
        }

        void Resolve()
        {
            var rig = GameObject.Find("XR Rig");
            if (rig == null) return;
            var br = rig.GetComponent<VRInputBridge>();
            if (br != null)
            {
                m_LeftAct = br.leftAct.action;
                m_RightAct = br.rightAct.action;
                m_LeftSel = br.leftGrip.action;
                m_RightSel = br.rightGrip.action;
            }
            foreach (var c in rig.GetComponentsInChildren<ActionBasedController>(true))
            {
                bool left = c.name.ToLower().Contains("left");
                if (left) { m_LeftActVal = c.activateActionValue.action; }
                else { m_RightActVal = c.activateActionValue.action; }
            }
            Debug.Log("[探针] 启动。bridge=" + (br != null) + " leftAct=" + Name(m_LeftAct) + " rightAct=" + Name(m_RightAct)
                      + " leftActVal=" + Name(m_LeftActVal) + " rightActVal=" + Name(m_RightActVal));
        }

        static string Name(InputAction a)
        {
            return a == null ? "(null)" : a.name + (a.enabled ? "(on)" : "(off)");
        }

        void Update()
        {
            m_t += Time.unscaledDeltaTime;
            if (!m_deviceDumped && m_t > 2f) DumpDevices();
            if (m_LeftAct == null) Resolve();
            if (m_t < 1f) return;

            float lv = ReadVal(m_LeftActVal);
            float rv = ReadVal(m_RightActVal);
            bool lp = Pressed(m_LeftAct), rp = Pressed(m_RightAct);
            bool ls = Pressed(m_LeftSel), rs = Pressed(m_RightSel);

            bool changed = Mathf.Abs(lv - m_lastL) > 0.02f || Mathf.Abs(rv - m_lastR) > 0.02f || lp || rp || ls || rs;
            if (!changed) return;
            m_lastL = lv; m_lastR = rv;
            Debug.Log(string.Format("[探针] 扳机 左={0:F2}{1} 右={2:F2}{3} | 侧键 左按下={4} 右按下={5} | 动作 左={6} 右={7}",
                lv, lp ? " 触发" : "", rv, rp ? " 触发" : "", ls, rs,
                m_LeftAct != null && m_LeftAct.enabled, m_RightAct != null && m_RightAct.enabled));
        }

        static float ReadVal(InputAction a)
        {
            if (a == null) return 0f;
            try { return a.ReadValue<float>(); } catch { return 0f; }
        }

        static bool Pressed(InputAction a)
        {
            return a != null && a.WasPressedThisFrame();
        }

        void DumpDevices()
        {
            m_deviceDumped = true;
            var sbd = new System.Text.StringBuilder();
            sbd.AppendLine("[探针] 设备数=" + InputSystem.devices.Count + "  XR显示子系统=" + UnityEngine.XR.XRSettings.isDeviceActive
                           + "  loaded=" + UnityEngine.XR.XRSettings.loadedDeviceName);
            foreach (var d in InputSystem.devices)
            {
                bool isXr = d is UnityEngine.InputSystem.XR.XRController || d.layout.ToLower().Contains("xr");
                if (!isXr) continue;
                var tp = d.TryGetChildControl<UnityEngine.InputSystem.Controls.ButtonControl>("triggerPressed");
                var ta = d.TryGetChildControl<UnityEngine.InputSystem.Controls.AxisControl>("trigger");
                var gp = d.TryGetChildControl<UnityEngine.InputSystem.Controls.ButtonControl>("gripPressed");
                sbd.AppendLine("  - " + d.displayName + " [" + d.layout + "] enabled=" + d.enabled
                               + " trigger=" + (ta != null) + " triggerPressed=" + (tp != null) + " gripPressed=" + (gp != null));
            }
            Debug.Log(sbd.ToString());
        }
    }
}
