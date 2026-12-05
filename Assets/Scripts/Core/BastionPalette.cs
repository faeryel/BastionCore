using UnityEngine;

namespace BastionCore.Core
{
    /// <summary>
    /// Single source of truth for the Clair Obscur: Expedition 33 inspired pixel-art palette.
    /// Chiaroscuro obsidian shadows, weathered Parisian stone, antique gilded bronze,
    /// parchment ivory, paintress rose crimson, and luminous cyan/amber accents.
    /// </summary>
    public static class BastionPalette
    {
        // Chiaroscuro Forest Clearing & Stone
        public static readonly Color ArenaDeep       = Hex("#101A15");
        public static readonly Color ForestGrassDark = Hex("#182920");
        public static readonly Color ForestGrassMid  = Hex("#22382B");
        public static readonly Color ForestGrassLite = Hex("#2E4A37");
        public static readonly Color ForestTrunk     = Hex("#3B2920");
        public static readonly Color ForestCanopy1   = Hex("#162A1F");
        public static readonly Color ForestCanopy2   = Hex("#244230");
        public static readonly Color ForestAutumn    = Hex("#8F2D3C");
        public static readonly Color ArenaFloor      = Hex("#282530");
        public static readonly Color ArenaStoneLight = Hex("#3E394A");
        public static readonly Color ArenaRing       = Hex("#735A36");
        public static readonly Color ArenaRingGlow   = Hex("#CFA65B");
        public static readonly Color OutlineDark     = Hex("#07050A");

        // Gilded Monolith Tower
        public static readonly Color TowerPrimary    = Hex("#D8B064");
        public static readonly Color TowerSecondary  = Hex("#F5EAD6");
        public static readonly Color TowerCore       = Hex("#76C7C0");
        public static readonly Color TowerStone      = Hex("#4E485C");

        // Expeditioner Heroes (7 Distinct Class Palettes)
        public static readonly Color HeroArcher      = Hex("#3EB884"); // Emerald Ranger
        public static readonly Color HeroMage        = Hex("#E35D3B"); // Crimson Fire Mage
        public static readonly Color HeroLightning   = Hex("#B57CE6"); // Storm Violet
        public static readonly Color HeroFrost       = Hex("#68B5E8"); // Glacial Knight Blue
        public static readonly Color HeroHealer      = Hex("#5BE09B"); // Radiant Cleric Emerald-Gold
        public static readonly Color HeroPaladin     = Hex("#E8C468"); // Gilded Vanguard Melee Tank
        public static readonly Color HeroEngineer    = Hex("#EB9B3E"); // Forged Copper Monolith Artisan (Tower Repair)

        // Chiaroscuro Nevron Enemies & Boss
        public static readonly Color EnemyGrunt      = Hex("#BA3248"); // Paintress Crimson
        public static readonly Color EnemyRunner     = Hex("#E5A443"); // Gilded Wraith Ochre
        public static readonly Color EnemyTank       = Hex("#686278"); // Monolith Stone
        public static readonly Color EnemyBoss       = Hex("#9E1B32"); // Sovereign Wine-Red
        public static readonly Color BossCrown       = Hex("#F5D37E"); // Radiant Gilded Halo

        // Persona 5 High-Contrast 3-Color UI System (#D90429 Red, #0B090A Black, #FFFFFF White)
        public static readonly Color PersonaRed      = Hex("#D90429");
        public static readonly Color PersonaBlack    = Hex("#0B090A");
        public static readonly Color PersonaWhite    = Hex("#FFFFFF");

        public static readonly Color GoldAccent      = Hex("#D90429"); // Persona 5 Crimson Red Primary Accent
        public static readonly Color GoldDark        = Hex("#FFFFFF"); // Crisp White High-Contrast Trim
        public static readonly Color PanelBg         = Hex("#0B090A", 0.96f); // Obsidian Black Panel
        public static readonly Color PanelCardBg     = Hex("#141216", 0.98f); // Deep Ink Card
        public static readonly Color PanelBorder     = Hex("#FFFFFF"); // Sharp White Solid Border
        public static readonly Color ScrimDark       = Hex("#0B090A", 0.86f);

        public static readonly Color TextPrimary     = Hex("#FFFFFF"); // Pure White (WCAG AAA)
        public static readonly Color TextMuted       = Hex("#D6D2D8"); // High-Contrast Light Ash
        public static readonly Color DangerRed       = Hex("#D90429");
        public static readonly Color SuccessGreen    = Hex("#38D39F"); // Crisp WCAG-safe HP Bar & Upgrade Gain Green
        public static readonly Color SlowTint        = Hex("#9DD9E8");
        public static readonly Color HitFlash        = Hex("#FFFFFF");

        public static Color WithAlpha(Color color, float alpha)
        {
            return new Color(color.r, color.g, color.b, alpha);
        }

        private static Color Hex(string hex, float alpha = 1f)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color c))
            {
                c.a = alpha;
                return c;
            }
            return new Color(1f, 0f, 1f, alpha);
        }
    }
}
