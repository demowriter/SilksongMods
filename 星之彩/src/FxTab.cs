using System;
using UnityEngine;

namespace StarColor
{
    public sealed partial class Plugin
    {
        int fxSubTab; // Split, attachments, individual materials, background sigils

        // Cached procedural UI art for Split & FX tab (matches Editor.cs visual richness)
        Texture2D[] _comboThumbs;
        Texture2D[] _patternIcons;
        Texture2D _splitPreviewTex;
        int _splitPreviewHash;

        static readonly string[] SplitModesZh = { "关闭", "线性", "波浪", "内外核", "条带", "四象限", "菱格", "锯齿", "墨渍" };
        static readonly string[] SplitModesEn = { "Off", "Linear", "Wave", "Radial", "Band", "Cross", "Diamond", "Zigzag", "Blotch" };

        static readonly string[] ComboTitlesZh = { "阴阳双生", "冰火锯齿", "虚空墨渍", "樱雪幻舞" };
        static readonly string[] ComboTitlesEn = { "Yin-Yang", "Frost/Flame", "Void Blotch", "Sakura Snow" };
        static readonly string[] ComboHintsZh = { "左白右黑 · 双翼滴落", "3:7锯齿 · 光环拖尾", "斑驳侵蚀 · 电弧残影", "上下波浪 · 双翼花瓣" };
        static readonly string[] ComboHintsEn = { "B/W Split · Wings · Drip", "3:7 Zigzag · Halo · Trail", "Blotch · Bolts · Ghost", "Wave · Wings · Petals" };

        static readonly string[] AstralTitlesZh = { "星渊六翼", "古神光环", "深渊神眼", "星河裂隙", "背景阵纹" };
        static readonly string[] AstralTitlesEn = { "Six Wings", "Crown", "Oracle Eye", "Astral Rift", "Sigil" };
        static readonly string[] AstralHintsZh = { "跳跃展翼", "星环公转", "蓄力开眼", "沿轨消散" };
        static readonly string[] AstralHintsEn = { "Unfurl", "Orbit", "Awaken", "Fade" };

        static readonly string[] ParticleTitlesZh = { "液体滴落", "火焰燃烧", "雷电弧光", "霜雪冰屑", "星羽花瓣", "流光残影" };
        static readonly string[] ParticleTitlesEn = { "Liquid Drip", "Flames", "Lightning", "Frost", "Star Petals", "Afterimage" };
        static readonly string[] ParticleHintsZh = { "轮廓渗出 · 落地微涟漪", "周身升腾 · 炽焰火星", "高频跳跃 · 细碎电弧", "缓慢飘落 · 六角冰晶", "随风翻飞 · 光羽花瓣", "高速冲刺 · 幻影残像" };
        static readonly string[] ParticleHintsEn = { "Drips · Floor ripples", "Rising embers", "Snappy arcs", "Ice crystals", "Glowing petals", "Motion ghosts" };
        static readonly int[] ParticleBits = { FxConfig.AuraDrip, FxConfig.AuraFlame, FxConfig.AuraLightning, FxConfig.AuraFrost, FxConfig.AuraPetals, FxConfig.AuraAfterimage };

