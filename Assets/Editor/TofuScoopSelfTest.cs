using System.Collections;
using UnityEngine;
using UnityEditor;

namespace Tofu.EditorTools
{
    /// <summary>
    /// 自检：VR 触碰舀豆。在 Play 模式下执行，模拟「木勺被拿起、检测点插进最上层豆子」，
    /// 看那一层是否消失、勺上是否出现豆子。只改运行时状态，不动场景。
    /// </summary>
    public static class TofuScoopSelfTest
    {
        [MenuItem("豆腐仙人/工具/自检：VR 触碰舀豆")]
        static void Run()
        {
            if (!Application.isPlaying)
            {
                Debug.LogError("[自检] 先进入 Play 模式，再执行这个菜单");
                return;
            }
            var go = new GameObject("~TofuScoopSelfTest");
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
                var hold = scoop != null ? scoop.GetComponent<Holdable>() : null;
                Check("找到 BeanScoop", scoop != null, scoop != null ? scoop.name : "场景里没有");
                if (scoop == null) { Finish(); yield break; }

                Check("touchPoint 已接线", scoop.touchPoint != null,
                    scoop.touchPoint != null ? scoop.touchPoint.name + " pos=" + scoop.touchPoint.position.ToString("F3") : "空");

                // 找豆堆（现在是关着的，用 FindObjectsOfTypeAll 才找得到）
                Transform pile = null;
                foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
                {
                    if (t.name == "木桶_豆堆_泡发") { pile = t; break; }
                }
                Check("找到 木桶_豆堆_泡发", pile != null);
                if (pile == null) { Finish(); yield break; }

                pile.gameObject.SetActive(true);
                yield return null;
                Check("豆层已激活", scoop.LayersLeft > 0, "LayersLeft=" + scoop.LayersLeft);
                int baseLayers = scoop.LayersLeft;

                // 测试时绕过工序限制；被拿起用 MarkHeld 模拟
                int[] savedSteps = scoop.onlySteps;
                bool savedNeedsHold = scoop.touchNeedsHold;
                scoop.onlySteps = new int[0];
                scoop.touchNeedsHold = true;
                if (hold != null) hold.MarkHeld();

                var rb = scoop.GetComponent<Rigidbody>();
                bool savedKin = rb != null && rb.isKinematic;
                if (rb != null) rb.isKinematic = true;

                // 找最上面一层，把检测点挪到它的中心
                int top = -1;
                for (int i = scoop.layers.Length - 1; i >= 0; i--)
                {
                    if (scoop.layers[i] != null && scoop.layers[i].gameObject.activeSelf) { top = i; break; }
                }
                Check("找到最上面一层", top >= 0, "index=" + top);

                if (top >= 0 && scoop.touchPoint != null)
                {
                    // —— 第一勺：默认两勺一层，所以只装满勺子，不少层 ——
                    scoop.transform.position += BeanScoop.BoundsOf(scoop.layers[top]).center - scoop.touchPoint.position;
                    yield return new WaitForSecondsRealtime(0.4f);

                    Check("第一勺：勺子装满", scoop.HasBeans, "HasBeans=" + scoop.HasBeans);
                    Check("第一勺：豆层还在", scoop.LayersLeft == baseLayers, "LayersLeft=" + scoop.LayersLeft + "（应为 " + baseLayers + "）");

                    // 倒掉勺上的豆子，再碰一次 —— 第二勺就该少一层
                    scoop.Clear();
                    yield return new WaitForSecondsRealtime(0.5f);

                    Check("第二勺：整层消失", !scoop.layers[top].gameObject.activeSelf,
                        "第 " + (top + 1) + " 层 activeSelf=" + scoop.layers[top].gameObject.activeSelf);
                    Check("少了一层", scoop.LayersLeft == baseLayers - 1, "LayersLeft=" + scoop.LayersLeft + "（应为 " + (baseLayers - 1) + "）");
                    Check("勺上出现豆子", scoop.beansOnLadle != null && scoop.beansOnLadle.activeSelf,
                        scoop.beansOnLadle != null ? "activeSelf=" + scoop.beansOnLadle.activeSelf : "未指派");
                    Check("HasBeans=true", scoop.HasBeans);
                }

                // 还原（只还原运行时状态；场景里那一层本来就没变）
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
