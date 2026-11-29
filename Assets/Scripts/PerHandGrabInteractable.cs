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

        Transform Pick(IXRInteractor interactor)
        {
            if (interactor == null) return null;

            // 交互器的根节点名：XR Rig 下的 Left Controller / Right Controller
            string n = interactor.transform.root.name.ToLower();
            return n.Contains("left") ? leftAttach : rightAttach;
        }
    }
}
