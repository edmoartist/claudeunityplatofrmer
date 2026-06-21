using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;

namespace Platformer.UI
{
    /// <summary>
    /// Helpers for assembling uGUI at runtime, so the UI ships as code rather than
    /// binary prefab/scene assets (diff-friendly, no manual authoring). Uses the
    /// built-in legacy font so no font asset import is required.
    /// </summary>
    public static class UIFactory
    {
        private static Font _font;
        public static Font Font
        {
            get
            {
                if (_font == null)
                    _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")
                            ?? Resources.GetBuiltinResource<Font>("Arial.ttf");
                return _font;
            }
        }

        public static void EnsureEventSystem()
        {
            if (Object.FindObjectOfType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<StandaloneInputModule>();
        }

        public static Canvas CreateCanvas(string name, int sortOrder)
        {
            EnsureEventSystem();
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static RectTransform Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        /// <summary>Anchor a RectTransform to a normalized point and place/size it.</summary>
        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 anchoredPos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            return rt;
        }

        public static Image CreatePanel(Transform parent, Color color, bool fullscreen = true)
        {
            var go = new GameObject("Panel", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            if (fullscreen) Stretch(img.rectTransform);
            return img;
        }

        public static Text CreateText(Transform parent, string text, int size, TextAnchor anchor, Color color)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.alignment = anchor;
            t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        public static Button CreateButton(Transform parent, string label, UnityAction onClick)
        {
            var go = new GameObject("Button", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = new Color(0.18f, 0.20f, 0.26f, 0.96f);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;

            var colors = btn.colors;
            colors.normalColor = new Color(0.18f, 0.20f, 0.26f, 0.96f);
            colors.highlightedColor = new Color(0.30f, 0.50f, 0.80f, 1f);
            colors.selectedColor = new Color(0.30f, 0.50f, 0.80f, 1f);
            colors.pressedColor = new Color(0.22f, 0.38f, 0.62f, 1f);
            btn.colors = colors;

            var t = CreateText(go.transform, label, 28, TextAnchor.MiddleCenter, Color.white);
            Stretch(t.rectTransform);

            if (onClick != null) btn.onClick.AddListener(onClick);
            return btn;
        }

        /// <summary>Two-panel progress/health bar that scales by an anchor (no sprite needed).</summary>
        public static Image CreateBar(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size,
            Color back, Color fill, out Image fillImage)
        {
            var bg = CreatePanel(parent, back, fullscreen: false);
            bg.name = "BarBackground";
            Place(bg.rectTransform, anchor, pos, size);

            var f = CreatePanel(bg.transform, fill, fullscreen: false);
            f.name = "BarFill";
            var rt = f.rectTransform;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            fillImage = f;
            return bg;
        }

        public static void SetBarFill(Image fill, float normalized)
        {
            if (fill == null) return;
            var rt = fill.rectTransform;
            rt.anchorMax = new Vector2(Mathf.Clamp01(normalized), 1f);
            rt.offsetMax = Vector2.zero;
            rt.offsetMin = Vector2.zero;
        }
    }
}
