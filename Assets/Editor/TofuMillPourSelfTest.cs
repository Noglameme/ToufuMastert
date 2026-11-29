using System.Collections;
using UnityEngine;
using UnityEditor;

namespace Tofu.EditorTools
{
    /// <summary>
    /// 自检：VR 倒豆进磨眼。Play 模式下执行，模拟「勺子上有豆子 → 检测点碰到磨盘倒豆区」，
    /// 看磨眼是否多一层、勺上豆子是否消失。只改运行时状态，不动场景。
    /// </summary>
    public static class TofuMillPourSelfTest
    {
        [MenuItem("豆腐仙人/工具/自检：VR 倒豆进磨眼")]
        static void Run()
        {
            if (!Application.isPlaying)
            {
                Debug.LogError("[自检] 先进入 Play 模式，再执行这个菜单");
                return;
            }
            var go = new GameObject("~TofuMillPourSelfTest");
            go.AddComponent<Runner>();
        }

        class Runner : MonoBehaviour
        {
            int pass, fail;

            void Check(string what, bool ok, string detail = "")
            {
                if (ok) pass++; else fail++;
                Debug.Log("[自检] " + (ok ? "✔ " : "✘ ") + what + (string.IsNullOrEmpty(detail) ? "" : "　" + detail));
            }

            IEnumerator Start()
            {
                var scoop = FindObjectOfType<BeanScoop>();
                var mill = FindObjectOfType<MillGrinder>();
                var hold = scoop != null ? scoop.GetComponent<Holdable>() : null;

                Check("找到 BeanScoop 与 MillGrinder", scoop != null && mill != null,
                    (scoop != null ? "木勺" : "无木勺") + " / " + (mill != null ? mill.name : "无石磨"));
                if (scoop == null || mill == null) { Finish(); yield break; }

                Check("millPourZone 已接线", scoop.millPourZone != null,
                    scoop.millPourZone != null
                        ? scoop.millPourZone.name + " 尺寸=" + scoop.millPourZone.bounds.size.ToString("F3")
                        : "空");
                if (scoop.millPourZone == null) { Finish(); yield break; }

                Check("autoPourIntoMill 已打开", scoop.autoPourIntoMill);

                // 让勺子上先有豆子：激活豆堆，吃掉最上面一层
                Transform pile = null;
                foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
                    if (t.name == "木桶_豆堆_泡发") { pile = t; break; }
                Check("找到 木桶_豆堆_泡发", pile != null);
                if (pile == null) { Finish(); yield break; }

                pile.gameObject.SetActive(true);
                yield return null;

                int[] savedSteps = scoop.onlySteps;
                bool savedNeedsHold = scoop.touchNeedsHold;
                scoop.onlySteps = new int[0];
                scoop.touchNeedsHold = true;
                if (hold != null) hold.MarkHeld();

                var rb = scoop.GetComponent<Rigidbody>();
                bool savedKin = rb != null && rb.isKinematic;
                if (rb != null) rb.isKinematic = true;

                int top = -1;
                for (int i = scoop.layers.Length - 1; i >= 0; i--)
                    if (scoop.layers[i] != null && scoop.layers[i].gameObject.activeSelf) { top = i; break; }

                if (top >= 0 && scoop.touchPoint != null)
                {
                    scoop.transform.position += BeanScoop.BoundsOf(scoop.layers[top]).center - scoop.touchPoint.position;
                    yield return new WaitForSecondsRealtime(0.4f);
                }
                Check("勺上已有豆子", scoop.HasBeans, "HasBeans=" + scoop.HasBeans);

                int before = mill.Hopper;
                if (scoop.touchPoint != null)
                {
                    scoop.transform.position += scoop.millPourZone.bounds.center - scoop.touchPoint.position;
                    yield return new WaitForSecondsRealtime(0.5f);
                }

                Check("磨眼多了一层", mill.Hopper == before + 1, "before=" + before + " now=" + mill.Hopper);
                Check("勺上豆子消失", !scoop.HasBeans, "HasBeans=" + scoop.HasBeans);
                Check("勺上的豆子模型已藏起", scoop.beansOnLadle != null && !scoop.beansOnLadle.activeSelf,
                    scoop.beansOnLadle != null ? "activeSelf=" + scoop.beansOnLadle.activeSelf : "未指派");

                // 还原（只还原运行时状态）
                if (rb != null) rb.isKinematic = savedKin;
                if (hold != null) hold.MarkReleased();
                scoop.onlySteps = savedSteps;
                scoop.touchNeedsHold = savedNeedsHold;
                pile.gameObject.SetActive(false);

                Finish();
            }

            void Finish()
            {
                Debug.Log("[自检] 结束：通过 " + pass + "，失败 " + fail);
                Destroy(gameObject, 0.2f);
            }
        }
    }
}
