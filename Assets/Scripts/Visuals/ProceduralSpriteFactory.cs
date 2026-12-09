using System.Collections.Generic;
using BastionCore.Core;
using UnityEngine;

namespace BastionCore.Visuals
{
    // High-Detail 32-bit Pixel-Art Canvas & Sprite Generator (PPU = 32, FilterMode.Point, zero mipmaps).
    public static class ProceduralSpriteFactory
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        // Lightweight integer-pixel drawing canvas for multi-shaded pixel art
        private sealed class PixelCanvas
        {
            public readonly int W;
            public readonly int H;
            private readonly Color[] pixels;

            public PixelCanvas(int w, int h)
            {
                W = w;
                H = h;
                pixels = new Color[w * h];
            }

            public void Set(int x, int y, Color c)
            {
                if (x < 0 || x >= W || y < 0 || y >= H) return;
                // y=0 is TOP in design space -> flipped to Unity bottom-up
                int uy = H - 1 - y;
                pixels[uy * W + x] = c;
            }

            public Color Get(int x, int y)
            {
                if (x < 0 || x >= W || y < 0 || y >= H) return Color.clear;
                return pixels[(H - 1 - y) * W + x];
            }

            public void Rect(int x0, int y0, int w, int h, Color c)
            {
                for (int y = y0; y < y0 + h; y++)
                    for (int x = x0; x < x0 + w; x++)
                        Set(x, y, c);
            }

            public void ShadedRect(int x0, int y0, int w, int h, Color light, Color mid, Color dark)
            {
                for (int y = y0; y < y0 + h; y++)
                {
                    for (int x = x0; x < x0 + w; x++)
                    {
                        float tx = w > 1 ? (float)(x - x0) / (w - 1) : 0.5f;
                        Color c = tx < 0.30f ? light : (tx > 0.72f ? dark : mid);
                        Set(x, y, c);
                    }
                }
            }

            public void Ellipse(float cx, float cy, float rx, float ry, Color light, Color mid, Color dark, bool dither = false)
            {
                int minX = Mathf.FloorToInt(cx - rx - 1);
                int maxX = Mathf.CeilToInt(cx + rx + 1);
                int minY = Mathf.FloorToInt(cy - ry - 1);
                int maxY = Mathf.CeilToInt(cy + ry + 1);
                for (int y = minY; y <= maxY; y++)
                {
                    for (int x = minX; x <= maxX; x++)
                    {
                        float nx = (x - cx) / rx;
                        float ny = (y - cy) / ry;
                        if (nx * nx + ny * ny <= 1f)
                        {
                            // Top-left chiaroscuro key light
                            float shade = nx * 0.55f + ny * 0.65f;
                            if (dither && ((x + y) & 1) == 0) shade -= 0.12f;
                            Color c = shade < -0.22f ? light : (shade > 0.32f ? dark : mid);
                            Set(x, y, c);
                        }
                    }
                }
            }

            public void Line(int x0, int y0, int x1, int y1, Color c, int thickness = 1)
            {
                int dx = Mathf.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
                int dy = -Mathf.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
                int err = dx + dy;
                while (true)
                {
                    for (int oy = 0; oy < thickness; oy++)
                        for (int ox = 0; ox < thickness; ox++)
                            Set(x0 + ox, y0 + oy, c);
                    if (x0 == x1 && y0 == y1) break;
                    int e2 = 2 * err;
                    if (e2 >= dy) { err += dy; x0 += sx; }
                    if (e2 <= dx) { err += dx; y0 += sy; }
                }
            }

            public void Triangle(int x0, int y0, int x1, int y1, int x2, int y2, Color light, Color mid, Color dark)
            {
                int minX = Mathf.Min(x0, Mathf.Min(x1, x2));
                int maxX = Mathf.Max(x0, Mathf.Max(x1, x2));
                int minY = Mathf.Min(y0, Mathf.Min(y1, y2));
                int maxY = Mathf.Max(y0, Mathf.Max(y1, y2));
                for (int y = minY; y <= maxY; y++)
                {
                    for (int x = minX; x <= maxX; x++)
                    {
                        if (PointInTri(x, y, x0, y0, x1, y1, x2, y2))
                        {
                            float tx = maxX > minX ? (float)(x - minX) / (maxX - minX) : 0.5f;
                            Set(x, y, tx < 0.34f ? light : (tx > 0.72f ? dark : mid));
                        }
                    }
                }
            }

            public void AddOutline(Color outlineColor)
            {
                List<(int, int)> border = new List<(int, int)>();
                for (int y = 0; y < H; y++)
                {
                    for (int x = 0; x < W; x++)
                    {
                        if (Get(x, y).a > 0.1f) continue;
                        if (Get(x - 1, y).a > 0.1f || Get(x + 1, y).a > 0.1f ||
                            Get(x, y - 1).a > 0.1f || Get(x, y + 1).a > 0.1f)
                        {
                            border.Add((x, y));
                        }
                    }
                }
                for (int i = 0; i < border.Count; i++) Set(border[i].Item1, border[i].Item2, outlineColor);
            }

            public void AddGroundShadow(int cx, int cy, int rx, int ry)
            {
                Color shadow = BastionPalette.WithAlpha(BastionPalette.OutlineDark, 0.45f);
                for (int y = cy - ry; y <= cy + ry; y++)
                {
                    for (int x = cx - rx; x <= cx + rx; x++)
                    {
                        if (Get(x, y).a > 0.05f) continue;
                        float nx = (x - cx) / (float)rx;
                        float ny = (y - cy) / (float)ry;
                        if (nx * nx + ny * ny <= 1f) Set(x, y, shadow);
                    }
                }
            }

