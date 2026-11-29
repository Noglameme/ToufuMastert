using UnityEngine;
using UnityEditor;

namespace Tofu.EditorTools
{
    /// <summary>把 BoxCollider 自动贴到模型的实际包围盒上。</summary>
    public static class AutoFitCollider
    {
        [MenuItem("豆腐仙人/工具/碰撞箱贴合模型 %#b")]
        static void FitSelected()
        {
            var gos = Selection.gameObjects;
            if (gos == null || gos.Length == 0)
            {
                Debug.LogWarning("[Fit] 先在 Hierarchy 里选中要处理的物体（可多选）");
                return;
            }

            int n = 0;
            foreach (var go in gos)
            {
                if (Fit(go)) n++;
            }
            Debug.Log("[Fit] 已贴合 " + n + " 个物体");
        }

        /// <summary>给单个物体贴合（也供别的脚本调用）</summary>
        public static bool Fit(GameObject go)
        {
            if (go == null) return false;

            var t = go.transform;
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return false;

            // 在“本物体的局部空间”里累计包围盒：
            // 把每个 Renderer 世界包围盒的 8 个角点换算到局部，再取 min/max。
            bool has = false;
            Vector3 min = Vector3.zero, max = Vector3.zero;

            foreach (var r in renderers)
            {
                // 跳过不该参与碰撞的渲染器
                if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                if (!r.enabled) continue;

                Bounds wb = r.bounds;
                Vector3 c = wb.center, e = wb.extents;

                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = c + new Vector3(
                        (i & 1) == 0 ? -e.x : e.x,
                        (i & 2) == 0 ? -e.y : e.y,
                        (i & 4) == 0 ? -e.z : e.z);

                    Vector3 local = t.InverseTransformPoint(corner);

                    if (!has) { min = max = local; has = true; }
                    else
                    {
                        min = Vector3.Min(min, local);
                        max = Vector3.Max(max, local);
                    }
                }
            }

            if (!has) return false;

            var box = go.GetComponent<BoxCollider>();
            if (box == null) box = go.AddComponent<BoxCollider>();

            box.center = (min + max) * 0.5f;
            box.size   = max - min;

            EditorUtility.SetDirty(box);
            return true;
        }
    }
}