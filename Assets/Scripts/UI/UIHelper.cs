using BastionCore.Core;
using BastionCore.Visuals;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BastionCore.UI
{
    /// <summary>
    /// Reusable uGUI + TextMeshPro builder utilities styled with Clair Obscur: Expedition 33
    /// Belle Epoque 9-slice pixel-art gold filigree borders and BastionPalette.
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
            bool ornateFrame = true)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;

            var img = go.GetComponent<Image>();
            if (ornateFrame)
            {
                img.sprite = ProceduralSpriteFactory.GetOrnatePanelSprite();
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1.6f;
            }
            else
            {
                img.sprite = ProceduralSpriteFactory.GetSolidSquare();
            }
            img.color = bgColor;
            return rt;
        }

        public static Outline AddBorder(GameObject go, Color borderColor, float thickness = 2f)
        {
            var outline = go.AddComponent<Outline>();
            outline.effectColor = borderColor;
            outline.effectDistance = new Vector2(thickness, -thickness);
            return outline;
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
            img.sprite = ProceduralSpriteFactory.GetOrnatePanelSprite();
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1.6f;
            img.color = fillColor;

            var btn = go.GetComponent<Button>();
            ColorBlock colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.14f, 1.12f, 1.06f, 1f);
            colors.pressedColor = new Color(0.82f, 0.80f, 0.78f, 1f);
            colors.disabledColor = new Color(0.45f, 0.42f, 0.48f, 0.65f);
            btn.colors = colors;

            labelTmp = CreateText(go.transform, "Label", label, fontSize, textColor, TextAlignmentOptions.Center, FontStyles.Bold);
            StretchFull(labelTmp.rectTransform, 8f, 4f);
            return btn;
        }
    }
}
