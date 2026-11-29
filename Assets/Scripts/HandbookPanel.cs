using UnityEngine;
using UnityEngine.UI;

namespace Tofu
{
    /// <summary>Tab 呼出的秘籍面板：既是步骤教程，也是科普。</summary>
    public class HandbookPanel : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }

        public GameObject root;
        public Text titleText;
        public Text howText;
        public Text scienceText;
        public Text tipText;

        void Awake()
        {
            if (root == null) root = gameObject;
            SetOpen(false);
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Tab)) SetOpen(!IsOpen);
            if (Input.GetKeyDown(KeyCode.R) && ProcessManager.I != null && ProcessManager.I.Finished)
                ProcessManager.I.Restart();
            if (IsOpen) Refresh();
        }

        void SetOpen(bool open)
        {
            IsOpen = open;
            if (root != null) root.SetActive(open);
            if (open) Refresh();
        }

        void Refresh()
        {
            ProcessManager pm = ProcessManager.I;
            if (pm == null) return;
            int i = Mathf.Clamp(pm.Index, 0, pm.stepNames.Length - 1);

            if (titleText != null)
                titleText.text = string.Format("{0}　·　第 {1} 步 / 共 10 步", pm.stepNames[i], i + 1);
            if (howText != null) howText.text = pm.stepHow[i];
            if (scienceText != null) scienceText.text = pm.stepScience[i];
            if (tipText != null) tipText.text = "小贴士　" + pm.stepHint[i];
        }
    }
}
