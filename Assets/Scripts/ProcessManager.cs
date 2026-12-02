using UnityEngine;

namespace Tofu
{
    /// <summary>
    /// 演示的十道工序状态机。
    /// 每道工序只有一个"完成度"（0-1），满了就进入下一步。
    /// 每道工序都有当前目标物体（用于提示和高亮）；进度来源各不相同：多数靠互动键，浸泡与蹲脑按时间自动走。
    /// </summary>
    public class ProcessManager : MonoBehaviour
    {
        public static ProcessManager I;

        public string[] stepNames =
        {
            "选豆", "洗豆注水", "浸泡", "磨浆", "过滤",
            "煮浆", "点卤", "蹲脑", "压榨", "脱模"
        };

        [Tooltip("测试用倍速：进度条按这个倍数走，正式版设为 1")]
        public float speed = 3f;

        // 时间预算（秒），与策划案表 4 一致
        public float[] stepSeconds = { 30f, 40f, 10f, 70f, 50f, 80f, 60f, 25f, 45f, 30f };

        // 进度条满了以后给的一句话
        public string[] stepDone =
        {
            "豆子挑干净了，可以下水", "水位够了，泡一夜", "一夜过去，豆子泡开了",
            "浆磨够了，可以滤", "浆滤净了，可以煮", "煮透了，可以点卤",
            "卤水点住了，静置", "豆花凝住了，可以入模", "压到位了，可以脱模", "一块豆腐，成了"
        };

        // 提示条（一句话，20 字内）
        public string[] stepHint =
        {
            "按互动键挑掉坏豆，再把豆子倒进木桶", "把桶拿到水龙头底下，按互动键拧开水", "等一下，一夜就过去了",
            "舀豆倒进磨眼，接浆桶放好，按住互动键转磨", "把架子架到铁锅上，再放簸箕，然后舀豆浆", "对着灶台按互动键点火，等待豆浆沸腾",
            "拿起卤水壶，对着锅按住互动键淋", "什么都别做，等它凝住", "拿起铁锅把豆花倒进模具，再放压板压紧",
            "拿起压板，看看豆腐"
        };

        // 秘籍：这一道怎么做
        public string[] stepHow =
        {
            "簸箕里是干黄豆。按互动键把坏豆一颗颗挑掉，挑多挑少都能过，挑干净了后面整齐些。挑完把簸箕上的倒豆点伸到木桶上方，按互动键把豆子倒进去。", "豆子倒进桶里后，把桶挪到水龙头下面，按互动键拧开龙头；水面到内壁刻度线就算够，水多水少都不影响成败。", "浸泡是真实的一夜。这里用黑场加一行字带过，十来秒就过去了。",
            "木勺到桶里舀豆：VR 用勺上的检测点碰豆层，PC 对着泡发豆按左键。把豆子倒进磨眼（VR 碰磨盘上方，PC 对着磨盘按左键），再把接浆桶推到出浆口下方，按住互动键转磨。磨盘转一圈入料口少一层，第二圈起出浆流进桶里。", "把磨好的豆浆舀进架在铁锅上的簸箕，豆浆滤进铁锅，豆渣留在簸箕里。", "生豆浆含皂苷，八十多度会冒大量泡沫，那是假沸。要真的滚开并保持一会儿才算熟。",
            "豆浆降到八十度上下，分几次淋入卤水，一边淋一边搅。看到细小的絮状物出现就停手。", "点完卤什么都不做，静置一会儿，蛋白质自己会连成豆花。", "豆花舀进铺了纱布的模具，包好、盖板；拿起铁锅把豆花倒进模具，再放上压板连续按互动键压下去，水从缝里流出来。",
            "拿起压板，豆花就变成豆腐；掀开纱布切一刀，看看断面——到这儿这一锅就算走完了。"
        };

