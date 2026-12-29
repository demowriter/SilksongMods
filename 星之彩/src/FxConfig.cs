using System;
using System.Globalization;

namespace StarColor
{
    /// <summary>
    /// Extended visual effects settings for StarColor 1.2+:
    /// 1) Dual-zone Split Rendering (linear angle / wave erosion / radial core-rim + seam glow + independent zone-B palette & material)
    /// 2) Attachable Dynamic Aura VFX (liquid drip, flame/ember, lightning arcs, frost/snow, star petals, flow afterimage)
    /// Stored as an optional #FX line in StarColor.pal so older StarColor 1/2 files and share codes stay 100% compatible.
    /// </summary>
    internal sealed class FxConfig
    {
        // Split modes (0 = Off, 1..8 = 8 distinct split patterns)
        internal const int SplitOff = 0;
        internal const int SplitLinear = 1;
        internal const int SplitWave = 2;
        internal const int SplitRadial = 3;
        internal const int SplitBand = 4;     // 三段夹心条带
        internal const int SplitCross = 5;    // 十字四象限
        internal const int SplitDiamond = 6;  // 菱格交错
        internal const int SplitZigzag = 7;   // 锯齿闪电切分
        internal const int SplitBlotch = 8;   // 墨渍斑驳侵蚀
        internal const int SplitModeMax = 8;

        // Aura bitmask flags (stackable!)
        internal const int AuraDrip = 1 << 0;       // 液体滴落 / 虚空墨滴
        internal const int AuraFlame = 1 << 1;      // 火焰燃烧 / 炽焰余烬
        internal const int AuraLightning = 1 << 2;  // 雷电弧光
        internal const int AuraFrost = 1 << 3;      // 霜雪冰屑
        internal const int AuraPetals = 1 << 4;     // 星羽花瓣
        internal const int AuraAfterimage = 1 << 5; // 流光残影
        internal const int AuraWings = 1 << 6;      // 幻光双翼（分块时左右翼各取主/副区色）
        internal const int AuraHalo = 1 << 7;       // 星辉光环
        internal const int AuraTrail = 1 << 8;      // 丝滑拖尾光效
        internal const int AuraAllMask = 511;
        internal const int AstralMask = AuraWings | AuraHalo | AuraTrail;

        // Built-in quick Zone-B swatches (index 0 = Pure Black, 1 = Pure White, 2..9 = vibrant themes)
        internal static readonly string[] ZoneBNamesZh = { "玄黑", "圣白", "血焰", "霜月", "紫霆", "鎏金", "碧潮", "绯樱" };
        internal static readonly string[] ZoneBNamesEn = { "Obsidian", "Pure White", "Crimson", "Frost", "Violet", "Gilded", "Jade", "Blossom" };
        internal static readonly int[][] ZoneBSwatches =
        {
            // shade, core, light, glint, seamColor, materialStyle
            new[] { 0x05060a, 0x141722, 0x2f3548, 0x9aa4be, 0xffffff, 0 }, // 0: Obsidian (玄黑)
            new[] { 0x9ea7b8, 0xdce4f0, 0xf5f8ff, 0xffffff, 0x1a1e2e, 2 }, // 1: Pure White (圣白)
            new[] { 0x260318, 0xdc1234, 0xff6522, 0xffed9b, 0xffb347, 1 }, // 2: Crimson (血焰)
            new[] { 0x071829, 0x568bbd, 0xa5dcff, 0xffffff, 0xc8f4ff, 2 }, // 3: Frost (霜月)
            new[] { 0x130626, 0x7436ed, 0xd772ff, 0xfffaff, 0xb98bff, 4 }, // 4: Violet (紫霆)
            new[] { 0x221123, 0xbb6421, 0xffbf37, 0xfffdeb, 0xffe680, 6 }, // 5: Gilded (鎏金)
            new[] { 0x021a20, 0x009a83, 0x37f5b2, 0xf2fff3, 0x80ffdb, 5 }, // 6: Jade (碧潮)
            new[] { 0x280c37, 0xdf3f80, 0xff8baf, 0xfff9f2, 0xffc2dc, 6 }, // 7: Blossom (绯樱)
        };

