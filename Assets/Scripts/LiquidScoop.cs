using UnityEngine;

namespace Tofu
{
    /// <summary>能舀液体的勺子：记一勺的量，倒出去时清空。</summary>
    public class LiquidScoop : MonoBehaviour
    {
        [Tooltip("一次舀走多少液体（0–1，按容器总容量算）")]
        public float scoopAmount = 0.125f;

        [Tooltip("勺子上那层豆浆模型，舀起时显示")]
        public GameObject milkOnLadle;

        public bool HasMilk { get; private set; }

        void Awake()
        {
            if (milkOnLadle == null) { HasMilk = false; }
            SetVisual(false);
        }

        /// <summary>从容器里舀一勺；容器不够就舀走剩下的</summary>
        public float Scoop(LiquidContainer from)
        {
            if (from == null || HasMilk) return 0f;

            float take = Mathf.Min(scoopAmount, from.fill01);
            if (take <= 0.0001f) return 0f;

            from.fill01 -= take;
            HasMilk = true;
            SetVisual(true);
            return take;
        }

        /// <summary>把勺里的量倒出去，返回倒出的量</summary>
        public float Pour()
        {
            if (!HasMilk) return 0f;
            HasMilk = false;
            SetVisual(false);
            return scoopAmount;
        }

        void SetVisual(bool on)
        {
            if (milkOnLadle != null) milkOnLadle.SetActive(on);
        }
    }
}