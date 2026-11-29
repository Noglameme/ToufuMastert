using UnityEngine;
using UnityEngine.UI;

namespace Tofu
{
    /// <summary>屏幕 HUD：准星、交互提示、步骤名、进度条。</summary>
    public class HudController : MonoBehaviour
    {
        public Text stepText;
        public Text hintText;
        public Text percentText;
        public Text promptText;
        public Image crosshair;
        public Image barFill;
        [Tooltip("第二条进度条：第 6 步烧开后的 30 秒等待")]
        public Image secondFill;

        public Camera playerCamera;

        Interactor interactor;
        Color crossIdle = new Color(1f, 1f, 1f, 0.55f);
        Color crossHot = new Color(0.91f, 0.76f, 0.42f, 1f);

        void Start()
        {
            interactor = Object.FindObjectOfType<Interactor>();
        }

        void Update()
        {
            ProcessManager pm = ProcessManager.I;

            // 准星与提示
            if (interactor != null)
            {
                bool hot = !string.IsNullOrEmpty(interactor.Prompt);
                if (crosshair != null) crosshair.color = hot ? crossHot : crossIdle;
                if (promptText != null) promptText.text = interactor.Prompt;
            }

            if (pm == null) return;

            if (pm.Finished)
            {
                if (stepText != null) stepText.text = "演示结束 · 10 / 10";
                if (hintText != null) hintText.text = "这一锅走完了，按 R 重播";
                if (barFill != null) barFill.fillAmount = 1f;
                if (percentText != null) percentText.text = "100%";
                return;
            }

            if (stepText != null)
            {
                string s = string.Format("第 {0} 步 / 共 10 步　{1}", pm.Index + 1, pm.stepNames[pm.Index]);
                var it = FindObjectOfType<Interactor>();
                if (it != null && it.debugSub) s += "　（小步 " + pm.SubIndex + "）";
                stepText.text = s;
            }

            // 第 6 步：主条显示豆浆温度，百分比位置也显示温度；第二条显示等待
            var pot = (pm.Index == 5) ? Object.FindObjectOfType<BoilPot>() : null;

            if (pot != null)
            {
                if (hintText != null)
                    hintText.text = pot.Boiled
                        ? "烧开了，等它走完"
                        : "豆浆 " + Mathf.RoundToInt(pot.Temperature) + "°C　等着它滚";

                if (barFill != null) barFill.fillAmount = pot.Temperature / 100f;
                if (percentText != null) percentText.text = Mathf.RoundToInt(pot.Temperature) + "°C";

                if (secondFill != null)
                {
                    if (secondFill.transform.parent != null)
                        secondFill.transform.parent.gameObject.SetActive(pot.Boiled);
                    secondFill.gameObject.SetActive(pot.Boiled);
                    secondFill.fillAmount = pot.Hold01;
                }
            }
            else
            {
                if (hintText != null) hintText.text = pm.stepHint[pm.Index];
                if (barFill != null) barFill.fillAmount = pm.Progress;
                if (percentText != null) percentText.text = Mathf.RoundToInt(pm.Progress * 100f) + "%";

                if (secondFill != null)
                {
                    if (secondFill.transform.parent != null)
                        secondFill.transform.parent.gameObject.SetActive(false);
                    secondFill.gameObject.SetActive(false);
                }
            }
        }
    }
}
