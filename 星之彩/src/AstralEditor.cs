using UnityEngine;

namespace StarColor
{
    public sealed partial class Plugin
    {
        int fxPiece, fxStop=1, fxCue;
        bool EditingPiece => tab==4 && fxSubTab==2;
        // Zero is live play. Idle preview is distinct from a paused attack.
        internal static int PreviewCue => openEditor && openEditor.tab==4 && openEditor.fxSubTab==7 && openEditor.phasePreview ? openEditor.phase+3 :
            openEditor && openEditor.EditingPiece ? (openEditor.fxCue==0 ? -1 : openEditor.fxCue) : 0;
        string PieceName(int i) => (en?AstralTitlesEn:AstralTitlesZh)[i];
        static readonly string[] SigilNames = { "星轨仪", "蚀日冕", "蔷薇窗", "虚空荆棘", "月蝶", "龙角", "天衡", "魂灯", "孔雀", "冰晶", "碎星", "莲华", "衔尾蛇" };
        static readonly string[] SigilNamesEn = { "Orrery", "Eclipse", "Rose window", "Void thorns", "Moon moth", "Horns", "Scales", "Lantern", "Peacock", "Crystal", "Starfall", "Lotus", "Ouroboros" };
        static readonly string[] EmissionsZh = { "星晶", "花羽", "焰烬", "雷光", "水滴" };
        static readonly string[] EmissionsEn = { "Crystals", "Petals", "Embers", "Lightning", "Drops" };
        static readonly string[] ScenesZh = { "常态", "攻击", "受伤", "高速" };
        static readonly string[] ScenesEn = { "Idle", "Attack", "Damage", "Speed" };
        static readonly string[] VeilsZh = { "关闭", "呼吸", "液态", "波动", "碎镜", "疾流" };
        static readonly string[] VeilsEn = { "Off", "Breathe", "Liquid", "Waves", "Shatter", "Rush" };

        void EditPiece(int index)
        {
            fxPiece=index;
            fxCue=0;
            fxSubTab=2;
            GUI.FocusControl(null);
            ResetEditor();
        }

        void TogglePiece(FxConfig fx, int bit)
        {
            fx.AuraMask^=bit;
            if ((fx.AuraMask & bit)!=0) {
                state.Enabled=true;
                if (bit==FxConfig.AuraScreen && !fx.ScreenEnabled) {
                    fx.IdleScreen=1; fx.StrikeScreen=3; fx.HurtScreen=4; fx.FastScreen=5;
                }
            }
            Changed();
        }

