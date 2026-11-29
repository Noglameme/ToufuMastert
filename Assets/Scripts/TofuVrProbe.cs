using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace Tofu
{
    /// <summary>
    /// 运行时探针：进 Play 后第 3 秒、第 8 秒各打一次
    /// XR Rig 链路（XR Rig → XR Origin → Camera Offset → 左右手柄）的 activeSelf / activeInHierarchy，
    /// 以及 XR 子系统、VRInputBridge、Interactor 的手模式判定。
    /// 只为排查「VR 里手柄不生效」，不改任何东西。
    /// </summary>
    public static class TofuVrProbe
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var go = new GameObject("~TofuVrProbe");
            go.hideFlags = HideFlags.DontSave;
            Object.DontDestroyOnLoad(go);
            go.AddComponent<Runner>();
        }

        class Runner : MonoBehaviour
        {
            float t;
            int stage;

            void Update()
            {
                t += Time.unscaledDeltaTime;
                if (stage == 0 && t > 3f) { stage = 1; Dump("t=3s"); }
                else if (stage == 1 && t > 8f) { stage = 2; Dump("t=8s"); }
            }

            void Dump(string when)
            {
                Debug.Log("==== [VR探针] " + when + " ====");

                string[] names = { "XR Rig", "XR Origin (XR Rig)", "Camera Offset",
                                   "Left Controller", "Right Controller", "Main Camera" };
                foreach (var n in names)
                {
                    var go = FindInScene(n);
                    if (go == null) { Debug.Log("[VR探针] " + n + " 找不到"); continue; }
                    Debug.Log("[VR探针] " + n
                        + " activeSelf=" + go.activeSelf
                        + " activeInHierarchy=" + go.activeInHierarchy
                        + " 路径=" + PathOf(go.transform));
                }

                var displays = new List<XRDisplaySubsystem>();
                SubsystemManager.GetSubsystems(displays);
                Debug.Log("[VR探针] XRDisplaySubsystem 数量=" + displays.Count
                          + " 运行中=" + (displays.Count > 0 && displays[0] != null && displays[0].running));
                Debug.Log("[VR探针] XRSettings isDeviceActive=" + XRSettings.isDeviceActive
                          + " loadedDeviceName=" + XRSettings.loadedDeviceName
                          + " enabled=" + XRSettings.enabled);

                Debug.Log("[VR探针] VRInputBridge.I = " + (VRInputBridge.I == null ? "null" : "有"));

                var it = Object.FindObjectOfType<Interactor>();
                if (it != null)
                {
                    Debug.Log("[VR探针] Interactor useHandInVR=" + it.useHandInVR
                              + " HandMode=" + it.HandMode
                              + " vrHandLeft=" + (it.vrHandLeft == null ? "未填" : it.vrHandLeft.name + "/" + it.vrHandLeft.gameObject.activeInHierarchy)
                              + " vrHandRight=" + (it.vrHandRight == null ? "未填" : it.vrHandRight.name + "/" + it.vrHandRight.gameObject.activeInHierarchy));
                }
                Debug.Log("==== [VR探针] 结束 ====");
            }
        }

        static GameObject FindInScene(string name)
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

        static string PathOf(Transform t)
        {
            string s = t.name;
            for (var p = t.parent; p != null; p = p.parent) s = p.name + "/" + s;
            return s;
        }
    }
}
