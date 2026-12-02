using UnityEngine;

namespace Tofu
{
    /// <summary>
    /// 左右手交互。PC：左键 = 互动、E = 抓 / 放；VR：侧键 = 抓 / 放、扳机 = 互动（抓放本身交给 XRI）。
    /// 看着可拿的东西按下就拿起，松开就放下；
    /// 各道工序的推进方式不同：选豆靠挑坏豆，洗豆靠接水，磨浆 / 煮浆 / 压榨靠按住互动键，
    /// 过滤靠舀豆浆的勺数，浸泡与蹲脑按时间自动走；
    /// VR 里木勺舀豆、倒豆、倒豆浆靠勺上的检测点碰触，PC 仍是对着目标按左键。
    /// </summary>
    public class Interactor : MonoBehaviour
    {
        public float reach = 3.5f;
        public Transform handLeft;
        public Transform handRight;

        [Tooltip("VR 左手柄（XR Rig → Camera Offset → Left Controller）")]
        public Transform vrHandLeft;
        [Tooltip("VR 右手柄（XR Rig → Camera Offset → Right Controller）")]
        public Transform vrHandRight;
        [Tooltip("手部判定半径（米），0.12~0.18 比较自然")]
        public float handRadius = 0.10f;
        [Tooltip("VR 模式下用“手碰到”取代“看着”；PC 永远是射线")]
        public bool useHandInVR = true;

        // 本帧用哪只手：0=左 1=右 2=PC
        int activeSide = 2;
        bool gripDownNow, actDownNow, actHeldNow;
        float lastHandLog;
        float lastMillLog;
        [Tooltip("桶里出现的豆堆：直接把场景里的实例拖进来，运行时会自动隐藏，倒豆时克隆一份")]
        public GameObject bucketPileTemplate;
        [Tooltip("勾上以后在 Console 里打射线命中的物体和距离，调试用")]
        public bool debugAim = false;
        [Tooltip("勾上后每次扳机 / 侧键都打一行 [输入]，头显里排查用")]
        public bool debugInput = false;
        [Tooltip("勾上后按 ] 键可以把当前工序直接填满，用来跳步测试")]
        public bool debugSkipStep = false;
        [Tooltip("勾上＝拿放交给 XRI 的 XRGrabInteractable，代码里的 E 键抓取失效")]
        public bool grabByXRI = true;
        [Tooltip("泡发后的豆子：把场景里的实例拖进来，运行时会自动隐藏，浸泡结束时替换桶里的干豆")]
        public GameObject soakedPileTemplate;

        [Tooltip("第几步之后换成泡发豆（0 起算，浸泡是第 3 步 = 2）")]
        public int soakSwapAfterStep = 2;

        [Header("倒豆（第 0 步）：簸箕上的点 + 木桶 A 上方的区域")]
        [Tooltip("簸箕上的倒豆点（空物体）。名字里带「倒豆点」会自动找到，也可以直接拖")]
        public Transform beanPourPoint;
        [Tooltip("木桶 A 上方的判定区域，拖一个 Collider 进来（勾不勾 Is Trigger 都行）")]
        public Collider beanPourZone;

        [Header("手柄震动：只给这三个动作，抓取本身由 XR Direct Interactor 震")]
        [Tooltip("关掉＝这三个动作也不震。抓取/松手/手碰物体的震动来自手柄上的 XR Direct Interactor，不受这里影响")]
        public bool hapticEnabled = true;
        [Range(0f, 1f), Tooltip("拧水龙头的震动强度")]
        public float faucetHapticAmp = 0.45f;
        [Tooltip("拧水龙头的震动时长（秒）")]
        public float faucetHapticLen = 0.08f;
        [Range(0f, 1f), Tooltip("挑中一颗坏豆的震动强度")]
        public float pickBeanHapticAmp = 0.32f;
        [Tooltip("挑中一颗坏豆的震动时长（秒）")]
        public float pickBeanHapticLen = 0.06f;
        [Range(0f, 1f), Tooltip("倒豆入桶的震动强度")]
        public float pourHapticAmp = 0.5f;
        [Tooltip("倒豆入桶的震动时长（秒）")]
        public float pourHapticLen = 0.12f;

        GameObject bucketPile;      // 倒进桶里的那堆（PourBeansInto 里记下）
        bool soakSwapped;
        bool pourRefsTried;
        float pourRefsRetryAt;
        int beansLeftNow;

        Camera cam;
        float pressLogTimer;
        Holdable heldLeft;
        Holdable heldRight;

        public GameObject HoverObject { get; private set; }
        string promptText;
        /// <summary>HUD 提示：VR 里自动把 PC 键位（左键 / E）换成手柄键位（扳机 / 侧键）。</summary>
        public string Prompt
        {
            get
            {
                if (!HandMode || string.IsNullOrEmpty(promptText)) return promptText;
                return promptText.Replace("左键", "扳机").Replace("E　", "侧键　");
            }
            private set { promptText = value; }
        }
        public bool Advancing { get; private set; }
        public bool IsHoldingSomething { get { return heldLeft != null || heldRight != null; } }

        /// <summary>本帧是不是 VR 手模式（两只手柄都在场）。</summary>
        public bool HandMode { get; private set; }

