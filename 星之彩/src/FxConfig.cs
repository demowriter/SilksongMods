using System;
using System.Globalization;

namespace StarColor
{
    // Appended to #FX. Zero keeps the original Astral rig for old saves.
    internal enum AstralForm { Astral, Eclipse, Tempest, Tide, Blossom, Luna, Wyrm, Chronos, Wraith, Plume, Rlyeh, Gate, Chaos, Forest, Nucleus }

    internal sealed class AstralPaint
    {
        // -1 follows the hero. RGB and surface inheritance are independent.
        internal int[] Colors;
        internal int Style = -1, Speed = -1, Glow = -1;

        internal int Color(int stop, int[] hero) =>
            Colors != null ? Colors[stop] : hero[Palette.ReadAt(hero, Palette.Hero) + 1 + stop];

        internal void CopyColors(int[] values, int offset)
        {
            if (Colors == null) Colors = new int[4];
            Array.Copy(values, offset + 1, Colors, 0, 4);
        }

        internal void Reset()
        {
            Colors = null;
            Style = Speed = Glow = -1;
        }

        internal void CopyFrom(AstralPaint source)
        {
            Style=source.Style; Speed=source.Speed; Glow=source.Glow;
            Colors=(int[])source.Colors?.Clone();
        }

        internal string Encode() => $",{Style},{Speed},{Glow}," +
            (Colors == null ? "-1,-1,-1,-1" : string.Join(",", Colors));
    }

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
        internal const int AuraEye = 1 << 9;
        internal const int AuraSigil = 1 << 10;
        internal const int AuraInner = 1 << 11, AuraGround = 1 << 12, AuraSteps = 1 << 13,
            AuraStrike = 1 << 14, AuraScreen = 1 << 15;
        internal const int AuraAllMask = (1 << 16) - 1;
        internal const int Rings = AuraSigil | AuraInner | AuraGround;
        internal const int Reactions = AuraSteps | AuraStrike | AuraScreen;
        internal const int AstralMask = AuraWings | AuraHalo | AuraEye | AuraTrail;
        // Keep the first five palette rows stable for the 1.2.4 profile.
        internal const int WingRow=1, HaloRow=2, EyeRow=3, TrailRow=4, SigilRow=5;
        internal const int InnerRow=6, GroundRow=7, StepsRow=8, StrikeRow=9, ScreenRow=10;
        internal static readonly int[] Pieces = { AuraWings, AuraHalo, AuraEye, AuraTrail, AuraSigil,
            AuraInner, AuraGround, AuraSteps, AuraStrike, AuraScreen };
        internal readonly AstralPaint[] Paint = {
            new AstralPaint(), new AstralPaint(), new AstralPaint(), new AstralPaint(), new AstralPaint(),
            new AstralPaint(), new AstralPaint(), new AstralPaint(), new AstralPaint(), new AstralPaint()
        };
        internal int Sigil, SigilSize = 100, SigilOpacity = 60;
        internal AstralForm Form;
        internal AstralDesign Design=new AstralDesign();
        internal int Preview, StudioToken;
        internal bool HasArt=>Preview>=9 || AuraMask!=0 || Design.Active || NeedsPartner;
        internal PactOptions Pact=new PactOptions();
        internal int Companion=>Partner(Form);
        internal int Partner(AstralForm active)=>FamiliarFlight.Choose(Design.Familiar,Pact.Has(PactOptions.Follow)?active:Form);
        internal bool NeedsPartner {
            get {
                if(Companion!=0)return true;
                if(Design.Familiar!=1 || !Pact.Has(PactOptions.Follow) || !(Design.Has(1) || Preview!=0))return false;
                for(int i=AstralDesign.Phase+1;i<AstralDesign.WingColor;i+=10)if(Design.V[i]>=10)return true;
                return false;
            }
        }
        internal bool Border=>ScreenEnabled || (AuraMask&AuraScreen)!=0 && Design.Has(1);
        internal int Inner, InnerSize=60, InnerOpacity=70, Ground, GroundSize=100, GroundOpacity=75;
        internal int Steps, Strike, IdleScreen, StrikeScreen, HurtScreen, FastScreen, ScreenOpacity=52;
        internal bool ScreenEnabled => (AuraMask & AuraScreen)!=0 && (IdleScreen|StrikeScreen|HurtScreen|FastScreen)!=0;
        internal bool NewArt => Form >= AstralForm.Luna;
        internal bool UsesRingPage(bool extended) =>
            ((AuraMask & AuraSigil)!=0 && Design.UsesRing(extended)) ||
            ((AuraMask & AuraSigil) != 0 && (Sigil >= 4) == extended) ||
            ((AuraMask & AuraInner) != 0 && (Inner >= 4) == extended) ||
            ((AuraMask & AuraGround) != 0 && (Ground >= 4) == extended);

