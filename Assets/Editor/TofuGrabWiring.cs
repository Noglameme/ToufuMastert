using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using Tofu;

namespace Tofu.EditorTools
{
    /// <summary>
    /// 给过滤 / 压榨要用的三件道具补 XRI 抓取接线：
    /// 铁锅（拿起来倒豆花）、压板（拿起压板出豆腐）、架子（拿起来架到锅上）。
    /// 每件都补 Rigidbody + XRGrabInteractable + XriGrabLink，
    /// 并按"底下有没有碰撞体撑着"决定 Holdable.dropWithGravity：
    /// 有支撑就用重力（松手会掉），没支撑就不给重力（松手停在原地，不会穿地掉走）。
    /// 可重复执行，已接好的只做校验。
    /// </summary>
    public static class TofuGrabWiring
    {
        static readonly string[] Targets = { "铁锅", "压板", "架子" };

        [MenuItem("豆腐仙人/工具/抓取接线：铁锅·压板·架子")]
        public static void WireGrabAll()
        {
            var sb = new StringBuilder();
            sb.AppendLine("[抓取接线] ===== 开始 =====");
            int changed = 0;
            for (int i = 0; i < Targets.Length; i++)
                changed += Wire(GameObject.Find(Targets[i]), sb);

            if (changed > 0)
            {
                var scene = EditorSceneManager.GetActiveScene();
                if (!string.IsNullOrEmpty(scene.path)) EditorSceneManager.MarkSceneDirty(scene);
            }

            sb.AppendLine("[抓取接线] ===== 结束，改动 " + changed + " 处 =====");
            Debug.Log(sb.ToString());
        }

        static int Wire(GameObject go, StringBuilder sb)
        {
            if (go == null) { sb.AppendLine("---- 跳过：场景里找不到这个物体 ----"); return 0; }

            sb.AppendLine("---- " + go.name + " ----");
            int changed = 0;

            var hold = go.GetComponent<Holdable>();
            var anyCol = go.GetComponentInChildren<Collider>(true);
            if (hold == null) sb.AppendLine("  ！根上没有 Holdable：抓了也记不到手上");
            if (anyCol == null) sb.AppendLine("  ！没有任何碰撞体：手柄/射线抓不到");

            bool supported = false;
            string supportName = "无";
            if (anyCol != null)
            {
                Bounds b = WorldBounds(go);
                supported = HasSupport(go, b, out supportName);
                sb.AppendLine("  包围盒 center=" + b.center.ToString("F3") + " size=" + b.size.ToString("F3"));
                sb.AppendLine("  底下支撑=" + supportName);
            }

            // 1) Holdable：松手行为 + 提示名
            if (hold != null)
            {
                Undo.RecordObject(hold, "抓取接线");
                if (hold.dropWithGravity != supported)
                {
                    hold.dropWithGravity = supported;
                    changed++;
                }
                sb.AppendLine("  Holdable.dropWithGravity=" + supported
                    + (supported ? "（有支撑，松手会落下）" : "（无支撑，松手停在原地）"));

                if (hold.label != go.name)
                {
                    sb.AppendLine("  Holdable.label \"" + hold.label + "\" → \"" + go.name + "\"");
                    hold.label = go.name;
                    changed++;
                }
                EditorUtility.SetDirty(hold);
            }

            // 2) Interactable：只补显示名，绝不动 steps（steps 决定工序目标解析，动了会抢到别人头上）
            var it = go.GetComponent<Interactable>();
            if (it != null && string.IsNullOrEmpty(it.displayName))
            {
                Undo.RecordObject(it, "抓取接线");
                it.displayName = go.name;
                EditorUtility.SetDirty(it);
                changed++;
                sb.AppendLine("  Interactable.displayName → " + go.name);
            }

            // 3) Rigidbody
            var rb = go.GetComponent<Rigidbody>();
            if (rb == null)
            {
                Undo.AddComponent<Rigidbody>(go);
                rb = go.GetComponent<Rigidbody>();
                changed++;
                sb.AppendLine("  +Rigidbody");
            }
            if (rb != null)
            {
                Undo.RecordObject(rb, "抓取接线");
                rb.mass = 1f;
                rb.drag = 0f;
                rb.angularDrag = 0.05f;
                rb.useGravity = supported;
                rb.isKinematic = !supported;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                rb.interpolation = RigidbodyInterpolation.None;
                EditorUtility.SetDirty(rb);
                sb.AppendLine("  Rigidbody mass=1 drag=0 angularDrag=0.05 useGravity=" + supported
                    + " isKinematic=" + (!supported));
            }

            // 4) XRGrabInteractable（自带 [RequireComponent(Rigidbody)]）
            var grab = go.GetComponent<XRGrabInteractable>();
            if (grab == null)
            {
                Undo.AddComponent<XRGrabInteractable>(go);
                grab = go.GetComponent<XRGrabInteractable>();
                changed++;
                sb.AppendLine("  +XRGrabInteractable");
            }
            if (grab != null)
            {
                Undo.RecordObject(grab, "抓取接线");
                grab.useDynamicAttach = true;
                grab.matchAttachPosition = true;
                grab.matchAttachRotation = true;
                grab.snapToColliderVolume = true;
                grab.throwOnDetach = true;
                grab.forceGravityOnDetach = false;
                grab.retainTransformParent = true;
                grab.movementType = XRBaseInteractable.MovementType.VelocityTracking;
                EditorUtility.SetDirty(grab);
                sb.AppendLine("  XRGrabInteractable ok（动态锚点 / 位置旋转对齐 / 可抛掷）");
            }

            // 5) XriGrabLink：把抓取状态回填给 Interactor 的 heldLeft / heldRight
            var link = go.GetComponent<XriGrabLink>();
            if (link == null)
            {
                Undo.AddComponent<XriGrabLink>(go);
                link = go.GetComponent<XriGrabLink>();
                changed++;
                sb.AppendLine("  +XriGrabLink");
            }
            if (link != null)
            {
                Undo.RecordObject(link, "抓取接线");
                link.side = -1;
                EditorUtility.SetDirty(link);
                sb.AppendLine("  XriGrabLink.side=-1（哪只手抓就记哪只手）");
            }

            sb.AppendLine("  组件：" + ListComponents(go));
            return changed;
        }

