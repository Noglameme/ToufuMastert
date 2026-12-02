using UnityEngine;

namespace Tofu
{
    /// <summary>
    /// 石磨：入料口 0–2 层；每转一圈吃一层；第 1 圈后出残留豆浆；第 2 圈起出浆流进接浆桶。
    /// </summary>
    public class MillGrinder : MonoBehaviour
    {
        [Header("磨盘")]
        [Tooltip("要一起转的零件：上磨盘 + 手柄，两个都拖进来")]
        public Transform[] rotateParts;

        [Tooltip("绕哪个点转，一般拖 石磨 自己的 Transform")]
        public Transform pivotCenter;

        [Tooltip("按住互动键时每秒转多少度（PC 左键 / VR 扳机；360 = 4 秒一圈）")]
        public float degPerSecond = 90f;

        [Header("入料口（最多两层）")]
        public GameObject hopperLayer1;
        public GameObject hopperLayer2;
        public int maxLayers = 2;

        [Header("豆浆")]
        [Tooltip("下石磨的残留豆浆：第 1 圈后出现，之后一直显示")]
        public GameObject residualMilk;

        [Tooltip("出料口的豆浆瀑布：第 2 圈起、转的时候才显示")]
        public GameObject milkStream;

        [Tooltip("豆浆柱从 0 长到 1 需要几秒")]
        public float streamGrowSpeed = 3f;

        [Tooltip("出浆口位置（瀑布根部），用来找接浆桶")]
        public Transform spout;

        [Tooltip("接浆桶距出浆口的水平半径")]
        public float catchRadius = 0.45f;

        [Tooltip("只认名字以这个开头的桶；留空则任意有液面的桶都接")]
        public string catchNamePrefix = "水桶B";

        [Header("总量")]
        [Tooltip("桶里的泡发豆堆：用它的子物体数当层数")]
        public Transform soakedPile;

        [Tooltip("木勺：总圈数直接取它 Layers 数组的长度，保证“舀几层就磨几圈”")]
        public BeanScoop scoopSource;

        [Tooltip("数不到层数时用这个")]
        public int fallbackPileLayers = 4;

        int hopper;
        int turns;
        float angleAcc;
        float streamT;          // 0 = 没水，1 = 全长
        Vector3 streamFullScale;
        float streamHalfLen;
        float streamTopY;
        float streamBottomY;
        float lastStreamT;
        bool streamInited;
        bool grinding;
        LiquidContainer target;

        public int Hopper { get { return hopper; } }
        public int Turns { get { return turns; } }
        public bool Full { get { return hopper >= maxLayers; } }
        public bool Empty { get { return hopper <= 0; } }
        /// <summary>是否要求有接浆桶（配了 Spout 就要求）</summary>
        public bool NeedBucket { get { return spout != null; } }

        /// <summary>出浆口下方现在有没有桶</summary>
        public bool HasBucket { get { return target != null; } }

        public int PileLayers
        {
            get
            {
                if (soakedPile != null && soakedPile.childCount > 0) return soakedPile.childCount;
                return Mathf.Max(1, fallbackPileLayers);
            }
        }

        /// <summary>总圈数 = 总勺数（一勺磨一圈），例：木勺 8 层 × 2 勺/层 = 16 圈</summary>
        public int TotalTurns
        {
            get
            {
                if (scoopSource != null && scoopSource.layers != null && scoopSource.layers.Length > 0)
                    return scoopSource.TotalScoops;

                return PileLayers;
            }
        }

        void Start()
        {
            if (residualMilk != null) residualMilk.SetActive(false);
            if (milkStream != null) milkStream.SetActive(false);
            hopper = 0;
            RefreshHopper();
        }

        public bool AddLayer()
        {
            if (hopper >= maxLayers) return false;
            hopper++;
            RefreshHopper();
            return true;
        }

        void RefreshHopper()
        {
            if (hopperLayer1 != null) hopperLayer1.SetActive(hopper >= 1);
            if (hopperLayer2 != null) hopperLayer2.SetActive(hopper >= 2);
        }

        /// <summary>Interactor 每帧告诉它：现在是否在转</summary>
        public void SetGrinding(bool on)
        {
            grinding = on;
        }

