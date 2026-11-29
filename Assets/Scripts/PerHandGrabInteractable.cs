using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

namespace Tofu
{
    /// <summary>
    /// 让同一个物体"左手抓左边、右手抓右边"：
    /// 覆盖 GetAttachTransform，按抓取它的交互器（左手/右手）返回不同的抓握点。
    /// 用法：把物体上原来的 XRGrabInteractable 换成这个，再把两个空物体填进 Left/Right Attach。
    /// </summary>
    public class PerHandGrabInteractable : XRGrabInteractable
    {
        [Tooltip("左手抓取时贴哪个点；留空则用默认 Attach Transform")]
        public Transform leftAttach;

        [Tooltip("右手抓取时贴哪个点；留空则用默认 Attach Transform")]
        public Transform rightAttach;

        public override Transform GetAttachTransform(IXRInteractor interactor)
        {
            Transform t = Pick(interactor);
            return t != null ? t : base.GetAttachTransform(interactor);
        }

        /// <summary>
        /// 同上：root 永远是 XR Rig，要沿父链找 left / right。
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

        Transform Pick(IXRInteractor interactor)
        {
            if (interactor == null || interactor.transform == null) return null;

            // 交互器所在的控制器：XR Rig → XR Origin → Camera Offset → Left/Right Controller
            return IsLeftHand(interactor.transform) ? leftAttach : rightAttach;
        }
    }
}
