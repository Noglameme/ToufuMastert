using UnityEngine;

namespace Tofu
{
    /// <summary>火苗抖动：随机缩放 + 轻微上下浮动。</summary>
    public class FlameFlicker : MonoBehaviour
    {
        [Tooltip("每秒变几次")]
        public float speed = 12f;
        [Tooltip("缩放抖动幅度")]
        public float scaleJitter = 0.18f;
        [Tooltip("上下浮动幅度（米）")]
        public float bobAmount = 0.01f;

        Vector3 baseScale;
        Vector3 basePos;
        float seed;

        void Awake()
        {
            baseScale = transform.localScale;
            basePos = transform.localPosition;
            seed = Random.value * 100f;
        }

        void Update()
        {
            float t = Time.time * speed + seed;
            float n = Mathf.PerlinNoise(t, 0f) - 0.5f;

            transform.localScale = baseScale * (1f + n * scaleJitter * 2f);

            Vector3 p = basePos;
            p.y += n * bobAmount * 2f;
            transform.localPosition = p;
        }
    }
}
