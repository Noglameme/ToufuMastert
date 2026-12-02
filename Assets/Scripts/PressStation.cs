using UnityEngine;

namespace Tofu
{
    /// <summary>
    /// 模具：倒豆花 → 连点压板压几下 → 拿起压板，豆花变豆腐。
    /// 不做位置吸附；压板放下时把朝向归到 (0,0,0)；压够次数再松手就亮出豆腐。
    /// </summary>
    public class PressStation : MonoBehaviour
    {
        [Header("引用")]
        [Tooltip("压板（判断拿没拿起来，放下时把朝向归零）")]
        public Transform plate;
        [Tooltip("模具里的豆花（倒进来才显示）")]
        public GameObject tofuMold;
        [Tooltip("豆腐成品（默认隐藏）")]
        public GameObject tofuBlock;

        [Header("压榨")]
        [Tooltip("点几下算压完")]
        public int pressClicks = 3;
        [Tooltip("压板水平方向离模具中心多少米内算“压在上面”（只判定，不搬位置）")]
        public float plateRadius = 0.45f;
        [Tooltip("每点一下压板往下走的距离（米）")]
        public float pressStepM = 0.035f;
        [Tooltip("压板相对模具的高度允许范围")]
        public float plateMinY = -0.05f;
        public float plateMaxY = 0.70f;

        public bool Poured { get; private set; }
        public int Clicks { get; private set; }
        public bool Pressed { get { return Clicks >= pressClicks; } }

        bool wasHeld;

        /// <summary>压板是否压在模具（豆花）上方——只判定位置，不动它</summary>
        public bool PlateOnMold
        {
            get
            {
                if (plate == null) ResolveRefs();
                if (plate == null) return false;
                Vector3 d = plate.position - transform.position;
                return Mathf.Abs(d.x) <= plateRadius
                    && Mathf.Abs(d.z) <= plateRadius
                    && d.y >= plateMinY && d.y <= plateMaxY;
            }
        }

        /// <summary>压板此刻是否被拿在手上</summary>
        public bool PlateHeld
        {
            get
            {
                if (plate == null) ResolveRefs();
                var h = FindHoldable();
                return h != null && h.IsHeld;
            }
        }

        /// <summary>压板上的 Holdable：自己身上、子物体、父级都找一遍</summary>
        Holdable FindHoldable()
        {
            if (plate == null) return null;
            var h = plate.GetComponent<Holdable>();
            if (h == null) h = plate.GetComponentInChildren<Holdable>(true);
            if (h == null) h = plate.GetComponentInParent<Holdable>();
            return h;
        }

        /// <summary>给 Console 日志用的诊断串</summary>
        public string PlateDebug
        {
            get
            {
                if (plate == null) return "plate=null";
                var h = FindHoldable();
                return plate.name + " holdable=" + (h != null ? h.name + (h.IsHeld ? "(held)" : "(free)") : "无");
            }
        }

        void Awake()
        {
            ResolveRefs();
            if (tofuMold) tofuMold.SetActive(false);
            if (tofuBlock) tofuBlock.SetActive(false);

            Debug.Log("[Tofu] PressStation 就绪：plate=" + (plate != null ? plate.name : "缺")
                      + " mold=" + (tofuMold != null ? tofuMold.name : "缺")
                      + " tofu=" + (tofuBlock != null ? tofuBlock.name : "缺")
                      + " 需点击=" + pressClicks
                      + " 压板在模具上=" + PlateOnMold);
        }

        /// <summary>引用没拖全时按名字补</summary>
        void ResolveRefs()
        {
            if (plate == null)
            {
                var go = GameObject.Find("压板");
                if (go != null) plate = go.transform;
            }
            if (tofuMold == null)
            {
                var go = GameObject.Find("豆花");
                if (go != null) tofuMold = go;
            }
            if (tofuBlock == null)
            {
                var go = GameObject.Find("豆腐");
                if (go != null) tofuBlock = go;
            }
        }

        void Update()
        {
            var pm = ProcessManager.I;
            if (pm == null || pm.Index < 8) return;
            if (plate == null) return;

            bool held = PlateHeld;

            // 放下：朝向归零；如果已经压够了，顺手把豆腐亮出来（Interactor 那条路也会调）
            if (wasHeld && !held)
            {
                var rb = plate.GetComponentInParent<Rigidbody>();
                if (rb != null) rb.angularVelocity = Vector3.zero;
                plate.rotation = Quaternion.identity;

                if (Pressed) ShowTofu();
            }

            wasHeld = held;
        }

        public void PourIn()
        {
            if (Poured) return;
            Poured = true;
            if (tofuMold) tofuMold.SetActive(true);
            Debug.Log("[Tofu] 豆花已倒进模具，可以压了");
        }

        /// <summary>兼容旧调用：Interactor 每帧调一次，这里不用做事</summary>
        public void Tick() { }

        public void PressOnce()
        {
            if (Pressed) return;
            if (!PlateOnMold)
            {
                Debug.Log("[Tofu] 压板不在模具上方，压不动：相对位置="
                          + (plate != null ? (plate.position - transform.position).ToString("F2") : "plate=null")
                          + " 允许半径=" + plateRadius + " 高度[" + plateMinY + "," + plateMaxY + "]");
                return;
            }
            Clicks++;

            // 每点一下，压板真的往下走一点
            if (plate != null)
                plate.position -= Vector3.up * pressStepM;

            Debug.Log("[Tofu] 压第 " + Clicks + " 下（共 " + pressClicks + "），压板 y="
                      + (plate != null ? plate.position.y.ToString("F3") : "?"));
        }

        public void ShowTofu()
        {
            if (tofuMold == null || tofuBlock == null) ResolveRefs();

            if (tofuMold != null) tofuMold.SetActive(false);
            if (tofuBlock != null) tofuBlock.SetActive(true);

            Debug.Log("[Tofu] 豆腐出现：mold=" + (tofuMold != null ? tofuMold.name : "缺")
                      + " tofu=" + (tofuBlock != null ? tofuBlock.name : "缺"));
        }
    }
}
