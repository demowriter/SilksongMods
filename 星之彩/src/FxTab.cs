using System;
using UnityEngine;

namespace StarColor
{
    public sealed partial class Plugin
    {
        int fxSubTab, fxRing;
        Color[] splitPixels;

        Texture2D[] _patternIcons;
        Texture2D _splitPreviewTex;
        int _splitPreviewHash;

        static readonly string[] SplitModesZh = { "关闭", "线性", "波浪", "内外核", "条带", "四象限", "菱格", "锯齿", "墨渍" };
        static readonly string[] SplitModesEn = { "Off", "Linear", "Wave", "Radial", "Band", "Cross", "Diamond", "Zigzag", "Blotch" };

        static readonly string[] ComboTitlesZh = { "星渊", "日蚀圣裁", "霜雷天罚", "冥海挽歌", "绯樱神祭", "月魄蝶梦", "烬狱龙骨", "天衡圣轮", "幽冥魂幡", "虹羽天演", "拉莱耶之梦", "万门之钥", "千面神使", "森之黑山羊", "盲目痴愚" };
        static readonly string[] ComboTitlesEn = { "Astral", "Eclipse", "Tempest", "Undertow", "Rose Rite", "Luna", "Hellwyrm", "Chronos", "Wraith", "Prism", "R’lyeh", "The Key", "Masks", "Black Goat", "Nucleus" };
        static readonly string[] FormsZh = { "星渊", "日蚀", "霜雷", "冥海", "绯樱", "月魄", "龙骨", "天衡", "魂幡", "虹羽", "拉莱耶", "万门", "千面", "黑森", "混沌" };
        static readonly string[] FormsEn = { "Astral", "Solar", "Storm", "Tide", "Rose", "Luna", "Wyrm", "Chronos", "Wraith", "Plume", "R’lyeh", "Gate", "Masks", "Goat", "Nucleus" };
        static readonly int[] ComboAccents = { 0x7ce5e0, 0xffc36d, 0x80dfff, 0x70ebc8, 0xffa4c9, 0xb7afff, 0xff8650, 0xffda95, 0x78ffcb, 0xffb7ee, 0x62e9c9, 0xc19bff, 0xffbf6b, 0xbddc85, 0xff7a5a };
        static readonly string[] FxTabsZh = { "分块", "装扮", "细调", "阵纹", "行动", "全屏", "混搭", "觉醒", "神迹", "使魔" };
        static readonly string[] FxTabsEn = { "Split", "Outfit", "Details", "Sigils", "Actions", "Screen", "Mix", "Phases", "Omens", "Pets" };
        static readonly string[] AstralTitlesZh = { "六翼", "光环", "神眼", "拖尾", "外环", "内环", "脚环", "移动", "攻击", "全屏" };
        static readonly string[] AstralTitlesEn = { "Wings", "Halo", "Eye", "Trail", "Outer", "Inner", "Floor", "Move", "Hit", "Veil" };
        static readonly string[] ParticleTitlesZh = { "墨滴", "焰烬", "雷弧", "霜雪", "星瓣", "残影" };
        static readonly string[] ParticleTitlesEn = { "Drips", "Flame", "Bolts", "Frost", "Petals", "Echo" };
        static readonly int[] Ratios = { -26, -16, 0, 16, 26 };
        static readonly string[] RatioLabels = { "2:8", "3:7", "5:5", "7:3", "8:2" };

