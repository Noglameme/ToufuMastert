using UnityEngine;
using UnityEngine.UI;
using UnityEditor;

namespace Tofu.EditorTools
{
    /// <summary>
    /// 在 XR Rig 的 Left Controller 下生成"左手腕面板"（Canvas + 背景 + 5 行内容），
    /// 并把 VrWristHud 的引用全部接好。可重复执行：每次都会先删掉旧的 Wrist HUD 再建。
    /// 不会保存场景。
    /// </summary>
    public static class TofuWristHudSetup
    {
        const string ControllerPath = "XR Rig/XR Origin (XR Rig)/Camera Offset/Left Controller";
        const string CameraPath     = "XR Rig/XR Origin (XR Rig)/Camera Offset/Main Camera";
        const string FontPath       = "Assets/Fonts/SimHei.ttf";

        [MenuItem("豆腐仙人/工具/创建左手腕面板")]
        public static void CreateWristHud()
        {
            var ctrl = GameObject.Find(ControllerPath);
            if (ctrl == null)
            {
                Debug.LogError("[手腕面板] 没找到：" + ControllerPath);
                return;
            }

            var old = ctrl.transform.Find("Wrist HUD");
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

            var font = LoadFont();

            var root = new GameObject("Wrist HUD",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            Undo.RegisterCreatedObjectUndo(root, "创建左手腕面板");

            root.transform.SetParent(ctrl.transform, false);
            root.transform.localPosition = new Vector3(0.025f, 0.05f, 0.05f);
            root.transform.localRotation = Quaternion.identity;
            root.transform.localScale = Vector3.one * 0.0006f;

            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 0;

            var rt = (RectTransform)root.transform;
            rt.sizeDelta = new Vector2(260f, 170f);

            // 背景
            var bg = MakeImage(root.transform, "背景", new Color(0f, 0f, 0f, 0.6f));
            Stretch(bg.rectTransform);

            // 第 1 行：第 N 步 · 工序名
            var step = MakeText(root.transform, "工序", font, 24, new Color(1f, 0.86f, 0.5f));
            Place(step.rectTransform, 10f, -8f, 240f, 30f);

            // 第 2 行：工序小提示
            var hint = MakeText(root.transform, "小提示", font, 18, new Color(0.78f, 0.9f, 1f));
            Place(hint.rectTransform, 10f, -40f, 240f, 24f);

            // 第 3 行：操作提示（Interactor.Prompt）
            var prompt = MakeText(root.transform, "提示", font, 22, Color.white);
            Place(prompt.rectTransform, 10f, -66f, 240f, 46f);

            // 进度条
            var barBg = MakeImage(root.transform, "进度底", new Color(1f, 1f, 1f, 0.18f));
            Place(barBg.rectTransform, 10f, -118f, 240f, 10f);

            var bar = MakeImage(root.transform, "进度", new Color(0.95f, 0.78f, 0.35f));
            Place(bar.rectTransform, 10f, -118f, 240f, 10f);
            bar.type = Image.Type.Filled;
            bar.fillMethod = Image.FillMethod.Horizontal;
            bar.fillOrigin = 0;
            bar.fillAmount = 0f;

            // 百分比
            var pct = MakeText(root.transform, "百分比", font, 16, new Color(1f, 1f, 1f, 0.9f), TextAnchor.MiddleRight);
            Place(pct.rectTransform, 10f, -134f, 240f, 22f);

            // 接线
            var hud = root.AddComponent<VrWristHud>();
            hud.interactor = Object.FindObjectOfType<Interactor>();
            var camT = GameObject.Find(CameraPath);
            hud.faceCamera = camT != null ? camT.GetComponent<Camera>() : Camera.main;
            hud.group = root.GetComponent<CanvasGroup>();
            hud.stepText = step;
            hud.hintText = hint;
            hud.promptText = prompt;
            hud.percentText = pct;
            hud.barFill = bar;

            int wired = (hud.interactor != null ? 1 : 0) + (hud.faceCamera != null ? 1 : 0)
                      + (hud.group != null ? 1 : 0) + (hud.stepText != null ? 1 : 0)
                      + (hud.hintText != null ? 1 : 0) + (hud.promptText != null ? 1 : 0)
                      + (hud.percentText != null ? 1 : 0) + (hud.barFill != null ? 1 : 0);

            Selection.activeGameObject = root;
            EditorGUIUtility.PingObject(root);

            Debug.Log("[手腕面板] 已创建：" + ControllerPath + "/Wrist HUD"
                + "　子元素=" + root.transform.childCount
                + "　引用=" + wired + "/8"
                + "　字体=" + (font != null ? font.name : "无")
                + "　尺寸=260x170px × 0.0006 = 0.156x0.102m"
                + "　位置=" + root.transform.localPosition
                + "　场景未保存，请自行 Ctrl+S");
        }

        static Font LoadFont()
        {
            var f = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            if (f != null) return f;

            var hud = Object.FindObjectOfType<HudController>();
            if (hud != null && hud.promptText != null && hud.promptText.font != null)
                return hud.promptText.font;

            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        static RectTransform MakeRect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            return rt;
        }

        static Image MakeImage(Transform parent, string name, Color color)
        {
            var rt = MakeRect(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static Text MakeText(Transform parent, string name, Font font, int size, Color color,
                             TextAnchor anchor = TextAnchor.UpperLeft)
        {
            var rt = MakeRect(parent, name);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.raycastTarget = false;
            t.supportRichText = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.lineSpacing = 1f;
            return t;
        }

        static void Place(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