        // 手上那件东西（左手优先）。PC 的 E 键只会放进 heldLeft，VR 里哪只手拿都可能
        Holdable HeldTool { get { return heldLeft != null ? heldLeft : heldRight; } }

        /// <summary>左右手任意一只拿着指定 label 的东西。</summary>
        bool Holding(string label)
        {
            return (heldLeft != null && heldLeft.label == label)
                || (heldRight != null && heldRight.label == label);
        }

        /// <summary>手上（左右都算，左手优先）挂着的某种组件。</summary>
        T HeldComp<T>() where T : Component
        {
            if (heldLeft != null) { var c = heldLeft.GetComponent<T>(); if (c != null) return c; }
            if (heldRight != null) return heldRight.GetComponent<T>();
            return null;
        }
        [Tooltip("勾上以后在 Console 打小步（SubIndex）的变化")]
        public bool debugSub = false;
        // 手附近最近的、不是玩家自己、也不是手上拿着的那件东西
        Collider NearestToHand(Transform hand)
        {
            if (hand == null) return null;

            Collider best = null;      float bestD = float.MaxValue;
            Collider bestBean = null;  float bestBeanD = float.MaxValue;
            var pmNow = ProcessManager.I;
            bool step0 = pmNow != null && pmNow.Index == 0;

            Collider[] cols = Physics.OverlapSphere(hand.position, handRadius);
            for (int i = 0; i < cols.Length; i++)
            {
                Collider c = cols[i];
                if (c == null) continue;
                if (c.transform.IsChildOf(transform)) continue;
                if (heldLeft != null && c.transform.IsChildOf(heldLeft.transform)) continue;
                if (heldRight != null && c.transform.IsChildOf(heldRight.transform)) continue;
                if (c.isTrigger) continue;
                if (c.GetComponentInParent<UnityEngine.XR.Interaction.Toolkit.XRBaseInteractor>() != null) continue;

                float d = Vector3.Distance(hand.position, c.ClosestPoint(hand.position));

                if (step0 && c.GetComponentInParent<BadBean>() != null)
                {
                    if (d < bestBeanD) { bestBeanD = d; bestBean = c; }
                }
                else if (d < bestD) { bestD = d; best = c; }
            }

            // 选豆这一步：只要范围里有豆子，就取最近的那颗（不是随便一颗）
            if (step0 && bestBean != null) return bestBean;
            if (best != null) return best;

            // 兜底：手碰到了某个大物体的子网格（子网格没碰撞体，比如石磨的手柄），
            // 按"手的点到这个物体包围盒的距离"再找一次，避免"看着摸到了却没反应"
            var its = Object.FindObjectsOfType<Interactable>();
            Collider near = null;
            float nearD = handRadius * 1.6f;
            for (int i = 0; i < its.Length; i++)
            {
                var r = its[i].GetComponentsInChildren<Renderer>();
                if (r.Length == 0) continue;
                Bounds b = r[0].bounds;
                for (int k = 1; k < r.Length; k++) b.Encapsulate(r[k].bounds);
                float d = Vector3.Distance(hand.position, b.ClosestPoint(hand.position));
                if (d < nearD)
                {
                    var col = its[i].GetComponent<Collider>();
                    if (col == null) col = its[i].GetComponentInChildren<Collider>();
                    if (col != null) { nearD = d; near = col; }
                }
            }
            return near;
        }

