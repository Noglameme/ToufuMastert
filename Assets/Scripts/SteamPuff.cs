using UnityEngine;

namespace Tofu
{
    /// <summary>一团热气：往上飘、变大、变淡，到顶后回到起点。</summary>
    public class SteamPuff : MonoBehaviour
    {
        public float riseSpeed = 0.25f;
        public float growSpeed = 0.12f;
        public float lifeSeconds = 2.5f;
        [Tooltip("起始延迟，错开才连续")]
        public float startDelay = 0f;

        Vector3 basePos;
        Vector3 baseScale;
        Material mat;
        Color baseColor;
        float t;

        void Awake()
        {
            basePos = transform.localPosition;
            baseScale = transform.localScale;
            var r = GetComponent<Renderer>();
            if (r != null)
            {
                mat = r.material;
                baseColor = mat.color;
            }
            t = -startDelay;
        }

        void OnEnable()
        {
            // 每次被打开都从起点重播，否则会接着上次进度
            t = -startDelay;
            if (mat != null)
            {
                Color c = baseColor;
                c.a = 0f;
                mat.color = c;
            }
        }

        void Update()
        {
            float maxT = Mathf.Max(0.01f, lifeSeconds);
            t += Time.deltaTime;
            if (t < 0f) { SetAlpha(0f); return; }
            if (t > maxT) t = 0f;

            float k = t / maxT;

            transform.localPosition = basePos + Vector3.up * (riseSpeed * maxT * k);
            transform.localScale = baseScale * (1f + growSpeed * maxT * k);

            float a = Mathf.Sin(k * Mathf.PI);
            SetAlpha(baseColor.a * a);
        }

        void SetAlpha(float a)
        {
            if (mat == null) return;
            Color c = baseColor;
            c.a = a;
            mat.color = c;
        }
    }
}