        void EnsureFxUiAssets()
        {
            if (_patternIcons != null) return;
            _patternIcons = new Texture2D[9];
            for (int m = 0; m < 9; m++)
                _patternIcons[m] = RenderPatternIconTex(m);

            splitPixels = new Color[96*96];
            _splitPreviewTex = new Texture2D(96, 96, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            _splitPreviewHash = int.MinValue;
        }

        void DisposeFxUi()
        {
            if (_patternIcons != null)
            {
                for (int i = 0; i < _patternIcons.Length; i++) if (_patternIcons[i]) Destroy(_patternIcons[i]);
                _patternIcons = null;
            }
            splitPixels = null;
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
            var px = splitPixels;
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

        void ApplyComboPreset(AstralForm form)
        {
            state.HideArt=false;
            AstralPresets.Equip(state, form);
            finishRow=-1;fxSubTab = 1;
            fxCue = 0;
            ResetEditor();
            Changed();
            Notify(L("已装配「" + ComboTitlesZh[(int)form] + "」 · 可在部件细调中分别换色",
                     ComboTitlesEn[(int)form] + " equipped. Edit pieces in Details."));
        }

        // The small preview atlases contain outfit and sigil tiles. Inset UVs by
        // half a texel so adjacent cells cannot bleed into a scaled-down button.
        bool ArtButton(Rect r, string name, int index, bool sigil, bool selected)
        {
            bool modern=index>=(sigil?4:5);
            bool myth=!sigil && index>=10;
            int cell=myth?index-10:sigil ? (modern?index+1:index+5) : (modern?index-5:index);
            int n=modern?4:3;
            bool hot=Hover(r);
            Color accent=sigil?Accent:RGB(ComboAccents[index]);
            Box(r.x,r.y,r.width,r.height,7,selected?Focused:hot?Panel:Night);
            if(Event.current.type==EventType.Repaint) {
                var art=AstralArt.Preview(modern,myth);
                var uv=new Rect((cell%n+.5f/112)/n, (n-1-cell/n+.5f/96)/n, (1-1f/112)/n, (1-1f/96)/n);
                float w=Mathf.Min(r.width-4,(r.height-4)*112/96);
                float h=w*96/112;
                var old=GUI.color;
                GUI.color=new Color(1,1,1,selected?.91f:hot?.79f:.57f);
                GUI.DrawTextureWithTexCoords(new Rect(r.center.x-w/2,r.center.y-h/2,w,h),art,uv);
                GUI.color=old;
            }
            Box(r.x,r.y,r.width,r.height,7,selected||hot?accent:Edge,selected?1.5f:1);
            if(string.IsNullOrEmpty(name))return false;
            float y=r.center.y-12;
            Box(r.x+2,y+1,r.width-4,23,5,new Color(.02f,.025f,.08f,.53f));
            Text(r.x+1,y+1,r.width,24,name,13,Color.black,true,true);
            Text(r.x,y,r.width,24,name,13,selected?accent:Color.white,true,true);
            if(!sigil) Strip(r.center.x-23,r.yMax-5,46,4,Palette.Presets[AstralPresets.Card(index)],0);
            return Click(r);
        }

        void DrawFxSidebar()
        {
            var fx=state.Fx;
            Text(14,62,79,30,L("一键装配","Outfits"),13,Ink,true,true);
            if(Button(95,62,75,30,L("试装","Try on"),false,true,13)){
                OpenStudio(new Look(state.Current,fx),false);return;
            }
            for(int i=0;i<4;i++)if(Button(14+i%2*80,99+i/2*32,76,28,(en?OutfitFamilyEn:OutfitFamily)[i],outfitFamily==i,true,13))outfitFamily=i;
            bool all=outfitFamily==3;
            int first=all?0:outfitFamily*5, count=all?15:5;
            if(all)outfitScroll=GUI.BeginScrollView(new Rect(12,168,160,275),outfitScroll,new Rect(0,0,139,8*79),false,true);
            int equipped=-1;
            for(int k=0;k<=count;k++){
                int i=first+k;
                var r=new Rect((all?0:14)+(all?70:81)*(k%2),(all?0:168)+(all?79:93)*(k/2),all?67:75,all?74:87);
                if(k<count){
                    if(ArtButton(r,(en?ComboTitlesEn:ComboTitlesZh)[i],i,false,fx.AuraMask!=0 && (int)fx.Form==i))equipped=i;
                }else if(Button((int)r.x,(int)r.y,(int)r.width,(int)r.height,L("使魔契约","Familiar"),fxSubTab==9,true,13)){
                    fxSubTab=9;finishRow=-1;fxCue=0;phasePreview=false;ResetEditor();
                }
            }
            if(all)GUI.EndScrollView();
            if(equipped>=0){ApplyComboPreset((AstralForm)equipped);return;}
            if(Button(14,454,75,40,L("重置特效","Reset FX"),false,true,13)){
                fx.Reset();fxCue=0;fxRing=0;finishRow=-1;ResetEditor();Changed();
                Notify(L("已重置分块和特效","Split and effects reset"));
            }
            if(Button(95,454,75,40,state.HideArt?L("恢复","Show"):L("临时隐藏","Hide"),state.HideArt,true,13)){
                state.HideArt=!state.HideArt;Apply();
            }
        }

        void DrawFxTab()
        {
            Fill(179,65,1,431,Stroke);
            DrawFxSidebar();
            var fx=state.Fx;
            var tabs=en?FxTabsEn:FxTabsZh;
            for(int i=0;i<tabs.Length;i++) {
                if(Choice(X,62,Width,tabs.Length,i,tabs[i],fxSubTab==i,true,true)) {
                    if(i!=2)fxCue=0;
                    if(i!=7)phasePreview=false;
                    fxSubTab=i;finishRow=-1; ResetEditor();
                }
            }
            if(finishRow>=0){DrawFinish(fx);return;}
            string tip;
            switch(fxSubTab) {
                case 0:
                    EnsureFxUiAssets();
                    DrawSplitSubTab(fx);
                    tip=fx.SplitApplyMoves && (state.Current[12]&2)==0
                        ? L("请先在配置开关中开启「同步招式」。","Enable Recolor attacks in Options to split attacks.")
                        : L("拖动色球旋转分块，锁屏后转身不交换左右。","Drag the orb to rotate. Lock holds the split when turning.");
                    break;
                case 1:
                    DrawAuraSubTab(fx);
                    tip=L("左侧装配整套，右侧切换形态保留配色、阵纹与粒子。","Equip an outfit on the left. Changing form on the right keeps colors, sigils and particles.");
                    break;
                case 2:
                    DrawPieceTab(fx);
                    tip=L("颜色和材质可分别跟随角色，收起时自动保存。","Colors and surfaces can follow the hero independently. Close to save.");
                    break;
                case 3:
                    DrawSigilTab(fx);
                    tip=fxRing==2?L("脚环随起跳隐去，落地时扩散。","The floor ring fades in the air and expands on landing."):
                        L("内环大小相对于外环，三个阵纹可独立开启和调色。","Inner size is relative to the outer ring. Each ring has its own switch and colors.");
                    break;
                case 4:
                    DrawActionTab(fx);
                    tip=L("移动按距离洒落粒子，普攻和丝技触发爆发，重击增强。","Movement emits by distance. Attacks and Silk Skills emit bursts. Heavy hits amplify them.");
                    break;
                case 6:
                    DrawMix(fx);
                    tip=L("独立部件优先于觉醒形态，随套装可恢复联动。","An independent piece overrides phases. Choose Follow to relink.");
                    break;
                case 7:
                    DrawPhases(fx);
                    tip=L("靠右的状态优先。预览不触发战斗事件。","Rightmost match wins. Preview does not trigger combat.");
                    if(fx.Form>=AstralForm.Rlyeh){
                        int trigger=fx.Design.V[AstralDesign.Phase+10*phase];
                        if(phase==0 && trigger==0)tip=L("脱战收翼，静止后沉睡。调高展开可保留更多翼幅。","Wings fold out of combat. Increase Span to keep them open while resting.");
                        if(trigger==3)tip=L("战斗中满丝或反击触发。选「满丝」可在脱战后维持。","Full silk or a counter in combat. Select Full silk to stay active at rest.");
                        if(trigger==4)tip=L("战斗中残血触发，脱战后收起。","Low health triggers this phase in combat. It ends when combat stops.");
                    }
                    break;
                case 9:
                    DrawPact();
                    tip=L("使魔契约只保存在本机，分享外观不会改变你的战斗设置。","Your familiar and combat settings stay on this device.");
                    break;
                case 8:
                    DrawOmens(fx);
                    tip=L("神迹可叠加。性能档保存在本机。","Omens stack. Quality stays on this device.");
                    break;
                default:
                    DrawScreenTab(fx);
                    tip=L("同一时间只显示一层，优先顺序为受伤、攻击、高速、常态。","One overlay at a time. Priority runs from damage to attack, speed and idle.");
                    break;
            }
            Footer(AuraEffects.AstralFailed ? L("装扮加载失败，可重置特效后重试。","Reset FX to retry loading attachments.") : tip);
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
                    if (newAng != fx.SplitAngle || fx.SplitMode == 0) {
                        if (fx.SplitMode == 0) fx.SplitMode = FxConfig.SplitLinear;
                        fx.SplitAngle = newAng; Changed();
                    }
                }
            }
            Text(X, 212, 126, 22, fx.SplitMode == 0 ? L("点击形态开启", "Pick a pattern") : $"{fx.SplitAngle}°  ·  {L("拖动旋转", "Drag")}", 13, Muted, true);

            // Keep all nine patterns visible alongside the orb.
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
                Text(tx, ty + 40, tw, 22, (en ? SplitModesEn : SplitModesZh)[m], 13, sel ? Lilac : Ink, true, sel);
                if (Click(r)) { fx.SplitMode = m; Changed(); }
            }

