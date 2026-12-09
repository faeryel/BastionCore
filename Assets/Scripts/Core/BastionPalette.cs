using UnityEngine;

namespace BastionCore.Core
{
    // Single source of truth for the Clair Obscur: Expedition 33 inspired pixel-art palette.
    public static class BastionPalette
    {
        // Noir-Comic Gothic Arena & Stone
        public static readonly Color ArenaDeep       = Hex("#101218");
        public static readonly Color ForestGrassDark = Hex("#1D2029");
        public static readonly Color ForestGrassMid  = Hex("#2C303D");
        public static readonly Color ForestGrassLite = Hex("#454B5C");
        public static readonly Color ForestTrunk     = Hex("#23262F");
        public static readonly Color ForestCanopy1   = Hex("#181A22");
        public static readonly Color ForestCanopy2   = Hex("#282C38");
        public static readonly Color ForestAutumn    = Hex("#5B6170");
        public static readonly Color ArenaFloor      = Hex("#1A1C24");
        public static readonly Color ArenaStoneLight = Hex("#2E3240");
        public static readonly Color ArenaRing       = Hex("#5B6170");
        public static readonly Color ArenaRingGlow   = Hex("#00D8FF");
        public static readonly Color OutlineDark     = Hex("#08090C");

        // White Marble Chess-Spire Monolith
        public static readonly Color TowerPrimary    = Hex("#00D8FF");
        public static readonly Color TowerSecondary  = Hex("#F5F7FA");
        public static readonly Color TowerCore       = Hex("#00D8FF");
        public static readonly Color TowerStone      = Hex("#BCC2CE");

        // Noir-Comic Heroes (Monochrome Base + 1 Selective Neon Pop each)
        public static readonly Color HeroArcher      = Hex("#2BFFB0");
        public static readonly Color HeroMage        = Hex("#FF3B5C");
        public static readonly Color HeroLightning   = Hex("#B266FF");
        public static readonly Color HeroFrost       = Hex("#00D8FF");
        public static readonly Color HeroHealer      = Hex("#2BFFB0");
        public static readonly Color HeroPaladin     = Hex("#FFD24C");
        public static readonly Color HeroEngineer    = Hex("#00D8FF");

        // Dark-Faction Enemies & Boss
        public static readonly Color EnemyGrunt      = Hex("#FF2E4C");
        public static readonly Color EnemyRunner     = Hex("#FF6B4A");
        public static readonly Color EnemyTank       = Hex("#8C94A6");
        public static readonly Color EnemyBoss       = Hex("#FF2E4C");
        public static readonly Color BossCrown       = Hex("#F5F7FA");

        // Noir-Comic High-Contrast UI System (Black, White, Electric Cyan & Gold Pop)
        public static readonly Color PersonaRed      = Hex("#FF2E4C");
        public static readonly Color PersonaBlack    = Hex("#0E1015");
        public static readonly Color PersonaWhite    = Hex("#F5F7FA");

        public static readonly Color GoldAccent      = Hex("#00D8FF"); // Primary Electric Cyan Pop (Color Shift Knight signature!)
        public static readonly Color GoldDark        = Hex("#4F5666"); // Ash Grey Trim
        public static readonly Color PanelBg         = Hex("#111319", 0.92f);
        public static readonly Color PanelCardBg     = Hex("#1B1E28", 0.95f);
        public static readonly Color PanelBorder     = Hex("#F5F7FA", 0.88f);
        public static readonly Color ScrimDark       = Hex("#08090D", 0.82f);

        public static readonly Color TextPrimary     = Hex("#F5F7FA");
        public static readonly Color TextMuted       = Hex("#A0A7B8");
        public static readonly Color DangerRed       = Hex("#FF2E4C");
        public static readonly Color SuccessGreen    = Hex("#2BFFB0");
        public static readonly Color SlowTint        = Hex("#00D8FF");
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
