using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

namespace Tofu
{
    /// <summary>
    /// 手柄震动小工具。
    /// 只给「不经过 XRI 抓取」的动作补震动（拧水龙头 / 挑坏豆 / 倒豆）；
    /// 抓取、松手、手碰物体的震动由 XR Direct Interactor 自带的那套负责，互不干扰。
    /// </summary>
    public static class Haptics
    {
        /// <summary>沿手柄的层级找 XRBaseController（ActionBasedController 就是它）。</summary>
        public static XRBaseController FindController(Transform hand)
        {
            if (hand == null) return null;

            var c = hand.GetComponent<XRBaseController>();
            if (c != null) return c;

            c = hand.GetComponentInParent<XRBaseController>();
            if (c != null) return c;

            return hand.GetComponentInChildren<XRBaseController>(true);
        }

        /// <summary>震一下。amplitude 0~1，duration 秒。返回 false 表示没找到控制器或设备不支持。</summary>
        public static bool Pulse(Transform hand, float amplitude, float duration)
        {
            var c = FindController(hand);
            if (c == null) return false;
            return c.SendHapticImpulse(Mathf.Clamp01(amplitude), Mathf.Max(0f, duration));
        }
    }
}
