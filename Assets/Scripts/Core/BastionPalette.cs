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
        // Chiaroscuro Stone & Ink
        public static readonly Color ArenaDeep       = Hex("#0D0B12");
        public static readonly Color ArenaFloor      = Hex("#1A1622");
        public static readonly Color ArenaStoneLight = Hex("#2B2536");
        public static readonly Color ArenaRing       = Hex("#614B2E");
        public static readonly Color ArenaRingGlow   = Hex("#CFA65B");
        public static readonly Color OutlineDark     = Hex("#07050A");

        // Gilded Monolith Tower
        public static readonly Color TowerPrimary    = Hex("#D8B064");
        public static readonly Color TowerSecondary  = Hex("#F5EAD6");
        public static readonly Color TowerCore       = Hex("#76C7C0");
        public static readonly Color TowerStone      = Hex("#474154");

        // Expeditioner Heroes
        public static readonly Color HeroArcher      = Hex("#76C7C0"); // Lumina Teal
        public static readonly Color HeroMage        = Hex("#E36D4B"); // Chroma Ember
        public static readonly Color HeroLightning   = Hex("#B589D6"); // Clairvoyant Violet
        public static readonly Color HeroFrost       = Hex("#88C0D0"); // Porcelain Frost

        // Chiaroscuro Nevron Enemies & Boss
        public static readonly Color EnemyGrunt      = Hex("#BA3248"); // Paintress Crimson
        public static readonly Color EnemyRunner     = Hex("#E5A443"); // Gilded Wraith Ochre
        public static readonly Color EnemyTank       = Hex("#686278"); // Monolith Stone
        public static readonly Color EnemyBoss       = Hex("#9E1B32"); // Sovereign Wine-Red
        public static readonly Color BossCrown       = Hex("#F5D37E"); // Radiant Gilded Halo

        // Ornate Belle Epoque UI
        public static readonly Color GoldAccent      = Hex("#E6BD68");
        public static readonly Color GoldDark        = Hex("#8C6B35");
        public static readonly Color PanelBg         = Hex("#120F18", 0.94f);
        public static readonly Color PanelCardBg     = Hex("#1B1724", 0.97f);
        public static readonly Color PanelBorder     = Hex("#9A7842");
        public static readonly Color ScrimDark       = Hex("#07050A", 0.82f);

        public static readonly Color TextPrimary     = Hex("#F4ECE0");
        public static readonly Color TextMuted       = Hex("#A69CB2");
        public static readonly Color DangerRed       = Hex("#DF4452");
        public static readonly Color SuccessGreen    = Hex("#65B891");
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