        // PC 相机被关掉（VR 模式）时，自动改用当前激活的主相机，并把左右手挂到它下面。
        // 这样同一套交互脚本在 PC / VR 两种模式下都能用。
        void ResolveCamera()
        {
            Camera active = Camera.main;
            if (active == null || !active.gameObject.activeInHierarchy)
            {
                var all = Object.FindObjectsOfType<Camera>(false);
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] != null && all[i].isActiveAndEnabled) { active = all[i]; break; }
                }
            }
            if (active == null) return;

            cam = active;

            // VR：东西直接挂在手柄上（真·拿在手里），不再浮在脸前。
            // 左边按就挂左手，右边按就挂右手；进入 VR 时先默认右手。
            if (useHandInVR && vrHandRight != null && vrHandRight.gameObject.activeInHierarchy)
            {
                handLeft = vrHandLeft != null ? vrHandLeft : vrHandRight;
                handRight = vrHandRight;
                Debug.Log("[Tofu] Interactor 使用手柄作为持物点：左=" + handLeft.name + " 右=" + handRight.name);
                return;
            }

            if (handLeft == null) handLeft = new GameObject("手左").transform;
            if (handRight == null) handRight = new GameObject("手右").transform;

            handLeft.SetParent(cam.transform, false);
            handRight.SetParent(cam.transform, false);
            handLeft.localPosition = new Vector3(0.02f, -0.30f, 0.5f);
            handLeft.localRotation = Quaternion.Euler(8f, -6f, 0f);
            handRight.localPosition = new Vector3(-0.02f, -0.30f, 0.5f);
            handRight.localRotation = Quaternion.Euler(8f, 6f, 0f);

            Debug.Log("[Tofu] Interactor 相机已切换为：" + cam.name);
        }

        void Awake()
        {
            cam = GetComponentInChildren<Camera>();
            // 拿起来的东西端在身前：屏幕中间偏下一点
            if (handLeft != null)
            {
                handLeft.localPosition = new Vector3(0.02f, -0.30f, 0.5f);
                handLeft.localRotation = Quaternion.Euler(8f, -6f, 0f);
            }
            Prompt = "";
            if (bucketPileTemplate != null) bucketPileTemplate.SetActive(false);
            if (soakedPileTemplate != null) soakedPileTemplate.SetActive(false);
        }

        // 本帧读一次输入：左右手谁按了就把 activeSide 切到那只手
        void ReadInput()
        {
            var br = VRInputBridge.I;
            bool vron = useHandInVR && vrHandRight != null && vrHandRight.gameObject.activeInHierarchy;

            if (!vron)
            {
                activeSide = 2;
                gripDownNow = Input.GetKeyDown(KeyCode.E);
                actDownNow = Input.GetMouseButtonDown(0);
                actHeldNow = Input.GetMouseButton(0);
                return;
            }

            bool lg = br != null && br.GripLeftDown;
            bool rg = br != null && br.GripRightDown;
            bool la = br != null && br.ActLeftDown;
            bool ra = br != null && br.ActRightDown;
            bool lh = br != null && br.ActLeftHeld;
            bool rh = br != null && br.ActRightHeld;

            if (lg || la) activeSide = 0;
            else if (rg || ra) activeSide = 1;

            if (activeSide == 2) activeSide = 1;   // 默认右手

            // 手上没东西时，持物点跟着正在用的那只手走；拿着东西时不换，免得物品瞬移
            if (heldLeft == null)
                handLeft = (activeSide == 0 && vrHandLeft != null) ? vrHandLeft : vrHandRight;
            gripDownNow = activeSide == 0 ? lg : rg;
            actDownNow = activeSide == 0 ? la : ra;
            actHeldNow = activeSide == 0 ? lh : rh;
        }

        void Update()
        {
            if (cam == null || !cam.gameObject.activeInHierarchy) ResolveCamera();
            if (cam == null) return;
            ReadInput();
            ProcessManager.DebugSub = debugSub;
            beansLeftNow = FindObjectsOfType<BadBean>().Length;

            // 普通射线，但要跳过玩家自己的碰撞体：
            // 相机在胶囊体内部，低头时射线会先撞到自己的 CharacterController
            RaycastHit[] buf = new RaycastHit[8];
            int n = Physics.RaycastNonAlloc(new Ray(cam.transform.position, cam.transform.forward), buf, reach);

            RaycastHit hit = default(RaycastHit);
            bool got = false;
            for (int i = 0; i < n; i++)
            {
                Collider c = buf[i].collider;
                if (c == null) continue;
                if (c.transform.IsChildOf(transform)) continue;      // 自己身上的，全跳过
                if (!got || buf[i].distance < hit.distance)
                {
                    hit = buf[i];
                    got = true;
                }
            }
            Collider hoverCol = got ? hit.collider : null;

            // VR：手碰到哪个就互动哪个；左右手各算一次，取当前用的那只手
            bool handMode = useHandInVR && vrHandRight != null && vrHandRight.gameObject.activeInHierarchy;
            HandMode = handMode;
            if (handMode)
            {
                Collider cL = NearestToHand(vrHandLeft);
                Collider cR = NearestToHand(vrHandRight);
                if (activeSide == 0) hoverCol = cL;
                else if (activeSide == 1) hoverCol = cR;
                else hoverCol = cR != null ? cR : cL;
            }

            // 每秒打一条诊断：手模式是否成立、两只手在哪、半径多少、最近摸到什么
            if (debugAim && Time.time - lastHandLog > 1f)
            {
                lastHandLog = Time.time;
                Debug.Log("[Tofu] 手模式=" + handMode
                    + "  左手=" + (vrHandLeft == null ? "未填" : vrHandLeft.name + " act=" + vrHandLeft.gameObject.activeInHierarchy + " pos=" + vrHandLeft.position.ToString("F2"))
                    + "  右手=" + (vrHandRight == null ? "未填" : vrHandRight.name + " act=" + vrHandRight.gameObject.activeInHierarchy + " pos=" + vrHandRight.position.ToString("F2"))
                    + "  半径=" + handRadius
                    + "  当前手=" + (activeSide == 0 ? "左" : activeSide == 1 ? "右" : "PC")
                    + "  摸到=" + (hoverCol == null ? "无" : hoverCol.name));
            }

            // 手模式下 got 必须跟着 hoverCol 走，否则后面所有 "got && ..." 分支都不会进
            if (handMode) got = hoverCol != null;

            HoverObject = hoverCol != null ? hoverCol.gameObject : null;
            if (debugAim && hoverCol != null)
                Debug.Log("[Tofu] " + (handMode ? "手碰到：" : "射线：") + hoverCol.name);

            Holdable hoverHold = hoverCol != null ? hoverCol.GetComponentInParent<Holdable>() : null;
            LiquidContainer hoverLiquid = hoverCol != null ? hoverCol.GetComponentInParent<LiquidContainer>() : null;
            Scoop hoverScoop = hoverCol != null ? hoverCol.GetComponentInParent<Scoop>() : null;
            Interactable hoverIt = hoverCol != null ? hoverCol.GetComponentInParent<Interactable>() : null;
            BadBean hoverBean = hoverCol != null ? hoverCol.GetComponentInParent<BadBean>() : null;

            ProcessManager pm = ProcessManager.I;
            // 调试：勾上 debugSkipStep 后，按 ] 直接把当前工序填满
            if (debugSkipStep && pm != null && !pm.Finished && Input.GetKeyDown(KeyCode.RightBracket))
                pm.AddFixed(1f);
            bool onTarget = hoverIt != null && pm != null && !pm.Finished && hoverIt.ServesStep(pm.Index);

            // 输入探针：每次扳机 / 侧键都记一行。头显里按了没反应时，看这行定位是哪一环断了
            if (debugInput && (actDownNow || gripDownNow))
            {
                Debug.Log("[输入] " + (actDownNow ? "扳机" : "侧键")
                    + " 手=" + (activeSide == 0 ? "左" : activeSide == 1 ? "右" : "PC")
                    + " 模式=" + (handMode ? "VR" : "PC")
                    + " 摸到=" + (hoverCol == null ? "无" : hoverCol.name)
                    + " 拿着=" + (HeldTool == null ? "空手" : HeldTool.label)
                    + " 工序=" + (pm == null ? "-" : pm.Index.ToString())
                    + " 上一帧提示=" + (promptText == null ? "" : promptText));
            }

            // 浸泡结束（进入磨浆）时，把桶里的干豆换成泡发豆
            if (pm != null && !soakSwapped && pm.Index > soakSwapAfterStep && bucketPile != null)
            {
                soakSwapped = true;
                SwapToSoaked(bucketPile.transform.parent);
            }

            // 第 0 步内部的三小步：0 挑豆 / 1 去拿簸箕 / 2 端着簸箕去倒
            if (pm != null && pm.Index == 0)
            {
                if (beansLeftNow > 0) pm.SetSub(0);
                else if (!Holding("簸箕")) pm.SetSub(1);
                else pm.SetSub(2);
            }

            // 第 4 步内部的三小步：0 架架子 / 1 架簸箕 / 2 舀豆浆
            if (pm != null && pm.Index == 4)
            {
                var st4 = pm.CurrentTarget != null
                          ? pm.CurrentTarget.GetComponentInChildren<FilterStation>()
                          : null;

                if (st4 == null) pm.SetSub(2);
                else if (!st4.RackOk) pm.SetSub(0);
                else if (!st4.BasketOk) pm.SetSub(1);
                else pm.SetSub(2);
            }

            BuildPrompt(pm, hoverHold, hoverLiquid, hoverScoop, onTarget);
            if (onTarget && !pm.Finished && string.IsNullOrEmpty(Prompt)
                && HoverObject != null && !HoverObject.name.StartsWith("豆堆"))
                Prompt = pm.stepHint[pm.Index];
            // 指着坏豆：也给一句提示，准星才会变金
            if (hoverBean != null && pm != null && pm.Index == 0 && string.IsNullOrEmpty(Prompt))
                Prompt = "左键　挑掉这颗坏豆";
            // 第 4 步：还没架好时，看着别的东西也要提示下一步该干什么
            if (pm != null && pm.Index == 4 && !pm.Finished
                && pm.SubIndex < 2 && string.IsNullOrEmpty(Prompt))
            {
                Prompt = pm.SubIndex == 0 ? "先把架子架在铁锅上" : "把簸箕B 架到架子上";
            }
            var scoopTool = HeldComp<BeanScoop>();
            var milkSpoon = HeldComp<LiquidScoop>();
            // ---- 倒豆进磨眼（PC）：拿着满勺，对着石磨按左键；VR 走 BeanScoop 的碰触倒豆 ----
            var mill = FindObjectOfType<MillGrinder>();
            if (scoopTool != null && got && mill != null && scoopTool.HasBeans)
            {
                bool aimMill = false;
                for (Transform t = hoverCol.transform; t != null; t = t.parent)
                {
                    if (t.name.StartsWith("石磨")) { aimMill = true; break; }
                }

                if (aimMill)
                {
                    if (mill.Full)
                    {
                        Prompt = "磨眼满了";
                    }
                    else if (ActDown())
                    {
                        if (mill.AddLayer()) scoopTool.Clear();
                        Prompt = "";
                    }
                    else
                    {
                        Prompt = HandMode ? "让勺上的豆子碰到磨盘，豆子就倒进去了" : "左键　把豆子倒进磨眼";
                    }
                    return;
                }
            }

            // ---- 舀豆（PC）：手上拿着木勺，对着桶里的泡发豆按左键；VR 用勺上的检测点碰豆层 ----
            if (scoopTool != null && got)
            {
                // 射线打在桶、豆堆、或它们的子物体上，都算“对着桶”
                bool inBucket = false;
                for (Transform t = hoverCol.transform; t != null; t = t.parent)
                {
                    if (t.name.StartsWith("水桶A")) { inBucket = true; break; }
                }

                if (inBucket)
                {
                    if (scoopTool.LayersLeft == 0)
                    {
                        Prompt = "桶里没豆子了";
                    }
                    else if (ActDown() && !scoopTool.HasBeans)
                    {
                        scoopTool.Scoop();
                        Prompt = scoopTool.HasBeans ? "舀满了" : "再舀一勺";
                    }
                    else if (!scoopTool.HasBeans)
                    {
                        Prompt = "左键　舀一勺豆子";
                    }
                    else
                    {
                        Prompt = "勺子已经满了";
                    }
                    return;
                }
            }

            // ---- 舀豆浆（PC）：拿着木勺，对着木桶B 按左键 ----
            if (milkSpoon != null && got && !milkSpoon.HasMilk)
            {
                bool inBucketB = false;
                for (Transform t = hoverCol.transform; t != null; t = t.parent)
                    if (t.name.StartsWith("水桶B")) { inBucketB = true; break; }

                if (inBucketB)
                {
                    var src = hoverCol.GetComponentInParent<LiquidContainer>();
                    if (src != null)
                    {
                        if (src.fill01 <= 0.001f) Prompt = "桶里没豆浆了";
                        else if (ActDown())
                        {
                            milkSpoon.Scoop(src);
                            Prompt = "舀了一勺豆浆";
                        }
                        else Prompt = "左键　舀一勺豆浆";
                        return;
                    }
                }
            }

            // ---- 倒豆浆进簸箕B ----
            if (milkSpoon != null && milkSpoon.HasMilk && got)
            {
                var st = hoverCol.GetComponentInParent<FilterStation>();
                if (st != null)
                {
                    if (!st.RackOk) { Prompt = "先把架子架在铁锅上"; return; }
                    if (!st.BasketOk) { Prompt = "把簸箕B 架到架子上"; return; }

                    if (ActDown())
                    {
                        st.AddScoop(milkSpoon);
                        Prompt = "倒进簸箕了";
                    }
                    else Prompt = "左键　倒进簸箕";
                    return;
                }
            }
            
            // ---- 倒豆入桶：簸箕上的「倒豆点」进入木桶 A 上方区域，按互动键 ----
            if (Holding("簸箕") && pm != null && pm.Index == 0)
            {
                EnsurePourRefs(HeldTool);
                var pourPoint = BeanPourPointOf(HeldTool);
                var pourZone = beanPourZone;

                if (pourPoint != null && pourZone != null && BeanPourZoneHolds(pourPoint, pourZone))
                {
                    if (beansLeftNow > 0)
                    {
                        Prompt = "还有坏豆没挑干净";
                        return;
                    }

                    if (ActDown())
                    {
                        PourBeansInto(BucketOf(pourZone));
                        pm.AddFixed(1f - pm.Progress);
                        // 震拿簸箕的那只手（按住扳机的可能是另一只）
                        Haptic(HeldTool == heldRight ? vrHandRight : vrHandLeft, pourHapticAmp, pourHapticLen);
                        Prompt = "";
                    }
                    else
                    {
                        Prompt = "扳机　把豆子倒进桶里";
                    }
                    return;
                }
            }
            // ---- 水龙头：对着按互动键开关（PC 左键 / VR 扳机）----
            var faucet = got ? hoverCol.GetComponentInParent<Faucet>() : null;
            if (faucet != null)
            {
                if (ActDown()) { faucet.Toggle(); Haptic(faucetHapticAmp, faucetHapticLen); }
                else Prompt = faucet.running ? "左键　关上水龙头" : "左键　拧开水龙头";
                return;
            }

            // ---- 灶台：对着柴火按互动键点火 ----
            var pot = got ? hoverCol.GetComponentInParent<BoilPot>() : null;
            if (pot != null && pm != null && pm.Index == 5)
            {
                if (!pot.Lit)
                {
                    Prompt = "左键　点柴火";
                    if (ActDown()) pot.LightUp();
                }
                else if (pot.Boiled)
                {
                    Prompt = "豆浆烧开了，等它走完";
                }
                else
                {
                    Prompt = "豆浆 " + Mathf.RoundToInt(pot.Temperature) + "°C";
                }
                return;
            }

            // ---- 拿铁锅往模具里倒豆花 ----
            var ps = got ? hoverCol.GetComponentInParent<PressStation>() : null;
            // 模具本体没有碰撞体，射线常常打不到它；只要瞄着当前工序目标、距离够，就认这个目标上的 PressStation
            if (ps == null && pm != null && pm.Index == 8 && pm.CurrentTarget != null
                && Vector3.Distance(cam.transform.position, pm.CurrentTarget.position) <= reach)
                ps = pm.CurrentTarget.GetComponentInChildren<PressStation>(true);
            if (ps == null && pm != null && pm.Index == 8) ps = FindObjectOfType<PressStation>();
            if (ps != null && Holding("铁锅")
                && pm != null && pm.Index == 8 && !ps.Poured)
            {
                Prompt = "左键　倒进模具";
                if (ActDown())
                {
                    ps.PourIn();
                    pm.AddFixed(0.3f);   // 倒豆花占三成，压三下占三成，拿走压板占四成
                }
                return;
            }

            // ---- 挑坏豆 ----
            if (ActDown() && got)
            {
                var bean = hoverCol.GetComponentInParent<BadBean>();
                if (bean != null)
                {
                    bean.Pick();
                    Haptic(pickBeanHapticAmp, pickBeanHapticLen);
                    return;
                }
            }

            // ---- 拿 / 放：用 XRI 时这段不执行（由 XriGrabLink 回填 heldLeft/heldRight）----
            if (!grabByXRI && GripDown())
            {
                if (heldLeft != null) Drop(ref heldLeft);
                else Primary(true, ref heldLeft, handLeft, hoverHold, hoverLiquid, hoverScoop);
            }

            TickProgress(pm, onTarget, hoverLiquid);
        }

        bool IsStepTarget(Transform t)
        {
            ProcessManager pm = ProcessManager.I;
            if (pm == null || pm.Finished || pm.CurrentTarget == null || t == null) return false;
            if (t == pm.CurrentTarget || t.IsChildOf(pm.CurrentTarget)) return true;
            // 目标是个挂在根下的部件时，对着同一个根的其他部位也算（比如石磨的底盘）
            return t.IsChildOf(pm.CurrentTarget.root);
        }

        // ---- 输入封装：PC 鼠标键盘 + VR 手柄，任一成立就算按下 ----
        bool ActDown() { return actDownNow; }
        bool ActHeld() { return actHeldNow; }
        bool GripDown() { return gripDownNow; }

        // ---- 震动：只给「不经过 XRI 抓取」的动作补 ----
        // 抓取 / 松手 / 手碰物体 由手柄上的 XR Direct Interactor 自己震，这里绝不介入，避免震两下
        Transform HapticHand()
        {
            if (!HandMode) return null;
            if (activeSide == 0) return vrHandLeft;
            if (activeSide == 1) return vrHandRight;
            return null;
        }

        void Haptic(float amplitude, float duration)
        {
            Haptic(null, amplitude, duration);
        }

        /// <summary>hand 传 null 就用当前正在操作的那只手。</summary>
        void Haptic(Transform hand, float amplitude, float duration)
        {
            if (!hapticEnabled) return;
            Haptics.Pulse(hand != null ? hand : HapticHand(), amplitude, duration);
        }

        void Primary(bool emptyHand, ref Holdable slot, Transform hand,
                     Holdable hoverHold, LiquidContainer hoverLiquid, Scoop hoverScoop)
        {
            if (!emptyHand) return;
            if (hoverHold != null)
            {
                var it = hoverHold.GetComponentInParent<Interactable>();
                if (it != null && !it.canGrab) return;   // 组件说了不能拿
            }

            // 手上有勺子，看着液体 → 舀
            Scoop mine = HeldScoop();
            if (mine != null && hoverLiquid != null)
            {
                if (mine.hasLiquid) mine.TryPour(hoverLiquid);   // 有浆就倒回去
                else mine.TryScoop(hoverLiquid);                 // 没浆就舀一勺
                return;
            }

            if (hoverHold != null && hand != null)
            {
                slot = hoverHold;
                slot.PickUp(hand);
            }
        }

        Scoop HeldScoop()
        {
            if (heldLeft != null)
            {
                var s = heldLeft.GetComponent<Scoop>();
                if (s != null) return s;
            }
            if (heldRight != null)
            {
                var s2 = heldRight.GetComponent<Scoop>();
                if (s2 != null) return s2;
            }
            return null;
        }

        void Drop(ref Holdable slot)
        {
            if (slot == null) return;
            slot.Drop(cam.transform.forward * 0.4f);
            slot = null;
        }

        /// <summary>XRI 抓取/松手时回填左右手，side：0=左，1=右。</summary>
        public void SetHeld(int side, Holdable h)
        {
            if (side == 0) heldLeft = h;
            else heldRight = h;
        }

        public Holdable GetHeld(int side)
        {
            return side == 0 ? heldLeft : heldRight;
        }

        /// <summary>第一次用到时按名字自动找点 / 区域，省得 Inspector 漏拖。</summary>
        void EnsurePourRefs(Holdable basket)
        {
            if (pourRefsTried) return;
            if (Time.unscaledTime < pourRefsRetryAt) return;

            if (beanPourPoint == null)
            {
                var point = BeanPourPointOf(basket);
                if (point != null) beanPourPoint = point;
            }

            if (beanPourZone == null)
            {
                foreach (var t in FindObjectsOfType<Transform>(true))
                {
                    if (!t.name.StartsWith("水桶A")) continue;
                    foreach (var c in t.GetComponentsInChildren<Collider>(true))
                    {
                        if (!c.name.Contains("倒豆")) continue;
                        beanPourZone = c;
                        break;
                    }
                    if (beanPourZone != null) break;
                }
            }

            if (beanPourPoint == null || beanPourZone == null)
            {
                Debug.LogWarning("[Tofu] 倒豆点或倒豆区没找到，第 0 步倒豆会失效");
                pourRefsRetryAt = Time.unscaledTime + 1f;   // 还没建好就每秒再找一次
            }
            else
            {
                pourRefsTried = true;
            }
        }

        /// <summary>簸箕上的倒豆点。</summary>
        Transform BeanPourPointOf(Holdable basket)
        {
            if (beanPourPoint != null) return beanPourPoint;
            if (basket == null) return null;
            foreach (var t in basket.GetComponentsInChildren<Transform>(true))
                if (t.name.Contains("倒豆点")) return t;
            return null;
        }

        /// <summary>点是否在区域内：用 Collider.ClosestPoint，触发器同样有效，不依赖物理事件。</summary>
        bool BeanPourZoneHolds(Transform point, Collider zone)
        {
            Vector3 p = point.position;
            return (zone.ClosestPoint(p) - p).sqrMagnitude < 0.000001f;
        }

        /// <summary>区域挂在哪个桶下面，就往哪个桶里倒。</summary>
        Transform BucketOf(Collider zone)
        {
            if (zone == null) return null;
            for (var t = zone.transform; t != null; t = t.parent)
                if (t.name.StartsWith("水桶")) return t;
            return zone.transform;
        }

        /// <summary>把桌上的豆堆搬进桶里：挂到桶下面、缩到桶口以内。</summary>
        void PourBeansInto(Transform bucket)
        {
            // 1. 簸箕里的豆堆：隐藏
            var src = GameObject.Find("豆堆");
            if (src != null) src.SetActive(false);

            // 2. 桶里：克隆模板实例
            if (bucketPileTemplate == null)
            {
                Debug.LogWarning("[Tofu] 没有指定 bucketPileTemplate，桶里不会出现豆堆");
                return;
            }

            var inst = Instantiate(bucketPileTemplate, bucket);
            inst.name = "豆堆_桶里";
            inst.SetActive(true);
            inst.transform.localPosition = new Vector3(0f, 0.10f, 0f);
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;

            bucketPile = inst;
            Debug.Log("[Tofu] 豆子倒进 " + bucket.name);
        }

        void SwapToSoaked(Transform bucket)
        {
            if (soakedPileTemplate == null)
            {
                Debug.LogWarning("[Tofu] 没有指定 soakedPileTemplate，豆子不会变泡发");
                return;
            }

            // 藏掉干豆堆（不删，重播时场景重载会自己回来）
            if (bucketPile != null) bucketPile.SetActive(false);

            var inst = Instantiate(soakedPileTemplate);
            inst.name = "泡发豆_桶里";
            inst.SetActive(true);
            inst.transform.position = soakedPileTemplate.transform.position;
            inst.transform.rotation = soakedPileTemplate.transform.rotation;
            inst.transform.localScale = soakedPileTemplate.transform.localScale;
            inst.transform.SetParent(bucket, true);

            bucketPile = inst;
            // 让木勺改指向新克隆出来的这堆（原来的 pileRoot 是关着的模板）
            var scoops = FindObjectsOfType<BeanScoop>(true);
            for (int i = 0; i < scoops.Length; i++) scoops[i].SetPileRoot(inst.transform);

            // 水被豆子吸干：桶里的液面隐藏，并清零水位
            var lc = bucket.GetComponentInChildren<LiquidContainer>();
            if (lc != null)
            {
                lc.fill01 = 0f;
                if (lc.surface != null) lc.surface.gameObject.SetActive(false);
            }

            Debug.Log("[Tofu] 豆子泡发完成");
        }

        void BuildPrompt(ProcessManager pm, Holdable hoverHold, LiquidContainer hoverLiquid,
                         Scoop hoverScoop, bool onTarget)
        {
            Scoop mine = HeldScoop();

            if (mine != null && hoverLiquid != null)
            {
                Prompt = mine.hasLiquid
                    ? "左键　把" + hoverLiquid.liquidName + "倒回去"
                    : "左键　舀一勺" + hoverLiquid.liquidName;
                return;
            }

            if (onTarget && pm != null && !pm.Finished
                && (HoverObject == null || !HoverObject.name.StartsWith("豆堆")))
            {
                Prompt = pm.stepHint[pm.Index];
                return;
            }

            if (hoverHold != null)
            {
                // 手上已经有东西时，E 是放下，不是再拿一件
                if (HeldTool != null)
                {
                    Prompt = "E　放下 " + HeldTool.label + "　（先放下再拿别的）";
                    return;
                }
                Prompt = "E　拿起 " + hoverHold.label;
                return;
            }

            if (HeldTool != null)
            {
                Prompt = "E　放下 " + HeldTool.label;
                return;
            }

            if (mine != null)
            {
                Prompt = mine.hasLiquid ? "勺里有浆　看着容器按左键倒" : "木勺　去找液面舀一勺";
                return;
            }

            Prompt = "";
        }

        void TickProgress(ProcessManager pm, bool onTarget, LiquidContainer hoverLiquid)
        {
            Advancing = false;
            if (pm == null || pm.Finished) return;

            bool lmb = ActHeld();
            bool lmbDown = ActDown();
            float swirl = Mathf.Abs(Input.GetAxis("Mouse X")) + Mathf.Abs(Input.GetAxis("Mouse Y"));

            switch (pm.Index)
            {
                // 浸泡、蹲脑：等时间走完
                case 2:
                case 7:
                    pm.AddProgress(Time.deltaTime / pm.StepDuration);
                    return;

                // 磨浆：按住互动键转磨（PC 左键 / VR 扳机）；没放桶就转不动
                case 3:
                    {
                        var m = FindObjectOfType<MillGrinder>();
                        if (m != null)
                        {
                            bool canTurn = m.Hopper > 0 && (!m.NeedBucket || m.HasBucket);
                            m.SetGrinding(onTarget && lmb && canTurn);

                            if (onTarget)
                            {
                                if (m.Empty) Prompt = "磨眼里没豆子了";
                                else if (m.NeedBucket && !m.HasBucket) Prompt = "先把木桶B 放到出浆口下面";
                            }

                            Advancing = onTarget && lmb && canTurn;

                            if (debugAim && Time.time - lastMillLog > 1f)
                            {
                                lastMillLog = Time.time;
                                Debug.Log("[Tofu] 磨浆 onTarget=" + onTarget + " lmb=" + lmb +
                                          " hopper=" + m.Hopper + " needBucket=" + m.NeedBucket +
                                          " hasBucket=" + m.HasBucket + " canTurn=" + canTurn +
                                          " rotateParts=" + (m.rotateParts != null ? m.rotateParts.Length : -1));
                            }
                        }
                        return;
                    }

                // 选豆：进度只来自"点掉坏豆"和"倒豆入桶"，这里不再兜底
                case 0:
                    return;

                // 洗豆注水：把桶放到水龙头下面接水，水位涨满就过；不再对着桶按左键
                case 1:
                    {
                        var c = pm.CurrentTarget != null
                              ? pm.CurrentTarget.GetComponentInChildren<LiquidContainer>()
                              : null;
                        if (c != null && c.fill01 > pm.Progress)
                            pm.AddFixed(c.fill01 - pm.Progress);   // 进度条 = 水位，不受倍速影响
                        Advancing = c != null && c.fill01 > 0.02f;
                        return;
                    }

                // 过滤：进度由簸箕的漏斗数决定，不再按住连点
                case 4:
                {
                    var st = pm.CurrentTarget != null
                             ? pm.CurrentTarget.GetComponentInChildren<FilterStation>()
                             : null;
                    if (st != null && st.Progress > pm.Progress)
                        pm.AddFixed(st.Progress - pm.Progress);
                    return;
                }

                // 煮浆：读锅里的温度进度
                case 5:
                {
                    var b = pm.CurrentTarget != null
                            ? pm.CurrentTarget.GetComponentInChildren<BoilPot>()
                            : null;

                    // 兜底：目标没配好也能跑（整场只有一个锅）
                    if (b == null) b = Object.FindObjectOfType<BoilPot>();

                    if (b != null && b.Progress01 > pm.Progress)
                        pm.AddFixed(b.Progress01 - pm.Progress);

                    Advancing = b != null && b.Lit;
                    return;
                }

                // 点卤：手持卤水壶，按住淋，锅里的浆液跟着涨
                case 6:
                    {
                        Holdable held = heldLeft != null ? heldLeft : heldRight;
                        if (held != null && held.label == "卤水壶" && lmb && (onTarget || hoverLiquid != null))
                        {
                            if (hoverLiquid != null) hoverLiquid.Add(Time.deltaTime * 0.25f);
                            pm.AddProgress(Time.deltaTime / pm.StepDuration);
                            Advancing = true;
                        }
                        return;
                    }

                case 8:
                {
                    var ps = pm.CurrentTarget != null
                             ? pm.CurrentTarget.GetComponentInChildren<PressStation>()
                             : null;
                    // 兜底：Target Names 没填、或模具名字不一致时，直接找场景里唯一的压榨台
                    if (ps == null) ps = Object.FindObjectOfType<PressStation>();
                    if (ps == null)
                    {
                        Prompt = "场景里找不到 PressStation（模具）";
                        return;
                    }

                    pressLogTimer -= Time.deltaTime;
                    if (pressLogTimer <= 0f)
                    {
                        pressLogTimer = 1f;
                        Debug.Log("[Tofu] 第9步 poured=" + ps.Poured + " clicks=" + ps.Clicks
                                  + " pressed=" + ps.Pressed + " held=" + ps.PlateHeld
                                  + " onMold=" + ps.PlateOnMold
                                  + " plate[" + ps.PlateDebug + "]"
                                  + " progress=" + pm.Progress.ToString("F2"));
                    }

                    ps.Tick();

                    if (!ps.Poured)            { Prompt = "E　拿起铁锅，把豆花倒进模具"; return; }
                    if (!ps.Pressed && !ps.PlateOnMold) { Prompt = "把压板放到模具上"; return; }
                    if (!ps.Pressed)
                    {
                        Prompt = "左键　按压板（" + ps.Clicks + "/" + ps.pressClicks + "）";
                        if (lmbDown)
                        {
                            ps.PressOnce();
                            pm.AddFixed(0.3f / Mathf.Max(1, ps.pressClicks));
                        }
                        Advancing = true;
                    }
                    else if (ps.PlateHeld)
                    {
                        // 压完再拿起压板 → 豆花变豆腐，这一步收尾
                        ps.ShowTofu();                       // 先让豆腐出现，再补进度（否则进到下一步就没人调它了）
                        if (pm.Progress < 1f) pm.AddFixed(1f - pm.Progress);
                        Prompt = "豆腐出来了";
                    }
                    else Prompt = "E　拿起压板，豆花就成豆腐了";
                    return;
                }

                case 9:
                {
                    var ps = pm.CurrentTarget != null
                             ? pm.CurrentTarget.GetComponentInChildren<PressStation>()
                             : null;
                    if (ps != null && ps.tofuBlock != null && ps.tofuBlock.activeSelf)
                    {
                        pm.AddFixed(1f);
                        Prompt = "豆腐做好了";
                    }
                    else Prompt = "把压板拿起来";

                    return;
                }
            }
        }
    }
}
