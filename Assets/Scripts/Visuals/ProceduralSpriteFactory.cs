using System.Collections.Generic;
using BastionCore.Core;
using UnityEngine;

namespace BastionCore.Visuals
{
    /// <summary>
    /// Authentic Pixel-Art Sprite Generator (FilterMode.Point, uncompressed RGBA32, zero mipmaps).
    /// Crafts Clair Obscur: Expedition 33 inspired Belle Epoque monoliths, cloaked heroes,
    /// chiaroscuro monsters, gilded arena tiles, and ornate 9-slice gold UI frames on crisp pixel grids.
    /// </summary>
    public static class ProceduralSpriteFactory
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        public static Sprite GetPixelArt(string key, string[] rows, Dictionary<char, Color> legend, int ppu = 16)
        {
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            int height = rows.Length;
            int width = rows[0].Length;
            Texture2D tex = CreatePointTexture(width, height);

            for (int y = 0; y < height; y++)
            {
                string row = rows[height - 1 - y]; // Row 0 is top of sprite
                for (int x = 0; x < width; x++)
                {
                    char c = x < row.Length ? row[x] : '.';
                    tex.SetPixel(x, y, legend.TryGetValue(c, out Color col) ? col : Color.clear);
                }
            }

            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), ppu);
            Cache[key] = sp;
            return sp;
        }

        public static Sprite GetMainTowerSprite()
        {
            const string key = "PA_MainTower";
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            // 24x24 Belle Epoque Gilded Monolith Bastion with Lumina Core
            string[] art =
            {
                "..........oooo..........",
                ".........oGGGGoo........",
                "........oGYYYYGo........",
                ".......oGYWWWWYGo.......",
                "......oGGYSSSSYGGo......",
                ".....oGSSSGGGGSSGGo.....",
                "....oGSsGGOOOOGGsSGo....",
                "...oGSsGOCLLLLCOGsSGo...",
                "..oGGsGOCLWWWWLCOGsGGo..",
                ".oGYYGOCLWWLLWWLCOGYGGo.",
                "oGYSSGOCLWLLLLWLCOGSYGGo",
                "oGYSSGOCLLLLLLLLCOGSYGGo",
                "oGYSSGOCLWWLLWWLCOGSYGGo",
                ".oGYYGOCLWWWWWWLCOGYGGo.",
                "..oGGsGOCLLLLLLCOGsGGo..",
                "...oGSsGGOCCCCOGGsSGo...",
                "....oGSssGGGGGGssSGo....",
                ".....oGSSSssssSSGGo.....",
                "....oGGSSGGGGGGSSGGo....",
                "...oGYYSSSSSSSSSSYYGo...",
                "...oGSSSSSSSSSSSSSSGo...",
                "....oGGGGGGGGGGGGGGoo...",
                ".....oooooooooooooo.....",
                "........................"
            };

            var legend = new Dictionary<char, Color>
            {
                ['o'] = BastionPalette.OutlineDark,
                ['O'] = BastionPalette.ArenaDeep,
                ['G'] = BastionPalette.GoldDark,
                ['Y'] = BastionPalette.TowerPrimary,
                ['W'] = BastionPalette.TowerSecondary,
                ['S'] = BastionPalette.TowerStone,
                ['s'] = BastionPalette.ArenaStoneLight,
                ['C'] = BastionPalette.WithAlpha(BastionPalette.TowerCore, 0.85f),
                ['L'] = BastionPalette.TowerCore
            };
            return GetPixelArt(key, art, legend, 16);
        }

        public static Sprite GetTowerBarrelSprite()
        {
            const string key = "PA_TowerBarrel";
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            string[] art =
            {
                "..oooooooooooo..",
                ".oGGGGGGGGGGYGo.",
                "oGYYWWWWWWWWLYGo",
                "oGYYLLLLLLLLWYGo",
                "oGYYWWWWWWWWLYGo",
                ".oGGGGGGGGGGYGo.",
                "..oooooooooooo..",
                "................"
            };
            var legend = new Dictionary<char, Color>
            {
                ['o'] = BastionPalette.OutlineDark,
                ['G'] = BastionPalette.GoldDark,
                ['Y'] = BastionPalette.GoldAccent,
                ['W'] = BastionPalette.TowerSecondary,
                ['L'] = BastionPalette.TowerCore
            };
            return GetPixelArt(key, art, legend, 16);
        }

        public static Sprite GetHeroSprite(string heroKey, Color accent, Color secondary)
        {
            string key = $"PA24_Hero_{heroKey}";
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            // High-clarity 24x24 pixel-art RPG Heroes with unmistakable class headgear & large iconic weapons!
            string[] art = heroKey switch
            {
                // ARCHER: Green Ranger Hood + HUGE curved Longbow & glowing Cyan Arrow on right
                "Archer" => new[]
                {
                    "........................",
                    ".....oooooo.............",
                    "....oAAAAAAo....oo......",
                    "...oAAooooAAo....oBo....",
                    "...oAoEEEEoAo.....oBo...",
                    "...oAoEooEoAo.....oWBo..",
                    "....oOEEEEOo.....oWWBo..",
                    "...ooGGGGGGoo...oWo.oBo.",
                    "..oAAACCCCAAAo..oWo..oBo",
                    "..oAACCCCCCCCoooWWWWWWBo",
                    "..oAACCGGCCAAAAAWWWWWWWo",
                    "..oAACCCCCCCCoooWWWWWWBo",
                    "..oAAoCCCCoAAo..oWo..oBo",
                    "...oo.oGGGo.oo..oWo.oBo.",
                    ".....oCCCCCo.....oWWBo..",
                    ".....oCCoCCo.....oWBo...",
                    ".....oCCoCCo.....oBo....",
                    ".....oBBoBBo....oBo.....",
                    ".....oBBoBBo....oo......",
                    ".....oBBoBBo............",
                    "......oo.oo.............",
                    "........................",
                    "........................",
                    "........................"
                },

                // MAGE: Tall Pointed Crimson Wizard Hat + Tall Wood Staff topped with BLAZING FIREBALL!
                "Mage" => new[]
                {
                    ".......oo...............",
                    "......oAAo........oo....",
                    ".....oAAAAo......oFFo...",
                    "....oAAAAAAo....oFYYFo..",
                    "...oAAYGGYAAo..oFYWWYFo.",
                    ".ooGGGGGGGGGGoo.oFYYFo..",
                    "oAAAAAAAAAAAAAAo.oFFo...",
                    ".oooOEEEEEEOooo...oBo...",
                    "....oOEEEEOo......oBo...",
                    "...oGAAAAAAAGo....oBo...",
                    "..oGAAAYYYAAAGo...oBo...",
                    "..oGAAYWWWYAAAGoooBBo...",
                    "..oGAAAYYYAAAGGGGBBo....",
                    "..oGAAAAAAAAAGo...oBo...",
                    "..oGAAAGGGAAAGo...oBo...",
                    "..oGAAAGGGAAGGo...oBo...",
                    "..oGAAAGGGAAAGo...oBo...",
                    "...oAAoGGGoAAo....oBo...",
                    "...oAAo...oAAo....oBo...",
                    "...oGGo...oGGo....oBo...",
                    "....oo.....oo.....oo....",
                    "........................",
                    "........................",
                    "........................"
                },

                // LIGHTNING: Violet Storm Mantle + Floating Gold Crown + HUGE ZIG-ZAG LIGHTNING BOLT!
                "Lightning" => new[]
                {
                    ".................ooo....",
                    ".....oo..oo.....oYYYo...",
                    "....oYYooYYo...oYWWYo...",
                    "....oGGGGGGoo.oYWWYo....",
                    "...oOEEEEEEO.oYWWYo.....",
                    "...oOEYooYEO.oYWWWWYo...",
                    "....oOEEEEO...ooYWWYo...",
                    "...oGGAAAAGGoo.oYWWYo...",
                    "..oGAAACCCAAAGoYWWYo....",
                    "..oGAAYWWWYAAAYWWYo.....",
                    "..oGAAACCCAAAGoYYo......",
                    "..oGAAAAAAAAAGooBo......",
                    "...oGAAAGGGAGo..oBo.....",
                    "...oGAAAGGGAGo..oBo.....",
                    "...oAAAoGoAAAo..oBo.....",
                    "...oAAo...oAAo..oBo.....",
                    "...oAAo...oAAo..oBo.....",
                    "...oGGo...oGGo..oBo.....",
                    "....oo.....oo...oo......",
                    "........................",
                    "........................",
                    "........................",
                    "........................",
                    "........................"
                },

                // HEALER: White/Gold Cleric Hood & Robe + Tall Gold Staff with HUGE EMERALD '+' CROSS!
                "Healer" => new[]
                {
                    "..................oo....",
                    ".....oooooo......oAAo...",
                    "....oWWWWWWo.....oAAo...",
                    "...oWWGGGGWWo..ooAAAAoo.",
                    "...oWoEEEEoWo..oAAAAAAo.",
                    "...oWoEooEoWo..ooAAAAoo.",
                    "....oOEEEEOo.....oAAo...",
                    "...ooGGGGGGoo....oGYo...",
                    "..oWWGGYYGGWWo....oYo...",
                    "..oWWWGYYGWWWo....oYo...",
                    "..oWWWGYYGWWWo...oYYo...",
                    "..oWWWGYYGWWWo..oYYo....",
                    "..oWWWGYYGWWWo...oYo....",
                    "..oWWWGYYGWWWo...oYo....",
                    "..oWWWGYYGWWWo...oYo....",
                    "..oWWWGYYGWWWo...oYo....",
                    "...oWWGYYGWWo....oYo....",
                    "...oWWoGGooWWo...oYo....",
                    "...oGGo..oGGo....oYo....",
                    "....oo....oo.....oo.....",
                    "........................",
                    "........................",
                    "........................",
                    "........................"
                },

                // FROST KNIGHT: Plumed Knight Helmet + BIG Ice Tower Shield (left) + Tall Ice Spear (right)!
                _ => new[]
                {
                    "........oo........oo....",
                    ".......oAAo......oWWo...",
                    "......oAAAAo.....oAWo...",
                    ".....oSSSSSSo....oAAo...",
                    "....oSSWWWWSSo...oAAo...",
                    "....oSOEEEEOSo....oBo...",
                    "....oSOooooOSo....oBo...",
                    "..ooooGGGGGGoo....oBo...",
                    ".oAAAAoSSSSSSoo...oBo...",
                    "oAAWWAAoSSSSSSoo..oBo...",
                    "oAWWWWAoSSGGSSSoooBBo...",
                    "oAAWWAAoSSSSSSSooBBo....",
                    "oAAWWAAoSSGGSSSo..oBo...",
                    ".oAAAAoSSSSSSSSo..oBo...",
                    "..oAAo.oSSooSSo...oBo...",
                    "...oo..oSSooSSo...oBo...",
                    ".......oSSooSSo...oBo...",
                    ".......oGGo.oGGo..oBo...",
                    "........oo...oo...oBo...",
                    "..................oo....",
                    "........................",
                    "........................",
                    "........................",
                    "........................"
                }
            };

            var legend = new Dictionary<char, Color>
            {
                ['o'] = BastionPalette.OutlineDark,
                ['O'] = BastionPalette.ArenaDeep,
                ['C'] = new Color(0.16f, 0.24f, 0.22f, 1f),
                ['S'] = new Color(0.56f, 0.68f, 0.78f, 1f),
                ['B'] = new Color(0.48f, 0.31f, 0.18f, 1f),
                ['A'] = accent,
                ['W'] = secondary,
                ['G'] = BastionPalette.GoldDark,
                ['Y'] = BastionPalette.GoldAccent,
                ['F'] = new Color(1.0f, 0.42f, 0.14f, 1f),
                ['E'] = new Color(0.95f, 0.85f, 0.74f, 1f)
            };
            return GetPixelArt(key, art, legend, 16);
        }

        public static Sprite GetForestClearingBackdrop(int width = 320, int height = 180)
        {
            const string key = "PA_ForestClearingBackdrop";
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            Texture2D tex = CreatePointTexture(width, height);
            System.Random rng = new System.Random(1833); // Deterministic Clair Obscur seed

            float cx = width * 0.5f;
            float cy = height * 0.5f;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float dx = (x - cx) / (width * 0.5f);
                    float dy = (y - cy) / (height * 0.5f);
                    float r = Mathf.Sqrt(dx * dx * 0.82f + dy * dy);

                    // Subtle organic noise
                    int hash = ((x * 73856093) ^ (y * 19349663)) & 255;
                    float noise = hash / 255f;

                    Color col;
                    if (r < 0.58f + (noise - 0.5f) * 0.08f)
                    {
                        // Sunlit mossy forest clearing grass
                        col = (noise > 0.62f)
                            ? BastionPalette.ForestGrassLite
                            : (noise > 0.22f ? BastionPalette.ForestGrassMid : BastionPalette.ForestGrassDark);

                        // Subtle grass blade tufts
                        if ((x % 7 == 0 && y % 5 == 0) && noise > 0.45f)
                            col = BastionPalette.ForestGrassDark;

                        // Occasional Clair Obscur crimson poppies & golden wildflower specks
                        if (r > 0.24f && hash == 17)
                            col = BastionPalette.EnemyGrunt;
                        else if (r > 0.22f && hash == 93)
                            col = BastionPalette.GoldAccent;
                    }
                    else if (r < 0.84f + (noise - 0.5f) * 0.1f)
                    {
                        // Mid-shaded forest edge under trees
                        col = (noise > 0.55f) ? BastionPalette.ForestGrassDark : BastionPalette.ForestCanopy1;
                    }
                    else
                    {
                        // Deep woodland border shadow
                        col = (noise > 0.65f) ? BastionPalette.ForestCanopy1 : BastionPalette.ArenaDeep;
                    }

                    // Faint weathered dirt cross-paths leading into the clearing
                    bool onPath = (Mathf.Abs(dx) < 0.055f + (noise - 0.5f) * 0.015f || Mathf.Abs(dy) < 0.07f + (noise - 0.5f) * 0.015f) && r < 0.72f;
                    if (onPath && noise > 0.30f)
                    {
                        col = Color.Lerp(col, new Color(0.24f, 0.21f, 0.18f, 1f), 0.55f);
                    }

                    tex.SetPixel(x, y, col);
                }
            }

            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 16);
            Cache[key] = sp;
            return sp;
        }

        public static Sprite GetPixelTreeSprite(string variantKey, Color leafDark, Color leafMid, Color leafLite)
        {
            string key = $"PA_Tree_{variantKey}";
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            string[] art =
            {
                ".........oooooo.........",
                ".......ooLLLLLLoo.......",
                "......oLLMMMMMMLLo......",
                ".....oLMMMMMMMMMMLo.....",
                "....oLMMLLMMMMMMMDLo....",
                "...oLMLLLLMMMMMMMDDDo...",
                "..oLMMMMLLMMMMMMMMDDDo..",
                "..oLMMMMMMMMMMMMMMMDDo..",
                ".oLMMMMMMMLLMMMMMMMMDDo.",
                ".oMMLLMMMLLLLMMMMMMMDDDo",
                ".oMLLLMMMMMMMMMMMMMMDDDo",
                "oMMMMMMMMMMMMMMMMMMMMDDo",
                "oMMMMMMMMMMMLLMMMMMMMDDo",
                "oDMMMMMMMMMLLLMMMMMMMDDo",
                ".oDDMMMMMMMMMMMMMMMMDDo.",
                ".oDDDMMMMMMMMMMMMMMDDDo.",
                "..oDDDDMMMMMMMMMMDDDDo..",
                "...oDDDDDDDDDDDDDDDDo...",
                "....oooDDDDDDDDDDooo....",
                ".......ooBTTTTBoo.......",
                ".........oTTTTBo........",
                ".........oTTTTBo........",
                ".........oTTTTBo........",
                "........oBTTTTBBo.......",
                ".......oSSBBBBSSSo......",
                "......oSSSSSSSSSSSo.....",
                ".......ooooooooooo......",
                "........................"
            };

            var legend = new Dictionary<char, Color>
            {
                ['o'] = BastionPalette.OutlineDark,
                ['D'] = leafDark,
                ['M'] = leafMid,
                ['L'] = leafLite,
                ['T'] = BastionPalette.ForestTrunk,
                ['B'] = new Color(0.16f, 0.11f, 0.09f, 1f),
                ['S'] = BastionPalette.WithAlpha(BastionPalette.OutlineDark, 0.55f)
            };
            return GetPixelArt(key, art, legend, 16);
        }

        public static Sprite GetPixelRockSprite()
        {
            const string key = "PA_ForestRock";
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            string[] art =
            {
                "....oooooo....",
                "..ooGGLLLLoo..",
                ".oGGLLSSSSSLo.",
                "oGLLSSSSSSSSDo",
                "oLSSSSSSSSDDDo",
                "oSSSSSSSSDDDDo",
                ".oDDDDDDDDDDo.",
                "..oooooooooo.."
            };
            var legend = new Dictionary<char, Color>
            {
                ['o'] = BastionPalette.OutlineDark,
                ['G'] = BastionPalette.ForestGrassLite,
                ['L'] = BastionPalette.TowerStone,
                ['S'] = BastionPalette.ArenaStoneLight,
                ['D'] = BastionPalette.ArenaFloor
            };
            return GetPixelArt(key, art, legend, 16);
        }

        public static Sprite GetEnemySprite(string enemyKey)
        {
            string key = $"PA_Enemy_{enemyKey}";
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            if (enemyKey == "Boss")
            {
                // 24x24 Paintress / Sovereign Dreadnought Boss with broken gilded halo & crimson heart
                string[] bossArt =
                {
                    "......oooo....oooo......",
                    "....ooYYYYooooYYYYoo....",
                    "...oYYWWWWYYYYWWWWYYo...",
                    "..oYYo....oooo....oYYo..",
                    "..oYo...ooRRRRoo...oYo..",
                    "..oo...oRRWWWWWRo...oo..",
                    "......oRWOOOOOOWRo......",
                    ".....oROOYYOOYYOORo.....",
                    "....oRROOOOOOOOOORRo....",
                    "...oRRGGRRRRRRRRGGRRo...",
                    "..oRRGGRRYYYYYYRRGGRRo..",
                    ".oRROGGRRYWWWWYRRGGORRo.",
                    ".oRROGGRRYWYYWYRRGGORRo.",
                    "..oROGGRRYYYYYYRRGGORo..",
                    "..oROGGGRRRRRRRRGGGORo..",
                    "...oOOGGGRRRRRRGGGOOo...",
                    "...oOORRGGRRRRGGRROOo...",
                    "..oOORRRGGRRRRGGRRROOo..",
                    "..oOORo.oRRRRRRo.oROOo..",
                    "..oOOo..oRROORRo..oOOo..",
                    "...oo...oRo..oRo...oo...",
                    "........oo....oo........",
                    "........................",
                    "........................"
                };
                var bossLegend = new Dictionary<char, Color>
                {
                    ['o'] = BastionPalette.OutlineDark,
                    ['O'] = BastionPalette.ArenaDeep,
                    ['R'] = BastionPalette.EnemyBoss,
                    ['G'] = BastionPalette.GoldDark,
                    ['Y'] = BastionPalette.BossCrown,
                    ['W'] = BastionPalette.TowerSecondary
                };
                return GetPixelArt(key, bossArt, bossLegend, 16);
            }

            if (enemyKey == "Tank")
            {
                // 16x16 Obsidian Stone Monolith Golem
                string[] tankArt =
                {
                    "....oooooooo....",
                    "..ooSSSSSSSSoo..",
                    ".oSSGGGGGGGGSSo.",
                    "oSSGSSSSSSSSGSSo",
                    "oSSSOOYYYYOOSSSo",
                    "oSSSOORRRROOSSSo",
                    "oSSGSSSSSSSSGSSo",
                    "oSSGSSSGGSSSGSSo",
                    "oSSGSSSYYSSSGSSo",
                    "oSSGSSSGGSSSGSSo",
                    ".oSSGGGGGGGGSSo.",
                    ".oSSSSS..SSSSSo.",
                    "..oSSSo..oSSSo..",
                    "..oGGGo..oGGGo..",
                    "...ooo....ooo...",
                    "................"
                };
                var tankLegend = new Dictionary<char, Color>
                {
                    ['o'] = BastionPalette.OutlineDark,
                    ['O'] = BastionPalette.ArenaDeep,
                    ['S'] = BastionPalette.EnemyTank,
                    ['G'] = BastionPalette.GoldDark,
                    ['Y'] = BastionPalette.GoldAccent,
                    ['R'] = BastionPalette.EnemyGrunt
                };
                return GetPixelArt(key, tankArt, tankLegend, 16);
            }

            if (enemyKey == "Runner")
            {
                // 16x16 Gilded Wraith Dart
                string[] runArt =
                {
                    "......oooo......",
                    "....ooYYYYoo....",
                    "...oYYWWWWYYo...",
                    "..oYYOOOOOOYYo..",
                    ".oYYOOYWWYOOYYo.",
                    "oGGYYOOOOOOYYGGo",
                    "oG..oYYYYYYo..Go",
                    "....oYGGGGYo....",
                    "...oYGOOOOGYo...",
                    "..oYG.oYYo.GYo..",
                    "..oo...oo...oo..",
                    "................",
                    "................",
                    "................",
                    "................",
                    "................"
                };
                var runLegend = new Dictionary<char, Color>
                {
                    ['o'] = BastionPalette.OutlineDark,
                    ['O'] = BastionPalette.ArenaDeep,
                    ['Y'] = BastionPalette.EnemyRunner,
                    ['G'] = BastionPalette.GoldDark,
                    ['W'] = BastionPalette.TowerSecondary
                };
                return GetPixelArt(key, runArt, runLegend, 16);
            }

            // Default: Grunt (16x16 Chiaroscuro Nevron Fiend)
            string[] gruntArt =
            {
                ".....oooooo.....",
                "....oRRRRRRo....",
                "...oRROOOORRo...",
                "..oRROWWWWORRo..",
                "..oRROOYYOORRo..",
                "..oRROOOOOORRo..",
                "...oRRGGGGRRo...",
                "..oRRRRGGRRRRo..",
                ".oRRRoRRRRoRRRo.",
                ".oRRo.oRRo.oRRo.",
                "..oo..oRRo..oo..",
                ".....oRoRo......",
                ".....oo.oo......",
                "................",
                "................",
                "................"
            };
            var gruntLegend = new Dictionary<char, Color>
            {
                ['o'] = BastionPalette.OutlineDark,
                ['O'] = BastionPalette.ArenaDeep,
                ['R'] = BastionPalette.EnemyGrunt,
                ['G'] = BastionPalette.GoldDark,
                ['Y'] = BastionPalette.BossCrown,
                ['W'] = BastionPalette.TowerSecondary
            };
            return GetPixelArt(key, gruntArt, gruntLegend, 16);
        }

        public static Sprite GetHeroSlotSprite()
        {
            const string key = "PA_HeroSlot";
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            string[] art =
            {
                "....oooooooo....",
                "..ooGGGGGGGGoo..",
                ".oGGSSSSSSSSGGo.",
                ".oGSssssssssSGo.",
                "oGSsOOOOOOOOsSGo",
                "oGSsOssssssOsSGo",
                "oGSsOsGGGGsOsSGo",
                "oGSsOsGssGsOsSGo",
                "oGSsOsGssGsOsSGo",
                "oGSsOsGGGGsOsSGo",
                "oGSsOssssssOsSGo",
                "oGSsOOOOOOOOsSGo",
                ".oGSssssssssSGo.",
                ".oGGSSSSSSSSGGo.",
                "..ooGGGGGGGGoo..",
                "....oooooooo...."
            };
            var legend = new Dictionary<char, Color>
            {
                ['o'] = BastionPalette.OutlineDark,
                ['O'] = BastionPalette.ArenaDeep,
                ['S'] = BastionPalette.ArenaStoneLight,
                ['s'] = BastionPalette.ArenaFloor,
                ['G'] = BastionPalette.ArenaRing
            };
            return GetPixelArt(key, art, legend, 16);
        }

        public static Sprite GetProjectileSprite(string projKey, Color mainColor, Color coreColor)
        {
            string key = $"PA_Proj_{projKey}";
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            string[] art = projKey switch
            {
                "Arrow" => new[]
                {
                    "........oo..",
                    ".......oCCo.",
                    "oooooooCCWWo",
                    "oGGGGGGCCWWo",
                    "oooooooCCWWo",
                    ".......oCCo.",
                    "........oo..",
                    "............"
                },
                "MageOrb" => new[]
                {
                    "..oooo..",
                    ".oCCCCo.",
                    "oCCWWCCo",
                    "oCWWWWCo",
                    "oCWWWWCo",
                    "oCCWWCCo",
                    ".oCCCCo.",
                    "..oooo.."
                },
                "Frost" => new[]
                {
                    "....oo....",
                    "...oCCo...",
                    "..oCWWCo..",
                    "ooCWWWWCoo",
                    "oCWWWWWWCo",
                    "ooCWWWWCoo",
                    "..oCWWCo..",
                    "...oCCo...",
                    "....oo....",
                    ".........."
                },
                _ => new[] // Tower Bolt
                {
                    "..oooo..",
                    ".oGGGGoo",
                    "oGCWWCGo",
                    "oGWWWWGo",
                    "oGCWWCGo",
                    ".oGGGGoo",
                    "..oooo..",
                    "........"
                }
            };

            var legend = new Dictionary<char, Color>
            {
                ['o'] = BastionPalette.OutlineDark,
                ['G'] = BastionPalette.GoldDark,
                ['C'] = mainColor,
                ['W'] = coreColor
            };
            return GetPixelArt(key, art, legend, 16);
        }

        public static Sprite GetPetalSprite(string key, Color color)
        {
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;
            string[] art =
            {
                ".oo.",
                "oPPo",
                "oPPo",
                ".oo."
            };
            var legend = new Dictionary<char, Color>
            {
                ['o'] = BastionPalette.WithAlpha(color, 0.55f),
                ['P'] = color
            };
            return GetPixelArt(key, art, legend, 16);
        }

        public static Sprite GetPixelRing(string key, int size, Color ringColor, float innerR = 0.94f, float outerR = 0.99f)
        {
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            Texture2D tex = CreatePointTexture(size, size);
            float inv = 1f / size;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2((x + 0.5f) * inv * 2f - 1f, (y + 0.5f) * inv * 2f - 1f);
                    float r = p.magnitude;
                    bool onRing = r >= innerR && r <= outerR;
                    tex.SetPixel(x, y, onRing ? ringColor : Color.clear);
                }
            }
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            Cache[key] = sp;
            return sp;
        }

        public static Sprite GetArenaStoneDisc(int size = 160)
        {
            const string key = "PA_ArenaStoneDisc";
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            Texture2D tex = CreatePointTexture(size, size);
            float inv = 1f / size;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2((x + 0.5f) * inv * 2f - 1f, (y + 0.5f) * inv * 2f - 1f);
                    float r = p.magnitude;
                    if (r > 0.98f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    // Ornate golden rim & concentric stone masonry pattern
                    if (r > 0.955f)
                    {
                        tex.SetPixel(x, y, BastionPalette.ArenaRingGlow);
                    }
                    else if (r > 0.935f)
                    {
                        tex.SetPixel(x, y, BastionPalette.OutlineDark);
                    }
                    else if (Mathf.Abs(r - 0.62f) < 0.015f || Mathf.Abs(r - 0.30f) < 0.015f)
                    {
                        tex.SetPixel(x, y, BastionPalette.ArenaRing);
                    }
                    else
                    {
                        // Subtle pixel-art cobblestone grid & chiaroscuro radial dither
                        bool mortarX = (x % 12 == 0);
                        bool mortarY = (y % 12 == 0);
                        bool checker = ((x / 2 + y / 2) % 2 == 0);
                        Color baseCol = (mortarX || mortarY)
                            ? BastionPalette.OutlineDark
                            : (r < 0.45f && checker ? BastionPalette.ArenaStoneLight : BastionPalette.ArenaFloor);
                        tex.SetPixel(x, y, baseCol);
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
                    float r = p.magnitude;
                    // Stepped pixel-art dithering glow rings
                    float step = Mathf.Floor(Mathf.Clamp01(1f - r) * 5f) / 5f;
                    bool dither = ((x + y) % 2 == 0);
                    float a = step * step * color.a * (dither ? 1f : 0.72f);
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

                    if (outerEdge)
                        tex.SetPixel(x, y, BastionPalette.OutlineDark);
                    else if (cornerFiligree)
                        tex.SetPixel(x, y, BastionPalette.GoldAccent);
                    else if (innerTrim)
                        tex.SetPixel(x, y, BastionPalette.PanelBorder);
                    else
                        tex.SetPixel(x, y, Color.white);
                }
            }
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 16, 0, SpriteMeshType.FullRect, new Vector4(4, 4, 4, 4));
            Cache[key] = sp;
            return sp;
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