        void DrawPieceTab(FxConfig fx)
        {
            for(int i=0;i<FxConfig.Pieces.Length;i++)
                if(Choice(X,98,Width,FxConfig.Pieces.Length,i,PieceName(i),fxPiece==i))
                    EditPiece(i);

            int bit=FxConfig.Pieces[fxPiece];
            var paint=fx.Paint[fxPiece];
            bool linked=paint.Colors==null;
            if(Toggle(X,131,(fx.AuraMask&bit)!=0,L("显示","Show"))) TogglePiece(fx,bit);
            if(Choice(X+96,132,268,2,0,L("跟随角色配色","Hero colors"),linked,true,true) && !linked) {
                paint.Colors=null;
                ResetEditor(); Changed();
            }
            if(Choice(X+96,132,268,2,1,L("独立配色","Custom colors"),!linked,true,true) && linked) {
                paint.CopyColors(state.Current,Palette.ReadAt(state.Current,Palette.Hero));
                ResetEditor(); Changed();
            }
            if(Button(Right-158,132,158,30,L("还原此部件","Reset this piece"),false,true,13)) {
                paint.Reset();if(fxPiece>0)fx.Design.V[AstralDesign.Response+fxPiece+1]=100; ResetEditor(); Changed();
            }

            for(int i=0;i<4;i++) {
                var r=new Rect(X+136*i,167,130,28);
                bool chosen=i==fxStop;
                Box(r.x,r.y,r.width,r.height,6,chosen?Focused:Hover(r)?Stroke:Slate);
                if(chosen)Box(r.x,r.y,r.width,r.height,6,Lilac,1);
                Box(r.x+5,r.y+5,57,18,4,RGB(paint.Color(i,state.Current)));
                Text(r.x+63,r.y,64,28,(en?EnglishStops:Labels)[i+1],13,chosen?Ink:Muted,true);
                if(Click(r)) {
                    fxStop=i;
                    GUI.FocusControl(null);
                    ResetEditor();
                }
            }
            DrawPicker();

            int hover=-1;
            for(int i=0;i<Palette.Presets.Length;i++) {
                var r=new Rect(X+i*45,336,42,28);
                bool hot=Hover(r);
                if(hot) hover=i;
                Box(r.x,r.y,42,28,5,hot?Focused:Panel);
                for(int j=0;j<4;j++) Fill(r.x+3+9*j,r.y+4,9,20,RGB(Palette.Presets[i][j+1]));
                if(hot)Box(r.x,r.y,42,28,5,Accent,1);
                if(Click(r)) {
                    paint.CopyColors(Palette.Presets[i],0);
                    ResetEditor(); Changed();
                }
            }

            int src=Palette.ReadAt(state.Current,Palette.Hero);
            int style=paint.Style<0 ? Palette.Primary(state.Current[src+5]) : paint.Style;
            string title=hover>=0 ? L("取色  ·  ","Colors  ·  ")+NameAt(hover) : L("动态材质  ·  ","Surface  ·  ")+TextureName(style);
            Text(X,367,186,30,title,13,hover>=0?Accent:Ink,false,true);
            Text(X+186,367,63,30,L("预览","Preview"),13,Muted,true);
            for(int i=0;i<3;i++) {
                string pose=i==0 ? L("常态","Idle") : i==1 ? L("蓄力","Charge") : L("重击","Impact");
                if(Choice(X+250,367,Width-250,3,i,pose,fxCue==i,true,true)) fxCue=i;
            }
            for(int i=-1;i<8;i++) {
                if(Choice(X,402,Width,9,i+1,i<0?L("跟随","Auto"):TextureName(i),paint.Style==i)) {
                    paint.Style=i; Changed();
                }
            }
            int speed=paint.Speed<0 ? state.Current[src+6] : paint.Speed;
            int glow=paint.Glow<0 ? state.Current[src+7] : paint.Glow;
            int nextSpeed=Slider(32,X,436,262,L("流速","Rate"),speed,20,200,Accent);
            int nextGlow=Slider(33,X+276,436,262,L("辉光","Glow"),glow,0,200,Lilac);
            if(nextSpeed!=speed || nextGlow!=glow) {
                if(nextSpeed!=speed)paint.Speed=nextSpeed;
                if(nextGlow!=glow)paint.Glow=nextGlow;
                Changed();
            }
            if(Button(X,468,127,27,L("流速跟随","Auto rate"),paint.Speed<0,true,13)){paint.Speed=-1;Changed();}
            if(Button(X+135,468,127,27,L("辉光跟随","Auto glow"),paint.Glow<0,true,13)){paint.Glow=-1;Changed();}
            if(fxPiece>0)Bar(fx,AstralDesign.Response+fxPiece+1,X+276,470,262,L("响应","Gain"),0,200);
            else if(Button(X+276,468,262,27,L("分开调整左右翼","Tune each wing"),false,true,13)){fxSubTab=6;fit=0;finishRow=-1;}
        }

        void DrawSigilTab(FxConfig fx)
        {
            for(int i=0;i<3;i++) {
                if(Choice(X,104,286,3,i,PieceName(FxConfig.SigilRow-1+i),fxRing==i))fxRing=i;
            }
            int slot=FxConfig.SigilRow-1+fxRing,bit=FxConfig.Pieces[slot];
            bool on=(fx.AuraMask&bit)!=0;
            if(Toggle(X+300,103,on,L("显示","Show"))) TogglePiece(fx,bit);
            if(Button(Right-142,104,142,30,L("配色与材质","Colors & surface"),false,true,13)) {
                EditPiece(slot); return;
            }
            int active=fxRing==0?fx.Sigil:fxRing==1?fx.Inner:fx.Ground;
            for(int i=0;i<SigilNames.Length;i++) {
                int row=i<4?0:i<9?1:2, col=row==0?i:row==1?i-4:i-9;
                float step=(Width+6f)/(row==1?5:4);
                var r=new Rect(X+col*step,147+row*93,step-6,86);
                if(!ArtButton(r,(en?SigilNamesEn:SigilNames)[i],i,true,on && active==i))continue;
                if(fxRing==0)fx.Sigil=i;
                else if(fxRing==1)fx.Inner=i;
                else fx.Ground=i;
                fx.AuraMask|=bit; state.Enabled=true; Changed();
            }
            Box(X,433,Width,61,9,Slate);
            int radius=fxRing==0?fx.SigilSize:fxRing==1?fx.InnerSize:fx.GroundSize;
            int opacity=fxRing==0?fx.SigilOpacity:fxRing==1?fx.InnerOpacity:fx.GroundOpacity;
            int size=Slider(34,X+14,451,246,fxRing==1?L("比例","Ratio"):L("大小","Size"),radius,
                fxRing==0?65:fxRing==1?30:50,fxRing==0?155:fxRing==1?90:180,Accent);
            int tint=Slider(35,X+278,451,246,L("浓度","Tint"),opacity,10,100,Lilac);
            if(size==radius && tint==opacity)return;
            if(fxRing==0) { fx.SigilSize=size; fx.SigilOpacity=tint; }
            else if(fxRing==1) { fx.InnerSize=size; fx.InnerOpacity=tint; }
            else { fx.GroundSize=size; fx.GroundOpacity=tint; }
            Changed();
        }

