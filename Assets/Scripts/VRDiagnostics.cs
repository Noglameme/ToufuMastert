using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.XR;

namespace Tofu
{
    /// <summary>
    /// VR 自检：只在运行时打印信息，不改场景、不改逻辑、不加任何物体到 Hierarchy。
    /// 用 [RuntimeInitializeOnLoadMethod] 自动挂一个隐藏的 DontSave 物体，所以不用手动拖到场景里。
    /// </summary>
    public static class VRDiagnostics
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var go = new GameObject("~VRDiagnostics");
            go.hideFlags = HideFlags.DontSave;
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<Reporter>();
        }

        class Reporter : MonoBehaviour
        {
            float timer;
            int tick;
            Vector3 lastHeadPos;
            bool hasLast;

            void Start()
            {
                Debug.Log("================ [VR自检] 开始 ================");
                PrintOnce();
            }

            void Update()
            {
                timer += Time.unscaledDeltaTime;
                if (timer < 2f) return;
                timer = 0f;
                tick++;
                PrintTick();
                if (tick >= 30)   // 跑满 60 秒后不再刷屏
                {
                    Debug.Log("================ [VR自检] 结束（60 秒） ================");
                    Destroy(gameObject);
                }
            }

            void PrintOnce()
            {
                Debug.Log("[VR自检] XR 显示子系统 running = " + IsXRPresent());
                Debug.Log("[VR自检] OpenXR 运行时 = " + RuntimeName());

                var displays = new List<XRDisplaySubsystem>();
                SubsystemManager.GetSubsystems(displays);
                foreach (var d in displays)
                    Debug.Log("[VR自检] XR Display 子系统 running = " + d.running);

                var xrRig = FindByName("XR Rig");
                var player = FindByName("玩家");
                Debug.Log("[VR自检] XR Rig 存在 = " + (xrRig != null) + "，activeInHierarchy = " + (xrRig != null && xrRig.activeInHierarchy));
                Debug.Log("[VR自检] 玩家 存在 = " + (player != null) + "，activeInHierarchy = " + (player != null && player.activeInHierarchy));

                var cams = Resources.FindObjectsOfTypeAll<Camera>()
                                   .Where(c => c != null && c.gameObject.scene.IsValid())
                                   .ToArray();
                Debug.Log("[VR自检] 场景里 Camera 数量 = " + cams.Length);
                foreach (var c in cams)
                {
                    Debug.Log(string.Format("[VR自检]   Camera '{0}' enabled={1} activeInHierarchy={2} tag={3} depth={4} stereo={5}",
                        c.name, c.enabled, c.gameObject.activeInHierarchy, c.tag, c.depth, c.stereoTargetEye));
                }

                var main = Camera.main;
                Debug.Log("[VR自检] Camera.main = " + (main == null ? "null（没有相机带 MainCamera 标签）" : main.name));
                Debug.Log("[VR自检] 正在渲染的相机 = " + (main != null && main.isActiveAndEnabled ? main.name : "无"));
            }

            void ReportSpoon(string when)
            {
                var spoon = GameObject.Find("木勺");
                if (spoon == null)
                {
                    Debug.Log("[VR自检] " + when + " 找不到名为「木勺」的物体");
                    return;
                }
                var tr = spoon.transform;
                Debug.Log("[VR自检] " + when + " 木勺 activeInHierarchy=" + spoon.activeInHierarchy +
                          " activeSelf=" + spoon.activeSelf +
                          " pos=" + tr.position.ToString("F3") +
                          " scale=" + tr.localScale.ToString("F3") +
                          " parent=" + (tr.parent != null ? tr.parent.name : "<根>") +
                          " renderers=" + spoon.GetComponentsInChildren<Renderer>(true).Length);
            }

            void PrintTick()
            {
                if (tick == 1) ReportSpoon("t=2s");
                if (tick == 2) ReportSpoon("t=4s");
                var main = Camera.main;
                string head = "n/a";
                if (main != null)
                {
                    Vector3 p = main.transform.position;
                    if (hasLast)
                    {
                        float d = (p - lastHeadPos).magnitude;
                        head = string.Format("pos=({0:F2},{1:F2},{2:F2}) 两秒位移={3:F3}m", p.x, p.y, p.z, d);
                    }
                    else
                    {
                        head = string.Format("pos=({0:F2},{1:F2},{2:F2})", p.x, p.y, p.z);
                    }
                    lastHeadPos = p;
                    hasLast = true;
                }

                float fps = Time.smoothDeltaTime > 0.0001f ? 1f / Time.smoothDeltaTime : 0f;
                Debug.Log(string.Format("[VR自检] t={0}s  FPS≈{1:F0}  present={2}  相机={3}  {4}",
                    (tick - 1) * 2, fps, IsXRPresent(),
                    main == null ? "null" : main.name, head));
            }
        }

        static bool IsXRPresent()
        {
            var displays = new List<XRDisplaySubsystem>();
            SubsystemManager.GetSubsystems(displays);
            for (int i = 0; i < displays.Count; i++)
                if (displays[i] != null && displays[i].running) return true;
            return false;
        }

        static GameObject FindByName(string name)
        {
            var all = Resources.FindObjectsOfTypeAll<Transform>();
            for (int i = 0; i < all.Length; i++)
            {
                var t = all[i];
                if (t == null || !t.gameObject.scene.IsValid()) continue;
                if (t.name == name) return t.gameObject;
            }
            return null;
        }

        static string RuntimeName()
        {
            try
            {
                // 用反射读 OpenXR 包里的 OpenXRRuntime，避免脚本硬依赖该包导致编译失败
                var t = AppDomain.CurrentDomain.GetAssemblies()
                    .Select(a => a.GetType("UnityEngine.XR.OpenXR.OpenXRRuntime", false))
                    .FirstOrDefault(x => x != null);
                if (t == null) return "(未找到 OpenXRRuntime 类型，可能没装 OpenXR 包)";
                var p = t.GetProperty("name", BindingFlags.Public | BindingFlags.Static);
                if (p == null) return "(OpenXRRuntime.name 属性不存在)";
                return p.GetValue(null) as string ?? "(空)";
            }
            catch (Exception e)
            {
                return "(读取失败: " + e.GetType().Name + ")";
            }
        }
    }
}
