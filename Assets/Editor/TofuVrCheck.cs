using UnityEditor;
using UnityEngine;

namespace Tofu.EditorTools
{
    /// <summary>
    /// 排查「VR 里手柄不生效」：打印场景里 XR Rig / 手柄 / 玩家的激活状态与完整父链，
    /// 以及 XR 运行时和 InputSystem 设备。
    /// 菜单：豆腐仙人/工具/检查：XR 激活状态
    /// </summary>
    public static class TofuVrCheck
    {
        [MenuItem("豆腐仙人/工具/检查：XR 激活状态")]
        public static void Run()
        {
            Debug.Log("==== [XR检查] 开始 ====");

            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            foreach (var go in scene.GetRootGameObjects())
                Debug.Log("[XR检查] 根「" + go.name + "」 activeSelf=" + go.activeSelf
                          + "  activeInHierarchy=" + go.activeInHierarchy);

            string[] names = { "XR Rig", "XR Device Simulator", "Left Controller", "Right Controller", "Main Camera", "玩家", "相机" };
            var all = Object.FindObjectsOfType<Transform>(true);
            foreach (var n in names)
            {
                int hit = 0;
                foreach (var t in all)
                {
                    if (t.name != n) continue;
                    hit++;
                    Debug.Log("[XR检查] 「" + n + "#" + hit + "」 路径=" + PathOf(t)
                              + "  activeSelf=" + t.gameObject.activeSelf
                              + "  activeInHierarchy=" + t.gameObject.activeInHierarchy
                              + "  组件=" + Comps(t.gameObject));
                }
                if (hit == 0) Debug.Log("[XR检查] 没找到「" + n + "」");
            }

            Debug.Log("[XR检查] XRSettings isDeviceActive=" + UnityEngine.XR.XRSettings.isDeviceActive
                      + " loadedDeviceName=" + UnityEngine.XR.XRSettings.loadedDeviceName
                      + " enabled=" + UnityEngine.XR.XRSettings.enabled);

            var devices = UnityEngine.InputSystem.InputSystem.devices;
            Debug.Log("[XR检查] InputSystem 设备数=" + devices.Count);
            foreach (var d in devices)
                Debug.Log("[XR检查] 设备 " + d.displayName + " / layout=" + d.layout + " / id=" + d.deviceId);

            Debug.Log("==== [XR检查] 结束 ====");
        }

        static string PathOf(Transform t)
        {
            string s = t.name;
            for (var p = t.parent; p != null; p = p.parent) s = p.name + "/" + s;
            return s;
        }

        static string Comps(GameObject go)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var c in go.GetComponents<Component>())
                sb.Append(c == null ? "null" : c.GetType().Name).Append(',');
            return sb.ToString();
        }
    }
}
