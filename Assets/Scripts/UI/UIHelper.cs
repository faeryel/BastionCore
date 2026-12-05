using BastionCore.Core;
using BastionCore.Visuals;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BastionCore.UI
{
    /// <summary>
    /// Hades II / Tactical Card Minimalist uGUI Builder:
    /// - Smooth high-resolution 128x128 Bilinear 9-slice gilded vector frames (NOT pixel-art UI!)
    /// - Automatically loads custom generated UI art from Resources/UI/ (ui_panel_frame, ui_button_frame) if present
    /// - Translucent obsidian panels (88% alpha) with fine 1.5px antique gold borders & diamond corner accents
    /// - Smooth subtle 1.03x hover lift for fast tactical card readability
    /// </summary>
    public static class UIHelper
    {
        private static Sprite cachedPanelFrame;
        private static Sprite cachedButtonFrame;
        private static Sprite cachedTitleCrest;

        public static Sprite GetTitleCrest()
        {
            if (cachedTitleCrest != null) return cachedTitleCrest;
            cachedTitleCrest = Resources.Load<Sprite>("UI/ui_title_crest");
            return cachedTitleCrest;
        }

        public static Sprite GetGadgetIcon(BastionCore.Combat.GadgetType kind)
        {
            string path = kind switch
            {
                BastionCore.Combat.GadgetType.Bomb => "UI/icon_gadget_bomb",
                BastionCore.Combat.GadgetType.Frost => "UI/icon_gadget_frost",
                BastionCore.Combat.GadgetType.Stun => "UI/icon_gadget_stun",
                BastionCore.Combat.GadgetType.Taunt => "UI/icon_gadget_taunt",
                _ => null
            };
            return string.IsNullOrEmpty(path) ? null : Resources.Load<Sprite>(path);
        }

        private static Sprite EnsureNineSlice(Sprite raw, float borderPx)
        {
            if (raw == null) return null;
            if (raw.border.sqrMagnitude > 1f) return raw;
            Texture2D tex = raw.texture;
            if (tex == null) return raw;
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            return Sprite.Create(
                tex,
                new Rect(0, 0, tex.width, tex.height),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(borderPx, borderPx, borderPx, borderPx));
        }

        private static Sprite GetSmoothOrnateFrame(bool isButton)
        {
            if (isButton)
            {
                if (cachedButtonFrame != null) return cachedButtonFrame;
                Sprite custom = Resources.Load<Sprite>("UI/ui_button_frame");
                if (custom != null) { cachedButtonFrame = EnsureNineSlice(custom, 32f); return cachedButtonFrame; }
                cachedButtonFrame = BuildHadesFrameSprite(96, 2, true);
                return cachedButtonFrame;
            }
            else
            {
                if (cachedPanelFrame != null) return cachedPanelFrame;
                Sprite custom = Resources.Load<Sprite>("UI/ui_panel_frame");
                if (custom != null) { cachedPanelFrame = EnsureNineSlice(custom, 44f); return cachedPanelFrame; }
                cachedPanelFrame = BuildHadesFrameSprite(128, 2, false);
                return cachedPanelFrame;
            }
        }

        /// <summary>
        /// Generates a smooth, non-pixelated high-res 9-slice gilded dark-fantasy frame with
        /// crisp gold hairline trim and subtle Hades II diamond corner ornaments.
        /// </summary>
        private static Sprite BuildHadesFrameSprite(int size, int borderPx, bool compactCorners)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color goldHi = new Color(0.95f, 0.84f, 0.56f, 0.92f);
            Color goldMid = new Color(0.76f, 0.60f, 0.34f, 0.80f);
            Color darkRim = new Color(0.03f, 0.02f, 0.05f, 0.92f);
            Color innerFill = Color.white; // Tinted by Image.color!

            int corner = compactCorners ? 8 : 12;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int dx = Mathf.Min(x, size - 1 - x);
                    int dy = Mathf.Min(y, size - 1 - y);
                    int manhattan = dx + dy;

                    // Subtle chamfered corner (2px diagonal cut for refined Hades II feel)
                    if (manhattan < 2)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    // Outer dark ink rim (1px)
                    if (dx == 0 || dy == 0 || manhattan == 2)
                    {
                        tex.SetPixel(x, y, darkRim);
                        continue;
                    }

                    // Fine gilded gold hairline border
                    if (dx <= borderPx || dy <= borderPx || manhattan == 3)
                    {
                        tex.SetPixel(x, y, (y > size / 2) ? goldHi : goldMid);
                        continue;
                    }

                    // Subtle Hades II diamond filigree accent in each corner
                    if (dx < corner && dy < corner && (dx + dy == corner || (dx == 5 && dy == 5)))
                    {
                        tex.SetPixel(x, y, goldHi);
                        continue;
                    }

                    tex.SetPixel(x, y, innerFill);
                }
            }

            tex.Apply();
            int slice = corner + 4;
            return Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(slice, slice, slice, slice));
        }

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
            if (ornateFrame)
            {
                img.sprite = GetSmoothOrnateFrame(isButton: false);
                img.type = Image.Type.Sliced;
            }
            else
            {
                img.sprite = ProceduralSpriteFactory.GetSolidSquare();
            }
            img.color = bgColor;
            return rt;
        }

        public static Outline AddBorder(GameObject go, Color borderColor, float thickness = 1.5f)
        {
            var outline = go.AddComponent<Outline>();
            outline.effectColor = borderColor;
            outline.effectDistance = new Vector2(thickness, -thickness);
            return outline;
        }

        public static Shadow AddHardShadow(GameObject go, Color shadowColor, float offsetX = 2f, float offsetY = -2f)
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
            img.sprite = GetSmoothOrnateFrame(isButton: true);
            img.type = Image.Type.Sliced;
            img.color = fillColor;

            // Smooth Hades II tactile hover lift (zero jarring tilt)
            var snap = go.AddComponent<PersonaButtonSnap>();
            snap.HoverScale = 1.03f;
            snap.HoverTiltZ = 0f;
            snap.SnapSpeed = 18f;

            var btn = go.GetComponent<Button>();
            ColorBlock colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.14f, 1.12f, 1.08f, 1f);
            colors.pressedColor = new Color(0.84f, 0.82f, 0.80f, 1f);
            colors.disabledColor = new Color(0.45f, 0.43f, 0.48f, 0.60f);
            btn.colors = colors;

            labelTmp = CreateText(go.transform, "Label", label, fontSize, textColor, TextAlignmentOptions.Center, FontStyles.Bold);
            StretchFull(labelTmp.rectTransform, 10f, 4f);
            return btn;
        }
    }
}
