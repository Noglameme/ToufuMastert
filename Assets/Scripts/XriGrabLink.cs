using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

namespace Tofu
{
    /// <summary>
    /// 把 XRI 的抓取事件翻译成我们自己的 heldLeft / heldRight。
    /// 挂在"可拿物体"上，和 Holdable、XRGrabInteractable 同一个物体。
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class XriGrabLink : MonoBehaviour
    {
        [Tooltip("-1 = 自动按控制器名字判断左右；0 = 强制左手；1 = 强制右手")]
        public int side = -1;

        XRGrabInteractable grab;
        Holdable hold;
        Interactor interactor;

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            hold = GetComponent<Holdable>();
            grab.selectEntered.AddListener(OnGrab);
            grab.selectExited.AddListener(OnRelease);
        }

        void OnDisable()
        {
            grab.selectEntered.RemoveListener(OnGrab);
            grab.selectExited.RemoveListener(OnRelease);
        }

        Interactor FindInteractor()
        {
            if (interactor == null) interactor = FindObjectOfType<Interactor>();
            return interactor;
        }

        /// <summary>
        /// 判断是左手还是右手。
        /// 注意：不能看 transform.root —— 交互器在 XR Rig 下面，root 永远是 "XR Rig"，
        /// 那样会一律判成右手。必须沿父链往上找名字里带 left / right 的那一级：
        /// XR Rig → XR Origin (XR Rig) → Camera Offset → Left Controller → Left Direct Interactor
        /// </summary>
        static bool IsLeftHand(Transform t)
        {
            for (Transform p = t; p != null; p = p.parent)
            {
                string n = p.name.ToLower();
                if (n.Contains("left")) return true;
                if (n.Contains("right")) return false;
            }
            return false;
        }

        void OnGrab(SelectEnterEventArgs args)
        {
            int s = side;
            if (s < 0)
            {
                var t = args.interactorObject != null ? args.interactorObject.transform : null;
                s = (t != null && IsLeftHand(t)) ? 0 : 1;
            }

            if (hold != null) hold.MarkHeld();

            var it = FindInteractor();
            if (it != null) it.SetHeld(s, hold);
        }

        void OnRelease(SelectExitEventArgs args)
        {
            var it = FindInteractor();
            if (it != null)
            {
                if (hold != null && it.GetHeld(0) == hold) it.SetHeld(0, null);
                if (hold != null && it.GetHeld(1) == hold) it.SetHeld(1, null);
            }
            if (hold != null) hold.MarkReleased();
        }
    }
}