        // 秘籍：为什么这么做
        public string[] stepScience =
        {
            "黄豆里混着瘪豆和虫眼豆，它们出浆少、颜色也暗。古人靠手挑，一簸箕一簸箕地筛。",
            "干豆吸水会胀到两倍大。水不够，豆子吸不满，磨出来就粗。",
            "泡豆是让蛋白质吸水软化，磨的时候才容易被磨细。夏天短、冬天长，古法看的是豆子捏得开不开。",
            "石磨靠上下两扇磨盘的磨齿把豆子碾碎。转速太快会发热，反而把蛋白质烫坏；慢而匀才是对的。",
            "豆浆里混着豆渣，喝起来会涩。纱布越细、挤得越净，豆浆越滑。",
            "皂苷遇热起泡，泡沫把热气盖住，看着像开了其实只有八十多度。没煮透的豆浆会让人闹肚子。",
            "卤水里的钙镁离子会把蛋白质拉在一起，形成网状的凝块。点多了网太密，口感偏老；点少了网太松，不成形。",
            "凝块长大需要时间，搅动会把刚连起来的网打散，所以要静置。",
            "压榨是把凝块之间的水挤出去。压得越久越紧实，压得短就嫩。",
            "刚做好的豆腐断面细腻、有光。切面能看出压得匀不匀。"
        };

        // 当前工序的目标物体名：先找服务该步的 Interactable，找不到再按这个名字在场景里找
        public string[] targetNames =
        {
            "簸箕", "水桶A", "水桶A", "磨盘转轴", "纱布台",
            "铁锅", "卤水壶", "模具", "压板", "豆腐"
        };

        public int Index { get; private set; }
        /// <summary>当前工序内部的小步序号，0 起算；换工序时归零</summary>
        public int SubIndex { get; private set; }
        /// <summary>由玩家身上的 Interactor 控制：勾上后在 Console 打小步变化</summary>
        public static bool DebugSub = false;

        /// <summary>由交互脚本设置：这道工序进行到第几个小步了</summary>
        public void SetSub(int sub)
        {
            if (SubIndex == sub) return;
            int from = SubIndex;
            SubIndex = sub;
            if (DebugSub)
                Debug.Log("[Tofu] 第 " + (Index + 1) + " 步　小步 " + from + " → " + sub);
        }
        public float Progress { get; private set; }
        public bool Finished { get { return Index >= stepNames.Length; } }
        public Transform CurrentTarget { get; private set; }
        public string CurrentDoneText { get { return Finished ? "演示结束，可以重播" : stepDone[Index]; } }

        void Awake()
        {
            I = this;
        }

        void Start()
        {
            ResolveTarget();
        }

        void ResolveTarget()
        {
            CurrentTarget = null;
            if (Finished) return;
            // 优先按 Interactable 组件找（Inspector 里能看见），找不到再退回按名字找
            var it = Tofu.Interactable.FindForStep(Index);
            if (it != null) { CurrentTarget = it.transform; return; }

            string n = targetNames[Index];
            if (string.IsNullOrEmpty(n)) { CurrentTarget = null; return; }   // 空名字 = 这一步自动走
            GameObject go = GameObject.Find(n);
            if (go != null) CurrentTarget = go.transform;
            else Debug.LogWarning("[Tofu] 第 " + (Index + 1) + " 步找不到目标物：" + n);
        }

        public float StepDuration
        {
            get { return Finished ? 1f : Mathf.Max(1f, stepSeconds[Index]); }
        }

        /// <summary>推进当前工序的完成度。delta 为 0-1 的比例增量。</summary>
        public void AddProgress(float delta)
        {
            if (Finished || delta <= 0f) return;
            Progress += delta * Mathf.Max(0.1f, speed);
            if (Progress >= 1f)
            {
                Progress = 1f;
                Advance();
            }
        }

        /// <summary>离散事件用（点一下、倒一次）：不受测试倍速影响。</summary>
        public void AddFixed(float delta)
        {
            if (Finished || delta <= 0f) return;
            Progress += delta;
            if (Progress >= 1f)
            {
                Progress = 1f;
                Advance();
            }
        }

        void Update()
        {
            // 测试时按 = 切换 1 / 2 / 3 / 6 倍速
            if (Input.GetKeyDown(KeyCode.Equals) || Input.GetKeyDown(KeyCode.KeypadPlus))
            {
                speed = speed >= 6f ? 1f : speed * 2f;
                Debug.Log("[Tofu] 进度倍速 = " + speed + "x");
            }
        }

        void Advance()
        {
            Index++;
            Progress = 0f;
            SubIndex = 0;
            ResolveTarget();
        }

        public void Restart()
        {
            Index = 0;
            Progress = 0f;
            ResolveTarget();
        }
    }
}
