using UnityEngine;

namespace Tofu
{
    /// <summary>簸箕过滤站：接豆浆 → 漏进铁锅 → 豆渣逐勺变大。</summary>
    public class FilterStation : MonoBehaviour
    {
        [Header("就位判定")]
        [Tooltip("铁锅的位置（架子要架在它上方）")]
        public Transform potAnchor;
        [Tooltip("架子在铁锅上方的允许水平误差（米）")]
        public float placeRadius = 0.45f;
        [Tooltip("架子物体：用来判断是否已架在锅上")]
        public Transform rack;
        [Tooltip("簸箕B 要落在架子上的哪个位置")]
        public Transform basketSlot;
        [Tooltip("簸箕离槽位多远算架好了（米）")]
        public float basketRadius = 0.40f;
        [Header("架子吸附")]
        [Tooltip("关掉就完全不吸附，松手纯物理落下")]
        public bool rackSnapEnabled = true;
        [Tooltip("架子底面中心要落在哪：铁锅原点 + 这个偏移（米）")]
        public Vector3 rackSnapOffset = new Vector3(0f, 0.30f, 0f);
        [Tooltip("松手时离锅多近才吸（按可见几何算，米）")]
        public float rackSnapRadius = 0.80f;
        [Tooltip("按可见几何的底面吸附（推荐）。取消勾选则按架子的原点吸附")]
        public bool rackSnapUseBounds = true;

        [Header("液体")]
        [Tooltip("簸箕B 自己的豆浆液面")]
        public LiquidContainer basket;
        [Tooltip("铁锅的豆浆液面")]
        public LiquidContainer pot;
        [Tooltip("簸箕里永远留底的量（0–1）")]
        public float basketResidual = 0.12f;
        [Tooltip("每秒从簸箕漏进锅里的比例")]
        public float drainSpeed = 0.35f;
        [Tooltip("豆渣铺满时，漏速还剩多少（1 = 完全不衰减，0.25 = 只剩四分之一）")]
        [Range(0.05f, 1f)] public float clogMin = 0.25f;

        [Header("豆浆柱")]
        [Tooltip("簸箕下面那根柱，往下长")]
        public Transform stream;
        [Tooltip("长满/缩回要几秒")]
        public float streamTime = 0.3f;
        
        [Tooltip("豆渣铺满时，豆浆柱还剩多粗（1 = 不变细，0.6 = 六成粗）")]
        [Range(0.2f, 1f)] public float streamThin = 0.6f;
        [Header("豆渣（每一勺一个槽位）")]
        [Tooltip("按顺序填：第 1 勺显示哪个、第 2 勺显示哪个……做几勺就填几项")]
        public GameObject[] okaraPerScoop = new GameObject[8];
        [Tooltip("一共舀几勺算舀完")]
        public int scoopsToEmpty = 8;
        [Tooltip("第 5 步之前把豆浆液面、豆浆柱都藏起来（合并簸箕时需要）")]
        public bool hideBeforeFilter = true;

        void LateUpdate()
        {
            if (!rackSnapEnabled) return;
            if (rack == null || potAnchor == null) return;

            var h = rack.GetComponent<Holdable>();
            if (h != null && h.IsHeld) { rackSnapped = false; return; }   // 拿在手上不吸
            if (rackSnapped) return;                                      // 已经放好

            if (rackBody == null) rackBody = rack.GetComponent<Rigidbody>();

            Bounds b = BoundsOf(rack);
            Vector3 anchor = rackSnapUseBounds ? b.center : rack.position;

            // 水平距离判定
            Vector3 flatA = new Vector3(anchor.x, 0f, anchor.z);
            Vector3 flatP = new Vector3(potAnchor.position.x, 0f, potAnchor.position.z);
            if ((flatA - flatP).magnitude > rackSnapRadius) return;

            // 目标：底面中心 = 锅原点 + 偏移
            Vector3 target = potAnchor.position + rackSnapOffset;
            Vector3 delta = target - anchor;
            if (rackSnapUseBounds) delta.y -= b.extents.y;

            if (rackBody != null)
            {
                rackBody.velocity = Vector3.zero;
                rackBody.angularVelocity = Vector3.zero;
                rackBody.isKinematic = true;
            }

            rack.position += delta;
            rackSnapped = true;
        }

        public int Scoops { get; private set; }

        /// <summary>第 5 步的完成度（0–1）</summary>
        public float Progress
        {
            get { return Mathf.Clamp01((float)Scoops / Mathf.Max(1, scoopsToEmpty)); }
        }

