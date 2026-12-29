namespace StarColor
{
    // Only the FX layer is replaced. Base cards, per-component edits, profile
    // slots and crest links remain the user's, including on repeated equips.
    internal static class AstralPresets
    {
        internal static void Equip(Palette state, AstralForm form)
        {
            var fx = state.Fx;
            fx.EquipAstral();
            fx.Form = form;

            void Outfit(int card, int split, int angle, int offset, int softness, int seam, int zone,
                        int sigil, int size, int opacity, int particles, int rate, int scale)
            {
                state.Select(card, 0);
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

            switch (form)
            {
                case AstralForm.Eclipse:
                    // Furnace gold and obsidian, a ruby iris against the sun.
                    Outfit(7, FxConfig.SplitRadial, 0, 6, 13, 71, 0,
                           1, 124, 75, FxConfig.AuraFlame, 139, 103);
                    Paint(FxConfig.WingRow, 6, 106, 102, 0x210812, 0xbd4a0c, 0xffbd42, 0xfff7ca);
                    Paint(FxConfig.HaloRow, 7, 72, 115, 0x290907, 0xe78b20, 0xffdb77, 0xfffbe4);
                    Paint(FxConfig.EyeRow, 1, 124, 111, 0x28031b, 0xec1520, 0xff7d24, 0xffef9b);
                    Paint(FxConfig.TrailRow, 1, 154, 108, 0x1b0411, 0xc72512, 0xff8a13, 0xffeb7c);
                    Paint(FxConfig.SigilRow, 1, 84, 69, 0x2e0212, 0x8e180a, 0xff5320, 0xffc46b);
                    break;
                case AstralForm.Tempest:
                    // Cut ice, a live violet meridian and a blue-white flash.
                    Outfit(4, FxConfig.SplitZigzag, 337, -6, 7, 69, 4,
                           0, 110, 74, FxConfig.AuraLightning | FxConfig.AuraFrost, 116, 100);
                    Paint(FxConfig.WingRow, 2, 148, 108, 0x031339, 0x125cb8, 0x59e7ff, 0xf9ffff);
                    Paint(FxConfig.HaloRow, 4, 156, 118, 0x1a0b52, 0x8540fb, 0xcaaaff, 0xf8ffff);
                    Paint(FxConfig.EyeRow, 4, 172, 98, 0x09053a, 0x3039da, 0x29e7ff, 0xeeffff);
                    Paint(FxConfig.TrailRow, 4, 185, 123, 0x0f064e, 0x6727e0, 0x49dcff, 0xecfeff);
                    Paint(FxConfig.SigilRow, 2, 117, 92, 0x070d41, 0x283ed6, 0x41b8ff, 0xcbf9ff);
                    break;
                case AstralForm.Tide:
                    // A bioluminescent, slow-moving mantle above a thorn vortex.
                    Outfit(6, FxConfig.SplitBlotch, 28, -11, 21, 54, 0,
                           3, 121, 84, FxConfig.AuraDrip | FxConfig.AuraAfterimage, 128, 98);
                    Paint(FxConfig.WingRow, 5, 68, 112, 0x030b22, 0x006560, 0x20f4ba, 0xcdfff2);
                    Paint(FxConfig.HaloRow, 3, 61, 106, 0x0c062c, 0x5130a4, 0xc26dff, 0xf2d7ff);
                    Paint(FxConfig.EyeRow, 7, 87, 116, 0x0c092c, 0x008d87, 0x91ffab, 0xf6ffe0);
                    Paint(FxConfig.TrailRow, 5, 98, 104, 0x09052b, 0x114084, 0x0affbb, 0xdbfff5);
                    Paint(FxConfig.SigilRow, 3, 49, 111, 0x130726, 0x451496, 0xa264ff, 0x85fff2);
                    break;
                case AstralForm.Blossom:
                    // Rose glass, a fine champagne setting and floating petals.
                    Outfit(8, FxConfig.SplitWave, 75, 5, 28, 39, 1,
                           2, 116, 72, FxConfig.AuraPetals, 156, 102);
                    Paint(FxConfig.WingRow, 3, 88, 86, 0x330a33, 0xb01051, 0xff8eb4, 0xfff1cb);
                    Paint(FxConfig.HaloRow, 6, 69, 83, 0x3b1429, 0xd77a43, 0xffcf89, 0xfff6d7);
                    Paint(FxConfig.EyeRow, 0, 118, 120, 0x270521, 0xd7125c, 0xffb7d7, 0xfff6da);
                    Paint(FxConfig.TrailRow, 0, 97, 94, 0x290a46, 0xad287d, 0xff97b9, 0xffebd0);
                    Paint(FxConfig.SigilRow, 7, 53, 55, 0x1a0734, 0x681c68, 0xcc6394, 0xffddad);
                    break;
                default:
                    fx.Form = AstralForm.Astral;
                    state.Select(3, 0);
                    break;
            }
        }
    }
}
