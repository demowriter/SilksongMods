using UnityEngine;

namespace StarColor
{
    public sealed partial class Plugin
    {
        int fxPiece, fxStop=1, fxCue;
        bool EditingPiece => tab==4 && fxSubTab==2;
        // Zero is live play. Idle preview is distinct from a paused attack.
        internal static int PreviewCue => openEditor && openEditor.EditingPiece ? (openEditor.fxCue==0 ? -1 : openEditor.fxCue) : 0;
        string PieceName(int i) => (en?AstralTitlesEn:AstralTitlesZh)[i];
        static readonly string[] SigilNames = { "星轨仪", "蚀日冕", "蔷薇窗", "虚空荆棘" };
        static readonly string[] SigilNamesEn = { "Orrery", "Eclipse", "Rose window", "Void thorns" };
        static readonly string[] SigilHints = { "逆转星轨", "日芒轮转", "晶瓣轻摆", "荆棘回旋" };
        static readonly string[] SigilHintsEn = { "Counter-orbit", "Solar rays", "Swaying glass", "Spiral" };

        void EditPiece(int index)
        {
            fxPiece=index;
            fxSubTab=2;
            GUI.FocusControl(null);
            ResetEditor();
        }

        void TogglePiece(FxConfig fx, int bit)
        {
            fx.AuraMask^=bit;
            if ((fx.AuraMask & bit)!=0) state.Enabled=true;
            Changed();
        }

        void DrawPieceTab(FxConfig fx)
        {
            for(int i=0;i<FxConfig.Pieces.Length;i++)
                if(Choice(X,98,Width,5,i,PieceName(i),fxPiece==i))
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
                paint.Reset(); ResetEditor(); Changed();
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
            Text(X+186,367,63,30,L("预览","Preview"),12,Muted,true);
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
            if(Button(X,468,262,27,L("流速跟随角色","Use hero rate"),paint.Speed<0,true,12)) {
                paint.Speed=-1; Changed();
            }
            if(Button(X+276,468,262,27,L("辉光跟随角色","Use hero glow"),paint.Glow<0,true,12)) {
                paint.Glow=-1; Changed();
            }
        }

        void DrawSigilTab(FxConfig fx)
        {
            bool on=(fx.AuraMask&FxConfig.AuraSigil)!=0;
            if(Toggle(X,100,on,L("显示","Show"))) TogglePiece(fx,FxConfig.AuraSigil);
            Text(X+105,100,252,32,L("阵纹  ·  ","Sigil  ·  ")+(en?SigilNamesEn:SigilNames)[fx.Sigil],14,Ink,false,true);
            if(Button(Right-148,101,148,30,L("阵纹配色与特效","Edit sigil colors"),false,true,13)) {
                EditPiece(FxConfig.SigilRow-1);
                return;
            }
            for(int i=0;i<4;i++) {
                float x=X+274*(i%2), y=140+127*(i/2);
                var r=new Rect(x,y,264,119);
                bool chosen=on && fx.Sigil==i;
                Box(x,y,264,119,9,chosen?Focused:Hover(r)?Stroke:Slate);
                if(chosen) Box(x,y,264,119,9,Accent,1.4f);
                Box(x+7,y+7,105,105,8,Night);
                if(Event.current.type==EventType.Repaint)
                    GUI.DrawTextureWithTexCoords(new Rect(x+10,y+10,99,99),AstralArt.Preview(FxConfig.AuraSigil),
                        new Rect((i%2)*.5f+.002f,(1-i/2)*.5f+.002f,.496f,.496f));
                Text(x+125,y+27,132,28,(en?SigilNamesEn:SigilNames)[i],15,chosen?Accent:Ink,false,true);
                Text(x+125,y+60,132,22,(en?SigilHintsEn:SigilHints)[i],13,Muted);
                if(Click(r)) {
                    fx.Sigil=i;
                    fx.AuraMask|=FxConfig.AuraSigil;
                    state.Enabled=true;
                    Changed();
                }
            }
            Box(X,402,Width,92,9,Slate);
            int size=Slider(34,X+12,411,512,L("大小","Size"),fx.SigilSize,65,155,Accent);
            int opacity=Slider(35,X+12,456,512,L("浓度","Tint"),fx.SigilOpacity,10,100,Lilac);
            if(size!=fx.SigilSize || opacity!=fx.SigilOpacity) {
                fx.SigilSize=size; fx.SigilOpacity=opacity;
                Changed();
            }
        }
    }
}