        internal int LayerKey => AuraMask | ((int)Form<<16) | (UsesRingPage(false)?1<<20:0) |
            (UsesRingPage(true)?1<<21:0) | (ScreenEnabled?1<<22:0);

        // Built-in quick Zone-B swatches.
        internal static readonly string[] ZoneBNamesZh = { "玄黑", "圣白", "血焰", "霜月", "紫霆", "鎏金", "碧潮", "绯樱" };
        internal static readonly string[] ZoneBNamesEn = { "Obsidian", "White", "Crimson", "Frost", "Violet", "Gilded", "Jade", "Blossom" };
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
            // An outfit replaces the other outfit's materials as well as its mask.
            bool moves = SplitApplyMoves;
            Reset();
            SplitApplyMoves = moves;
            AuraMask = AstralMask | AuraSigil;
        }

        internal int[] CurrentZoneB => ZoneBSwatches[Math.Max(0, Math.Min(ZoneBSwatches.Length - 1, SplitZoneB))];

        internal FxConfig Clone() => Parse(Serialize());

        internal void ApplyZoneBPreset(int idx)
        {
            SplitZoneB = Math.Max(0, Math.Min(ZoneBSwatches.Length - 1, idx));
            SplitZoneBStyle = ZoneBSwatches[SplitZoneB][5];
        }

        internal void Reset()
        {
            Design = new AstralDesign { Quality=Design.Quality };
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
            Sigil = 0; SigilSize = 100; SigilOpacity = 60;
            Inner=Ground=Steps=Strike=IdleScreen=StrikeScreen=HurtScreen=FastScreen=0;
            InnerSize=60; InnerOpacity=70; GroundSize=100; GroundOpacity=75; ScreenOpacity=52;
            Form = AstralForm.Astral;
            foreach (var paint in Paint) paint.Reset();
        }

        internal bool Extended {
            get {
                var x=Design.V;
                for(int i=AstralDesign.Phase;i<AstralDesign.WingColor;i+=10)if(x[i]>11)return true;
                for(int i=AstralDesign.Classic;i<AstralDesign.Fields;i++)if(x[i]!=(i<AstralDesign.Response?-1:100))return true;
                return false;
            }
        }
        internal string Serialize()
        {
            string line = $"#FX:{SplitMode},{SplitAngle},{SplitOffset},{SplitSoftness},{SplitSeam}," +
                   $"{(SplitWorldLock ? 1 : 0)},{(SplitApplyMoves ? 1 : 0)},{SplitZoneB},{SplitZoneBStyle}," +
                   $"{AuraMask},{AuraIntensity},{AuraScale},{(AuraActionBoost ? 1 : 0)},1,{Sigil},{SigilSize},{SigilOpacity}";
            // Keep the first 53 fields in their original order, including form at index 52.
            var result = new System.Text.StringBuilder(line, 512);
            for (int i=0;i<5;i++) result.Append(Paint[i].Encode());
            result.Append($",{(int)Form},{Inner},{InnerSize},{InnerOpacity},{Ground},{GroundSize},{GroundOpacity}," +
                          $"{Steps},{Strike},{IdleScreen},{StrikeScreen},{HurtScreen},{FastScreen},{ScreenOpacity}");
            for (int i=5;i<Paint.Length;i++) result.Append(Paint[i].Encode());
            int count=Extended?AstralDesign.Fields:AstralDesign.Classic;
            for(int i=AstralDesign.Start;i<count;i++) result.Append(',').Append(Design.V[i]);
            return result.ToString();
        }

        internal static FxConfig Parse(string line)
        {
            var fx = new FxConfig();
            if (string.IsNullOrEmpty(line) || !line.StartsWith("#FX:", StringComparison.Ordinal)) return fx;
            var parts = line.Substring(4).Split(',');
            // A truncated extension must not clamp a 16-bit mask to every old attachment.
            if (parts.Length < 13 || (parts.Length > 53 && parts.Length < 101) ||
                (parts.Length>101 && parts.Length!=AstralDesign.Classic && parts.Length!=AstralDesign.Fields)) return fx;
            if(parts.Length>=AstralDesign.Classic){
                var data=new int[parts.Length];
                for(int i=AstralDesign.Start;i<data.Length;i++)
                    if(!int.TryParse(parts[i],NumberStyles.Integer,CultureInfo.InvariantCulture,out data[i]))return fx;
                if(!fx.Design.Read(data))return fx;
            }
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
            bool legacy = parts.Length < 17;
            bool extended = parts.Length >= 101;
            fx.AuraMask = Read(9, 0, 0, legacy ? 511 : extended ? AuraAllMask : 2047);
            if (legacy && (fx.AuraMask & AuraHalo) != 0) fx.AuraMask |= AuraEye;
            fx.AuraIntensity = Read(10, 100, 20, 200);
            fx.AuraScale = Read(11, 100, 50, 200);
            fx.AuraActionBoost = Read(12, 1, 0, 1) == 1;
            // Field 13 is reserved for the retired style switch.
            if (legacy) return fx;
            fx.Sigil = Read(14,0,0,extended ? 12 : 3);
            fx.SigilSize = Read(15,100,65,155);
            fx.SigilOpacity = Read(16,60,10,100);
            if (parts.Length > 52) {
                int form = Read(52,0,0,int.MaxValue);
                if (form <= (int)(parts.Length>=AstralDesign.Classic ? AstralForm.Nucleus : extended ? AstralForm.Plume : AstralForm.Blossom)) fx.Form=(AstralForm)form;
            }
            if (extended) {
                fx.Inner = Read(53,0,0,12); fx.InnerSize = Read(54,60,30,90); fx.InnerOpacity = Read(55,70,10,100);
                fx.Ground = Read(56,0,0,12); fx.GroundSize = Read(57,100,50,180); fx.GroundOpacity = Read(58,75,10,100);
                fx.Steps = Read(59,0,0,4); fx.Strike = Read(60,0,0,4);
                fx.IdleScreen = Read(61,0,0,5); fx.StrikeScreen = Read(62,0,0,5);
                fx.HurtScreen = Read(63,0,0,5); fx.FastScreen = Read(64,0,0,5);
                fx.ScreenOpacity = Read(65,52,5,100);
            }
            for (int slot=0;slot<(extended ? fx.Paint.Length : 5);slot++) {
                var paint = fx.Paint[slot];
                int cursor = slot < 5 ? 17 + 7*slot : 66 + 7*(slot-5);
                if (parts.Length < cursor+7) break;
                paint.Style = Read(cursor++,-1,-1,7);
                int speed = Read(cursor++,-1,-1,200);
                paint.Speed = speed < 20 ? -1 : speed;
                paint.Glow = Read(cursor++,-1,-1,200);
                int[] colors = new int[4];
                for (int i=0; i<4; i++) colors[i] = Read(cursor++,-1,-1,0xffffff);
                if (Array.IndexOf(colors,-1) < 0) paint.Colors = colors;
            }
            return fx;
        }
    }
}
