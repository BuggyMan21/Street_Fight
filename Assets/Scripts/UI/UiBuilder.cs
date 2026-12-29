using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace VibeFighter
{
    public static class UiBuilder
    {
        public static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        public static void StretchFull(RectTransform rt, float pad = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(pad, pad);
            rt.offsetMax = new Vector2(-pad, -pad);
        }

        public static Image CreateImage(string name, Transform parent, Sprite sprite, Color color, bool raycast = false)
        {
            var rt = CreateRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        public static TextMeshProUGUI CreateText(
            string name,
            Transform parent,
            string text,
            float fontSize,
            Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Center,
            FontStyles style = FontStyles.Bold,
            bool addOutline = false)
        {
            var rt = CreateRect(name, parent);
            var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = align;
            tmp.fontStyle = style;
            tmp.raycastTarget = false;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;

            if (addOutline)
            {
                tmp.outlineWidth = 0.22f;
                tmp.outlineColor = new Color32(2, 6, 23, 255);
            }
            return tmp;
        }

        public static Image CreatePanel(
            string name,
            Transform parent,
            Sprite sprite,
            Color fillColor,
            Color borderColor,
            float borderPx = 2f,
            bool raycast = true)
        {
            var img = CreateImage(name, parent, sprite, fillColor, raycast);
            var outline = img.gameObject.AddComponent<Outline>();
            outline.effectColor = borderColor;
            outline.effectDistance = new Vector2(borderPx, -borderPx);
            return img;
        }

        public static Button CreateButton(
            string name,
            Transform parent,
            Sprite whiteSprite,
            string label,
            float width,
            float height,
            float fontSize,
            Color accentColor,
            UnityAction onClick,
            out Image bgImage,
            out TextMeshProUGUI labelTmp)
        {
            var rt = CreateRect(name, parent);
            rt.sizeDelta = new Vector2(width, height);

            bgImage = rt.gameObject.AddComponent<Image>();
            bgImage.sprite = whiteSprite;
            bgImage.color = FighterPalette.PanelSlate;
            bgImage.raycastTarget = true;

            var outline = rt.gameObject.AddComponent<Outline>();
            outline.effectColor = FighterPalette.PanelBorder;
            outline.effectDistance = new Vector2(2f, -2f);

            var btn = rt.gameObject.AddComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(accentColor.r, accentColor.g, accentColor.b, 0.9f);
            colors.pressedColor = new Color(accentColor.r * 0.75f, accentColor.g * 0.75f, accentColor.b * 0.75f, 1f);
            colors.selectedColor = accentColor;
            colors.fadeDuration = 0.08f;
            btn.colors = colors;
            btn.targetGraphic = bgImage;
            if (onClick != null) btn.onClick.AddListener(onClick);

            labelTmp = CreateText("Label", rt, label, fontSize, FighterPalette.TextPrimary, TextAlignmentOptions.Center, FontStyles.Bold, true);
            StretchFull(labelTmp.rectTransform, 8f);
            return btn;
        }

        public static Slider CreateSlider(
            string name,
            Transform parent,
            Sprite whiteSprite,
            float width,
            float height,
            float initialValue,
            UnityAction<float> onChanged)
        {
            var root = CreateRect(name, parent);
            root.sizeDelta = new Vector2(width, height);

            var bg = CreateImage("Background", root, whiteSprite, FighterPalette.MeterTrack, true);
            StretchFull(bg.rectTransform);
            var bgOutline = bg.gameObject.AddComponent<Outline>();
            bgOutline.effectColor = FighterPalette.PanelBorder;
            bgOutline.effectDistance = new Vector2(2f, -2f);

            var fillArea = CreateRect("Fill Area", root);
            StretchFull(fillArea, 4f);

            var fill = CreateImage("Fill", fillArea, whiteSprite, FighterPalette.AccentBlue, false);
            StretchFull(fill.rectTransform);

            var handleArea = CreateRect("Handle Slide Area", root);
            StretchFull(handleArea, 6f);

            var handle = CreateImage("Handle", handleArea, whiteSprite, FighterPalette.AccentGold, true);
            handle.rectTransform.sizeDelta = new Vector2(22f, height + 6f);

            var slider = root.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = Mathf.Clamp01(initialValue);
            if (onChanged != null) slider.onValueChanged.AddListener(onChanged);
            return slider;
        }
    }
}
