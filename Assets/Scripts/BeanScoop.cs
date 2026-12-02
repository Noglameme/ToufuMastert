using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

namespace Tofu
{
    /// <summary>
    /// 挂在木勺上。PC：对着桶里的豆堆按左键舀；VR：勺上的检测点碰到豆层就舀（touchScoop）。
    /// 每 scoopsPerLayer 勺少一层（touchCountsAsScoop 勾上时与 PC 同一套计数）。
    /// 层数由你在 Inspector 里手动列，元素 0 = 最下面一层。
    /// </summary>
    public class BeanScoop : MonoBehaviour
    {
        [Tooltip("桶里的豆子层：元素 0 = 最下面一层，往上依次填。不想算的物体（水、桶盖）不要放进来")]
        public Transform[] layers = new Transform[0];

        [Tooltip("勺子上的那堆豆子（木勺的子物体，默认是关着的）")]
        public GameObject beansOnLadle;

        [Tooltip("舀几次算满（1 = 一舀就满）")]
        public int scoopsToFill = 1;

        [Tooltip("触发“减一层”时，桶里一次减少几层")]
        public int layersPerScoop = 1;

        [Tooltip("累计舀几次，桶里才减少一层（和“勺子几次装满”是两件事）")]
        public int scoopsPerLayer = 2;

        [Header("VR 触碰舀豆：勺子上的检测点碰到豆层，整层消失")]
        [Tooltip("勾上＝允许“勺子碰到豆子就整层消失”；不勾只有 PC 左键那套")]
        public bool touchScoop = true;
        [Tooltip("勺子上的检测点；留空自动取子物体 ladle 的包围盒中心")]
        public Transform touchPoint;
        [Tooltip("判定半径（米）：检测点到豆层包围盒的距离小于它就算碰到")]
        public float touchRadius = 0.05f;
        [Tooltip("检测间隔（秒），0.05 = 每秒 20 次")]
        public float touchInterval = 0.05f;
        [Tooltip("只在这些工序生效（0 起算：3 = 磨浆）；清空数组＝不限")]
        public int[] onlySteps = new int[] { 3 };
        [Tooltip("必须被手拿起来才检测，放在桶边不会误触")]
        public bool touchNeedsHold = true;

        [Tooltip("勾上＝VR 触碰按 PC 的舀勺次数算（默认两勺少一层，改 scoopsPerLayer）；不勾＝碰一下少一层")]
        public bool touchCountsAsScoop = true;

        [Header("VR 触碰倒豆进磨眼：勺子碰到磨盘上的豆子，豆子进磨眼")]
        [Tooltip("磨盘上方的倒豆区（用触发器碰撞体），勺子检测点进去就倒豆")]
        public Collider millPourZone;
        [Tooltip("勾上＝碰到就自动倒，不用按扳机；不勾只有 PC 对着磨盘按左键那套")]
        public bool autoPourIntoMill = true;
        [Tooltip("倒豆时的震动强度（0–1）")]
        public float pourHapticAmp = 0.35f;
        [Tooltip("倒豆时的震动时长（秒）")]
        public float pourHapticLen = 0.08f;

        int scooped;
        int sinceLayer;
        float nextTouchCheck;
        Holdable hold;
        Transform ladleAuto;
        MillGrinder millCache;

        public bool HasBeans { get { return scooped >= scoopsToFill; } }

        public int LayersLeft
        {
            get
            {
                int n = 0;
                for (int i = 0; i < layers.Length; i++)
                    if (layers[i] != null && layers[i].gameObject.activeSelf) n++;
                return n;
            }
        }
        
                /// <summary>桶里的豆子一共能舀几勺 = 层数 × 每层几勺</summary>
        public int TotalScoops
        {
            get { return layers.Length * Mathf.Max(1, scoopsPerLayer); }
        }

        void Awake()
        {
            hold = GetComponent<Holdable>();
            if (beansOnLadle != null) beansOnLadle.SetActive(false);
        }

        public bool Scoop()
        {
            if (LayersLeft == 0) return false;
            if (HasBeans) return false;

            scooped++;
            if (scooped >= scoopsToFill && beansOnLadle != null)
                beansOnLadle.SetActive(true);

            sinceLayer++;
            if (sinceLayer >= scoopsPerLayer)
            {
                sinceLayer = 0;

                int removed = 0;
                for (int i = layers.Length - 1; i >= 0 && removed < layersPerScoop; i--)
                {
                    if (layers[i] == null) continue;
                    if (!layers[i].gameObject.activeSelf) continue;

                    layers[i].gameObject.SetActive(false);
                    removed++;
                }
            }

            return true;
        }

        public void Clear()
        {
            scooped = 0;
            if (beansOnLadle != null) beansOnLadle.SetActive(false);
        }

        public void SetPileRoot(Transform root)
        {
            if (root == null) return;

            int n = Mathf.Min(layers.Length, root.childCount);
            for (int i = 0; i < n; i++) layers[i] = root.GetChild(i);
            for (int i = n; i < layers.Length; i++) layers[i] = null;

            scooped = 0;
            sinceLayer = 0;
            if (beansOnLadle != null) beansOnLadle.SetActive(false);
        }

