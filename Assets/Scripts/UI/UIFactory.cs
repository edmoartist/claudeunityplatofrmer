using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using TMPro;

namespace Platformer.UI
{
    public static class UIFactory
    {
        private static TMP_FontAsset _tmpFont;

        public static TMP_FontAsset TMPFont
        {
            get
            {
                if (_tmpFont == null)
                {
                    _tmpFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
                    if (_tmpFont == null)
                    {
                        var fonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
                        if (fonts.Length > 0) _tmpFont = fonts[0];
                    }
                }
                return _tmpFont;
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

        public static Image CreateRoundedPanel(Transform parent, Color color, bool fullscreen = true)
        {
            var img = CreatePanel(parent, color, fullscreen);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1f;
            return img;
        }

        public static TextMeshProUGUI CreateText(Transform parent, string text, float size,
            TextAlignmentOptions alignment, Color color)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.font = TMPFont;
            t.text = text;
            t.fontSize = size;
            t.alignment = alignment;
            t.color = color;
            t.overflowMode = TextOverflowModes.Overflow;
            t.enableWordWrapping = false;
            return t;
        }

        public static Button CreateButton(Transform parent, string label, UnityAction onClick,
            Color? bgColor = null, float fontSize = 28f)
        {
            Color bg = bgColor ?? new Color(0.14f, 0.16f, 0.22f, 0.95f);

            var go = new GameObject("Button", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = bg;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;

            var colors = btn.colors;
            colors.normalColor = bg;
            colors.highlightedColor = new Color(0.25f, 0.45f, 0.75f, 1f);
            colors.selectedColor = new Color(0.25f, 0.45f, 0.75f, 1f);
            colors.pressedColor = new Color(0.18f, 0.35f, 0.58f, 1f);
            colors.fadeDuration = 0.08f;
            btn.colors = colors;

            var t = CreateText(go.transform, label, fontSize, TextAlignmentOptions.Center, Color.white);
            Stretch(t.rectTransform);
            t.margin = new Vector4(12f, 0f, 12f, 0f);

            if (onClick != null) btn.onClick.AddListener(onClick);
            return btn;
        }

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

        public static Image CreateHealthBar(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size,
            out Image fillImage, out Image damageFlash)
        {
            var bg = CreatePanel(parent, new Color(0.08f, 0.08f, 0.1f, 0.8f), fullscreen: false);
            bg.name = "HealthBar";
            Place(bg.rectTransform, anchor, pos, size);

            // Border
            var border = CreatePanel(bg.transform, new Color(0.4f, 0.4f, 0.45f, 0.6f), fullscreen: true);
            border.name = "Border";
            var brt = border.rectTransform;
            brt.offsetMin = new Vector2(-2, -2);
            brt.offsetMax = new Vector2(2, 2);
            border.transform.SetAsFirstSibling();

            // Damage flash layer
            var dmg = CreatePanel(bg.transform, new Color(1f, 0.5f, 0.3f, 0f), fullscreen: false);
            dmg.name = "DamageFlash";
            var drt = dmg.rectTransform;
            drt.anchorMin = Vector2.zero;
            drt.anchorMax = Vector2.one;
            drt.offsetMin = Vector2.zero;
            drt.offsetMax = Vector2.zero;
            damageFlash = dmg;

            // Fill
            var f = CreatePanel(bg.transform, new Color(0.85f, 0.25f, 0.3f), fullscreen: false);
            f.name = "Fill";
            var frt = f.rectTransform;
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = Vector2.one;
            frt.offsetMin = new Vector2(3, 3);
            frt.offsetMax = new Vector2(-3, -3);
            fillImage = f;

            return bg;
        }

        public static void SetBarFill(Image fill, float normalized)
        {
            if (fill == null) return;
            var rt = fill.rectTransform;
            rt.anchorMax = new Vector2(Mathf.Clamp01(normalized), rt.anchorMax.y);
        }

        public static Image CreateIcon(Transform parent, Color color, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(go.GetComponent<MeshFilter>());
            Object.DestroyImmediate(go.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(go.GetComponent<MeshCollider>());

            var rt = go.AddComponent<RectTransform>();
            go.transform.SetParent(parent, false);
            go.name = "Icon";
            var img = go.AddComponent<Image>();
            img.color = color;
            Place(rt, anchor, pos, size);
            return img;
        }
    }
}
