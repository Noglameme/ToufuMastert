using UnityEngine;

namespace Tofu
{
    /// <summary>
    /// 豆渣一开始不出现：过滤（第 5 步，Index 4）过半了就显出来。
    /// </summary>
    public class OkaraGate : MonoBehaviour
    {
        public int showAtStep = 4;      // 过滤
        public float showAtProgress = 0.5f;

        void Start()
        {
            gameObject.SetActive(false);
        }

        void Update()
        {
            var pm = ProcessManager.I;
            if (pm == null) return;

            bool show = pm.Index > showAtStep ||
                        (pm.Index == showAtStep && pm.Progress >= showAtProgress);

            if (show && !gameObject.activeSelf) gameObject.SetActive(true);
            else if (!show && gameObject.activeSelf && pm.Index < showAtStep) gameObject.SetActive(false);
        }
    }
}
