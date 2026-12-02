using UnityEngine;

namespace Tofu
{
    /// <summary>
    /// 一颗坏豆：看着它按互动键（PC 左键 / VR 扳机）就被挑掉，同时推进"选豆"这道工序。
    /// </summary>
    public class BadBean : MonoBehaviour
    {
        public float weight = 1f / 11f;   // 挑掉这一颗占这一步的比例

        void Start()
        {
            // 场景里存的旧值不可信，按实际颗数现算；多加 1 是给"倒豆入桶"留的那一格
            var all = FindObjectsOfType<BadBean>();
            if (all.Length > 0) weight = 1f / (all.Length + 1);
        }

        public void Pick()
        {
            var pm = ProcessManager.I;
            if (pm != null && pm.Index == 0)
            {
                pm.AddFixed(weight);
            }
            Destroy(gameObject);
        }
    }
}