        Bounds BoundsOf(Transform t)
        {
            var rs = t.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(t.position, Vector3.one * 0.3f);

            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        /// <summary>架子架在铁锅上方了吗（按可见几何中心算）</summary>
        public bool RackOk
        {
            get
            {
                if (rack == null || potAnchor == null) return false;

                Bounds b = BoundsOf(rack);
                Vector3 d = new Vector3(b.center.x - potAnchor.position.x, 0f,
                                        b.center.z - potAnchor.position.z);
                return d.magnitude <= placeRadius;
            }
        }

        /// <summary>簸箕架到架子上了吗（按可见几何中心算）</summary>
        public bool BasketOk
        {
            get
            {
                if (basket == null) return false;
                if (basketSlot == null) return true;
                Bounds b = BoundsOf(basket.transform);
                Vector3 d = new Vector3(b.center.x - basketSlot.position.x, 0f,
                                        b.center.z - basketSlot.position.z);
                return d.magnitude <= basketRadius;
            }
        }

        public bool CanReceive { get { return RackOk && BasketOk; } }

        // 豆浆柱尺寸缓存
        Vector3 streamFullScale;
        Vector3 streamBasePos;
        float streamHalfLen, streamTopY, streamLastS;
        float lastCake;         // 0 = 干净，1 = 豆渣铺满
        bool streamInited;
        bool rackSnapped;
        Rigidbody rackBody;

        void Start()
        {
            for (int i = 0; i < okaraPerScoop.Length; i++)
                if (okaraPerScoop[i] != null) okaraPerScoop[i].SetActive(false);

            InitStream();
            SetStreamLen(0f);
        }

        void Update()
        {
            if (hideBeforeFilter)
            {
                var pm = ProcessManager.I;
                bool showMilk = pm == null || pm.Index >= 4;

                if (basket != null && basket.surface != null
                    && basket.surface.gameObject.activeSelf != showMilk)
                    basket.surface.gameObject.SetActive(showMilk);

                if (!showMilk && stream != null && stream.gameObject.activeSelf)
                    stream.gameObject.SetActive(false);
            }
            // 簸箕 → 铁锅：留底不倒干，且豆渣越多漏得越慢
            float draining = 0f;
            if (basket != null && pot != null && basket.fill01 > basketResidual)
            {
                // 已舀的勺数 / 总勺数 = 豆渣铺开的程度 → 漏速从 1 线性衰减到 clogMin
                float cake = Mathf.Clamp01((float)Scoops / Mathf.Max(1, scoopsToEmpty));
                lastCake = cake;
                float clog = Mathf.Lerp(1f, clogMin, cake);

                draining = Mathf.Min(drainSpeed * clog * Time.deltaTime, basket.fill01 - basketResidual);
                basket.fill01 -= draining;
                pot.fill01 = Mathf.Clamp01(pot.fill01 + draining);
            }

            // 豆浆柱：有在漏就长出来，漏完缩回去
            bool flowing = draining > 0.0001f;
            float target = flowing ? 1f : 0f;
            float s = Mathf.MoveTowards(streamLastS, target,
                                        Time.deltaTime / Mathf.Max(0.02f, streamTime));
            SetStreamLen(s);
        }

        /// <summary>玩家倒一勺豆浆进来（由 Interactor 调用）</summary>
        public bool AddScoop(LiquidScoop spoon)
        {
            if (spoon == null || !spoon.HasMilk) return false;
            if (basket == null) return false;

            float amount = spoon.Pour();
            basket.fill01 = Mathf.Clamp01(basket.fill01 + amount);

            if (Scoops < okaraPerScoop.Length && okaraPerScoop[Scoops] != null)
                okaraPerScoop[Scoops].SetActive(true);

            Scoops = Mathf.Min(Scoops + 1, Mathf.Max(1, scoopsToEmpty));
            return true;
        }

        void InitStream()
        {
            if (streamInited || stream == null) return;
            streamInited = true;

            streamFullScale = stream.localScale;
            streamBasePos = stream.localPosition;

            float meshH = 2f;
            var mf = stream.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null) meshH = mf.sharedMesh.bounds.size.y;

            streamHalfLen = meshH * streamFullScale.y * 0.5f;
            streamTopY = streamBasePos.y + streamHalfLen;
        }

        // 变长钉顶端（往下长），变短钉底端（上端往下压）
        // 同时按豆渣多少收缩直径：干净时满粗，堵住时只剩 streamThin 倍
        void SetStreamLen(float s)
        {
            if (stream == null) return;

            s = Mathf.Clamp01(s);
            bool growing = s >= streamLastS;
            streamLastS = s;

            float w = Mathf.Lerp(1f, Mathf.Clamp01(streamThin), lastCake);

            stream.localScale = new Vector3(streamFullScale.x * w,
                                            streamFullScale.y * s,
                                            streamFullScale.z * w);

            float halfLen = streamHalfLen;
            float y = growing
                ? streamTopY - halfLen * s
                : (streamTopY - halfLen * 2f) + halfLen * s;

            stream.localPosition = new Vector3(streamBasePos.x, y, streamBasePos.z);
            stream.gameObject.SetActive(s > 0.001f);
        }
    }
}