        /// <summary>记下豆浆柱原尺寸，算出顶端/底端</summary>
        void InitStream()
        {
            if (streamInited || milkStream == null) return;
            streamInited = true;

            var tr = milkStream.transform;
            streamFullScale = tr.localScale;

            float meshH = 2f;
            var mf = milkStream.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null)
                meshH = mf.sharedMesh.bounds.size.y;

            streamHalfLen = meshH * streamFullScale.y * 0.5f;
            streamTopY = tr.localPosition.y + streamHalfLen;
            streamBottomY = streamTopY - streamHalfLen * 2f;

            lastStreamT = 1f;
            SetStreamLen(0f);
        }

        /// <summary>s = 0…1。变长钉顶端，变短钉底端</summary>
        void SetStreamLen(float s)
        {
            if (milkStream == null) return;

            s = Mathf.Clamp01(s);
            bool growing = s >= lastStreamT;
            lastStreamT = s;

            var tr = milkStream.transform;
            tr.localScale = new Vector3(streamFullScale.x, streamFullScale.y * s, streamFullScale.z);

            Vector3 p = tr.localPosition;
            p.y = growing
                ? streamTopY - streamHalfLen * s
                : streamBottomY + streamHalfLen * s;
            tr.localPosition = p;
        }

        void Update()
        {
            // 注意：不要在 VR 下用「鼠标没按」来关研磨——VR 里永远没有鼠标按键，
            // 这一行会让研磨每帧刚打开就被关掉（曾导致“手碰到了但磨盘不转”）。
            // C 方案：每帧确认出浆口下方有没有桶
            FindTarget();

            bool needBucket = spout != null;
            bool bucketReady = !needBucket || target != null;

            bool canGrind = grinding && hopper > 0
                            && rotateParts != null && rotateParts.Length > 0
                            && bucketReady;

            if (canGrind)
            {
                float d = degPerSecond * Time.deltaTime;

                Vector3 center = pivotCenter != null
                                 ? pivotCenter.position
                                 : (rotateParts != null && rotateParts.Length > 0 && rotateParts[0] != null
                                     ? rotateParts[0].position
                                     : transform.position);
                for (int i = 0; i < rotateParts.Length; i++)
                {
                    if (rotateParts[i] != null)
                        rotateParts[i].RotateAround(center, Vector3.up, d);
                }

                // 第 2 圈起才出浆
                if (target != null)
                    target.fill01 = Mathf.Clamp01(target.fill01 + (1f / TotalTurns) * (d / 360f));

                angleAcc += d;
                while (angleAcc >= 360f)
                {
                    angleAcc -= 360f;
                    OnTurnDone();
                }
            }

            // 豆浆柱：在转 + 过了第 1 圈出浆；出/停都做生长/回缩
            InitStream();

            if (milkStream != null)
            {
                bool flowing = canGrind && turns >= 1;
                streamT = Mathf.MoveTowards(streamT, flowing ? 1f : 0f,
                                            streamGrowSpeed * Time.deltaTime);
                SetStreamLen(streamT);

                bool visible = streamT > 0.001f;
                if (milkStream.activeSelf != visible)
                    milkStream.SetActive(visible);
            }
        }

        void OnTurnDone()
        {
            turns++;

            if (turns == 1 && residualMilk != null)
                residualMilk.SetActive(true);

            if (hopper > 0)
            {
                hopper--;
                RefreshHopper();
            }

            // 进度 = 已磨圈数 / 总圈数，磨完自动进下一步
            if (ProcessManager.I != null)
                ProcessManager.I.AddFixed(1f / TotalTurns);
        }

        void FindTarget()
        {
            target = null;
            if (spout == null) return;

            var all = FindObjectsOfType<LiquidContainer>();
            float best = float.MaxValue;

            for (int i = 0; i < all.Length; i++)
            {
                var c = all[i];
                if (c == null || c.surface == null) continue;
                if (!string.IsNullOrEmpty(catchNamePrefix) && !c.name.StartsWith(catchNamePrefix)) continue;

                Vector3 d = c.transform.position - spout.position;
                float horiz = new Vector2(d.x, d.z).magnitude;
                if (horiz > catchRadius || d.y > 0.25f || d.y < -1.5f) continue;

                if (horiz < best) { best = horiz; target = c; }
            }
        }
    }
}