            public Sprite Build(string key, int ppu = 32)
            {
                Texture2D tex = CreatePointTexture(W, H);
                tex.SetPixels(pixels);
                tex.Apply();
                Sprite sp = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), ppu);
                Cache[key] = sp;
                return sp;
            }

            private static bool PointInTri(float px, float py, float x0, float y0, float x1, float y1, float x2, float y2)
            {
                float d1 = Sign(px, py, x0, y0, x1, y1);
                float d2 = Sign(px, py, x1, y1, x2, y2);
                float d3 = Sign(px, py, x2, y2, x0, y0);
                bool hasNeg = (d1 < 0) || (d2 < 0) || (d3 < 0);
                bool hasPos = (d1 > 0) || (d2 > 0) || (d3 > 0);
                return !(hasNeg && hasPos);
            }

            private static float Sign(float x1, float y1, float x2, float y2, float x3, float y3)
                => (x1 - x3) * (y2 - y3) - (x2 - x3) * (y1 - y3);
        }

        private static Color Shade(Color c, float mult) => new Color(
            Mathf.Clamp01(c.r * mult), Mathf.Clamp01(c.g * mult), Mathf.Clamp01(c.b * mult), c.a);

        public static Sprite GetMainTowerSprite()
        {
            const string key = "RES_MainTower";
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            Sprite loaded = Resources.Load<Sprite>("Sprites/tower_monolith");
            if (loaded != null)
            {
                Cache[key] = loaded;
                return loaded;
            }

            var pc = new PixelCanvas(64, 64);
            Color stoneL = Shade(BastionPalette.TowerStone, 1.32f);
            Color stoneM = BastionPalette.TowerStone;
            Color stoneD = Shade(BastionPalette.TowerStone, 0.62f);
            Color goldL = BastionPalette.TowerSecondary;
            Color goldM = BastionPalette.GoldAccent;
            Color goldD = BastionPalette.GoldDark;
            Color lumL = BastionPalette.TowerSecondary;
            Color lumM = BastionPalette.TowerCore;
            Color lumD = Shade(BastionPalette.TowerCore, 0.55f);

            // Stepped Belle Epoque pedestal base
            pc.ShadedRect(12, 49, 40, 8, stoneL, stoneM, stoneD);
            pc.ShadedRect(16, 44, 32, 6, goldL, goldM, goldD);
            pc.ShadedRect(18, 16, 28, 29, stoneL, stoneM, stoneD);

            // Ornate gilded side buttress pillars
            pc.ShadedRect(15, 22, 5, 24, goldL, goldM, goldD);
            pc.ShadedRect(44, 22, 5, 24, goldL, goldM, goldD);

            // Pointed Monolith Spire Crown
            pc.Triangle(32, 5, 17, 18, 47, 18, goldL, goldM, goldD);
            pc.Triangle(32, 9, 22, 18, 42, 18, stoneL, stoneM, stoneD);
            pc.Rect(30, 3, 4, 5, goldL);

            // Recessed chiaroscuro niche & glowing Lumina diamond heart
            pc.Ellipse(32, 31, 9.5f, 10.5f, BastionPalette.ArenaDeep, BastionPalette.OutlineDark, BastionPalette.OutlineDark);
            pc.Ellipse(32, 31, 7.5f, 8.5f, lumL, lumM, lumD, dither: true);
            pc.Triangle(32, 22, 26, 31, 38, 31, lumL, lumM, lumM);
            pc.Triangle(32, 40, 26, 31, 38, 31, lumM, lumD, lumD);
            pc.Rect(30, 28, 3, 4, Color.white);

            // Gold filigree trim lines
            pc.Rect(18, 18, 28, 2, goldM);
            pc.Rect(18, 42, 28, 2, goldM);

            pc.AddOutline(BastionPalette.OutlineDark);
            pc.AddGroundShadow(32, 57, 23, 5);
            return pc.Build(key, 32);
        }

        public static Sprite GetTowerBarrelSprite()
        {
            const string key = "HD_TowerBarrel";
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            var pc = new PixelCanvas(32, 16);
            pc.ShadedRect(3, 5, 22, 6, BastionPalette.GoldAccent, BastionPalette.GoldDark, BastionPalette.ArenaFloor);
            pc.Rect(6, 7, 16, 2, BastionPalette.TowerCore);
            pc.Rect(22, 4, 5, 8, BastionPalette.GoldAccent);
            pc.Rect(25, 6, 4, 4, BastionPalette.TowerSecondary);
            pc.AddOutline(BastionPalette.OutlineDark);
            return pc.Build(key, 32);
        }

        // High-Detail 48x48 Pixel-Art RPG Heroes with 4-tone shading, distinct armor/robes, expressive headgear, and huge clear class weapons.
        public static Sprite GetHeroSprite(string heroKey, Color accent, Color secondary)
        {
            string key = $"RES_Hero_{heroKey}";
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            string resPath = $"Sprites/hero_{heroKey.ToLowerInvariant()}";
            Sprite loaded = Resources.Load<Sprite>(resPath);
            if (loaded != null)
            {
                Cache[key] = loaded;
                return loaded;
            }

            var pc = new PixelCanvas(48, 48);
            Color skinL = new Color(0.98f, 0.87f, 0.76f, 1f);
            Color skinM = new Color(0.86f, 0.72f, 0.60f, 1f);
            Color skinD = new Color(0.65f, 0.50f, 0.42f, 1f);
            Color accL = Shade(accent, 1.32f);
            Color accM = accent;
            Color accD = Shade(accent, 0.58f);
            Color goldL = BastionPalette.TowerSecondary;
            Color goldM = BastionPalette.GoldAccent;
            Color goldD = BastionPalette.GoldDark;
            Color woodL = new Color(0.64f, 0.44f, 0.25f, 1f);
            Color woodM = new Color(0.46f, 0.30f, 0.16f, 1f);
            Color woodD = new Color(0.28f, 0.17f, 0.09f, 1f);
            Color steelL = new Color(0.86f, 0.92f, 0.96f, 1f);
            Color steelM = new Color(0.56f, 0.64f, 0.74f, 1f);
            Color steelD = new Color(0.32f, 0.38f, 0.48f, 1f);

            int cx = 20; // Character slightly left-of-center to showcase large iconic weapon on right!

            switch (heroKey)
            {
                case "Paladin": // MELEE SHIELD & GREATSWORD VANGUARD TANK
                    // big gilded cape flowing behind
                    pc.Triangle(cx - 10, 40, cx + 10, 40, cx, 18, BastionPalette.EnemyBoss, Shade(BastionPalette.EnemyBoss, 0.7f), BastionPalette.ArenaDeep);
                    // Armored greaves & boots
                    pc.ShadedRect(cx - 6, 33, 5, 9, steelL, steelM, steelD);
                    pc.ShadedRect(cx + 1, 33, 5, 9, steelL, steelM, steelD);
                    pc.Rect(cx - 7, 39, 6, 3, goldD);
                    pc.Rect(cx + 1, 39, 6, 3, goldD);
                    // Heavy gilded breastplate & broad pauldrons
                    pc.ShadedRect(cx - 8, 20, 16, 14, goldL, goldM, goldD);
                    pc.ShadedRect(cx - 6, 22, 12, 10, steelL, steelM, steelD);
                    pc.Rect(cx - 1, 22, 2, 10, goldM); // Golden cross chest emblem
                    pc.Rect(cx - 5, 25, 10, 2, goldM);
                    pc.Ellipse(cx - 9, 22, 4.2f, 3.8f, goldL, goldM, goldD);
                    pc.Ellipse(cx + 9, 22, 4.2f, 3.8f, goldL, goldM, goldD);
                    // Knight Greathelm with tall crimson-gold plume
                    pc.Triangle(cx, 3, cx - 5, 11, cx + 4, 11, BastionPalette.EnemyGrunt, BastionPalette.EnemyBoss, BastionPalette.OutlineDark);
                    pc.ShadedRect(cx - 6, 9, 12, 11, steelL, steelM, steelD);
                    pc.Rect(cx - 4, 14, 8, 2, BastionPalette.OutlineDark); // T-visor slit
                    pc.Rect(cx - 1, 14, 2, 5, BastionPalette.OutlineDark);
                    pc.Rect(cx - 6, 10, 12, 2, goldM); // Helm brow band
                    // big TOWER SHIELD on left
                    pc.ShadedRect(2, 17, 11, 19, goldL, goldM, goldD);
                    pc.ShadedRect(4, 19, 7, 15, steelL, steelM, steelD);
                    pc.Rect(7, 21, 2, 11, goldL);
                    pc.Rect(5, 25, 6, 2, goldL);
                    // big BROAD GREATSWORD raised on right.
                    pc.ShadedRect(34, 6, 5, 24, Color.white, steelL, steelM);
                    pc.Triangle(36, 2, 33, 7, 39, 7, Color.white, steelL, steelM);
                    pc.Rect(31, 29, 11, 3, goldM); // Crossguard
                    pc.ShadedRect(35, 32, 3, 6, woodL, woodM, woodD); // Hilt
                    pc.Rect(34, 37, 5, 3, goldL); // Pommel
                    break;

                case "Archer": // HOODED FOREST RANGER + GIANT CURVED LONGBOW & CYAN ARROW
                    // Boots & tunic
                    pc.ShadedRect(cx - 5, 34, 4, 8, woodL, woodM, woodD);
                    pc.ShadedRect(cx + 1, 34, 4, 8, woodL, woodM, woodD);
                    pc.ShadedRect(cx - 7, 20, 14, 15, accL, accM, accD);
                    pc.Rect(cx - 7, 28, 14, 3, woodM); // Leather belt
                    pc.Rect(cx - 1, 28, 3, 3, goldM);  // Belt buckle
                    // Flowing ranger cloak & scarf
                    pc.Triangle(cx - 11, 36, cx - 5, 20, cx - 3, 35, accM, accD, BastionPalette.ArenaDeep);
                    pc.Ellipse(cx, 14, 6.2f, 6.5f, accL, accM, accD); // Ranger hood
                    pc.Ellipse(cx + 1, 15, 4.2f, 4.4f, skinL, skinM, skinD); // Face inside hood
                    pc.Rect(cx, 14, 1, 2, BastionPalette.OutlineDark);
                    pc.Rect(cx + 3, 14, 1, 2, BastionPalette.OutlineDark);
                    // Quiver on back
                    pc.Line(cx - 8, 12, cx - 5, 22, woodM, 3);
                    pc.Rect(cx - 9, 10, 3, 3, goldL);
                    // GIANT CURVED GOLDEN LONGBOW on right + GLOWING CYAN ARROW
                    pc.Line(29, 8, 36, 15, woodL, 2);
                    pc.Line(36, 15, 38, 24, goldM, 3);
                    pc.Line(38, 24, 36, 33, goldM, 2);
                    pc.Line(36, 33, 29, 40, woodL, 2);
                    pc.Line(29, 10, 29, 38, BastionPalette.TowerSecondary, 1); // Bowstring
                    // Drawn glowing arrow.
                    pc.Line(22, 24, 43, 24, BastionPalette.TowerCore, 2);
                    pc.Triangle(46, 24, 41, 21, 41, 27, Color.white, BastionPalette.TowerCore, BastionPalette.TowerCore);
                    break;

                case "Mage": // TALL POINTED CRIMSON WIZARD HAT + BLAZING FIREBALL STAFF
                    // Flowing crimson & gold sorcerer robes
                    pc.Triangle(cx, 18, cx - 10, 41, cx + 10, 41, accL, accM, accD);
                    pc.ShadedRect(cx - 3, 22, 6, 19, goldL, goldM, goldD); // Gold center stole
                    pc.Ellipse(cx, 16, 4.6f, 4.6f, skinL, skinM, skinD);
                    pc.Rect(cx - 2, 16, 1, 2, BastionPalette.OutlineDark);
                    pc.Rect(cx + 2, 16, 1, 2, BastionPalette.OutlineDark);
                    // ICONIC TALL POINTED WIZARD HAT (sweeping brim + tall curved tip.)
                    pc.ShadedRect(cx - 12, 12, 24, 3, accL, accM, accD);
                    pc.Triangle(cx - 3, 2, cx - 8, 13, cx + 8, 13, accL, accM, accD);
                    pc.Rect(cx - 7, 11, 14, 2, goldM); // Gold hatband
                    // TALL WOOD STAFF topped with big FIREBALL.
                    pc.ShadedRect(35, 16, 3, 26, woodL, woodM, woodD);
                    pc.Line(cx + 6, 26, 35, 26, accM, 3); // Arm holding staff
                    pc.Ellipse(37, 11, 6.8f, 6.8f, new Color(1f, 0.36f, 0.10f), accM, accD, dither: true);
                    pc.Ellipse(37, 11, 4.4f, 4.4f, Color.white, BastionPalette.GoldAccent, new Color(1f, 0.52f, 0.12f));
                    pc.Rect(36, 9, 2, 2, Color.white);
                    break;

                case "Lightning": // AMETHYST STORM CLAIRVOYANT + HUGE CRACKLING LIGHTNING BOLT
                    // Violet chiaroscuro robe & gold mantle
                    pc.Triangle(cx, 19, cx - 9, 41, cx + 9, 41, accL, accM, accD);
                    pc.ShadedRect(cx - 9, 20, 18, 5, goldL, goldM, goldD);
                    pc.Ellipse(cx, 14, 5.2f, 5.2f, skinL, skinM, skinD);
                    // Storm circlet crown & glowing eyes
                    pc.Rect(cx - 6, 9, 12, 3, goldM);
                    pc.Rect(cx - 5, 6, 2, 4, goldL);
                    pc.Rect(cx + 3, 6, 2, 4, goldL);
                    pc.Rect(cx - 2, 14, 2, 2, BastionPalette.HeroLightning);
                    pc.Rect(cx + 2, 14, 2, 2, BastionPalette.HeroLightning);
                    // big ZIG-ZAG GOLDEN-WHITE LIGHTNING BOLT SCEPTER on right.
                    pc.Line(39, 4, 31, 15, BastionPalette.GoldAccent, 4);
                    pc.Line(31, 15, 41, 17, Color.white, 4);
                    pc.Line(41, 17, 32, 30, BastionPalette.GoldAccent, 4);
                    pc.Line(32, 30, 35, 41, woodM, 3);
                    pc.Line(38, 6, 33, 15, Color.white, 2);
                    pc.Line(39, 18, 33, 28, Color.white, 2);
                    break;

                case "Healer": // IVORY-GOLD CLERIC ROBE + HUGE GLOWING EMERALD '+' CROSS STAFF
                    // Pure ivory & gold cleric vestment
                    pc.Triangle(cx, 18, cx - 10, 41, cx + 10, 41, Color.white, BastionPalette.TowerSecondary, BastionPalette.TextMuted);
                    pc.ShadedRect(cx - 3, 21, 6, 20, goldL, goldM, goldD);
                    pc.Rect(cx - 1, 25, 2, 7, accM); // Small green cross on chest
                    pc.Rect(cx - 3, 27, 6, 2, accM);
                    // White-gold hood & serene face
                    pc.Ellipse(cx, 13, 6.8f, 6.8f, Color.white, BastionPalette.TowerSecondary, goldD);
                    pc.Ellipse(cx, 15, 4.3f, 4.4f, skinL, skinM, skinD);
                    pc.Rect(cx - 2, 14, 1, 2, BastionPalette.OutlineDark);
                    pc.Rect(cx + 2, 14, 1, 2, BastionPalette.OutlineDark);
                    // TALL GOLD STAFF topped with big BRIGHT EMERALD '+' HEALER CROSS.
                    pc.ShadedRect(35, 17, 3, 25, goldL, goldM, goldD);
                    pc.Line(cx + 6, 26, 35, 26, BastionPalette.TowerSecondary, 3);
                    pc.ShadedRect(34, 4, 5, 15, accL, accM, accD);  // Vertical cross bar
                    pc.ShadedRect(29, 9, 15, 5, accL, accM, accD);  // Horizontal cross bar
                    pc.Rect(35, 6, 3, 11, Color.white);
                    pc.Rect(31, 10, 11, 3, Color.white);
                    break;

                case "Engineer": // BASTION ARTISAN (COPPER GOGGLES, LEATHER SMITH APRON, GIANT STEEL WRENCH!)
                    Color apronL = new Color(0.55f, 0.36f, 0.22f, 1f);
                    Color apronM = new Color(0.38f, 0.24f, 0.15f, 1f);
                    Color apronD = new Color(0.22f, 0.13f, 0.08f, 1f);
                    // Sturdy artisan boots
                    pc.ShadedRect(cx - 5, 34, 4, 8, apronM, apronD, BastionPalette.OutlineDark);
                    pc.ShadedRect(cx + 1, 34, 4, 8, apronM, apronD, BastionPalette.OutlineDark);
                    // Deep slate tunic + thick leather forging apron & brass buckle belt
                    pc.ShadedRect(cx - 7, 20, 14, 15, steelM, steelD, BastionPalette.OutlineDark);
                    pc.ShadedRect(cx - 5, 22, 10, 13, apronL, apronM, apronD);
                    pc.Rect(cx - 7, 28, 14, 2, goldM);
                    pc.Rect(cx - 2, 27, 4, 4, goldL); // Brass belt buckle
                    // Copper pauldron on left shoulder
                    pc.Ellipse(cx - 6, 22, 4.2f, 3.6f, accL, accM, accD);
                    // Hooded cap + iconic brass smithing goggles with glowing cyan lenses.
                    pc.Ellipse(cx, 13, 6.8f, 6.2f, apronL, apronM, apronD);
                    pc.Ellipse(cx, 15, 4.4f, 4.2f, skinL, skinM, skinD);
                    pc.Rect(cx - 6, 11, 12, 3, accM); // Goggle strap
                    pc.Rect(cx - 5, 10, 4, 4, goldL); // Left brass goggle frame
                    pc.Rect(cx + 1, 10, 4, 4, goldL); // Right brass goggle frame
                    pc.Rect(cx - 4, 11, 2, 2, BastionPalette.TowerCore); // Glowing cyan lens
                    pc.Rect(cx + 2, 11, 2, 2, BastionPalette.TowerCore); // Glowing cyan lens
                    // Left hand holding warm glowing amber repair spark/lantern
                    pc.Ellipse(8, 26, 3.8f, 3.8f, Color.white, accL, accM);
                    // big clear STEEL MECHANIC WRENCH on right.
                    pc.Line(cx + 5, 29, 36, 12, steelM, 4);
                    pc.Line(cx + 5, 28, 35, 11, steelL, 2);
                    // U-shaped wrench jaws at top-right.
                    pc.Ellipse(38, 10, 5.5f, 5.5f, steelL, steelM, steelD);
                    pc.Rect(38, 5, 6, 5, Color.clear); // Cutout for wrench jaw notch
                    pc.Set(41, 7, Color.clear);
                    pc.Set(40, 8, Color.clear);
                    pc.AddOutline(BastionPalette.OutlineDark);
                    pc.AddGroundShadow(cx + 1, 42, 11, 3);
                    return pc.Build(key, 36);

                default: // FROST KNIGHT (MELEE ICE HALBERD & GLACIAL SHIELD BRUISER)
                    pc.ShadedRect(cx - 6, 33, 5, 9, steelL, steelM, steelD);
                    pc.ShadedRect(cx + 1, 33, 5, 9, steelL, steelM, steelD);
                    pc.ShadedRect(cx - 8, 20, 16, 14, accL, accM, accD);
                    pc.ShadedRect(cx - 5, 22, 10, 10, steelL, steelM, steelD);
                    // Plumed Frost Helmet
                    pc.Triangle(cx, 3, cx - 5, 11, cx + 5, 11, Color.white, accL, accM);
                    pc.ShadedRect(cx - 6, 9, 12, 11, accL, steelL, steelM);
                    pc.Rect(cx - 4, 14, 8, 2, BastionPalette.ArenaDeep);
                    pc.Rect(cx - 2, 14, 2, 2, Color.white);
                    pc.Rect(cx + 2, 14, 2, 2, Color.white);
                    // Icy Buckler Shield on left
                    pc.Ellipse(7, 26, 5.5f, 7.5f, Color.white, accL, accD);
                    pc.Rect(6, 22, 2, 8, Color.white);
                    pc.Rect(4, 25, 6, 2, Color.white);
                    // big CRYSTALLINE FROST HALBERD / SPEAR on right.
                    pc.ShadedRect(35, 15, 3, 27, steelL, steelM, steelD);
                    pc.Triangle(36, 2, 31, 16, 41, 16, Color.white, accL, accM); // Spear tip
                    pc.Triangle(45, 14, 37, 10, 37, 22, Color.white, accL, accD); // Halberd axe blade!
                    break;
            }

            pc.AddOutline(BastionPalette.OutlineDark);
            pc.AddGroundShadow(cx + 2, 43, 12, 3);
            return pc.Build(key, 32);
        }

        public static Sprite GetEnemySprite(string enemyKey)
        {
            string key = $"DF_ForestEnemy_{enemyKey}";
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            string resPath = $"Sprites/enemy_{enemyKey.ToLowerInvariant()}";
            Sprite loaded = Resources.Load<Sprite>(resPath);
            if (loaded != null)
            {
                Cache[key] = loaded;
                return loaded;
            }

            if (enemyKey == "Boss")
            {
                // 80x80 Original Dark Fantasy Boss: Fallen Forest Monarch (Gilded Stag Antlers + Crimson Cloak + Rune Halberd)
                var pc = new PixelCanvas(80, 80);
                Color redL = Shade(BastionPalette.EnemyBoss, 1.42f);
                Color redM = BastionPalette.EnemyBoss;
                Color redD = Shade(BastionPalette.EnemyBoss, 0.48f);
                Color armorL = new Color(0.46f, 0.43f, 0.50f, 1f);
                Color armorM = new Color(0.28f, 0.25f, 0.32f, 1f);
                Color armorD = new Color(0.14f, 0.12f, 0.17f, 1f);
                Color goldL = BastionPalette.BossCrown;
                Color goldM = BastionPalette.GoldAccent;
                Color goldD = BastionPalette.GoldDark;
                Color boneL = BastionPalette.TowerSecondary;
                Color boneM = new Color(0.75f, 0.68f, 0.58f, 1f);

                // Sweeping tattered wine-crimson royal cape
                pc.Triangle(36, 26, 8, 70, 62, 70, redL, redM, redD);
                pc.Triangle(20, 42, 6, 68, 28, 66, redM, redD, BastionPalette.ArenaDeep);

                // Towering Gilded Stag Antler Crown (clear Dark Fantasy Forest Monarch.)
                pc.Line(29, 20, 17, 7, goldM, 3);
                pc.Line(17, 7, 13, 14, goldL, 2);
                pc.Line(22, 13, 22, 4, goldL, 2);
                pc.Line(43, 20, 55, 7, goldM, 3);
                pc.Line(55, 7, 59, 14, goldL, 2);
                pc.Line(50, 13, 50, 4, goldL, 2);

                // Armored obsidian-gold torso & spiked pauldrons
                pc.ShadedRect(24, 30, 24, 28, armorL, armorM, armorD);
                pc.ShadedRect(27, 56, 7, 14, armorM, armorD, BastionPalette.OutlineDark);
                pc.ShadedRect(38, 56, 7, 14, armorM, armorD, BastionPalette.OutlineDark);
                pc.Ellipse(21, 34, 7.5f, 6.5f, goldL, goldM, goldD);
                pc.Ellipse(51, 34, 7.5f, 6.5f, goldL, goldM, goldD);

                // golden-crimson solar heart inside chest armor
                pc.Ellipse(36, 42, 6.5f, 7.5f, Color.white, goldL, redL, dither: true);
                pc.Rect(34, 38, 4, 8, Color.white);

                // Crowned skull-helm head with glowing molten eyes
                pc.ShadedRect(29, 17, 14, 14, boneL, boneM, armorD);
                pc.Rect(27, 16, 18, 4, goldM); // Royal crown band
                pc.Rect(31, 23, 3, 2, BastionPalette.DangerRed);
                pc.Rect(38, 23, 3, 2, BastionPalette.DangerRed);
                pc.Rect(32, 23, 1, 1, goldL);
                pc.Rect(39, 23, 1, 1, goldL);

                // Giant Gilded Battle Halberd held on right.
                pc.ShadedRect(62, 10, 4, 62, goldL, goldM, goldD);
                pc.Triangle(64, 3, 58, 16, 70, 16, Color.white, goldL, goldM);
                pc.Triangle(78, 22, 65, 13, 65, 34, redL, goldL, goldD);
                pc.Line(50, 40, 62, 40, armorL, 4);

                pc.AddOutline(BastionPalette.OutlineDark);
                pc.AddGroundShadow(38, 72, 26, 5);
                return pc.Build(key, 30);
            }

            if (enemyKey == "Tank")
            {
                // 60x60 Original Dark Fantasy Tank: Corrupted Ancient Moss Treant / Forest Ent.
                var pc = new PixelCanvas(60, 60);
                Color barkL = new Color(0.42f, 0.30f, 0.21f, 1f);
                Color barkM = new Color(0.28f, 0.19f, 0.13f, 1f);
                Color barkD = new Color(0.15f, 0.10f, 0.07f, 1f);
                Color mossL = new Color(0.32f, 0.56f, 0.30f, 1f);
                Color mossM = BastionPalette.ForestGrassLite;
                Color mossD = BastionPalette.ForestGrassDark;
                Color ember = new Color(1.0f, 0.62f, 0.18f, 1f);

                // big gnarled tree trunk torso & root legs
                pc.ShadedRect(17, 16, 26, 26, barkL, barkM, barkD);
                pc.ShadedRect(16, 40, 10, 13, barkM, barkD, BastionPalette.OutlineDark);
                pc.ShadedRect(34, 40, 10, 13, barkM, barkD, BastionPalette.OutlineDark);

                // Huge mossy boulder-wood fists on left & right
                pc.Ellipse(11, 31, 7.5f, 11f, barkL, barkM, barkD, dither: true);
                pc.Ellipse(49, 31, 7.5f, 11f, barkL, barkM, barkD, dither: true);

                // Moss canopy & jagged deadwood branches sprouting from shoulders/head
                pc.Ellipse(20, 14, 9f, 6.5f, mossL, mossM, mossD, dither: true);
                pc.Ellipse(40, 14, 9f, 6.5f, mossL, mossM, mossD, dither: true);
                pc.Ellipse(30, 12, 11f, 7f, mossL, mossM, mossD, dither: true);
                pc.Line(18, 12, 11, 3, barkL, 3);
                pc.Line(42, 12, 49, 3, barkL, 3);

                // Hollow tree face with amber eyes & carved chest rune
                pc.Ellipse(30, 23, 8f, 5f, barkD, BastionPalette.OutlineDark, BastionPalette.OutlineDark);
                pc.Rect(24, 21, 4, 3, ember);
                pc.Rect(33, 21, 4, 3, ember);
                pc.Rect(25, 22, 2, 1, Color.white);
                pc.Rect(34, 22, 2, 1, Color.white);
                pc.Line(26, 31, 30, 36, ember, 2);
                pc.Line(30, 36, 34, 31, ember, 2);

                pc.AddOutline(BastionPalette.OutlineDark);
                pc.AddGroundShadow(30, 54, 21, 4);
                return pc.Build(key, 34);
            }

            if (enemyKey == "Runner")
            {
                // 52x40 Original Dark Fantasy Runner: Dire Shadow Forest Wolf sprinting right.
                var pc = new PixelCanvas(52, 40);
                Color furL = new Color(0.36f, 0.35f, 0.42f, 1f);
                Color furM = new Color(0.20f, 0.19f, 0.25f, 1f);
                Color furD = new Color(0.10f, 0.09f, 0.14f, 1f);
                Color maneL = BastionPalette.GoldAccent;
                Color maneM = BastionPalette.GoldDark;

                // Bushy wolf tail streaming left
                pc.Triangle(2, 17, 14, 14, 12, 23, furL, furM, furD);
                // Lean sprinting wolf torso
                pc.Ellipse(24, 20, 12f, 6.5f, furL, furM, furD);
                // Sprinting 4 wolf legs
                pc.Line(15, 24, 9, 34, furM, 3);
                pc.Line(19, 24, 17, 34, furD, 3);
                pc.Line(31, 24, 36, 34, furM, 3);
                pc.Line(35, 23, 42, 32, furL, 3);
                // Bristling golden-tipped wolf ruff/mane
                pc.Triangle(26, 10, 18, 17, 34, 17, maneL, maneM, furD);
                // Fierce wolf head, pointed ears & snapping jaw facing right
                pc.Ellipse(37, 15, 6.5f, 5.5f, furL, furM, furD);
                pc.Triangle(33, 5, 31, 12, 36, 11, furL, furM, furD);  // Back ear
                pc.Triangle(38, 6, 36, 12, 40, 12, furL, furM, furD);  // Front ear
                pc.ShadedRect(41, 14, 8, 5, furL, furM, furD);         // Snout
                pc.Rect(43, 18, 2, 2, Color.white);                    // Fang!
                pc.Rect(46, 18, 2, 2, Color.white);
                pc.Rect(38, 13, 3, 2, BastionPalette.DangerRed);       // Glowing predator eye
                pc.Rect(39, 13, 1, 1, BastionPalette.BossCrown);

                pc.AddOutline(BastionPalette.OutlineDark);
                pc.AddGroundShadow(26, 35, 16, 3);
                return pc.Build(key, 38);
            }

            // Default Grunt: 48x48 Original Dark Fantasy Forest Goblin / Shadow Imp with jagged cleaver.
            var g = new PixelCanvas(48, 48);
            Color gobL = new Color(0.46f, 0.58f, 0.34f, 1f);
            Color gobM = new Color(0.30f, 0.42f, 0.22f, 1f);
            Color gobD = new Color(0.18f, 0.26f, 0.14f, 1f);
            Color ragL = Shade(BastionPalette.EnemyGrunt, 1.25f);
            Color ragM = BastionPalette.EnemyGrunt;
            Color ragD = Shade(BastionPalette.EnemyGrunt, 0.50f);
            Color steelL = new Color(0.82f, 0.85f, 0.88f, 1f);
            Color steelD = new Color(0.42f, 0.45f, 0.50f, 1f);

            // Hunched goblin legs & tattered crimson forest cloak
            g.ShadedRect(17, 33, 5, 8, gobM, gobD, BastionPalette.OutlineDark);
            g.ShadedRect(25, 33, 5, 8, gobM, gobD, BastionPalette.OutlineDark);
            g.Triangle(23, 20, 11, 36, 34, 36, ragL, ragM, ragD);
            g.ShadedRect(16, 22, 14, 12, ragL, ragM, ragD);

            // Goblin head with big pointed ears & fierce yellow-red eyes
            g.Triangle(6, 14, 16, 14, 15, 21, gobL, gobM, gobD);   // Left pointed ear
            g.Triangle(39, 14, 29, 14, 30, 21, gobL, gobM, gobD);  // Right pointed ear
            g.Ellipse(23, 17, 7.5f, 6.5f, gobL, gobM, gobD);
            g.Rect(19, 16, 3, 2, BastionPalette.GoldAccent);
            g.Rect(25, 16, 3, 2, BastionPalette.GoldAccent);
            g.Rect(20, 16, 1, 1, BastionPalette.DangerRed);
            g.Rect(26, 16, 1, 1, BastionPalette.DangerRed);
            g.Rect(21, 20, 5, 1, Color.white); // Toothy grin

            // Jagged rusted iron cleaver held on right.
            g.Line(29, 27, 36, 25, gobM, 3);
            g.ShadedRect(35, 13, 6, 14, steelL, steelD, BastionPalette.ArenaFloor);
            g.Triangle(41, 11, 35, 14, 41, 18, steelL, steelL, steelD);
            g.Rect(35, 26, 3, 6, BastionPalette.ForestTrunk);

            g.AddOutline(BastionPalette.OutlineDark);
            g.AddGroundShadow(24, 42, 12, 3);
            return g.Build(key, 36);
        }

        private static Sprite LoadResSpriteWithPpu(string resPath, float ppu)
        {
            string cacheKey = $"VFX_RES_{resPath}_{ppu:0}";
            if (Cache.TryGetValue(cacheKey, out Sprite hit) && hit != null) return hit;

            Texture2D tex = Resources.Load<Texture2D>(resPath);
            if (tex == null)
            {
                Sprite spLoaded = Resources.Load<Sprite>(resPath);
                if (spLoaded != null) tex = spLoaded.texture;
            }
            if (tex == null) return null;

            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Sprite created = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), ppu);
            Cache[cacheKey] = created;
            return created;
        }

        public static Sprite GetMeleeSlashSprite(string key, Color outerColor, Color coreColor)
        {
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            string res = (key != null && key.IndexOf("Frost", System.StringComparison.OrdinalIgnoreCase) >= 0)
                ? "Sprites/vfx_slash_frost"
                : "Sprites/vfx_slash_gold";
            Sprite custom = LoadResSpriteWithPpu(res, 154f);
            if (custom != null)
            {
                Cache[key] = custom;
                return custom;
            }

            var pc = new PixelCanvas(40, 40);
            for (int y = 0; y < 40; y++)
            {
                for (int x = 0; x < 40; x++)
                {
                    float dx = (x - 20f) / 18f;
                    float dy = (y - 20f) / 18f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    // Bold crescent slash facing +X
                    if (dx > -0.15f && r >= 0.52f && r <= 0.96f)
                    {
                        float innerShift = Mathf.Sqrt((dx + 0.25f) * (dx + 0.25f) + dy * dy);
                        if (innerShift > 0.72f)
                        {
                            pc.Set(x, y, r > 0.76f ? coreColor : outerColor);
                        }
                    }
                }
            }
            return pc.Build(key, 32);
        }

        public static Sprite GetProjectileSprite(string projKey, Color mainColor, Color coreColor)
        {
            string key = $"HD_Proj_{projKey}";
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            string resPath = projKey switch
            {
                "Arrow" => "Sprites/vfx_proj_arrow",
                "MageOrb" => "Sprites/vfx_proj_fireball",
                "Frost" => "Sprites/vfx_proj_frost",
                _ => "Sprites/vfx_proj_tower"
            };
            float ppu = projKey == "MageOrb" ? 128f : 120f;
            Sprite custom = LoadResSpriteWithPpu(resPath, ppu);
            if (custom != null)
            {
                Cache[key] = custom;
                return custom;
            }

            var pc = new PixelCanvas(20, 14);
            switch (projKey)
            {
                case "Arrow":
                    pc.Line(2, 7, 15, 7, BastionPalette.GoldAccent, 2);
                    pc.Triangle(19, 7, 13, 3, 13, 11, Color.white, mainColor, mainColor);
                    pc.Line(2, 5, 5, 7, coreColor, 1);
                    pc.Line(2, 9, 5, 7, coreColor, 1);
                    break;
                case "MageOrb":
                    pc.Ellipse(10, 7, 5.5f, 5.5f, coreColor, mainColor, Shade(mainColor, 0.55f));
                    pc.Ellipse(9, 6, 2.5f, 2.5f, Color.white, coreColor, coreColor);
                    break;
                case "Frost":
                    pc.Triangle(18, 7, 8, 2, 8, 12, Color.white, mainColor, Shade(mainColor, 0.6f));
                    pc.Triangle(2, 7, 8, 3, 8, 11, mainColor, Shade(mainColor, 0.7f), Shade(mainColor, 0.5f));
                    break;
                default:
                    pc.Ellipse(10, 7, 4.5f, 4.5f, Color.white, mainColor, BastionPalette.GoldDark);
                    break;
            }
            pc.AddOutline(BastionPalette.OutlineDark);
            return pc.Build(key, 32);
        }

        public static Sprite GetForestClearingBackdrop(int width = 480, int height = 270)
        {
            const string key = "RES_ForestClearingBackdrop";
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            Sprite loaded = Resources.Load<Sprite>("Sprites/bg_forest_clearing");
            if (loaded != null)
            {
                Cache[key] = loaded;
                return loaded;
            }

            Texture2D tex = CreatePointTexture(width, height);
            float cx = width * 0.5f;
            float cy = height * 0.5f;

            Color sunlitGrass = new Color(0.22f, 0.36f, 0.24f, 1f);
            Color warmDirt = new Color(0.28f, 0.24f, 0.19f, 1f);
            Color paleStone = new Color(0.32f, 0.30f, 0.34f, 1f);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float dx = (x - cx) / (width * 0.5f);
                    float dy = (y - cy) / (height * 0.5f);
                    float r = Mathf.Sqrt(dx * dx * 0.80f + dy * dy);

                    int h1 = ((x * 73856093) ^ (y * 19349663)) & 255;
                    int h2 = (((x / 3) * 83492791) ^ ((y / 3) * 297121507)) & 255;
                    float n1 = h1 / 255f;
                    float n2 = h2 / 255f;

                    Color col;
                    if (r < 0.44f + (n2 - 0.5f) * 0.10f)
                    {
                        col = (n1 > 0.62f) ? sunlitGrass : (n1 > 0.25f ? BastionPalette.ForestGrassLite : BastionPalette.ForestGrassMid);
                    }
                    else if (r < 0.66f + (n2 - 0.5f) * 0.10f)
                    {
                        col = (n1 > 0.58f) ? BastionPalette.ForestGrassMid : BastionPalette.ForestGrassDark;
                    }
                    else if (r < 0.86f + (n2 - 0.5f) * 0.08f)
                    {
                        col = (n1 > 0.52f) ? BastionPalette.ForestGrassDark : BastionPalette.ForestCanopy1;
                    }
                    else
                    {
                        col = (n1 > 0.65f) ? BastionPalette.ForestCanopy1 : BastionPalette.ArenaDeep;
                    }

                    // 2px pixel grass blade tufts
                    if (r < 0.72f && ((x + (y / 2) * 5) % 13 == 0) && (y % 7 < 2) && n1 > 0.4f)
                    {
                        col = Shade(col, 0.78f);
                    }

                    // Wildflower clusters (Clair Obscur crimson poppies & golden expedition blooms)
                    if (r > 0.19f && r < 0.68f)
                    {
                        if (h1 == 17 || h1 == 18) col = BastionPalette.EnemyGrunt;
                        else if (h1 == 91) col = BastionPalette.GoldAccent;
                        else if (h1 == 145) col = BastionPalette.TowerSecondary;
                    }

                    // Weathered ancient dirt & cobblestone cross-paths
                    bool onPath = (Mathf.Abs(dx) < 0.048f + (n2 - 0.5f) * 0.018f || Mathf.Abs(dy) < 0.062f + (n2 - 0.5f) * 0.018f) && r < 0.76f;
                    if (onPath && n1 > 0.22f)
                    {
                        col = (h1 % 11 == 0) ? paleStone : Color.Lerp(col, warmDirt, 0.68f);
                    }

                    tex.SetPixel(x, y, col);
                }
            }

            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 24);
            Cache[key] = sp;
            return sp;
        }

        public static Sprite GetPixelTreeSprite(string variantKey, Color leafDark, Color leafMid, Color leafLite)
        {
            string key = $"HD48_Tree_{variantKey}";
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            var pc = new PixelCanvas(48, 56);
            Color trunkL = Shade(BastionPalette.ForestTrunk, 1.35f);
            Color trunkM = BastionPalette.ForestTrunk;
            Color trunkD = Shade(BastionPalette.ForestTrunk, 0.58f);

            // Gnarled trunk & root flare
            pc.ShadedRect(20, 32, 8, 19, trunkL, trunkM, trunkD);
            pc.Triangle(20, 44, 14, 51, 22, 51, trunkL, trunkM, trunkD);
            pc.Triangle(28, 44, 26, 51, 34, 51, trunkM, trunkD, trunkD);

            // Multi-clustered volumetric 4-tone pixel canopy (deep foliage depth.)
            pc.Ellipse(16, 26, 12f, 11f, leafMid, leafDark, Shade(leafDark, 0.72f), dither: true);
            pc.Ellipse(32, 26, 12f, 11f, leafMid, leafDark, Shade(leafDark, 0.72f), dither: true);
            pc.Ellipse(24, 24, 15f, 12f, leafLite, leafMid, leafDark, dither: true);
            pc.Ellipse(19, 17, 11f, 10f, leafLite, leafMid, leafDark, dither: true);
            pc.Ellipse(29, 18, 10f, 9f, leafLite, leafMid, leafDark, dither: true);
            pc.Ellipse(24, 12, 10f, 8f, Shade(leafLite, 1.18f), leafLite, leafMid, dither: true);

            pc.AddOutline(BastionPalette.OutlineDark);
            pc.AddGroundShadow(24, 52, 15, 3);
            return pc.Build(key, 32);
        }

        public static Sprite GetPixelRockSprite()
        {
            const string key = "HD_ForestRock";
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            var pc = new PixelCanvas(28, 20);
            pc.Ellipse(14, 12, 11f, 6.5f, BastionPalette.TowerStone, BastionPalette.ArenaStoneLight, BastionPalette.ArenaFloor, dither: true);
            pc.Ellipse(11, 8, 6.5f, 3.2f, BastionPalette.ForestGrassLite, BastionPalette.ForestGrassMid, BastionPalette.ForestGrassDark); // Moss cap
            pc.AddOutline(BastionPalette.OutlineDark);
            pc.AddGroundShadow(14, 17, 11, 2);
            return pc.Build(key, 32);
        }

        public static Sprite GetHeroSlotSprite() => GetPixelRockSprite();

        public static Sprite GetPetalSprite(string key, Color color)
        {
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;
            var pc = new PixelCanvas(6, 6);
            pc.Rect(2, 1, 2, 4, color);
            pc.Rect(1, 2, 4, 2, color);
            return pc.Build(key, 32);
        }

        public static Sprite GetPixelRing(string key, int size, Color ringColor, float innerR = 0.94f, float outerR = 0.99f)
        {
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            if (key == "AoE_Ring_PA" || key == "TauntAuraRing")
            {
                Sprite customRing = LoadResSpriteWithPpu("Sprites/vfx_explosion_ring", 256f);
                if (customRing != null)
                {
                    Cache[key] = customRing;
                    return customRing;
                }
            }

            Texture2D tex = CreatePointTexture(size, size);
            float inv = 1f / size;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2((x + 0.5f) * inv * 2f - 1f, (y + 0.5f) * inv * 2f - 1f);
                    float r = p.magnitude;
                    tex.SetPixel(x, y, (r >= innerR && r <= outerR) ? ringColor : Color.clear);
                }
            }
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            Cache[key] = sp;
            return sp;
        }

        public static Sprite GetArenaStoneDisc(int size = 192)
        {
            const string key = "HD_ArenaStoneDisc";
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            Texture2D tex = CreatePointTexture(size, size);
            float inv = 1f / size;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2((x + 0.5f) * inv * 2f - 1f, (y + 0.5f) * inv * 2f - 1f);
                    float r = p.magnitude;
                    if (r > 0.98f) { tex.SetPixel(x, y, Color.clear); continue; }

                    if (r > 0.955f) tex.SetPixel(x, y, BastionPalette.ArenaRingGlow);
                    else if (r > 0.935f) tex.SetPixel(x, y, BastionPalette.OutlineDark);
                    else if (Mathf.Abs(r - 0.62f) < 0.014f || Mathf.Abs(r - 0.30f) < 0.014f) tex.SetPixel(x, y, BastionPalette.ArenaRing);
                    else
                    {
                        bool mortar = (x % 14 == 0) || (y % 14 == 0);
                        bool moss = ((x * 37 ^ y * 91) & 31) == 0 && r > 0.68f;
                        Color c = mortar ? BastionPalette.OutlineDark
                            : (moss ? BastionPalette.ForestGrassMid
                            : (((x / 2 + y / 2) & 1) == 0 && r < 0.48f ? BastionPalette.ArenaStoneLight : BastionPalette.ArenaFloor));
                        tex.SetPixel(x, y, c);
                    }
                }
            }
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            Cache[key] = sp;
            return sp;
        }

        public static Sprite GetSoftPixelGlow(string key, int size, Color color)
        {
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            Texture2D tex = CreatePointTexture(size, size);
            float inv = 1f / size;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2((x + 0.5f) * inv * 2f - 1f, (y + 0.5f) * inv * 2f - 1f);
                    float step = Mathf.Floor(Mathf.Clamp01(1f - p.magnitude) * 6f) / 6f;
                    float a = step * step * color.a * (((x + y) & 1) == 0 ? 1f : 0.75f);
                    tex.SetPixel(x, y, new Color(color.r, color.g, color.b, a));
                }
            }
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            Cache[key] = sp;
            return sp;
        }

        public static Sprite GetOrnatePanelSprite()
        {
            const string key = "PA_OrnatePanel";
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            const int s = 16;
            Texture2D tex = CreatePointTexture(s, s);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    bool outerEdge = x == 0 || y == 0 || x == s - 1 || y == s - 1;
                    bool innerTrim = x == 1 || y == 1 || x == s - 2 || y == s - 2;
                    bool cornerFiligree = (x <= 2 || x >= s - 3) && (y <= 2 || y >= s - 3);
                    if (outerEdge) tex.SetPixel(x, y, BastionPalette.OutlineDark);
                    else if (cornerFiligree) tex.SetPixel(x, y, BastionPalette.GoldAccent);
                    else if (innerTrim) tex.SetPixel(x, y, BastionPalette.PanelBorder);
                    else tex.SetPixel(x, y, Color.white);
                }
            }
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 16, 0, SpriteMeshType.FullRect, new Vector4(4, 4, 4, 4));
            Cache[key] = sp;
            return sp;
        }

        public static Sprite GetTauntBeaconSprite()
        {
            const string key = "TauntBeacon_32";
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            Sprite custom = LoadResSpriteWithPpu("Sprites/vfx_taunt_beacon", 180f);
            if (custom != null)
            {
                Cache[key] = custom;
                return custom;
            }

            var c = new PixelCanvas(32, 32);
            Color ink = BastionPalette.OutlineDark;
            Color gold = BastionPalette.GoldAccent;
            Color goldHi = new Color(1.0f, 0.94f, 0.72f);
            Color pole = new Color(0.45f, 0.34f, 0.24f);
            Color crimson = new Color(0.84f, 0.22f, 0.24f);
            Color crimsonDark = new Color(0.54f, 0.12f, 0.15f);

            // Ground shadow
            c.AddGroundShadow(16, 28, 8, 3);
            // Stone base pedestal
            c.Rect(11, 24, 10, 4, new Color(0.38f, 0.40f, 0.44f));
            c.Rect(12, 23, 8, 2, gold);
            // Spear pole
            c.Rect(15, 4, 2, 21, pole);
            // Gilded spear finial at top
            c.Rect(14, 2, 4, 3, gold);
            c.Set(15, 1, goldHi);
            c.Set(16, 1, goldHi);
            // Crossbar
            c.Rect(9, 7, 14, 2, gold);
            // Flowing crimson war banner with gold chevron
            c.Rect(10, 9, 12, 11, crimson);
            c.Rect(10, 17, 12, 3, crimsonDark);
            c.Rect(11, 20, 4, 2, crimsonDark);
            c.Rect(17, 20, 4, 2, crimsonDark);
            // Gold emblem in banner center
            c.Rect(14, 11, 4, 5, gold);
            c.Rect(15, 12, 2, 3, goldHi);

            c.AddOutline(ink);
            return c.Build(key, 32);
        }

        public static Sprite GetSolidSquare()
        {
            const string key = "SolidSquare";
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;
            Texture2D tex = CreatePointTexture(4, 4);
            for (int y = 0; y < 4; y++)
                for (int x = 0; x < 4; x++)
                    tex.SetPixel(x, y, Color.white);
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4);
            Cache[key] = sp;
            return sp;
        }

        private static Texture2D CreatePointTexture(int width, int height)
        {
            return new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
        }
    }
}
