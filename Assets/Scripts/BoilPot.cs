using UnityEngine;

namespace Tofu
{
    /// <summary>锅：点火 → 温度升到 100 → 出现 30 秒等待条 → 走满即完成。</summary>
    public class BoilPot : MonoBehaviour
    {
        [Header("引用")]
        [Tooltip("锅里的豆浆液面（可选，只用来读/写 fill01）")]
        public LiquidContainer liquid;
        [Tooltip("柴火/火苗：点火后显示（可选）")]
        public Transform fire;
        [Tooltip("锅上方的热气（整组），点火并烧热后才显示")]
        public Transform steam;
        [Tooltip("豆浆到这个温度开始冒热气")]
        public float steamStartTemp = 60f;

        [Header("温度")]
        public float startTemp = 20f;
        public float boilTemp = 100f;
        [Tooltip("每秒升多少度：20→100 大约 10 秒")]
        public float heatPerSecond = 8f;

        [Header("等待")]
        [Tooltip("名义等待 30 秒")]
        public float holdSeconds = 30f;
        [Tooltip("条走多快：5 表示 30 秒的条 6 秒走完")]
        public float holdSpeed = 5f;

        public bool Lit { get; private set; }
        public float Temperature { get; private set; }
        public float Hold01 { get; private set; }
        public bool Boiled { get { return Temperature >= boilTemp; } }
        public bool Done { get; private set; }

        /// <summary>交给流程进度用：温度段 0–0.7，等待段 0.7–1.0</summary>
        public float Progress01
        {
            get
            {
                if (Done) return 1f;
                float t = Mathf.InverseLerp(startTemp, boilTemp, Temperature) * 0.7f;
                return t + Hold01 * 0.3f;
            }
        }

        void Awake()
        {
            Temperature = startTemp;
            if (fire != null) fire.gameObject.SetActive(false);
            if (steam != null) steam.gameObject.SetActive(false);
        }

        /// <summary>点火（对着柴火按互动键）</summary>
        public void LightUp()
        {
            if (Lit) return;
            Lit = true;
            if (fire != null) fire.gameObject.SetActive(true);
            Debug.Log("[Tofu] 柴火点着了");
        }

        void Update()
        {
            // 不在第 6 步了：熄火；如果已经回到前面的步骤，把温度也清掉
            var pm = ProcessManager.I;
            if (pm != null && pm.Index != 5)
            {
                if (Lit)
                {
                    Lit = false;
                    if (fire != null) fire.gameObject.SetActive(false);
                    if (steam != null) steam.gameObject.SetActive(false);
                }

                if (pm.Index < 5)
                {
                    Temperature = startTemp;
                    Hold01 = 0f;
                    Done = false;
                }
                return;
            }
            if (!Lit) return;

            if (Temperature < boilTemp)
            {
                Temperature = Mathf.Min(boilTemp, Temperature + heatPerSecond * Time.deltaTime);
            }
            else
            {
                // 到了 100°C 就开始走第二条，不等现实 30 秒
                Hold01 = Mathf.Clamp01(Hold01 + Time.deltaTime * holdSpeed / Mathf.Max(1f, holdSeconds));
                if (Hold01 >= 1f) Done = true;
            }
                    // 热气：点着火并且烧热了才冒
            if (steam != null)
            {
                bool want = Lit && Temperature >= steamStartTemp;
                if (steam.gameObject.activeSelf != want)
                    steam.gameObject.SetActive(want);
            }
        }
    }
}