        void EnsureFxUiAssets()
        {
            if (_comboThumbs != null) return;
            _comboThumbs = new Texture2D[4];
            _comboThumbs[0] = RenderSplitCardTex(156, 56, FxConfig.SplitLinear, 0f, 0f, 0.06f, 0.45f,
                RGB(0xc4cee0), RGB(0xf5f8ff), RGB(0x090b12), RGB(0x282e42), RGB(0xffffff));
            _comboThumbs[1] = RenderSplitCardTex(156, 56, FxConfig.SplitZigzag, 0f, -0.18f, 0.08f, 0.65f,
                RGB(0x1f4f7a), RGB(0x9ee0ff), RGB(0x6e0e22), RGB(0xff5a22), RGB(0xffcf6e));
            _comboThumbs[2] = RenderSplitCardTex(156, 56, FxConfig.SplitBlotch, 35f, -0.10f, 0.14f, 0.65f,
                RGB(0x3a1c78), RGB(0xc878ff), RGB(0x090b14), RGB(0x222638), RGB(0xb894ff));
            _comboThumbs[3] = RenderSplitCardTex(156, 56, FxConfig.SplitWave, 90f, 0f, 0.22f, 0.48f,
                RGB(0x882055), RGB(0xff8cb8), RGB(0x284e78), RGB(0xd8f4ff), RGB(0xfff0f6));

            _patternIcons = new Texture2D[9];
            for (int m = 0; m < 9; m++)
                _patternIcons[m] = RenderPatternIconTex(m);

            _splitPreviewTex = new Texture2D(96, 96, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            _splitPreviewHash = int.MinValue;
        }

        void DisposeFxUi()
        {
            if (_comboThumbs != null)
            {
                for (int i = 0; i < _comboThumbs.Length; i++) if (_comboThumbs[i]) Destroy(_comboThumbs[i]);
                _comboThumbs = null;
            }
            if (_patternIcons != null)
            {
                for (int i = 0; i < _patternIcons.Length; i++) if (_patternIcons[i]) Destroy(_patternIcons[i]);
                _patternIcons = null;
            }
            if (_splitPreviewTex) { Destroy(_splitPreviewTex); _splitPreviewTex = null; }
            _splitPreviewHash = int.MinValue;
        }

        static float EvalSplitDist(int mode, float x, float y, float angDeg, float off)
        {
            float rad = angDeg * Mathf.Deg2Rad;
            float ca = Mathf.Cos(rad), sa = Mathf.Sin(rad);
            float u = x * ca + y * sa;
            float v = -x * sa + y * ca;
            switch (mode)
            {
                case FxConfig.SplitLinear: return u - off;
                case FxConfig.SplitWave: return u - off + Mathf.Sin(v * 5.2f) * 0.16f;
                case FxConfig.SplitRadial: return Mathf.Sqrt(x * x + y * y) - (0.56f + off * 0.36f);
                case FxConfig.SplitBand: return (0.26f + Mathf.Abs(off) * 0.22f) - Mathf.Abs(u - off * 0.55f);
                case FxConfig.SplitCross:
                {
                    float ax = u - off * 0.65f, ay = v;
                    return (ax * ay >= 0f ? 1f : -1f) * Mathf.Min(Mathf.Abs(ax), Mathf.Abs(ay));
                }
                case FxConfig.SplitDiamond:
                {
                    float freq = 1.6f + Mathf.Clamp01((off + 1f) * 0.5f) * 2.0f;
                    float gx = Mathf.Abs((u * freq - Mathf.Floor(u * freq)) - 0.5f) * 2f;
                    float gy = Mathf.Abs((v * freq - Mathf.Floor(v * freq)) - 0.5f) * 2f;
                    return (gx + gy - 1f) * 0.35f;
                }
                case FxConfig.SplitZigzag:
                {
                    float f = v * 2.0f;
                    float zz = (Mathf.Abs((f - Mathf.Floor(f)) - 0.5f) * 4f - 1f) * 0.22f;
                    return u - off + zz;
                }
                case FxConfig.SplitBlotch:
                {
                    float n1 = Mathf.Sin(u * 4.1f + v * 2.7f) * 0.5f + 0.5f;
                    float n2 = Mathf.Cos(u * 2.4f - v * 4.5f) * 0.5f + 0.5f;
                    return (n1 * 0.55f + n2 * 0.45f) - (0.50f - off * 0.36f);
                }
                default: return -1f;
            }
        }

        static float SmoothStep(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / Mathf.Max(0.0001f, b - a));
            return t * t * (3f - 2f * t);
        }

