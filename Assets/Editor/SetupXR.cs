using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Management;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using Unity.XR.CoreUtils;
using UnityEngine.SpatialTracking;

namespace Tofu.EditorTools
{
    /// <summary>VR 第一步：开 OpenXR 加载器、在场景里加 XR Origin、PC/VR 一键切换。</summary>
    public static class SetupXR
    {
        const string SettingsDir = "Assets/XR";
        const string SettingsPath = "Assets/XR/XRGeneralSettingsPerBuildTarget.asset";
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string OpenXRLoader = "UnityEngine.XR.OpenXR.OpenXRLoader";


        static GameObject FindIncludingInactive(string name)
        {
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (root.name == name) return root;
                var all = root.GetComponentsInChildren<Transform>(true);
                foreach (var t in all)
                    if (t.name == name) return t.gameObject;
            }
            return null;
        }

        [MenuItem("豆腐仙人/XR：1 启用 OpenXR 加载器")]
        public static void EnableOpenXR()
        {
            var perTarget = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(SettingsPath);
            if (perTarget == null)
            {
                if (!AssetDatabase.IsValidFolder(SettingsDir))
                    AssetDatabase.CreateFolder("Assets", "XR");
                perTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(perTarget, SettingsPath);
            }

            foreach (var group in new[] { BuildTargetGroup.Standalone, BuildTargetGroup.Android })
            {
                var settings = perTarget.SettingsForBuildTarget(group);
                if (settings == null)
                {
                    settings = ScriptableObject.CreateInstance<XRGeneralSettings>();
                    settings.name = group + " Settings";
                    AssetDatabase.AddObjectToAsset(settings, perTarget);
                    perTarget.SetSettingsForBuildTarget(group, settings);
                }
                if (settings.Manager == null)
                {
                    settings.Manager = ScriptableObject.CreateInstance<XRManagerSettings>();
                    settings.Manager.name = group + " Manager";
                    AssetDatabase.AddObjectToAsset(settings.Manager, perTarget);
                    settings.AssignedSettings = settings.Manager;
                }
                bool ok = XRPackageMetadataStore.AssignLoader(settings.Manager, OpenXRLoader, group);
                Debug.Log("[Tofu] " + group + " 绑定 OpenXR 加载器：" + ok);
            }

            EditorUtility.SetDirty(perTarget);
            AssetDatabase.SaveAssets();
            Debug.Log("[Tofu] OpenXR 加载器已启用（Standalone + Android）");
        }

        [MenuItem("豆腐仙人/XR：2 场景加 XR Origin")]
        public static void AddXROrigin()
        {
            EditorSceneManager.SaveOpenScenes();          // 先把你当前场景的改动落盘，别丢
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var old = FindIncludingInactive("XR Origin");
            if (old != null) Object.DestroyImmediate(old);

            var originGo = new GameObject("XR Origin");
            var origin = originGo.AddComponent<XROrigin>();

            var offsetGo = new GameObject("Camera Offset");
            offsetGo.transform.SetParent(originGo.transform, false);

            var camGo = new GameObject("XR Camera");
            camGo.transform.SetParent(offsetGo.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 70f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 100f;
            camGo.tag = "Untagged";
            camGo.AddComponent<AudioListener>();

            var tpd = camGo.AddComponent<TrackedPoseDriver>();
            // deviceType / poseSource 是只读属性，只能通过序列化字段改；默认就是「通用 XR 设备 + 头心」
            var so = new SerializedObject(tpd);
            var tt = so.FindProperty("m_TrackingType");
            if (tt != null) tt.enumValueIndex = 1;      // 0=旋转 1=旋转+位移
            so.ApplyModifiedProperties();

            origin.CameraFloorOffsetObject = offsetGo;
            origin.Camera = cam;

            originGo.SetActive(false);   // 默认还是 PC 模式
            EditorUtility.SetDirty(originGo);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Tofu] XR Origin 已加入场景并保存（默认关闭，PC 玩家保持启用）");
        }

        [MenuItem("豆腐仙人/XR：3 切换 PC 与 VR")]
        public static void ToggleMode()
        {
            var xr = FindIncludingInactive("XR Rig");
            if (xr == null) xr = FindIncludingInactive("XR Origin");
            SetMode(xr == null || !xr.activeSelf);
        }

        [MenuItem("豆腐仙人/XR：切到 VR 模式")]
        public static void EnterVR() { SetMode(true); }

        [MenuItem("豆腐仙人/XR：切到 PC 模式")]
        public static void EnterPC() { SetMode(false); }

        static void SetMode(bool toVR)
        {
            var player = FindIncludingInactive("玩家");
            var xr = FindIncludingInactive("XR Rig");
            if (xr == null) xr = FindIncludingInactive("XR Origin");
            if (xr == null) { Debug.LogWarning("[Tofu] 场景里没有 XR Rig / XR Origin，先执行 XR：2 或 XR：5"); return; }

            // 玩家 永远保持激活：Interactor / ProcessManager 都挂在它上面。
            // 切到 VR 时只关掉它自己的相机和键鼠控制器。
            if (player != null) player.SetActive(true);

            var fps = player != null ? player.GetComponent<FpsController>() : null;
            var pcCam = player != null ? player.GetComponentInChildren<Camera>(true) : null;
            var pcCamGo = pcCam != null ? pcCam.gameObject : null;
            var pcListener = pcCamGo != null ? pcCamGo.GetComponent<AudioListener>() : null;

            if (pcCamGo != null) pcCamGo.SetActive(!toVR);
            if (fps != null) fps.enabled = !toVR;

            xr.SetActive(toVR);

            // Camera.main 只能有一个
            var xrCam = xr.GetComponentInChildren<Camera>(true);
            if (pcCam != null) pcCam.tag = toVR ? "Untagged" : "MainCamera";
            if (xrCam != null) xrCam.tag = toVR ? "MainCamera" : "Untagged";

            if (pcListener != null) pcListener.enabled = !toVR;
            var xrListener = xrCam != null ? xrCam.GetComponent<AudioListener>() : null;
            if (xrListener != null) xrListener.enabled = toVR;

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log("[Tofu] 已切到 " + (toVR ? "VR：XR Rig 启用，玩家 只跑逻辑（相机/键鼠已关）" : "PC：玩家相机与键鼠恢复"));
        }
    }
}
