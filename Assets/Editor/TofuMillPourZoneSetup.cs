using UnityEngine;
using UnityEditor;

namespace Tofu.EditorTools
{
    /// <summary>
    /// 在石磨下建一个「磨盘倒豆区」（Is Trigger 的 BoxCollider，罩住磨盘上的豆子），
    /// 并把木勺的 BeanScoop.millPourZone 指过来。可以重复执行，旧的会先删掉。
    /// </summary>
    public static class TofuMillPourZone
    {
        const string ZoneName = "磨盘倒豆区";

        [MenuItem("豆腐仙人/工具/创建磨盘倒豆区")]
        static void Create()
        {
            var mill = Object.FindObjectOfType<MillGrinder>();
            if (mill == null) { Debug.LogError("[磨盘倒豆区] 场景里没找到 MillGrinder（石磨）"); return; }

            Transform millT = mill.transform;
            Transform beans = null;
            foreach (var t in millT.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "豆子") { beans = t; break; }
            }
            if (beans == null) { Debug.LogError("[磨盘倒豆区] 石磨下面没找到叫「豆子」的子物体"); return; }

            Bounds b = BoundsOf(beans);
            if (b.size == Vector3.zero) b = new Bounds(beans.position, Vector3.one * 0.2f);

            var old = millT.Find(ZoneName);
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

            var go = new GameObject(ZoneName);
            Undo.RegisterCreatedObjectUndo(go, "创建磨盘倒豆区");
            go.transform.SetParent(millT, true);
            go.transform.position = b.center;
            go.transform.localRotation = Quaternion.identity;

            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = Vector3.zero;

            Vector3 size = b.size + new Vector3(0.06f, 0.06f, 0.06f);   // 盖住豆子，四周留一点余量
            Vector3 ls = millT.lossyScale;
            box.size = new Vector3(size.x / Mathf.Max(0.0001f, ls.x),
                                   size.y / Mathf.Max(0.0001f, ls.y),
                                   size.z / Mathf.Max(0.0001f, ls.z));

            var scoop = Object.FindObjectOfType<BeanScoop>();
            if (scoop == null)
            {
                Debug.LogWarning("[磨盘倒豆区] 场景里找不到 BeanScoop（木勺），区域建好了但没接线");
            }
            else
            {
                Undo.RecordObject(scoop, "接磨盘倒豆区");
                scoop.millPourZone = box;
                scoop.autoPourIntoMill = true;
                EditorUtility.SetDirty(scoop);
            }

            Selection.activeGameObject = go;
            EditorGUIUtility.PingObject(go);

            Debug.Log("[磨盘倒豆区] 已创建：" + millT.name + "/" + ZoneName
                + "　中心=" + b.center.ToString("F3")
                + "　尺寸=" + box.size.ToString("F3")
                + "（豆子包围盒 " + b.size.ToString("F3") + " + 0.06 余量，Is Trigger=true）"
                + "　接线=" + (scoop != null ? "木勺.BeanScoop.millPourZone 已指过来" : "无")
                + "　场景未保存");
        }

        [MenuItem("豆腐仙人/工具/检查：磨盘倒豆区")]
        static void Verify()
        {
            var mill = Object.FindObjectOfType<MillGrinder>();
            var scoop = Object.FindObjectOfType<BeanScoop>();
            var zone = mill != null ? mill.transform.Find(ZoneName) : null;
            if (zone == null) { Debug.LogError("[磨盘倒豆区] 没找到 石磨/" + ZoneName); return; }

            var box = zone.GetComponent<BoxCollider>();
            Debug.Log("[磨盘倒豆区] 检查：路径=" + mill.transform.name + "/" + ZoneName
                + "　activeSelf=" + zone.gameObject.activeSelf
                + "　BoxCollider=" + (box != null)
                + "　isTrigger=" + (box != null && box.isTrigger)
                + "　本地尺寸=" + (box != null ? box.size.ToString("F3") : "-")
                + "　世界中心=" + (box != null ? box.bounds.center.ToString("F3") : "-")
                + "　世界尺寸=" + (box != null ? box.bounds.size.ToString("F3") : "-")
                + "　Rigidbody=" + (zone.GetComponent<Rigidbody>() != null)
                + "　接线=" + (scoop != null && scoop.millPourZone == box ? "木勺.BeanScoop.millPourZone 指本区" : "未接线或不一致"));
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
