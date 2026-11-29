using UnityEngine;
using UnityEngine.InputSystem;

namespace Tofu
{
    /// <summary>
    /// VR 手柄 → 游戏动作的桥。
    /// 只做三件事：把右手的「侧键 / 扳机」翻译成 Interactor 认识的三个信号
    /// （抓放、做事按下、做事按住）。PC 的鼠标键盘逻辑一行都不用改。
    ///
    /// 挂在 XR Rig 根上即可。两个 Action 建议引用
    /// XRI Default Input Actions 里的 XRI RightHand Interaction / Select 与 Activate，
    /// 这样以后改键位还是在那份 .inputactions 里改，不用碰代码。
    /// </summary>
    public class VRInputBridge : MonoBehaviour
    {
        public static VRInputBridge I;

        [Header("右侧手柄：抓 / 放（建议绑 XRI RightHand Interaction / Select）")]
        [Tooltip("左手侧键：抓 / 放")]
        public InputActionProperty leftGrip;
        [Tooltip("右手侧键：抓 / 放")]
        public InputActionProperty rightGrip;
        [Tooltip("左手 X 键：互动")]
        public InputActionProperty leftAct;
        [Tooltip("右手 A 键：互动")]
        public InputActionProperty rightAct;

        public bool logInput = false;

        // ---- Interactor 只读这三个 ----
        public bool GripLeftDown { get { return leftGrip.action != null && leftGrip.action.WasPressedThisFrame(); } }
        public bool GripRightDown { get { return rightGrip.action != null && rightGrip.action.WasPressedThisFrame(); } }
        public bool ActLeftDown { get { return leftAct.action != null && leftAct.action.WasPressedThisFrame(); } }
        public bool ActRightDown { get { return rightAct.action != null && rightAct.action.WasPressedThisFrame(); } }
        public bool ActLeftHeld { get { return leftAct.action != null && leftAct.action.IsPressed(); } }
        public bool ActRightHeld { get { return rightAct.action != null && rightAct.action.IsPressed(); } }

        void Awake()
        {
            I = this;
            Enable(leftGrip);
            Enable(rightGrip);
            Enable(leftAct);
            Enable(rightAct);
        }

        void OnDestroy()
        {
            if (I == this) I = null;
        }

        static void Enable(InputActionProperty p)
        {
            if (p.action != null && !p.action.enabled) p.action.Enable();
        }

        void Update()
        {
            if (!logInput) return;
            if (GripLeftDown) Debug.Log("[VR] 左手 侧键");
            if (GripRightDown) Debug.Log("[VR] 右手 侧键");
            if (ActLeftDown) Debug.Log("[VR] 左手 X");
            if (ActRightDown) Debug.Log("[VR] 右手 A");
        }
    }
}
