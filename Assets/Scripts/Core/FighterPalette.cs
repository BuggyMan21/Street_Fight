using UnityEngine;

namespace VibeFighter
{
    /// <summary>
    /// Single source of truth for the game's art-bible palette colors.
    /// </summary>
    public static class FighterPalette
    {
        public static readonly Color BackgroundDeep = Hex("#020617");
        public static readonly Color BackdropDim = Hex("#05070D");
        public static readonly Color PanelSlate = Hex("#0F172A");
        public static readonly Color PanelBorder = Hex("#1E293B");
        public static readonly Color TextPrimary = Hex("#F8FAFC");
        public static readonly Color TextMuted = Hex("#CBD5E1");
        public static readonly Color AccentGold = Hex("#FACC15");
        public static readonly Color AccentBlue = Hex("#38BDF8");
        public static readonly Color AccentRed = Hex("#F43F5E");
        public static readonly Color HitGreen = Hex("#22C55E");
        public static readonly Color GuardPurple = Hex("#A855F7");
        public static readonly Color MeterTrack = Hex("#0B1120");
        public static readonly Color HitTint = Hex("#FF7A7A");
        public static readonly Color BlockTint = Hex("#93C5FD");
        public static readonly Color SuperRed = Hex("#FF5A5A");
        public static readonly Color SuperGold = Hex("#FFD24A");
        public static readonly Color SuperBlue = Hex("#7EC8FF");

        public static Color Hex(string hex, float alpha = 1f)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color c))
            {
                c.a = alpha;
                return c;
            }
            return new Color(1f, 1f, 1f, alpha);
        }
    }
}
