using UnityEngine;

namespace Tofu
{
    /// <summary>
    /// 挂到任意物体上：轮到它的小步时，头顶出现一个金色圆点。
    /// 条件用 (工序, 小步) 表示，可以填多条。
    /// </summary>
    public class TargetBeacon : MonoBehaviour
    {
        [System.Serializable]
        public struct BeaconWhen
        {
            [Tooltip("第几道工序，0 起算（界面第 1 步 = 0）")]
            public int step;
            [Tooltip("这道工序里的第几小步，0 起算；填 -1 = 整道工序都显示")]
            public int sub;
        }

        [Tooltip("什么时候显示，可以加多条；留空 = 跟着流程当前目标（挂在玩家身上用）")]
        public BeaconWhen[] when = new BeaconWhen[0];

        [Tooltip("球离物体原点多高（米）")]
        public float height = 0.42f;

        [Tooltip("球的直径（米）")]
        public float size = 0.11f;

        Transform dot;
        Material mat;

        void Start()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "工序标记_" + gameObject.name;
            go.transform.localScale = Vector3.one * size;

            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);              // 不能挡射线

            var shader = Shader.Find("HDRP/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            mat = new Material(shader);
            var gold = new Color(1f, 0.78f, 0.30f);
            mat.color = gold;
            if (mat.HasProperty("_UnlitColor")) mat.SetColor("_UnlitColor", gold);
            if (mat.HasProperty("_EmissiveColor")) mat.SetColor("_EmissiveColor", gold * 2f);

            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;

            dot = go.transform;
            dot.gameObject.SetActive(false);
        }

        bool ShouldShow(ProcessManager pm)
        {
            if (when == null || when.Length == 0) return true;   // 空 = 旧行为
            for (int i = 0; i < when.Length; i++)
            {
                if (when[i].step != pm.Index) continue;
                if (when[i].sub < 0 || when[i].sub == pm.SubIndex) return true;
            }
            return false;
        }

        void Update()
        {
            if (dot == null) return;

            var pm = ProcessManager.I;
            if (pm == null || pm.Finished) { Hide(); return; }

            Transform anchor = transform;

            if (when == null || when.Length == 0)
            {
                anchor = pm.CurrentTarget;          // 旧用法：挂在玩家身上
                if (anchor == null) { Hide(); return; }
            }
            else if (!ShouldShow(pm))
            {
                Hide();
                return;
            }

            if (!dot.gameObject.activeSelf) dot.gameObject.SetActive(true);

            float bob = Mathf.Sin(Time.time * 2.6f + GetInstanceID() * 0.7f) * 0.05f;
            dot.position = anchor.position + Vector3.up * (height + bob);
            dot.localScale = Vector3.one * (size * (1f + Mathf.Sin(Time.time * 2.6f) * 0.12f));
            dot.Rotate(Vector3.up, 90f * Time.deltaTime, Space.World);
        }

        void Hide()
        {
            if (dot != null && dot.gameObject.activeSelf) dot.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            if (dot != null) Destroy(dot.gameObject);
            if (mat != null) Destroy(mat);
        }
    }
}