        // ---------------- VR 触碰舀豆 ----------------
        // 每 touchInterval 秒查一次：勺子上的检测点碰到某一层的包围盒，就算一次舀。
        // touchCountsAsScoop 勾上（默认）：和 PC 同一套计数，每 scoopsPerLayer 勺少一层；
        // 不勾：碰一下整层消失（旧行为）。
        // 一次只处理一层；勺上装满豆子后只检查「倒进磨眼」，不再继续舀。
        void Update()
        {
            if (!touchScoop) return;
            if (Time.unscaledTime < nextTouchCheck) return;
            nextTouchCheck = Time.unscaledTime + Mathf.Max(0.01f, touchInterval);

            if (touchNeedsHold)
            {
                if (hold == null) hold = GetComponent<Holdable>();
                if (hold == null || !hold.IsHeld) return;
            }

            if (onlySteps != null && onlySteps.Length > 0)
            {
                var pm = ProcessManager.I;
                if (pm == null || pm.Finished) return;
                bool ok = false;
                for (int i = 0; i < onlySteps.Length; i++)
                    if (pm.Index == onlySteps[i]) { ok = true; break; }
                if (!ok) return;
            }

            Vector3 p = TouchWorldPoint();

            // 勺上已经有豆子：碰到磨盘上的倒豆区就直接倒进磨眼
            if (HasBeans)
            {
                TryPourIntoMill(p);
                return;
            }

            float r = Mathf.Max(0.001f, touchRadius);
            float r2 = r * r;

            // 从最上面一层往下找第一个碰到的
            for (int i = layers.Length - 1; i >= 0; i--)
            {
                var L = layers[i];
                if (L == null || !L.gameObject.activeInHierarchy) continue;
                if (BoundsOf(L).SqrDistance(p) <= r2)
                {
                    if (touchCountsAsScoop)
                    {
                        Scoop();   // 和 PC 同一套：每 scoopsPerLayer 勺少一层
                        Debug.Log("[Tofu] VR 舀豆：第 " + sinceLayer + "/" + Mathf.Max(1, scoopsPerLayer) + " 勺　剩余 " + LayersLeft + " 层");
                    }
                    else
                    {
                        ScoopLayerInVR(i);   // 旧行为：碰一下整层消失
                    }
                    return;
                }
            }
        }

        Vector3 TouchWorldPoint()
        {
            if (touchPoint != null) return touchPoint.position;

            if (ladleAuto == null)
            {
                foreach (var t in GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.ToLower().Contains("ladle")) { ladleAuto = t; break; }
                }
            }
            if (ladleAuto != null) return BoundsOf(ladleAuto).center;
            return transform.position;
        }

        void ScoopLayerInVR(int index)
        {
            if (index < 0 || index >= layers.Length) return;
            var L = layers[index];
            if (L == null) return;

            L.gameObject.SetActive(false);          // 整层消失
            sinceLayer = 0;
            scooped = Mathf.Max(scooped, Mathf.Max(1, scoopsToFill));   // 勺上算满了
            if (beansOnLadle != null) beansOnLadle.SetActive(true);     // 勺上出现豆子

            Debug.Log("[Tofu] VR 舀豆：勺子碰到第 " + (index + 1) + " 层，整层消失，勺上出现豆子");
        }

        // ---------------- VR 触碰倒豆进磨眼 ----------------
        // 勺子上有豆子时，检测点进入「磨盘倒豆区」的范围，就把这一勺倒进磨眼。
        // 磨眼满了不倒，豆子留在勺上。
        void TryPourIntoMill(Vector3 p)
        {
            if (!autoPourIntoMill) return;
            if (millPourZone == null) return;

            if (millCache == null) millCache = FindObjectOfType<MillGrinder>();
            if (millCache == null) return;
            if (millCache.Full) return;

            Vector3 cp = millPourZone.ClosestPoint(p);
            if ((cp - p).sqrMagnitude > 1e-8f) return;   // 点不在区域内

            if (!millCache.AddLayer()) return;

            Clear();
            Haptic();
            Debug.Log("[Tofu] VR 倒豆：勺子碰到磨盘，磨眼已有 " + millCache.Hopper + " 层");
        }

        Transform SelectingHand()
        {
            var grab = GetComponent<XRGrabInteractable>();
            if (grab != null && grab.interactorsSelecting.Count > 0)
                return grab.interactorsSelecting[0].transform;
            return transform;
        }

        void Haptic()
        {
            var hand = SelectingHand();
            if (hand == null) return;
            if (pourHapticAmp <= 0f || pourHapticLen <= 0f) return;
            Haptics.Pulse(hand, Mathf.Clamp01(pourHapticAmp), pourHapticLen);
        }

        /// <summary>几个物体合起来的世界包围盒（和 FilterStation 同一套算法）。</summary>
        public static Bounds BoundsOf(Transform t)
        {
            var rs = t.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(t.position, Vector3.zero);
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }
    }
}