        void EffectHeader(FxConfig fx,int y,int slot,string title)
        {
            int bit=FxConfig.Pieces[slot];
            bool on=(fx.AuraMask&bit)!=0;
            if(Toggle(X+14,y,on))TogglePiece(fx,bit);
            Text(X+65,y,282,32,title,13,on?Ink:Muted,false,true);
            if(Button(Right-163,y+1,149,30,L("配色与材质","Colors & surface"),false,true,13))EditPiece(slot);
        }

        void DrawActionTab(FxConfig fx)
        {
            var names=en?EmissionsEn:EmissionsZh;
            for(int row=0;row<2;row++) {
                int slot=FxConfig.StepsRow-1+row,bit=FxConfig.Pieces[slot],y=108+row*134;
                Box(X,y,Width,120,9,Slate);
                EffectHeader(fx,y+12,slot,row==0?L("移动粒子","Movement particles"):L("攻击粒子","Attack particles"));
                int active=row==0?fx.Steps:fx.Strike;
                for(int i=0;i<names.Length;i++) {
                    if(!Choice(X+14,y+68,Width-28,names.Length,i,names[i],(fx.AuraMask&bit)!=0 && active==i,true,true))continue;
                    if(row==0)fx.Steps=i;
                    else fx.Strike=i;
                    fx.AuraMask|=bit; state.Enabled=true; Changed();
                }
            }
            Box(X,376,Width,118,9,Slate);
            EffectHeader(fx,388,FxConfig.GroundRow-1,L("脚底光环","Floor ring"));
            Text(X+14,440,330,32,L("当前阵纹  ·  ","Current sigil  ·  ")+(en?SigilNamesEn:SigilNames)[fx.Ground],13,Muted);
            if(Button(Right-163,441,149,30,L("选择脚环","Pick floor ring"),false,true,13)) {
                fxRing=2; fxSubTab=3; ResetEditor();
            }
        }

        void DrawScreenTab(FxConfig fx)
        {
            Box(X,108,Width,60,9,Slate);
            EffectHeader(fx,122,FxConfig.ScreenRow-1,L("全屏特效","Screen effects"));
            var scenes=en?ScenesEn:ScenesZh;
            var names=en?VeilsEn:VeilsZh;
            for(int scene=0;scene<scenes.Length;scene++) {
                int y=187+scene*61;
                int selected=scene==0?fx.IdleScreen:scene==1?fx.StrikeScreen:scene==2?fx.HurtScreen:fx.FastScreen;
                Text(X+5,y,64,30,scenes[scene],13,fx.ScreenEnabled?Ink:Muted);
                for(int i=0;i<names.Length;i++) {
                    if(!Choice(X+70,y,Width-70,names.Length,i,names[i],selected==i,true,fx.ScreenEnabled))continue;
                    if(scene==0)fx.IdleScreen=i;
                    else if(scene==1)fx.StrikeScreen=i;
                    else if(scene==2)fx.HurtScreen=i;
                    else fx.FastScreen=i;
                    if(i!=0) { fx.AuraMask|=FxConfig.AuraScreen; state.Enabled=true; }
                    else if(!fx.ScreenEnabled) fx.AuraMask&=~FxConfig.AuraScreen;
                    Changed();
                }
            }
            Box(X,432,Width,62,9,Slate);
            int opacity=Slider(36,X+14,451,Width-28,L("浓度","Tint"),fx.ScreenOpacity,5,100,Accent);
            if(opacity!=fx.ScreenOpacity) { fx.ScreenOpacity=opacity; Changed(); }
        }
    }
}
