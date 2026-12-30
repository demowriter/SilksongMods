namespace StarColor
{
    // Only the FX layer is replaced. Base cards, per-component edits, profile
    // slots and crest links remain the user's, including on repeated equips.
    internal static class AstralPresets
    {
        // Resolve stable palette IDs once. The editor draws every card on every repaint.
        static readonly int[] Cards = System.Array.ConvertAll(new[] { 5, 9, 6, 8, 10, 0, 4, 9, 8, 13, 8, 6, 9, 10, 4 }, Palette.CardFor);
        internal static int Card(int index) => Cards[index];

        internal static void Equip(Palette state, AstralForm form)
        {
            var fx = state.Fx;
            fx.EquipAstral();
            fx.Form = form;

            void Outfit(int split, int angle, int offset, int softness, int seam, int zone,
                        int sigil, int size, int opacity, int particles, int rate, int scale)
            {
                state.Select(Card((int)form), 0);
                fx.SplitMode = split;
                fx.SplitAngle = angle;
                fx.SplitOffset = offset;
                fx.SplitSoftness = softness;
                fx.SplitSeam = seam;
                fx.ApplyZoneBPreset(zone);
                fx.Sigil = sigil;
                fx.SigilSize = size;
                fx.SigilOpacity = opacity;
                fx.AuraMask |= particles;
                fx.AuraIntensity = rate;
                fx.AuraScale = scale;
            }

            void Paint(int row, int style, int speed, int glow, int shadow, int core, int edge, int star)
            {
                var piece = fx.Paint[row-1];
                piece.Style = style;
                piece.Speed = speed;
                piece.Glow = glow;
                piece.Colors = new[] { shadow, core, edge, star };
            }

            void Stage(int inner,int size,int opacity,int floor,int radius,int steps,int strike,
                       int idle,int attack,int hurt,int fast,int screen)
            {
                fx.AuraMask |= FxConfig.AuraInner | FxConfig.AuraGround | FxConfig.Reactions;
                fx.Inner=inner; fx.InnerSize=size; fx.InnerOpacity=opacity;
                fx.Ground=floor; fx.GroundSize=radius; fx.Steps=steps; fx.Strike=strike;
                fx.IdleScreen=idle; fx.StrikeScreen=attack; fx.HurtScreen=hurt;
                fx.FastScreen=fast; fx.ScreenOpacity=screen;
            }

            switch (form)
            {
                case AstralForm.Eclipse:
                    // Furnace gold and obsidian, a ruby iris against the sun.
                    Outfit(FxConfig.SplitRadial, 0, 6, 13, 71, 0,
                           1, 124, 75, FxConfig.AuraFlame, 139, 103);
                    Paint(FxConfig.WingRow, 6, 106, 102, 0x210812, 0xbd4a0c, 0xffbd42, 0xfff7ca);
                    Paint(FxConfig.HaloRow, 7, 72, 115, 0x290907, 0xe78b20, 0xffdb77, 0xfffbe4);
                    Paint(FxConfig.EyeRow, 1, 124, 111, 0x28031b, 0xec1520, 0xff7d24, 0xffef9b);
                    Paint(FxConfig.TrailRow, 1, 154, 108, 0x1b0411, 0xc72512, 0xff8a13, 0xffeb7c);
                    Paint(FxConfig.SigilRow, 1, 84, 69, 0x2e0212, 0x8e180a, 0xff5320, 0xffc46b);
                    break;
                case AstralForm.Tempest:
                    // Cut ice, a live violet meridian and a blue-white flash.
                    Outfit(FxConfig.SplitZigzag, 337, -6, 7, 69, 4,
                           0, 110, 74, FxConfig.AuraLightning | FxConfig.AuraFrost, 116, 100);
                    Paint(FxConfig.WingRow, 2, 148, 108, 0x031339, 0x125cb8, 0x59e7ff, 0xf9ffff);
                    Paint(FxConfig.HaloRow, 4, 156, 118, 0x1a0b52, 0x8540fb, 0xcaaaff, 0xf8ffff);
                    Paint(FxConfig.EyeRow, 4, 172, 98, 0x09053a, 0x3039da, 0x29e7ff, 0xeeffff);
                    Paint(FxConfig.TrailRow, 4, 185, 123, 0x0f064e, 0x6727e0, 0x49dcff, 0xecfeff);
                    Paint(FxConfig.SigilRow, 2, 117, 92, 0x070d41, 0x283ed6, 0x41b8ff, 0xcbf9ff);
                    break;
                case AstralForm.Tide:
                    // A bioluminescent, slow-moving mantle above a thorn vortex.
                    Outfit(FxConfig.SplitBlotch, 28, -11, 21, 54, 0,
                           3, 121, 84, FxConfig.AuraDrip | FxConfig.AuraAfterimage, 128, 98);
                    Paint(FxConfig.WingRow, 5, 68, 112, 0x030b22, 0x006560, 0x20f4ba, 0xcdfff2);
                    Paint(FxConfig.HaloRow, 3, 61, 106, 0x0c062c, 0x5130a4, 0xc26dff, 0xf2d7ff);
                    Paint(FxConfig.EyeRow, 7, 87, 116, 0x0c092c, 0x008d87, 0x91ffab, 0xf6ffe0);
                    Paint(FxConfig.TrailRow, 5, 98, 104, 0x09052b, 0x114084, 0x0affbb, 0xdbfff5);
                    Paint(FxConfig.SigilRow, 3, 49, 111, 0x130726, 0x451496, 0xa264ff, 0x85fff2);
                    break;
                case AstralForm.Blossom:
                    // Rose glass, a fine champagne setting and floating petals.
                    Outfit(FxConfig.SplitWave, 75, 5, 28, 39, 1,
                           2, 116, 72, FxConfig.AuraPetals, 156, 102);
                    Paint(FxConfig.WingRow, 3, 88, 86, 0x330a33, 0xb01051, 0xff8eb4, 0xfff1cb);
                    Paint(FxConfig.HaloRow, 6, 69, 83, 0x3b1429, 0xd77a43, 0xffcf89, 0xfff6d7);
                    Paint(FxConfig.EyeRow, 0, 118, 120, 0x270521, 0xd7125c, 0xffb7d7, 0xfff6da);
                    Paint(FxConfig.TrailRow, 0, 97, 94, 0x290a46, 0xad287d, 0xff97b9, 0xffebd0);
                    Paint(FxConfig.SigilRow, 7, 53, 55, 0x1a0734, 0x681c68, 0xcc6394, 0xffddad);
                    break;
                case AstralForm.Luna:
                    Outfit(FxConfig.SplitWave, 34, 3, 42, 26, 3, 4, 120, 62, FxConfig.AuraPetals, 103, 97);
                    Stage(10, 64, 67, 11, 99, 1, 0, 1, 3, 4, 5, 53);
                    Paint(FxConfig.WingRow, 3, 78, 94, 0x150d48, 0x6256ce, 0x69ddff, 0xffedff);
                    Paint(FxConfig.HaloRow, 2, 53, 85, 0x362157, 0x9266de, 0xf4bdf6, 0xfffdf7);
                    Paint(FxConfig.EyeRow, 0, 118, 127, 0x16042c, 0x2726a0, 0x36eafa, 0xfff5ff);
                    Paint(FxConfig.TrailRow, 5, 100, 91, 0x12042a, 0x4e49b7, 0x61d8ff, 0xfbe6ff);
                    Paint(FxConfig.SigilRow, 3, 51, 72, 0x1c1552, 0x5536b1, 0xc382f4, 0xfff9ff);
                    Paint(FxConfig.InnerRow, 0, 77, 116, 0x130a5e, 0x4289de, 0x62e0ff, 0xfaffff);
                    Paint(FxConfig.GroundRow, 5, 62, 96, 0x260950, 0x7751cd, 0xe9a0ff, 0xfdefff);
                    break;
                case AstralForm.Wyrm:
                    Outfit(FxConfig.SplitBlotch, 342, -7, 14, 63, 0, 5, 125, 79, FxConfig.AuraFlame, 128, 102);
                    Stage(12, 58, 53, 5, 114, 2, 2, 1, 4, 3, 5, 63);
                    Paint(FxConfig.WingRow, 1, 132, 98, 0x150611, 0x891428, 0xff5623, 0xffd582);
                    Paint(FxConfig.HaloRow, 1, 108, 107, 0x17041a, 0x911824, 0xff6e26, 0xffefa3);
                    Paint(FxConfig.EyeRow, 6, 146, 125, 0x1c0414, 0xbf1004, 0xff900d, 0xffffa7);
                    Paint(FxConfig.TrailRow, 1, 164, 89, 0x160412, 0xb4191b, 0xff631d, 0xffebab);
                    Paint(FxConfig.SigilRow, 1, 100, 83, 0x19081e, 0x7e0c28, 0xdf3522, 0xffb855);
                    Paint(FxConfig.InnerRow, 6, 78, 98, 0x2c0b07, 0xae410b, 0xff9823, 0xffec90);
                    Paint(FxConfig.GroundRow, 1, 151, 110, 0x1c0614, 0x9f0f18, 0xff4008, 0xffbc6b);
                    break;
                case AstralForm.Chronos:
                    Outfit(FxConfig.SplitDiamond, 45, -4, 16, 44, 6, 6, 133, 75, FxConfig.AuraFrost, 87, 95);
                    Stage(10, 69, 64, 6, 115, 0, 3, 1, 4, 3, 5, 49);
                    Paint(FxConfig.WingRow, 6, 73, 86, 0x201123, 0xad5e23, 0xffc964, 0xfffbe1);
                    Paint(FxConfig.HaloRow, 7, 61, 79, 0x312016, 0xd28d34, 0xffdb6d, 0xffffe6);
                    Paint(FxConfig.EyeRow, 2, 142, 127, 0x011b2c, 0x008784, 0x35ffe2, 0xfbffff);
                    Paint(FxConfig.TrailRow, 6, 129, 95, 0x341344, 0x9e4e16, 0xffd350, 0xffffda);
                    Paint(FxConfig.SigilRow, 6, 45, 93, 0x220e27, 0xaa5026, 0xffbd39, 0xfff6c7);
                    Paint(FxConfig.InnerRow, 4, 88, 112, 0x011f32, 0x087e92, 0x73e6dc, 0xe2fff0);
                    Paint(FxConfig.GroundRow, 7, 63, 82, 0x2d180a, 0xc28828, 0xffdc80, 0xfffbd9);
                    break;
                case AstralForm.Wraith:
                    Outfit(FxConfig.SplitBlotch, 74, -15, 35, 37, 4, 7, 118, 68, FxConfig.AuraDrip | FxConfig.AuraAfterimage, 92, 100);
                    Stage(12, 60, 54, 7, 90, 4, 4, 2, 3, 4, 2, 56);
                    Paint(FxConfig.WingRow, 5, 82, 86, 0x0c0b28, 0x24556e, 0x55ebca, 0xe4fff8);
                    Paint(FxConfig.HaloRow, 3, 54, 89, 0x0b1125, 0x206982, 0x54eddf, 0xf5ffed);
                    Paint(FxConfig.EyeRow, 7, 100, 123, 0x080a22, 0x056355, 0x23feaf, 0xffffe7);
                    Paint(FxConfig.TrailRow, 5, 81, 82, 0x130637, 0x3d3689, 0x50dfc1, 0xf0ffed);
                    Paint(FxConfig.SigilRow, 5, 56, 80, 0x0d0a29, 0x0c605a, 0x47ebc5, 0xd4fff8);
                    Paint(FxConfig.InnerRow, 3, 57, 89, 0x0c1038, 0x673e95, 0xad86ff, 0xdbfcff);
                    Paint(FxConfig.GroundRow, 5, 97, 110, 0x021231, 0x086159, 0x42f3bf, 0xdafff8);
                    break;
                case AstralForm.Plume:
                    Outfit(FxConfig.SplitRadial, 98, 11, 26, 47, 5, 8, 126, 60, FxConfig.AuraPetals, 114, 94);
                    Stage(11, 62, 58, 8, 108, 1, 1, 3, 3, 4, 5, 55);
                    Paint(FxConfig.WingRow, 3, 109, 93, 0x230c4a, 0x4462bd, 0x17eeca, 0xffe492);
                    Paint(FxConfig.HaloRow, 6, 88, 105, 0x210e31, 0xb94877, 0xfeb45f, 0xffffd9);
                    Paint(FxConfig.EyeRow, 4, 150, 120, 0x160d35, 0xb51bc3, 0x45ffdc, 0xf5fff6);
                    Paint(FxConfig.TrailRow, 3, 121, 106, 0x1d053d, 0x783ce9, 0xfd65bc, 0xffec9f);
                    Paint(FxConfig.SigilRow, 3, 64, 76, 0x141134, 0x295eaa, 0x4af9e5, 0xffe9ab);
                    Paint(FxConfig.InnerRow, 6, 75, 102, 0x261342, 0xba367e, 0xff94c0, 0xfff3c8);
                    Paint(FxConfig.GroundRow, 3, 94, 94, 0x200845, 0x693cc7, 0x62ebe8, 0xffe790);
                    break;
                case AstralForm.Rlyeh:
                    Outfit(8,80,-2,19,48,6,8,113,52,1,92,94);
                    Stage(12,61,53,8,102,4,4,1,2,4,5,47);
                    Paint(1,5,89,104,0x02112a,0x057f84,0x56f6bd,0xd7fffe);
                    Paint(2,6,59,91,0x02112a,0x057f84,0xeabd76,0xd7fffe);
                    Paint(3,4,132,124,0x02112a,0xeabd76,0xd7fffe,0xffffff);
                    Paint(4,5,117,92,0x02112a,0x057f84,0x56f6bd,0xd7fffe);
                    Paint(5,7,47,69,0x02112a,0x057f84,0x56f6bd,0xd7fffe);
                    Paint(6,3,72,76,0x02112a,0x057f84,0xeabd76,0xd7fffe);
                    Paint(7,5,62,85,0x02112a,0x057f84,0x56f6bd,0xd7fffe);
                    fx.Design.V[AstralDesign.Flags]=63; fx.Design.V[AstralDesign.Signs]=81; fx.Design.V[AstralDesign.Ceiling]=90;
                    break;
                case AstralForm.Gate:
                    Outfit(3,127,-1,19,48,4,10,121,52,8,92,94);
                    Stage(6,61,53,10,102,0,0,1,1,4,5,47);
                    Paint(1,3,89,104,0x190935,0x7158d3,0xebb2ff,0xeaffff);
                    Paint(2,6,59,91,0x190935,0x7158d3,0x7ee7ff,0xeaffff);
                    Paint(3,4,132,124,0x190935,0x7ee7ff,0xeaffff,0xffffff);
                    Paint(4,3,117,92,0x190935,0x7158d3,0xebb2ff,0xeaffff);
                    Paint(5,7,47,69,0x190935,0x7158d3,0xebb2ff,0xeaffff);
                    Paint(6,3,72,76,0x190935,0x7158d3,0x7ee7ff,0xeaffff);
                    Paint(7,3,62,85,0x190935,0x7158d3,0xebb2ff,0xeaffff);
                    fx.Design.V[AstralDesign.Flags]=63; fx.Design.V[AstralDesign.Signs]=514; fx.Design.V[AstralDesign.Ceiling]=90;
                    break;
                case AstralForm.Chaos:
                    Outfit(1,90,0,19,48,5,6,103,52,2,92,94);
                    Stage(10,61,53,6,102,2,0,1,4,4,5,47);
                    Paint(1,6,89,104,0x180b26,0xa14617,0xffcc61,0xffffda);
                    Paint(2,6,59,91,0x180b26,0xa14617,0xf4304a,0xffffda);
                    Paint(3,4,132,124,0x180b26,0xf4304a,0xffffda,0xffffff);
                    Paint(4,6,117,92,0x180b26,0xa14617,0xffcc61,0xffffda);
                    Paint(5,7,47,69,0x180b26,0xa14617,0xffcc61,0xffffda);
                    Paint(6,3,72,76,0x180b26,0xa14617,0xf4304a,0xffffda);
                    Paint(7,6,62,85,0x180b26,0xa14617,0xffcc61,0xffffda);
                    fx.Design.V[AstralDesign.Flags]=63; fx.Design.V[AstralDesign.Signs]=37; fx.Design.V[AstralDesign.Ceiling]=90;
                    break;
                case AstralForm.Forest:
                    Outfit(8,37,1,19,48,6,12,114,52,16,92,94);
                    Stage(11,61,53,12,102,1,4,1,2,4,5,47);
                    Paint(1,5,89,104,0x120d1f,0x416243,0xcace89,0xffefcc);
                    Paint(2,6,59,91,0x120d1f,0x416243,0xfc245a,0xffefcc);
                    Paint(3,4,132,124,0x120d1f,0xfc245a,0xffefcc,0xffffff);
                    Paint(4,5,117,92,0x120d1f,0x416243,0xcace89,0xffefcc);
                    Paint(5,7,47,69,0x120d1f,0x416243,0xcace89,0xffefcc);
                    Paint(6,3,72,76,0x120d1f,0x416243,0xfc245a,0xffefcc);
                    Paint(7,5,62,85,0x120d1f,0x416243,0xcace89,0xffefcc);
                    fx.Design.V[AstralDesign.Flags]=63; fx.Design.V[AstralDesign.Signs]=152; fx.Design.V[AstralDesign.Ceiling]=90;
                    break;
                case AstralForm.Nucleus:
                    Outfit(3,163,2,19,48,2,7,124,52,34,92,94);
                    Stage(12,61,53,7,102,2,3,1,3,4,5,47);
                    Paint(1,1,89,104,0x240422,0xb61229,0xff763b,0xfff8be);
                    Paint(2,6,59,91,0x240422,0xb61229,0xffc133,0xfff8be);
                    Paint(3,4,132,124,0x240422,0xffc133,0xfff8be,0xffffff);
                    Paint(4,1,117,92,0x240422,0xb61229,0xff763b,0xfff8be);
                    Paint(5,7,47,69,0x240422,0xb61229,0xff763b,0xfff8be);
                    Paint(6,3,72,76,0x240422,0xb61229,0xffc133,0xfff8be);
                    Paint(7,1,62,85,0x240422,0xb61229,0xff763b,0xfff8be);
                    fx.Design.V[AstralDesign.Flags]=63; fx.Design.V[AstralDesign.Signs]=260; fx.Design.V[AstralDesign.Ceiling]=90;
                    break;
                default:
                    fx.Form = AstralForm.Astral;
                    state.Select(Card(0), 0);
                    break;
            }
            if (fx.NewArt) {
                // Start the action layers in harmony with their outfit, then edit each independently.
                fx.Paint[FxConfig.StepsRow-1].CopyFrom(fx.Paint[FxConfig.TrailRow-1]);
                fx.Paint[FxConfig.StrikeRow-1].CopyFrom(fx.Paint[(form==AstralForm.Chronos?FxConfig.EyeRow:FxConfig.WingRow)-1]);
                fx.Paint[FxConfig.ScreenRow-1].CopyFrom(fx.Paint[FxConfig.SigilRow-1]);
            }
        }
    }
}
