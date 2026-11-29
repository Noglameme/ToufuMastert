using UnityEngine;
using UnityEditor;

namespace Tofu.EditorTools
{
    /// <summary>
    /// 在木勺下建一个空物体「舀豆检测点」，放在 ladle 包围盒中心，并接到 BeanScoop.touchPoint。
    /// 幂等：重复执行只会把已有的点挪回正确位置。
    /// </summary>
    public static class TofuScoopPointSetup
    {
        [MenuItem("豆腐仙人/工具/创建舀豆检测点")]
        static void Create()
        {
            var scoop = Object.FindObjectOfType<BeanScoop>();
            if (scoop == null)
            {
                Debug.LogError("[舀豆点] 场景里没找到 BeanScoop（应该挂在木勺上）");
                return;
            }

            Transform ladle = null;
            foreach (var t in scoop.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.ToLower().Contains("ladle")) { ladle = t; break; }
            }

            Vector3 local;
            if (ladle != null)
            {
                Bounds b = BoundsOf(ladle);
                local = scoop.transform.InverseTransformPoint(b.center);
            }
            else
            {
                local = Vector3.zero;
                Debug.LogWarning("[舀豆点] 没找到名字含 ladle 的子物体，检测点放在木勺原点");
            }

            Transform old = scoop.transform.Find("舀豆检测点");
            GameObject go = old != null ? old.gameObject : null;
            if (go == null)
            {
                go = new GameObject("舀豆检测点");
                Undo.RegisterCreatedObjectUndo(go, "Create Scoop Touch Point");
                go.transform.SetParent(scoop.transform, false);
            }

            Undo.RecordObject(go.transform, "Move Scoop Touch Point");
            go.transform.localPosition = local;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            Undo.RecordObject(scoop, "Assign Scoop Touch Point");
            scoop.touchPoint = go.transform;
            EditorUtility.SetDirty(scoop);

            Selection.activeGameObject = go;
            EditorGUIUtility.PingObject(go);

            Debug.Log("[舀豆点] 已创建：木勺/" + go.name
                + "　localPos=" + local.ToString("F3")
                + "　已接到 BeanScoop.touchPoint　场景未保存");
        }

        static Bounds BoundsOf(Transform t)
        {
            var rs = t.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(t.position, Vector3.zero);
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }
    }
}
