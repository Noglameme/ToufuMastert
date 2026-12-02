using UnityEngine;
using UnityEngine.InputSystem;

namespace Tofu
{
    /// <summary>
    /// VR 手柄 → 游戏动作的桥。
    /// 把左右手的「侧键 / 扳机」各自翻译成 Interactor 认识的信号
    /// （抓放按下、做事按下、做事按住）。PC 的鼠标键盘逻辑一行都不用改。
    ///
    /// 挂在 XR Rig 根上即可。四个 Action 分别引用
    /// XRI Default Input Actions 里的 XRI LeftHand / RightHand Interaction 的 Select 与 Activate，
    /// 这样以后改键位还是在那份 .inputactions 里改，不用碰代码。
    /// </summary>
    public class VRInputBridge : MonoBehaviour
    {
        public static VRInputBridge I;

        [Header("左右手柄：侧键 = 抓 / 放，扳机 = 互动")]
        [Tooltip("左手侧键：抓 / 放")]
        public InputActionProperty leftGrip;
        [Tooltip("右手侧键：抓 / 放")]
        public InputActionProperty rightGrip;
        [Tooltip("左手扳机：互动")]
        public InputActionProperty leftAct;
        [Tooltip("右手扳机：互动")]
        public InputActionProperty rightAct;

        public bool logInput = false;

        // ---- Interactor 读这些（左右手各一组）----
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
            if (ActLeftDown) Debug.Log("[VR] 左手 扳机");
            if (ActRightDown) Debug.Log("[VR] 右手 扳机");
        }
    }
}
