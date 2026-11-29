using UnityEngine;
using UnityEngine.UI;

namespace Tofu
{
    /// <summary>
    /// 左手腕面板：工序名 / 工序小提示 / 操作提示 / 进度条 / 百分比。
    /// 只读 Interactor.Prompt 与 ProcessManager 的公开状态，不修改任何玩法数据。
    /// 位置、尺寸、颜色直接改本物体与子物体的 RectTransform / Text / Image；
    /// 显示方式、透明度、抬手判定、内容开关和文字格式都在本组件的 Inspector 里。
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class VrWristHud : MonoBehaviour
    {
        [Header("引用（菜单会自动接好，也可手动换）")]
        public Interactor interactor;
        public Camera faceCamera;
        public CanvasGroup group;
        public Text stepText;
        public Text hintText;
        public Text promptText;
        public Text percentText;
        public Image barFill;

        [Header("显示方式")]
        [Tooltip("勾上 = 一直显示（长显）；取消 = 只有抬手时才淡入")]
        public bool alwaysShow = false;
        [Range(0f, 1f), Tooltip("抬手时的透明度")]
        public float raisedAlpha = 1f;
        [Range(0f, 1f), Tooltip("没抬手时的透明度（长显模式下不用）")]
        public float idleAlpha = 0f;
        [Tooltip("淡入速度，越大越快")]
        public float fadeInSpeed = 14f;
        [Tooltip("淡出速度，越大越快")]
        public float fadeOutSpeed = 6f;

        [Header("抬手判定")]
        [Tooltip("手腕离眼睛超过这个距离就算放下（米）")]
        public float raiseMaxDistance = 0.8f;
        [Tooltip("手腕相对视线偏离超过这个角度就算放下（度）")]
        public float raiseMaxAngle = 60f;
        [Tooltip("排查用：每 0.5 秒在 Console 打印距离 / 夹角 / 当前透明度")]
        public bool logRaise = false;

        [Header("朝向")]
        public bool faceCameraEachFrame = true;
        [Tooltip("转向相机的阻尼，越大跟得越紧；0 = 立即对齐")]
        public float faceLerp = 12f;

        [Header("内容开关")]
        public bool showStep = true;
        public bool showHint = true;
        public bool showPrompt = true;
        public bool showProgress = true;
        [Tooltip("把提示里的 PC 键位换成手柄键位：左键→扳机、右键→侧键")]
        public bool vrKeyNormalize = true;

        [Header("文字格式")]
        [Tooltip("{0} = 第几步（从 1 起），{1} = 工序名")]
        public string stepFormat = "第 {0} 步 · {1}";
        public string finishedText = "演示结束 · 10 / 10";
        [Tooltip("没有提示时显示什么，留空就是空着")]
        public string emptyPrompt = "　";

        float nextLogTime;

        void LateUpdate()
        {
            ResolveRefs();
            FaceCamera();
            RefreshText();
            RefreshAlpha();
        }

        void ResolveRefs()
        {
            if (interactor == null) interactor = Object.FindObjectOfType<Interactor>();
            if (group == null) group = GetComponent<CanvasGroup>();

            if (faceCamera == null)
            {
                var t = GameObject.Find("XR Rig/XR Origin (XR Rig)/Camera Offset/Main Camera");
                if (t != null) faceCamera = t.GetComponent<Camera>();
                if (faceCamera == null) faceCamera = Camera.main;
            }
        }

        void FaceCamera()
        {
            if (!faceCameraEachFrame || faceCamera == null) return;

            Vector3 dir = transform.position - faceCamera.transform.position;
            if (dir.sqrMagnitude < 0.000001f) return;

            Quaternion want = Quaternion.LookRotation(dir, faceCamera.transform.up);
            float k = faceLerp > 0f ? 1f - Mathf.Exp(-faceLerp * Time.deltaTime) : 1f;
            transform.rotation = Quaternion.Slerp(transform.rotation, want, k);
        }

        void RefreshText()
        {
            ProcessManager pm = ProcessManager.I;

            if (stepText != null)
            {
                string s = "";
                if (showStep && pm != null)
                    s = pm.Finished
                        ? finishedText
                        : string.Format(stepFormat, pm.Index + 1, pm.stepNames[pm.Index]);
                stepText.text = s;
            }

            if (hintText != null)
            {
                string s = "";
                if (showHint && pm != null && !pm.Finished
                    && pm.stepHint != null && pm.Index < pm.stepHint.Length)
                    s = pm.stepHint[pm.Index];
                hintText.text = NormalizeKeys(s);
            }

            if (promptText != null)
            {
                string s = (showPrompt && interactor != null) ? interactor.Prompt : "";
                promptText.text = string.IsNullOrEmpty(s) ? emptyPrompt : NormalizeKeys(s);
            }

            if (showProgress && pm != null)
            {
                float pr = Mathf.Clamp01(pm.Progress);
                if (barFill != null) barFill.fillAmount = pr;
                if (percentText != null) percentText.text = Mathf.RoundToInt(pr * 100f) + "%";
            }
            else
            {
                if (barFill != null) barFill.fillAmount = 0f;
                if (percentText != null) percentText.text = "";
            }
        }

        string NormalizeKeys(string s)
        {
            if (!vrKeyNormalize || string.IsNullOrEmpty(s)) return s;
            if (interactor != null && !interactor.HandMode) return s;   // PC 模式保留键盘/鼠标键名
            return s.Replace("左键", "扳机").Replace("右键", "侧键").Replace("E　", "侧键　");
        }

        void RefreshAlpha()
        {
            if (group == null) return;

            float want;
            if (alwaysShow) want = raisedAlpha;
            else want = RaisedByHand() ? raisedAlpha : idleAlpha;

            float speed = want > group.alpha ? fadeInSpeed : fadeOutSpeed;
            group.alpha = speed > 0f
                ? Mathf.MoveTowards(group.alpha, want, speed * Time.deltaTime)
                : want;
        }

        bool RaisedByHand()
        {
            if (faceCamera == null) return true;

            Vector3 toPanel = transform.position - faceCamera.transform.position;
            float dist = toPanel.magnitude;
            float angle = Vector3.Angle(faceCamera.transform.forward, toPanel);
            bool raised = dist <= raiseMaxDistance && angle <= raiseMaxAngle;

            if (logRaise && Time.unscaledTime >= nextLogTime)
            {
                nextLogTime = Time.unscaledTime + 0.5f;
                Debug.Log(string.Format("[手腕面板] 距离={0:F2}m 夹角={1:F0}° 判定={2} 透明度={3:F2}",
                    dist, angle, raised ? "抬起" : "放下", group != null ? group.alpha : -1f));
            }

            return raised;
        }
    }
}