        static string ListComponents(GameObject go)
        {
            var comps = go.GetComponents<Component>();
            var s = new StringBuilder();
            for (int i = 0; i < comps.Length; i++)
            {
                if (comps[i] == null) { s.Append("<missing> "); continue; }
                if (i > 0) s.Append(", ");
                s.Append(comps[i].GetType().Name);
            }
            return s.ToString();
        }

        static Bounds WorldBounds(GameObject go)
        {
            bool has = false;
            Bounds b = default(Bounds);

            var rs = go.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rs.Length; i++)
            {
                if (rs[i] == null || !rs[i].enabled) continue;
                if (!has) { b = rs[i].bounds; has = true; }
                else b.Encapsulate(rs[i].bounds);
            }
            if (!has)
            {
                var cs = go.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < cs.Length; i++)
                {
                    if (cs[i] == null) continue;
                    if (!has) { b = cs[i].bounds; has = true; }
                    else b.Encapsulate(cs[i].bounds);
                }
            }
            return b;
        }

        /// <summary>从包围盒底部往上偏 5cm 处往下打，看有没有别的碰撞体接住它</summary>
        static bool HasSupport(GameObject go, Bounds b, out string hitName)
        {
            hitName = "无";
            Vector3 from = new Vector3(b.center.x, b.min.y + 0.05f, b.center.z);
            RaycastHit[] hits = Physics.RaycastAll(from, Vector3.down, 0.25f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            for (int i = 0; i < hits.Length; i++)
            {
                var c = hits[i].collider;
                if (c == null || c.transform.IsChildOf(go.transform)) continue;
                if (hits[i].distance < best)
                {
                    best = hits[i].distance;
                    hitName = c.name + "（下缘下方 " + hits[i].distance.ToString("F3") + "m）";
                }
            }
            return best < float.MaxValue;
        }
    }
}