            // ── Direction + Non-equal Ratio Quick Bar ──
            if (Button(X, 250, 56, 26, L("左右", "L/R"), fx.SplitMode != 0 && fx.SplitAngle == 0, true, 13))
            { if (fx.SplitMode == 0) fx.SplitMode = FxConfig.SplitLinear; fx.SplitAngle = 0; Changed(); }
            if (Button(X + 61, 250, 56, 26, L("上下", "U/D"), fx.SplitMode != 0 && fx.SplitAngle == 90, true, 13))
            { if (fx.SplitMode == 0) fx.SplitMode = FxConfig.SplitLinear; fx.SplitAngle = 90; Changed(); }
            if (Button(X + 122, 250, 56, 26, L("斜切", "45°"), fx.SplitMode != 0 && fx.SplitAngle == 45, true, 13))
            { if (fx.SplitMode == 0) fx.SplitMode = FxConfig.SplitLinear; fx.SplitAngle = 45; Changed(); }

            for (int i = 0; i < Ratios.Length; i++)
            {
                if (Button(X + 188 + i * 48, 250, 44, 26, RatioLabels[i], fx.SplitOffset == Ratios[i], true, 13))
                {
                    if (fx.SplitMode == 0) fx.SplitMode = FxConfig.SplitLinear;
                    fx.SplitOffset = Ratios[i]; Changed();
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
            Text(X, 348, 260, 22, L("副区色板（区 A 使用主色板）", "Zone B palette"), 13, Ink, false, true);
            Text(X + 360, 348, 126, 22, L("招式同步分块", "Split attacks"), 13, Muted, false);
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
                Text(cx, 410, cw, 22, (en ? FxConfig.ZoneBNamesEn : FxConfig.ZoneBNamesZh)[k], 13, sel ? Accent : Ink, true, sel);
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
            var forms=en?FormsEn:FormsZh;
            var emitters=en?ParticleTitlesEn:ParticleTitlesZh;
            for(int row=0;row<6;row++) {
                int y=105+row*43;
                string label=row==0?L("星渊","Astral"):row==1?L("万象","Celestial"):row==2?L("旧神","Myth"):
                    row==3?L("部件","Pieces"):row==4?L("扩展","Extras"):L("粒子","Particles");
                Text(X,y,68,35,label,13,Muted);
                int cols=row==5?6:5;
                for(int col=0;col<cols;col++) {
                    int i=(row<3?row:row-3)*5+col;
                    int bit=row<3?0:row==5?1<<col:FxConfig.Pieces[i];
                    bool on=row<3?(int)fx.Form==i:(fx.AuraMask&bit)!=0;
                    string title=row<3?forms[i]:row==5?emitters[col]:PieceName(i);
                    float step=(Width-62f)/cols;
                    if(!Button(X+68+col*step,y,step-6,35,title,on,true,13))continue;
                    if(row<3) { fx.Form=(AstralForm)i; Changed(); }
                    else {
                        if(row!=5)fxPiece=i;
                        TogglePiece(fx,bit);
                    }
                }
            }
            Box(X,369,Width,125,9,Slate);
            int intensity=Slider(24,X+14,386,246,L("强度","Rate"),fx.AuraIntensity,20,200,Accent);
            int scale=Slider(25,X+278,386,246,L("大小","Size"),fx.AuraScale,50,200,Accent);
            if(intensity!=fx.AuraIntensity || scale!=fx.AuraScale) {
                fx.AuraIntensity=intensity; fx.AuraScale=scale; Changed();
            }
            Fill(X+14,427,Width-28,1,Stroke);
            Text(X+14,442,450,32,L("动作联动  ·  奔跑收翼、二段跳展翼、蓄力睁眼、重击爆发",
                 "Motion response  ·  Run, double jump, charge and heavy attacks"),13,Muted);
            if(Toggle(Right-56,442,fx.AuraActionBoost)) {
                fx.AuraActionBoost=!fx.AuraActionBoost; Changed();
            }
        }
    }
}