        // Split Rendering fields
        internal int SplitMode = SplitOff;       // 0..3
        internal int SplitAngle = 0;             // 0..359 (0 = left/right, 90 = top/bottom, 45 = diagonal)
        internal int SplitOffset = 0;            // -50..50
        internal int SplitSoftness = 8;          // 0..100 (0 = crisp hard split, higher = feathered)
        internal int SplitSeam = 35;             // 0..100 (glowing energy seam along boundary)
        internal bool SplitWorldLock = false;    // false = flips with hero facing, true = fixed screen left/right
        internal bool SplitApplyMoves = false;   // false = hero only, true = hero + moves
        internal int SplitZoneB = 0;             // 0..7 index into ZoneBSwatches
        internal int SplitZoneBStyle = 0;        // 0..7 surface texture for Zone B

        // Aura VFX fields
        internal int AuraMask = 0;               // bitmask of Aura*
        internal int AuraIntensity = 100;        // 20..200
        internal int AuraScale = 100;            // 50..200
        internal bool AuraActionBoost = true;    // surge on dash/attack/high speed
        internal const int ParticleMask = AuraDrip | AuraFlame | AuraLightning | AuraFrost | AuraPetals;

        internal void EquipAstral()
        {
            AuraActionBoost = true;
            AuraMask = AstralMask;
            AuraIntensity = AuraScale = 100;
            SplitMode = SplitOff;
        }

        internal int[] CurrentZoneB => ZoneBSwatches[Math.Max(0, Math.Min(ZoneBSwatches.Length - 1, SplitZoneB))];

        internal FxConfig Clone() => (FxConfig)MemberwiseClone();

        internal void ApplyZoneBPreset(int idx)
        {
            SplitZoneB = Math.Max(0, Math.Min(ZoneBSwatches.Length - 1, idx));
            SplitZoneBStyle = ZoneBSwatches[SplitZoneB][5];
        }

        internal void Reset()
        {
            SplitMode = SplitOff;
            SplitAngle = 0;
            SplitOffset = 0;
            SplitSoftness = 8;
            SplitSeam = 35;
            SplitWorldLock = false;
            SplitApplyMoves = false;
            SplitZoneB = 0;
            SplitZoneBStyle = 0;
            AuraMask = 0;
            AuraIntensity = 100;
            AuraScale = 100;
            AuraActionBoost = true;
        }

        internal string Serialize()
        {
            return $"#FX:{SplitMode},{SplitAngle},{SplitOffset},{SplitSoftness},{SplitSeam}," +
                   $"{(SplitWorldLock ? 1 : 0)},{(SplitApplyMoves ? 1 : 0)},{SplitZoneB},{SplitZoneBStyle}," +
                   $"{AuraMask},{AuraIntensity},{AuraScale},{(AuraActionBoost ? 1 : 0)},1";
        }

        internal static FxConfig Parse(string line)
        {
            var fx = new FxConfig();
            if (string.IsNullOrEmpty(line) || !line.StartsWith("#FX:", StringComparison.Ordinal)) return fx;
            var parts = line.Substring(4).Split(',');
            if (parts.Length < 13) return fx;
            int Read(int i, int def, int min, int max)
            {
                if (!int.TryParse(parts[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out int v)) return def;
                return Math.Max(min, Math.Min(max, v));
            }
            fx.SplitMode = Read(0, 0, 0, SplitModeMax);
            fx.SplitAngle = Read(1, 0, 0, 359);
            fx.SplitOffset = Read(2, 0, -50, 50);
            fx.SplitSoftness = Read(3, 8, 0, 100);
            fx.SplitSeam = Read(4, 35, 0, 100);
            fx.SplitWorldLock = Read(5, 0, 0, 1) == 1;
            fx.SplitApplyMoves = Read(6, 0, 0, 1) == 1;
            fx.SplitZoneB = Read(7, 0, 0, ZoneBSwatches.Length - 1);
            fx.SplitZoneBStyle = Read(8, 0, 0, 7);
            fx.AuraMask = Read(9, 0, 0, AuraAllMask);
            fx.AuraIntensity = Read(10, 100, 20, 200);
            fx.AuraScale = Read(11, 100, 50, 200);
            fx.AuraActionBoost = Read(12, 1, 0, 1) == 1;
            // Field 13 is reserved for the retired style switch.
            return fx;
        }
    }
}
