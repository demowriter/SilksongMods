using System;
using UnityEngine;

namespace StarColor
{
    public sealed partial class Plugin
    {
        int fit,phase;
        bool phasePreview;
        static readonly string[] Fittings={"左翼","右翼","冠环","神眼"},FittingsEn={"Left","Right","Crown","Eye"};
        static readonly string[] Levels={"沉寂","注视","共鸣","显圣","震怒","神罚"},LevelsEn={"Rest","Gaze","Resonate","Manifest","Wrath","Judgment"};
        static readonly string[] Triggers={"待机","战斗","三连击","满丝或反击","残血","首领击破","蓄满","弹反","重击","缚丝","闪避","击杀","满丝","命中","二段跳","落地"};
        static readonly string[] TriggersEn={"Idle","Combat","3 hits","Surge","Critical","Boss kill","Charged","Parry","Heavy","Bind","Evade","Kill","Full silk","Hit","Double jump","Landing"};
        static readonly string[] Signs={"虚空凝视","星辰轨道","万剑朝圣","神圣羽落","深渊触须","时钟领域","镜界倒影","灵魂伴星","空间裂隙","神谕文字"};
        static readonly string[] SignsEn={"Void gaze","Orbit","Blades","Feathers","Tendrils","Clock","Mirror","Companion","Rift","Oracle"};
        static readonly string[] Tiers={"自适应","极致","标准","轻量","自定义"},TiersEn={"Adaptive","Ultra","Standard","Light","Custom"};
        void SetDesign(FxConfig fx,int index,int value){
            if(fx.Design.V[index]==value)return;
            fx.Design.V[index]=value;state.Enabled=true;Changed();
        }
        void SwitchDesign(FxConfig fx,int x,int y,int width,int flag,string label){
            bool on=fx.Design.Has(flag);
            Text(x,y,width-43,32,label,13,on?Ink:Muted);
            if(Toggle(x+width-42,y,on))SetDesign(fx,AstralDesign.Flags,fx.Design.V[AstralDesign.Flags]^flag);
        }
        void Bar(FxConfig fx,int index,int x,int y,int w,string key,int low,int high){
            SetDesign(fx,index,Slider(index+100,x,y,w,key,fx.Design.V[index],low,high,Accent));
        }
        void CycleDesign(FxConfig fx,int index,int x,int y,int w,string title,string[] choices,bool condition=false){
            int n=fx.Design.V[index];
            string text=n<0?(condition?L("关闭","Off"):L("继承","Follow")):choices[n];
            Box(x,y,w,33,6,Panel);
            Text(x+8,y,w-16,33,title+"  ·  "+text,13,Ink,true);
            if(Button(x,y,27,33,"‹",false,true,14))SetDesign(fx,index,n==-1?choices.Length-1:n-1);
            if(Button(x+w-27,y,27,33,"›",false,true,14))SetDesign(fx,index,n+1==choices.Length?-1:n+1);
        }
        void DrawMix(FxConfig fx){
            var names=en?FittingsEn:Fittings;
            for(int j=0;j<4;j++)if(Choice(X,105,Width,4,j,names[j],j==fit))fit=j;
            int at=AstralDesign.Fit+7*fit,bit=FxConfig.Pieces[Math.Max(0,fit-1)];
            if(Button(X,144,131,31,L("随套装","Follow"),fx.Design.V[at]==-1)){
                fx.AuraMask|=bit;fx.Design.V[at]=-1;state.Enabled=true;Changed();
            }
            if(Button(X+138,144,119,31,L("隐藏","Hide"),fx.Design.V[at]==-2))SetDesign(fx,at,-2);
            if(Button(X+264,144,133,31,L("独立材质","Finish"))){
                if(fit<2)finishRow=AstralDesign.WingPaint+7*fit;
                else EditPiece(fit-1);
            }
            if(Button(X+404,144,134,31,L("复原部件","Reset piece"))){
                Array.Copy(new AstralDesign().V,at,fx.Design.V,at,7);
                if(fit<2){fx.Design.V[129+fit]=100;fx.Design.V[195+fit]=-1;ClearFinish(fx,AstralDesign.WingPaint+fit*7);}
                fx.Design.V[AstralDesign.Response+fit]=100;Changed();
            }
            for(int i=0;i<15;i++){
                if(ArtButton(new Rect(X+i%5*108,184+i/5*51,104,47),(en?FormsEn:FormsZh)[i],i,false,fx.Design.V[at]==i)){
                    fx.AuraMask|=bit;fx.Design.V[at]=i;state.Enabled=true;Changed();
                }
            }
            Bar(fx,at+1,X,344,258,L("横移","X"),-150,150); Bar(fx,at+2,X+280,344,258,L("纵移","Y"),-150,150);
            Bar(fx,at+3,X,380,258,L("尺寸","Size"),25,175); Bar(fx,at+4,X+280,380,258,L("转角","Tilt"),-180,180);
            Bar(fx,at+6,X,416,258,L("惯性","Lag"),0,100);
            if(fit<2){
                Bar(fx,129+fit,X+280,416,258,L("展开","Span"),0,200);
                CycleDesign(fx,195+fit,X,456,258,L("翼色","Wing"),en?FxConfig.ZoneBNamesEn:FxConfig.ZoneBNamesZh);
            }else Text(X,456,258,30,L("层次","Layer"),13,Muted);
            for(int i=0;i<3;i++)if(Choice(X+280,456,258,3,i,i==0?L("后景","Back"):i==1?L("默认","Default"):L("前景","Front"),fx.Design.V[at+5]==i-1))SetDesign(fx,at+5,i-1);
        }
        void DrawPhases(FxConfig fx){
            SwitchDesign(fx,X,104,126,1,L("神性觉醒","Awaken"));
            SwitchDesign(fx,X+136,104,126,2,L("命中联动","Hit FX"));
            SwitchDesign(fx,X+272,104,126,32,L("降临虚影","Avatar"));
            if(Button(X+409,104,129,31,phasePreview?L("退出预览","Exit preview"):L("预览此态","Preview"),phasePreview))phasePreview=!phasePreview;
            var names=en?LevelsEn:Levels;
            for(int i=0;i<6;i++)if(Choice(X,150,Width,6,i,names[i],phase==i))phase=i;
            int at=AstralDesign.Phase+10*phase;
            CycleDesign(fx,at,X,194,275,L("条件","When"),en?TriggersEn:Triggers,true);
            if(Button(X+284,194,121,33,L("独立材质","Finish")))finishRow=AstralDesign.StagePaint+7*phase;
            if(Button(X+412,194,126,33,L("重置本态","Reset phase"))){
                Array.Copy(AstralDesign.Defaults[phase],0,fx.Design.V,at,10);ClearFinish(fx,AstralDesign.StagePaint+7*phase);Changed();
            }
            CycleDesign(fx,at+1,X,239,264,L("形态","Form"),en?FormsEn:FormsZh);
            CycleDesign(fx,at+2,X+274,239,264,L("色调","Tone"),en?FxConfig.ZoneBNamesEn:FxConfig.ZoneBNamesZh);
            CycleDesign(fx,at+9,X,283,264,L("阵纹","Sigil"),en?SigilNamesEn:SigilNames);
            CycleDesign(fx,at+7,X+274,283,264,L("全屏","Screen"),en?VeilsEn:VeilsZh);
            Box(X,331,Width,162,9,Slate);
            Bar(fx,at+3,X+12,350,246,L("展开","Span"),0,160);Bar(fx,at+4,X+278,350,246,L("睁眼","Eye"),-1,100);
            Bar(fx,at+5,X+12,395,246,L("环速","Spin"),-300,300);Bar(fx,at+6,X+278,395,246,L("粒子","Dust"),0,200);
            Bar(fx,at+8,X+12,441,333,L("过渡","Fade"),40,1500);
            Text(X+365,440,161,26,L("毫秒  ·  负环速反转","ms  ·  − reverses spin"),13,Muted,true);
        }
        void DrawOmens(FxConfig fx){
            var signs=en?SignsEn:Signs;
            for(int n=0;n<10;n++){
                int x=X+n%5*108,y=108+n/5*76;
                var r=new Rect(x,y,103,70);int bit=1<<n;
                bool on=(fx.Design.V[132]&bit)!=0;
                Box(x,y,103,70,8,on?Focused:Hover(r)?Panel:Slate);
                if(Event.current.type==EventType.Repaint){
                    int cell=n==9?5:n;
                    var paper=n==9?AstralArt.Titans:AstralArt.Omens;
                    GUI.DrawTextureWithTexCoords(new Rect(x+30,y+2,43,43),paper,new Rect((cell%3+.008f)/3,(2-cell/3+.008f)/3,.328f,.328f));
                }
                Text(x,y+44,103,23,signs[n],13,on?Accent:Muted,true,true);
                if(on)Box(x,y,103,70,8,Accent,1);
                if(Click(r))SetDesign(fx,132,fx.Design.V[132]^bit);
            }
            Bar(fx,133,X,269,257,L("神迹","FX"),0,200);Bar(fx,134,X+280,269,258,L("亮度","Light"),0,100);
            Box(X,305,Width,58,8,Slate);
            SwitchDesign(fx,X+12,318,153,4,L("战斗淡化","In combat"));
            SwitchDesign(fx,X+191,318,153,8,L("主角保护","Hero clarity"));
            SwitchDesign(fx,X+369,318,155,16,L("危险保护","Danger fade"));
            var names=en?TiersEn:Tiers;
            Text(X,379,65,30,L("性能","Quality"),13,Muted);
            for(int n=0;n<5;n++)if(Choice(X+68,379,Width-68,5,n,names[n],state.Quality==n)){
                state.Quality=fx.Design.Quality=n;dirty=true;Apply();
            }
            if(state.Quality==4){
                int b=Slider(603,X,426,Width,L("预算","Cap"),state.Budget,15,100,Accent);
                if(b!=state.Budget){state.Budget=b;dirty=true;Apply();}
            }else Text(X,424,Width,31,L("镜界倒影只在地面出现，空间裂隙随冲刺产生。","Mirror appears on the ground. Rift opens during a dash."),13,Muted);
            Text(X,459,Width,31,L("危险保护会在附近敌人和弹幕周围淡化特效。","Danger fade protects nearby enemies and projectiles from occlusion."),13,Muted);
        }
    }
}
