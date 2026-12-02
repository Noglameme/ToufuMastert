using System.Collections.Generic;
using UnityEngine;

namespace Tofu
{
    /// <summary>
    /// 挂在道具上的"可交互"组件：声明这个物体叫什么、能不能拿、服务哪几道工序。
    /// Interactor 与 ProcessManager 优先读这个组件；流程找目标找不到服务该步的组件时，才退回按名字找。
    /// </summary>
    public class Interactable : MonoBehaviour
    {
        [Tooltip("显示名，留空则用物体名")]
        public string displayName = "";

        [Tooltip("勾上表示可以拿在手里")]
        public bool canGrab = false;

        [Tooltip("归属的工序序号（0 起）。比如 0=选豆 1=注水 4=过滤 5=煮浆 6=点卤 8=压榨 9=脱模")]
        public int[] steps = new int[0];

        [Tooltip("对着它时显示的提示，留空则用工序自带的提示")]
        public string hint = "";

        static readonly List<Interactable> all = new List<Interactable>();

        public string Name
        {
            get { return string.IsNullOrEmpty(displayName) ? gameObject.name : displayName; }
        }

        public bool ServesStep(int step)
        {
            if (steps == null || steps.Length == 0) return false;
            for (int i = 0; i < steps.Length; i++) if (steps[i] == step) return true;
            return false;
        }

        void OnEnable() { if (!all.Contains(this)) all.Add(this); }
        void OnDisable() { all.Remove(this); }

        /// <summary>找服务这一道工序的物体（同一工序有多个时取第一个）。</summary>
        public static Interactable FindForStep(int step)
        {
            for (int i = 0; i < all.Count; i++)
                if (all[i] != null && all[i].isActiveAndEnabled && all[i].ServesStep(step))
                    return all[i];
            return null;
        }

        public static int Count { get { return all.Count; } }
    }
}
