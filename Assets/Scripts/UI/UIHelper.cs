using BastionCore.Core;
using BastionCore.Visuals;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BastionCore.UI
{
    /// <summary>
    /// Persona 5-inspired High-Contrast uGUI + TextMeshPro Builder:
    /// - Strict 3-color system (#D90429 Red, #0B090A Black, #FFFFFF White)
    /// - Sharp corners (0 radius), thick solid borders, hard offset block shadows (no soft blur!)
    /// - Optional PersonaSkew (-9 deg) + snappy 140ms PersonaButtonSnap hover micro-interactions
    /// </summary>
    public static class UIHelper
    {
        public static RectTransform CreatePanel(
            Transform parent,
            string name,
            Color bgColor,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            bool ornateFrame = true,
            bool skew = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;

            var img = go.GetComponent<Image>();
            img.sprite = ProceduralSpriteFactory.GetSolidSquare();
            img.color = bgColor;

            if (ornateFrame)
            {
                // Thick solid Persona 5 white border + hard offset red/black block shadow
                AddBorder(go, BastionPalette.PersonaWhite, 2.5f);
                AddHardShadow(go, BastionPalette.PersonaRed, 6f, -6f);
            }

            if (skew)
            {
                var sk = go.AddComponent<PersonaSkew>();
                sk.SkewX = -0.14f;
            }

            return rt;
        }

        public static Outline AddBorder(GameObject go, Color borderColor, float thickness = 2.5f)
        {
            var outline = go.AddComponent<Outline>();
            outline.effectColor = borderColor;
            outline.effectDistance = new Vector2(thickness, -thickness);
            return outline;
        }

        public static Shadow AddHardShadow(GameObject go, Color shadowColor, float offsetX = 6f, float offsetY = -6f)
        {
            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = shadowColor;
            shadow.effectDistance = new Vector2(offsetX, offsetY);
            return shadow;
        }

        public static TextMeshProUGUI CreateText(
            Transform parent,
            string name,
            string text,
            float fontSize,
            Color color,
            TextAlignmentOptions alignment = TextAlignmentOptions.Center,
            FontStyles style = FontStyles.Normal)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);

            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.fontStyle = style;
            tmp.raycastTarget = false;
            return tmp;
        }

        public static void StretchFull(RectTransform rt, float padX = 0f, float padY = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padX, padY);
            rt.offsetMax = new Vector2(-padX, -padY);
        }

        public static Button CreateButton(
            Transform parent,
            string name,
            string label,
            Color fillColor,
            Color textColor,
            float fontSize,
            out TextMeshProUGUI labelTmp)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);

            var img = go.GetComponent<Image>();
            img.sprite = ProceduralSpriteFactory.GetSolidSquare();
            img.color = fillColor;

            // Persona 5 Sharp Skew + Solid Border + Hard Offset Block Shadow + Snappy Hover Micro-interaction
            var skew = go.AddComponent<PersonaSkew>();
            skew.SkewX = -0.14f;

            bool isRedFill = fillColor.r > 0.7f && fillColor.g < 0.25f;
            AddBorder(go, isRedFill ? BastionPalette.PersonaWhite : BastionPalette.PersonaWhite, 2.2f);
            AddHardShadow(go, isRedFill ? BastionPalette.PersonaBlack : BastionPalette.PersonaRed, 5f, -5f);

            var snap = go.AddComponent<PersonaButtonSnap>();
            snap.HoverScale = 1.045f;
            snap.HoverTiltZ = -1.4f;

            var btn = go.GetComponent<Button>();
            ColorBlock colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.18f, 1.18f, 1.18f, 1f);
            colors.pressedColor = new Color(0.80f, 0.80f, 0.80f, 1f);
            colors.disabledColor = new Color(0.42f, 0.40f, 0.44f, 0.65f);
            btn.colors = colors;

            // Keep button text high-contrast on red/black/white fills
            Color safeText = isRedFill ? BastionPalette.PersonaWhite : textColor;
            labelTmp = CreateText(go.transform, "Label", label, fontSize, safeText, TextAlignmentOptions.Center, FontStyles.Bold);
            StretchFull(labelTmp.rectTransform, 10f, 4f);
            return btn;
        }
    }
}
