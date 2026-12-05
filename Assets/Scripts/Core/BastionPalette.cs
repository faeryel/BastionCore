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

        // Hades II / Tactical Card Minimalist Dark-Fantasy UI System
        public static readonly Color PersonaRed      = Hex("#C9364A"); // Deep Wine-Crimson Boss/Danger Accent
        public static readonly Color PersonaBlack    = Hex("#0D0B14"); // Deep Translucent Obsidian
        public static readonly Color PersonaWhite    = Hex("#F4ECE0"); // Warm Parchment Ivory

        public static readonly Color GoldAccent      = Hex("#E6BD68"); // Antique Gilded Gold
        public static readonly Color GoldDark        = Hex("#8C6B35"); // Weathered Bronze Trim
        public static readonly Color PanelBg         = Hex("#0D0B14", 0.88f); // Translucent Obsidian (lets Forest shine through!)
        public static readonly Color PanelCardBg     = Hex("#161321", 0.92f); // Sleek Dark Tactical Card
        public static readonly Color PanelBorder     = Hex("#B89352", 0.85f); // Fine Gilded Gold Hairline Border
        public static readonly Color ScrimDark       = Hex("#08070D", 0.78f);

        public static readonly Color TextPrimary     = Hex("#F4ECE0"); // Warm Ivory (WCAG AAA)
        public static readonly Color TextMuted       = Hex("#A69CB2"); // Soft Muted Lavender-Grey
        public static readonly Color DangerRed       = Hex("#DF4C5A");
        public static readonly Color SuccessGreen    = Hex("#38D39F"); // Crisp Emerald HP Bar & Upgrade Gain
        public static readonly Color SlowTint        = Hex("#9DD9E8");
        public static readonly Color HitFlash        = Hex("#FFF4DC");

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