        static Texture2D RenderSplitCardTex(int w, int h, int mode, float ang, float off, float soft, float seam,
            Color aDark, Color aLight, Color bDark, Color bLight, Color seamCol)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float ny = (y / (float)(h - 1)) * 2f - 1f;
                for (int x = 0; x < w; x++)
                {
                    float nx = (x / (float)(w - 1)) * 2f - 1f;
                    float d = EvalSplitDist(mode, nx, ny, ang, off);
                    float m = SmoothStep(-soft, soft, d);
                    float grad = Mathf.Clamp01(0.35f + 0.45f * (ny * 0.5f + 0.5f) + 0.2f * Mathf.Sin(nx * 3f + ny * 2f));
                    Color cA = Color.Lerp(aDark, aLight, grad);
                    Color cB = Color.Lerp(bDark, bLight, grad);
                    Color c = Color.Lerp(cA, cB, m);
                    if (seam > 0.01f)
                    {
                        float sw = 0.04f + seam * 0.08f;
                        float glow = Mathf.Exp(-(d / sw) * (d / sw)) * seam;
                        c = Color.Lerp(c, seamCol, Mathf.Clamp01(glow));
                    }
                    // Subtle dark scrim on left/bottom so crisp white card text is always ultra-legible
                    float scrim = Mathf.Clamp01(0.42f + (1f - (ny * 0.5f + 0.5f)) * 0.32f);
                    c = Color.Lerp(c, new Color(0.05f, 0.06f, 0.12f, 1f), scrim * 0.58f);
                    c.a = 1f;
                    px[y * w + x] = c;
                }
            }
            tex.SetPixels(px); tex.Apply(false, true);
            return tex;
        }

        static Texture2D RenderPatternIconTex(int mode)
        {
            const int s = 32;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[s * s];
            Color colA = new Color(0.76f, 0.86f, 1.0f, 1f);
            Color colB = new Color(0.22f, 0.25f, 0.42f, 1f);
            Color colOff = new Color(0.32f, 0.36f, 0.50f, 1f);
            Color seamC = new Color(0.49f, 0.90f, 0.88f, 1f);
            for (int y = 0; y < s; y++)
            {
                float ny = (y / (float)(s - 1)) * 2f - 1f;
                for (int x = 0; x < s; x++)
                {
                    float nx = (x / (float)(s - 1)) * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    if (r > 0.92f) { px[y * s + x] = Color.clear; continue; }
                    float aa = Mathf.Clamp01((0.92f - r) * 14f);
                    Color c;
                    if (mode == 0)
                    {
                        float ring = Mathf.Abs(r - 0.72f) < 0.11f || Mathf.Abs(nx + ny) < 0.11f ? 1f : 0f;
                        c = Color.Lerp(colB, colOff, ring);
                    }
                    else
                    {
                        float d = EvalSplitDist(mode, nx, ny, 0f, 0f);
                        float m = SmoothStep(-0.08f, 0.08f, d);
                        c = Color.Lerp(colA, colB, m);
                        float seam = Mathf.Exp(-(d / 0.09f) * (d / 0.09f)) * 0.75f;
                        c = Color.Lerp(c, seamC, seam);
                    }
                    c.a = aa;
                    px[y * s + x] = c;
                }
            }
            tex.SetPixels(px); tex.Apply(false, true);
            return tex;
        }

        void RefreshLiveSplitPreview(FxConfig fx)
        {
            int heroOff = Palette.ReadAt(state.Current, Palette.Hero);
            int aCore = state.Current[heroOff + 2], aLight = state.Current[heroOff + 3], aShade = state.Current[heroOff + 1];
            var zb = fx.CurrentZoneB;
            int hash = fx.SplitMode ^ (fx.SplitAngle << 4) ^ ((fx.SplitOffset + 64) << 13) ^ (fx.SplitSoftness << 20)
                     ^ (fx.SplitSeam << 24) ^ (fx.SplitZoneB << 28) ^ aCore ^ (aLight * 3) ^ zb[1];
            if (hash == _splitPreviewHash) return;
            _splitPreviewHash = hash;

            const int s = 96;
            var px = new Color[s * s];
            Color cAShade = RGB(aShade), cACore = RGB(aCore), cALight = RGB(aLight);
            Color cBShade = RGB(zb[0]), cBCore = RGB(zb[1]), cBLight = RGB(zb[2]);
            Color cSeam = Color.Lerp(cALight, RGB(zb[3]), 0.5f);
            float off = fx.SplitOffset / 50f;
            float soft = Mathf.Max(0.02f, fx.SplitSoftness / 100f * 0.85f);
            float seam = fx.SplitSeam / 100f;

            for (int y = 0; y < s; y++)
            {
                float ny = (y / (float)(s - 1)) * 2f - 1f;
                for (int x = 0; x < s; x++)
                {
                    float nx = (x / (float)(s - 1)) * 2f - 1f;
                    // Stylized Hornet-like cloaked silhouette inside circular preview badge
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    if (r > 0.94f) { px[y * s + x] = Color.clear; continue; }
                    float edgeAa = Mathf.Clamp01((0.94f - r) * 20f);
                    float lit = Mathf.Clamp01(0.55f + ny * 0.28f - r * 0.25f);
                    Color cA = lit < 0.5f ? Color.Lerp(cAShade, cACore, lit * 2f) : Color.Lerp(cACore, cALight, (lit - 0.5f) * 2f);
                    Color c;
                    if (fx.SplitMode == FxConfig.SplitOff)
                    {
                        c = cA;
                    }
                    else
                    {
                        Color cB = lit < 0.5f ? Color.Lerp(cBShade, cBCore, lit * 2f) : Color.Lerp(cBCore, cBLight, (lit - 0.5f) * 2f);
                        float d = EvalSplitDist(fx.SplitMode, nx, ny, fx.SplitAngle, off);
                        float m = SmoothStep(-soft, soft, d);
                        c = Color.Lerp(cA, cB, m);
                        if (seam > 0.01f)
                        {
                            float sw = 0.03f + seam * 0.07f;
                            float g = Mathf.Exp(-(d / sw) * (d / sw)) * seam;
                            c = Color.Lerp(c, cSeam, Mathf.Clamp01(g));
                        }
                    }
                    // Subtle rim highlight around orb preview
                    float rim = Mathf.Exp(-Mathf.Pow((r - 0.88f) * 14f, 2f)) * 0.35f;
                    c = Color.Lerp(c, Color.white, rim);
                    c.a = edgeAa;
                    px[y * s + x] = c;
                }
            }
            _splitPreviewTex.SetPixels(px);
            _splitPreviewTex.Apply(false, false);
        }

        void ApplyComboPreset(int preset)
        {
            var fx = state.Fx;
            state.Enabled = true;
            if (preset == 4)
            {
                // Select the user's Aurora card without overwriting their edits.
                state.Select(3, 0);
                fx.EquipAstral();
                fxSubTab = 1;
                Notify(L("星渊已显现 · 可在部件细调中分别换色", "Astral equipped. Edit pieces in Details."));
            }
            else if (preset == 0)
            {
                state.Select(4, 0);
                state.Write(Palette.Hero, 1, 0x9aa4b8);
                state.Write(Palette.Hero, 2, 0xe2e8f5);
                state.Write(Palette.Hero, 3, 0xf7faff);
                state.Write(Palette.Hero, 4, 0xffffff);
                fx.SplitMode = FxConfig.SplitLinear;
                fx.SplitAngle = 0; fx.SplitOffset = 0; fx.SplitSoftness = 4; fx.SplitSeam = 40;
                fx.SplitWorldLock = false; fx.ApplyZoneBPreset(0);
                fx.AuraMask = FxConfig.AuraDrip | FxConfig.AuraWings;
                fx.AuraIntensity = 115; fx.AuraScale = 100;
                Notify(L("已应用「阴阳双生」", "Applied Yin-Yang preset"));
            }
            else if (preset == 1)
            {
                state.Select(4, 0); state.Reset(Palette.Hero);
                fx.SplitMode = FxConfig.SplitZigzag;
                fx.SplitAngle = 0; fx.SplitOffset = -16; fx.SplitSoftness = 8; fx.SplitSeam = 60;
                fx.SplitWorldLock = false; fx.ApplyZoneBPreset(2);
                fx.AuraMask = FxConfig.AuraFlame | FxConfig.AuraFrost | FxConfig.AuraTrail | FxConfig.AuraHalo | FxConfig.AuraEye;
                fx.AuraIntensity = 110; fx.AuraScale = 105;
                Notify(L("已应用「冰火锯齿」", "Applied Frost/Flame preset"));
            }
            else if (preset == 2)
            {
                state.Select(5, 0); state.Reset(Palette.Hero);
                fx.SplitMode = FxConfig.SplitBlotch;
                fx.SplitAngle = 35; fx.SplitOffset = -8; fx.SplitSoftness = 14; fx.SplitSeam = 65;
                fx.SplitWorldLock = false; fx.ApplyZoneBPreset(0);
                fx.AuraMask = FxConfig.AuraDrip | FxConfig.AuraAfterimage | FxConfig.AuraLightning;
                fx.AuraIntensity = 120; fx.AuraScale = 100;
                Notify(L("已应用「虚空墨渍」", "Applied Void Blotch preset"));
            }
            else if (preset == 3)
            {
                state.Select(8, 0); state.Reset(Palette.Hero);
                fx.SplitMode = FxConfig.SplitWave;
                fx.SplitAngle = 90; fx.SplitOffset = 0; fx.SplitSoftness = 26; fx.SplitSeam = 45;
                fx.SplitWorldLock = false; fx.ApplyZoneBPreset(3);
                fx.AuraMask = FxConfig.AuraWings | FxConfig.AuraPetals | FxConfig.AuraFrost;
                fx.AuraIntensity = 105; fx.AuraScale = 100;
                Notify(L("已应用「樱雪幻舞」", "Applied Sakura Snow preset"));
            }
            else
            {
                fx.Reset();
                Notify(L("已重置全部分块与附加特效", "Reset all Split & Aura FX"));
            }
            ResetEditor();
            Changed();
        }

        static int CountBits(int mask)
        {
            int c = 0;
            while (mask != 0) { c += mask & 1; mask >>= 1; }
            return c;
        }

        void DrawFxSidebar()
        {
            var fx = state.Fx;
            Text(18, 60, 156, 26, L("主题组合", "Combos"), 15, Ink, false, true);
            var feature = new Rect(14, 90, 156, 54);
            Box(14, 90, 156, 54, 8, Hover(feature) ? Focused : new Color32(35, 35, 73, 255));
            Box(14, 90, 156, 54, 8, Hover(feature) ? Accent : new Color32(117, 113, 185, 255), 1.3f);
            if (Event.current.type == EventType.Repaint)
                GUI.DrawTextureWithTexCoords(new Rect(22, 102, 54, 29),
                    AstralArt.Preview(FxConfig.AuraTrail), new Rect(0, .482f, 1, .518f));
            Text(81, 95, 86, 22, L("星渊", "Astral"), 15, Ink, false, true);
            Text(81, 117, 86, 20, L("一键显现", "Equip set"), 12, Accent);
            if (Click(feature)) { ApplyComboPreset(4); return; }

            for (int i = 0; i < 4; i++)
            {
                int y = 152 + i * 64;
                var r = new Rect(14, y, 156, 58);
                bool hot = Hover(r);
                if (hot) Box(r.x - 2, r.y - 2, r.width + 4, r.height + 4, 9, Lilac, 1.4f);
                if (Event.current.type == EventType.Repaint && _comboThumbs[i])
                    GUI.DrawTexture(r, _comboThumbs[i]);
                else Box(r.x, r.y, r.width, r.height, 7, Panel);
                Box(r.x, r.y, r.width, r.height, 7, new Color32(255, 255, 255, 28), 1f);
                Text(r.x + 10, r.y + 7, 136, 22, (en ? ComboTitlesEn : ComboTitlesZh)[i], 14, Color.white, false, true);
                Text(r.x + 10, r.y + 30, 136, 18, (en ? ComboHintsEn : ComboHintsZh)[i], 11, new Color32(226, 234, 248, 225));
                if (Click(r)) { ApplyComboPreset(i); return; }
            }

            // Clean divider + status readout
            Fill(18, 410, 148, 1, Stroke);
            string splitStr = fx.SplitMode == 0
                ? L("分块  ·  未开启", "Split  ·  Off")
                : L("分块  ·  ", "Split  ·  ") + (en ? SplitModesEn : SplitModesZh)[fx.SplitMode];
            int auraCount = CountBits(fx.AuraMask);
            string auraStr = auraCount == 0
                ? L("装扮  ·  未开启", "Aura   ·  Off")
                : L($"装扮  ·  已开 {auraCount} 项", $"Aura   ·  {auraCount} on");
            Text(18, 413, 152, 20, splitStr, 12, fx.SplitMode != 0 ? Lilac : Muted, false, fx.SplitMode != 0);
            Text(18, 434, 152, 20, auraStr, 12, auraCount > 0 ? Accent : Muted, false, auraCount > 0);

            if (Button(14, 460, 156, 34, L("重置分块与特效", "Reset all FX"), false, true, 13))
            {
                ApplyComboPreset(99);
                return;
            }
        }

        void DrawFxTab()
        {
            EnsureFxUiAssets();
            Fill(179, 65, 1, 462, Stroke);
            DrawFxSidebar();

            var fx = state.Fx;

            int active = CountBits(fx.AuraMask & ~FxConfig.AuraSigil);
            for(int i=0;i<4;i++) {
                string label = i==0 ? L("分块渲染","Split") : i==1 ?
                    L("特效与装扮","Aura & Wings") + (active>0 ? $" · {active}" : "") :
                    i==2 ? L("部件细调","Details") : L("背景阵纹","Sigils");
                if(Choice(X,62,Width,4,i,label,fxSubTab==i,true,true)) {
                    if(i!=2)fxCue=0;
                    fxSubTab=i;
                    ResetEditor();
                }
            }
            switch(fxSubTab) {
                case 0: DrawSplitSubTab(fx); break;
                case 1: DrawAuraSubTab(fx); break;
                case 2: DrawPieceTab(fx); break;
                case 3: DrawSigilTab(fx); break;
            }
            Footer(AuraEffects.AstralFailed ? L("装扮加载失败，可关闭所有装扮后重试。", "Turn off all FX to retry.") :
                fxSubTab==0 ? L("拖动左侧预览球可直接旋转角度，分块随角色身姿变化。", "Drag the orb to rotate the split angle.") :
                fxSubTab==1 ? L("点选部件开启或关闭，在「部件细调」中单独调整配色和动态材质。", "Toggle pieces here. Use Details for colors and materials.") :
                fxSubTab==2 ? L("编辑色值会独立保存当前部件的配色。颜色和材质均可单独跟随角色。", "Colors and surfaces can follow the hero independently. Close to save.") :
                L("阵纹可单独开启。启用动作联动后，蓄力收拢，重击向外扩散。", "Sigils can work alone. Action response contracts on charge and expands on release."));
        }

        void DrawSplitSubTab(FxConfig fx)
        {
            RefreshLiveSplitPreview(fx);

            // ── Top visual studio block: Live Interactive Preview Orb (left) + 9 Pattern Icon Tiles (right) ──
            Box(X, 102, 126, 140, 9, Slate);
            var orbRect = new Rect(X + 15, 110, 96, 96);
            if (Event.current.type == EventType.Repaint && _splitPreviewTex)
                GUI.DrawTexture(orbRect, _splitPreviewTex);
            // Interactive drag on orb sets split angle directly!
            if (Drag(orbRect, 29, out var p))
            {
                float dx = p.x - 0.5f, dy = 0.5f - p.y;
                if (dx * dx + dy * dy > 0.01f)
                {
                    int newAng = (Mathf.RoundToInt(Mathf.Atan2(dy, dx) * Mathf.Rad2Deg) + 360) % 360;
                    if (fx.SplitMode == 0) fx.SplitMode = FxConfig.SplitLinear;
                    if (newAng != fx.SplitAngle) { fx.SplitAngle = newAng; Changed(); }
                }
            }
            Text(X, 212, 126, 22, fx.SplitMode == 0 ? L("点击形态开启", "Pick a pattern") : $"{fx.SplitAngle}°  ·  {L("拖动旋转", "Drag")}", 11, Muted, true);

            // 9 visual pattern tiles (3 rows x 3 cols? Better: 2 rows: 5 + 4 right beside preview orb -> 402px wide!)
            int gx = X + 136, gw = Width - 136; // 402px
            for (int m = 0; m < 9; m++)
            {
                int row = m < 5 ? 0 : 1;
                int cols = row == 0 ? 5 : 4;
                int col = row == 0 ? m : m - 5;
                float tw = (gw - (cols - 1) * 6f) / cols;
                float tx = gx + col * (tw + 6f);
                float ty = 102 + row * 73;
                var r = new Rect(tx, ty, tw, 67);
                bool sel = fx.SplitMode == m;
                Box(tx, ty, tw, 67, 8, sel ? Focused : Hover(r) ? Stroke : Panel);
                if (sel) Box(tx, ty, tw, 67, 8, Lilac, 1.3f);
                if (Event.current.type == EventType.Repaint && _patternIcons[m])
                    GUI.DrawTexture(new Rect(tx + (tw - 30f) * 0.5f, ty + 7, 30, 30), _patternIcons[m]);
                Text(tx, ty + 40, tw, 22, (en ? SplitModesEn : SplitModesZh)[m], 12, sel ? Lilac : Ink, true, sel);
                if (Click(r)) { fx.SplitMode = m; Changed(); }
            }

            // ── Direction + Non-equal Ratio Quick Bar ──
            if (Button(X, 250, 56, 26, L("左右", "L/R"), fx.SplitMode != 0 && fx.SplitAngle == 0, true, 12))
            { if (fx.SplitMode == 0) fx.SplitMode = FxConfig.SplitLinear; fx.SplitAngle = 0; Changed(); }
            if (Button(X + 61, 250, 56, 26, L("上下", "U/D"), fx.SplitMode != 0 && fx.SplitAngle == 90, true, 12))
            { if (fx.SplitMode == 0) fx.SplitMode = FxConfig.SplitLinear; fx.SplitAngle = 90; Changed(); }
            if (Button(X + 122, 250, 56, 26, L("斜切", "45°"), fx.SplitMode != 0 && fx.SplitAngle == 45, true, 12))
            { if (fx.SplitMode == 0) fx.SplitMode = FxConfig.SplitLinear; fx.SplitAngle = 45; Changed(); }

            int[] ratios = { -26, -16, 0, 16, 26 };
            string[] ratioLbl = { "2:8", "3:7", "5:5", "7:3", "8:2" };
            for (int i = 0; i < ratios.Length; i++)
            {
                if (Button(X + 188 + i * 48, 250, 44, 26, ratioLbl[i], fx.SplitOffset == ratios[i], true, 12))
                {
                    if (fx.SplitMode == 0) fx.SplitMode = FxConfig.SplitLinear;
                    fx.SplitOffset = ratios[i]; Changed();
                }
            }
            if (Toggle(X + 448, 247, fx.SplitWorldLock, L("锁屏", "Lock"))) { fx.SplitWorldLock = !fx.SplitWorldLock; Changed(); }

            int ang = Slider(20, X, 284, 260, L("角度", "Ang"), fx.SplitAngle, 0, 359, Accent);
            int off = Slider(21, X + 278, 284, 260, L("比例", "Pos"), fx.SplitOffset, -50, 50, Accent);
            int soft = Slider(22, X, 314, 260, L("羽化", "Soft"), fx.SplitSoftness, 0, 100, Accent);
            int seam = Slider(23, X + 278, 314, 260, L("光带", "Seam"), fx.SplitSeam, 0, 100, Warm);
            if (ang != fx.SplitAngle || off != fx.SplitOffset || soft != fx.SplitSoftness || seam != fx.SplitSeam)
            {
                fx.SplitAngle = ang; fx.SplitOffset = off; fx.SplitSoftness = soft; fx.SplitSeam = seam;
                Changed();
            }

            // ── Zone B Color Swatch Cards + Apply Moves toggle on section header ──
            Text(X, 348, 260, 22, L("副区色板（区 A 使用主色板）", "Zone B palette"), 14, Ink, false, true);
            Text(X + 360, 348, 126, 22, L("招式同步分块", "Split attacks"), 12, Muted, false);
            if (Toggle(X + 496, 343, fx.SplitApplyMoves)) { fx.SplitApplyMoves = !fx.SplitApplyMoves; Changed(); }

            float chipStep = (Width + 6f) / 8f;
            for (int k = 0; k < FxConfig.ZoneBSwatches.Length; k++)
            {
                float cx = X + k * chipStep;
                float cw = chipStep - 6f;
                var r = new Rect(cx, 376, cw, 58);
                bool sel = fx.SplitZoneB == k;
                Box(cx, 376, cw, 58, 8, sel ? Focused : Hover(r) ? Stroke : Panel);
                if (sel) Box(cx, 376, cw, 58, 8, Accent, 1.3f);
                var sw = FxConfig.ZoneBSwatches[k];
                Box(cx + 5, 381, cw - 10, 26, 5, RGB(sw[1]));
                Fill(cx + 5, 402, cw - 10, 5, RGB(sw[2]));
                Text(cx, 410, cw, 22, (en ? FxConfig.ZoneBNamesEn : FxConfig.ZoneBNamesZh)[k], 12, sel ? Accent : Ink, true, sel);
                if (Click(r))
                {
                    fx.ApplyZoneBPreset(k);
                    if (fx.SplitMode == 0) fx.SplitMode = FxConfig.SplitLinear;
                    Changed();
                }
            }

            // ── Zone B Material Track ──
            Text(X, 448, 56, 30, L("副材质", "Mat B"), 13, Muted);
            for (int k = 0; k < 8; k++)
            {
                if (Choice(X + 60, 448, Width - 60, 8, k, TextureName(k), fx.SplitZoneBStyle == k))
                { fx.SplitZoneBStyle = k; Changed(); }
            }
        }

        void DrawAuraSubTab(FxConfig fx)
        {
            int heroOff = Palette.ReadAt(state.Current, Palette.Hero);
            Color tintA = RGB(state.Current[heroOff + 3]);
            Color tintB = fx.SplitMode != 0 ? RGB(fx.CurrentZoneB[2]) : tintA;

            Text(X,98,260,22,L("星渊装扮","Astral attachments"),14,Ink,false,true);
            if(Button(Right-120,96,120,26,L("分别调色","Edit pieces"),false,true,13)) {
                EditPiece(fxPiece); return;
            }
            for(int i=0;i<4;i++) {
                int bit=FxConfig.Pieces[i];
                bool on=(fx.AuraMask & bit)!=0;
                var r=new Rect(X+i*136,128,130,72);
                Box(r.x,r.y,r.width,r.height,8,on?Focused:Hover(r)?Stroke:Slate);
                if(on) Box(r.x,r.y,r.width,r.height,8,Accent,1.3f);
                Box(r.x+6,r.y+15,42,42,7,Night);
                if(Event.current.type==EventType.Repaint) {
                    var tex=AstralArt.Preview(i==2?FxConfig.AuraTrail:bit);
                    Color previous=GUI.color;
                    GUI.color=new Color(1,1,1,on?1:.62f);
                    if(i>=2) GUI.DrawTextureWithTexCoords(new Rect(r.x+7,r.y+25,40,21),tex,
                        i==2?new Rect(0,.482f,1,.518f):new Rect(0,.08f,1,.36f));
                    else GUI.DrawTexture(new Rect(r.x+8,r.y+17,38,38),tex,ScaleMode.ScaleToFit);
                    GUI.color=previous;
                }
                Text(r.x+54,r.y+11,74,25,PieceName(i),13,on?Accent:Ink,false,true);
                Text(r.x+54,r.y+36,72,22,(en?AstralHintsEn:AstralHintsZh)[i],12,Muted);
                if(Click(r)) {
                    fxPiece=i;
                    TogglePiece(fx,bit);
                }
            }

            // 2. Environmental particle emitters (3x2 icon-badged cards)
            Text(X, 212, 300, 22, L("动态粒子特效（支持多选叠加）", "Dynamic particles (Stackable)"), 14, Ink, false, true);
            for (int i = 0; i < 6; i++)
            {
                int bit = ParticleBits[i];
                bool on = (fx.AuraMask & bit) != 0;
                float bx = X + (i % 3) * 182;
                float by = 238 + (i / 3) * 68;
                var r = new Rect(bx, by, 174, 60);
                Box(r.x, r.y, r.width, r.height, 8, on ? Focused : Hover(r) ? Stroke : Slate);
                if (on) Box(r.x, r.y, r.width, r.height, 8, Lilac, 1.3f);

                Box(r.x + 8, r.y + 10, 40, 40, 7, Night);
                var iconTex = AstralArt.Preview(FxConfig.ParticleMask);
                if (Event.current.type == EventType.Repaint && iconTex)
                {
                    Color oldC = GUI.color;
                    Color tc = (i % 2 == 1) ? tintB : tintA;
                    GUI.color = on ? Color.Lerp(tc, Color.white, 0.2f) : new Color(tc.r, tc.g, tc.b, 0.55f);
                    int cell = i == 0 ? 0 : i == 1 ? 4 : i == 2 ? 8 : i == 3 ? 2 : i == 4 ? 6 : 7;
                    GUI.DrawTextureWithTexCoords(new Rect(r.x + 12, r.y + 14, 32, 32), iconTex,
                        new Rect((cell % 3) / 3f, (2 - cell / 3) / 3f, 1/3f, 1/3f));
                    GUI.color = oldC;
                }
                Text(r.x + 54, r.y + 8, 114, 22, (en ? ParticleTitlesEn : ParticleTitlesZh)[i], 14, on ? Lilac : Ink, false, true);
                Text(r.x + 54, r.y + 32, 114, 20, (en ? ParticleHintsEn : ParticleHintsZh)[i], 11, Muted);
                if (Click(r))
                {
                    fx.AuraMask ^= bit;
                    if (fx.AuraMask != 0) state.Enabled = true;
                    Changed();
                }
            }

            // 3. Clean tuning card (matches DrawOptions style)
            Box(X, 380, Width, 114, 9, Slate);
            int inten = Slider(24, X + 14, 394, 246, L("密度", "Rate"), fx.AuraIntensity, 20, 200, Accent);
            int scale = Slider(25, X + 278, 394, 246, L("大小", "Size"), fx.AuraScale, 50, 200, Accent);
            if (inten != fx.AuraIntensity || scale != fx.AuraScale)
            {
                fx.AuraIntensity = inten; fx.AuraScale = scale; Changed();
            }

            Fill(X + 14, 434, Width - 28, 1, Stroke);
            Text(X + 14, 446, 450, 32, L("动作联动  ·  奔跑收翼、二段跳展翼、蓄力与施法睁眼", "Action response  ·  Run, double jump, charge and cast"), 13, Muted);
            if (Toggle(X + Width - 56, 446, fx.AuraActionBoost))
            {
                fx.AuraActionBoost = !fx.AuraActionBoost; Changed();
            }
        }
    }
}
