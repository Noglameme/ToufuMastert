using System.Collections;
using UnityEditor;
using UnityEngine;
using Tofu;

namespace Tofu.EditorTools
{
    /// <summary>
    /// 一键自检：只检查"压榨"和"过滤"两道工序的判定闸门能不能被满足。
    /// 用法：先进 Play 模式，再点菜单 豆腐仙人/工具/自检：压榨与过滤。
    /// 检查完自动退出 Play 模式，场景里的临时改动不会保存。
    /// </summary>
    static class TofuSelfTest
    {
        [MenuItem("豆腐仙人/工具/自检：压榨与过滤")]
        static void Run()
        {
            if (!EditorApplication.isPlaying)
            {
                Debug.LogError("[自检] 请先进入 Play 模式（▶）再点这个菜单");
                return;
            }
            var go = new GameObject("~TofuSelfTest");
            go.AddComponent<SelfTestRunner>();
        }
    }

    class SelfTestRunner : MonoBehaviour
    {
        int pass, fail;

        void Start()
        {
            StartCoroutine(Run());
        }

        void Check(string what, bool ok, string detail = "")
        {
            if (ok) { pass++; Debug.Log("[自检] ✔ " + what + (detail.Length > 0 ? "　" + detail : "")); }
            else { fail++; Debug.LogError("[自检] ✘ " + what + (detail.Length > 0 ? "　" + detail : "")); }
        }

        static Bounds BoundsOf(Transform t)
        {
            var rs = t.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(t.position, Vector3.one * 0.3f);
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        IEnumerator Run()
        {
            Debug.Log("[自检] 开始");
            yield return null;

            var ps = Object.FindObjectOfType<PressStation>();
            var fs = Object.FindObjectOfType<FilterStation>();

            // ---------- 压榨 ----------
            if (ps == null) Check("找到 PressStation", false, "场景里没有");
            else
            {
                Check("PressStation 引用齐全",
                      ps.plate != null && ps.tofuMold != null && ps.tofuBlock != null,
                      "plate=" + (ps.plate != null ? ps.plate.name : "缺")
                      + " 豆花=" + (ps.tofuMold != null ? ps.tofuMold.name : "缺")
                      + " 豆腐=" + (ps.tofuBlock != null ? ps.tofuBlock.name : "缺"));

                ps.PourIn();
                yield return null;
                Check("倒豆花后 Poured", ps.Poured,
                      "豆花显示=" + (ps.tofuMold != null && ps.tofuMold.activeSelf));

                // 压板送到模具正上方 0.25m
                Vector3 onMold = ps.transform.position + new Vector3(0f, 0.25f, 0f);
                ps.plate.position = onMold;
                yield return null;
                Check("压板放到模具上方 PlateOnMold", ps.PlateOnMold,
                      "相对位置=" + (ps.plate.position - ps.transform.position).ToString("F2"));

                float y0 = ps.plate.position.y;
                for (int i = 0; i < ps.pressClicks; i++)
                {
                    ps.plate.position = onMold + Vector3.up * (y0 - onMold.y); // 不让重力提前吃掉判定
                    ps.PressOnce();
                    yield return null;
                }
                Check("连点三下 Pressed", ps.Pressed,
                      "Clicks=" + ps.Clicks + "/" + ps.pressClicks
                      + " 压板累计下降=" + (y0 - ps.plate.position.y).ToString("F3"));

                // 模拟"拿在手上"：Interactor 就是在 PlateHeld 时调 ShowTofu
                var h = ps.plate.GetComponent<Holdable>();
                if (h == null) h = ps.plate.GetComponentInParent<Holdable>();
                if (h != null) h.MarkHeld();
                yield return null;
                Check("压板拿起 PlateHeld", ps.PlateHeld, "holdable=" + (h != null ? h.name : "缺"));
                ps.ShowTofu();
                yield return null;
                Check("豆腐出现 tofuBlock 激活", ps.tofuBlock != null && ps.tofuBlock.activeSelf,
                      "豆花已隐藏=" + (ps.tofuMold != null && !ps.tofuMold.activeSelf));
                if (h != null) h.MarkReleased();
                yield return null;
            }

            // ---------- 过滤 ----------
            if (fs == null) Check("找到 FilterStation", false, "场景里没有");
            else
            {
                Check("FilterStation 引用齐全",
                      fs.rack != null && fs.basket != null && fs.potAnchor != null,
                      "rack=" + (fs.rack != null ? fs.rack.name : "缺")
                      + " basket=" + (fs.basket != null ? fs.basket.name : "缺")
                      + " pot=" + (fs.potAnchor != null ? fs.potAnchor.name : "缺"));

                if (fs.rack != null && fs.potAnchor != null)
                {
                    // 架子放到锅心偏 0.5m（在 0.80 吸附半径内，超出 0.45 的判定半径）看它会不会自己吸正
                    Bounds rb = BoundsOf(fs.rack);
                    Vector3 pot = fs.potAnchor.position;
                    fs.rack.position += new Vector3(pot.x + 0.5f - rb.center.x,
                                                    pot.y + 0.6f - rb.center.y,
                                                    pot.z - rb.center.z);
                    yield return null;
                    yield return null;
                    yield return null;
                    Bounds rb2 = BoundsOf(fs.rack);
                    float flat = new Vector2(rb2.center.x - pot.x, rb2.center.z - pot.z).magnitude;
                    Check("架子放下后 RackOk", fs.RackOk,
                          "水平误差=" + flat.ToString("F3") + "（判定≤0.45，吸附≤0.80）"
                          + " 架子Y=" + fs.rack.position.y.ToString("F2"));
                }

                if (fs.basket != null && fs.basketSlot != null)
                {
                    Bounds bb = BoundsOf(fs.basket.transform);
                    Vector3 slot = fs.basketSlot.position;
                    fs.basket.transform.position += new Vector3(slot.x - bb.center.x, 0f, slot.z - bb.center.z);
                    yield return null;
                    yield return null;
                    Check("簸箕罩住 Basket Slot 后 BasketOk", fs.BasketOk,
                          "水平误差=" + new Vector2(BoundsOf(fs.basket.transform).center.x - slot.x,
                                                   BoundsOf(fs.basket.transform).center.z - slot.z).magnitude.ToString("F3")
                          + "（判定≤" + fs.basketRadius.ToString("F2") + "）");
                    Check("两道闸门都过 CanReceive", fs.CanReceive,
                          "RackOk=" + fs.RackOk + " BasketOk=" + fs.BasketOk);
                }
            }

            Debug.Log("[自检] 结束：通过 " + pass + "，失败 " + fail);
            yield return new WaitForSeconds(1.0f);
            EditorApplication.isPlaying = false;   // 退出 Play，临时改动丢弃
        }
    }
}
