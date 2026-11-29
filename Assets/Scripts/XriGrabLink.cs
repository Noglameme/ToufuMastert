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

        void OnGrab(SelectEnterEventArgs args)
        {
            int s = side;
            if (s < 0)
            {
                var t = args.interactorObject != null ? args.interactorObject.transform : null;
                string n = t != null ? t.root.name.ToLower() : "";
                s = n.Contains("left") ? 0 : 1;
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
