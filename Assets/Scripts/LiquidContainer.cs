using UnityEngine;

namespace Tofu
{
    /// <summary>容器里的液体：0-1 的液位，表现层把液面抬起来、并按液位缩放。</summary>
    public class LiquidContainer : MonoBehaviour
    {
        public Transform surface;
        public float baseY = 0.05f;
        public float topY = 0.50f;
        public string liquidName = "水";

        [Header("液面大小：相对当前 Scale 的倍率")]
        [Tooltip("空的时候液面多大（1 = 和现在摆的一样）")]
        public float sizeEmpty = 0.85f;
        [Tooltip("满的时候液面多大")]
        public float sizeFull = 1.00f;

        [Range(0f, 1f)] public float fill01;

        float shownFill;
        float ripple;
        Vector3 baseScale;
        Renderer sr;
        Material mat;
        Color baseColor;
        float baseAlpha;

        void Start()
        {
            shownFill = fill01;

            if (surface != null)
            {
                baseScale = surface.localScale;

                sr = surface.GetComponent<Renderer>();
                if (sr != null)
                {
                    mat = sr.material;
                    baseColor = mat.color;
                    if (mat.HasProperty("_BaseColor")) baseColor = mat.GetColor("_BaseColor");
                    baseAlpha = baseColor.a;
                }
            }
            Apply(true);
        }

        public void Add(float amount)
        {
            if (amount <= 0f) return;
            fill01 = Mathf.Clamp01(fill01 + amount);
            ripple = Mathf.Min(0.012f, ripple + amount * 0.08f);
        }

        public bool Remove(float amount)
        {
            if (fill01 <= 0.02f) return false;
            fill01 = Mathf.Clamp01(fill01 - amount);
            return true;
        }

        public bool HasLiquid { get { return fill01 > 0.02f; } }

        void Update()
        {
            shownFill = Mathf.MoveTowards(shownFill, fill01, Time.deltaTime * 0.9f);
            ripple = Mathf.MoveTowards(ripple, 0f, Time.deltaTime * 0.05f);
            Apply(false);
        }

        void Apply(bool force)
        {
            if (surface == null) return;

            float bob = force ? 0f : Mathf.Sin(Time.time * 7f) * ripple;

            // 高度
            Vector3 p = surface.localPosition;
            p.y = Mathf.Lerp(baseY, topY, shownFill) + bob;
            surface.localPosition = p;

            // 大小：空 → 满，按 fill01 插值
            float size = Mathf.Lerp(sizeEmpty, sizeFull, shownFill);
            surface.localScale = new Vector3(baseScale.x * size, baseScale.y, baseScale.z * size);

            // 淡入淡出
            if (mat != null)
            {
                float a = Mathf.Lerp(0f, baseAlpha, Mathf.Clamp01(shownFill / 0.06f));
                Color c = new Color(baseColor.r, baseColor.g, baseColor.b, a);
                mat.color = c;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            }

            bool show = shownFill > 0.005f;
            if (surface.gameObject.activeSelf != show) surface.gameObject.SetActive(show);
        }
    }
}