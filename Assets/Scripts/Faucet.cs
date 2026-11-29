using UnityEngine;

namespace Tofu
{
    /// <summary>水龙头：拧开就往下方最近的容器里灌水。</summary>
    public class Faucet : MonoBehaviour
    {
        [Tooltip("出水口（水流从这点往下）")]
        public Transform spout;
        [Tooltip("水流模型：长度你已经设好的那根")]
        public Transform stream;
        [Tooltip("每秒灌进容器的比例，0.35 大约 3 秒灌满")]
        public float rate = 0.35f;
        [Tooltip("桶口离出水口多远之内算接住了（米）")]
        public float reachRadius = 0.45f;
        [Tooltip("水柱长满/缩回要几秒")]
        public float streamTime = 0.25f;

        public bool running;

        Vector3 fullScale;
        Vector3 basePos;
        float halfLen;
        float topY;         // 满长时顶端
        float bottomY;      // 满长时底端
        float lastS;        // 上一帧长度，判断在变长还是变短

        void Start()
        {
            if (stream == null) return;

            fullScale = stream.localScale;
            basePos = stream.localPosition;

            float meshH = 2f;
            var mf = stream.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null) meshH = mf.sharedMesh.bounds.size.y;

            halfLen = meshH * fullScale.y * 0.5f;
            topY = basePos.y + halfLen;
            bottomY = topY - halfLen * 2f;

            lastS = 1f;        // 让第一次调用按“变短”处理
            SetLen(0f);
        }

        void Update()
        {
            if (stream != null)
            {
                float cur = fullScale.y > 0.0001f ? stream.localScale.y / fullScale.y : 0f;
                float target = running ? 1f : 0f;

                float s = Mathf.MoveTowards(cur, target,
                                            Time.deltaTime / Mathf.Max(0.02f, streamTime));
                SetLen(s);

                bool show = s > 0.001f;
                if (stream.gameObject.activeSelf != show) stream.gameObject.SetActive(show);
            }

            if (!running) return;

            var c = FindUnder();
            if (c != null) c.Add(rate * Time.deltaTime);
        }

        // s = 0（没有）… 1（满长）
        // 变长：顶端固定，往下长；变短：底端固定，上端往下压
        void SetLen(float s)
        {
            if (stream == null) return;

            s = Mathf.Clamp01(s);
            bool growing = s >= lastS;
            lastS = s;

            stream.localScale = new Vector3(fullScale.x, fullScale.y * s, fullScale.z);

            float y = growing
                ? topY - halfLen * s        // 打开
                : bottomY + halfLen * s;    // 关闭

            stream.localPosition = new Vector3(basePos.x, y, basePos.z);
        }

        LiquidContainer FindUnder()
        {
            if (spout == null) return null;

            LiquidContainer best = null;
            float bestDist = float.MaxValue;
            var all = FindObjectsOfType<LiquidContainer>();
            foreach (var c in all)
            {
                Vector3 d = c.transform.position - spout.position;
                float horizontal = new Vector2(d.x, d.z).magnitude;
                if (horizontal > reachRadius || d.y > 0.25f) continue;
                if (horizontal < bestDist) { bestDist = horizontal; best = c; }
            }
            return best;
        }

        public void Toggle()
        {
            running = !running;
            Debug.Log("[Tofu] 水龙头" + (running ? "打开" : "关上"));
        }
    }
}