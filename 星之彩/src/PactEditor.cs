using System;
using UnityEngine;

namespace StarColor
{
    public sealed partial class Plugin
    {
        int pactTab,outfitFamily,finishRow=-1,finishStop=1;
        Vector2 outfitScroll;
        static readonly string[] OutfitFamily={"星渊","万象","旧神","全部"},OutfitFamilyEn={"Astral","Myriad","Old Gods","All"};
        static readonly string[] PactPages={"契约","外观","行为","联动"},PactPagesEn={"Pact","Look","Behavior","Synergy"};
        static readonly string[] Positions={"自由","左侧","右侧","上方"},PositionsEn={"Roam","Left","Right","Above"};
        static readonly string[] Familiars={"潮瞳","星钥","无相","棘灵","噬星"},FamiliarsEn={"Tide Eye","Star Key","Faceless","Briar","Star Eater"};
        static readonly string[] Spells={"触须横扫，潮浪追击","开启星门，双枪连射","三枚面刃交错追击","荆棘破土，绽开血花","蓄力后引爆范围星核"};
        static readonly string[] SpellsEn={"Tentacle sweep and tidal wave","Two spears from a star gate","Three pursuing mask blades","Thorn eruption and blood bloom","Charged area detonation"};
        void LocalChange(){dirty=true;Apply();}
        void SetPact(int key,int value){
            var v=state.Pact.V;
            if(v[key]!=value){v[key]=value;LocalChange();}
        }
        void ChoosePartner(int index){
            state.Familiar=index;
            if(index>0){state.Enabled=true;state.HideArt=false;}
            LocalChange();
        }
        void PactFlag(int x,int y,int width,int flag,string name){
            bool on=state.Pact.Has(flag);
            Box(x,y,width,44,7,Slate);
            Text(x+12,y+5,width-67,34,name,13,on?Ink:Muted);
            if(Toggle(x+width-51,y+6,on))SetPact(0,state.Pact.V[0]^flag);
        }
        void PactBar(int key,int x,int y,int w,string title){
            SetPact(key,Slider(710+key,x,y,w,title,state.Pact.V[key],PactOptions.Low[key],PactOptions.High[key],Accent));
        }
        void DrawPact(){
            var v=state.Pact.V;
            var names=en?FamiliarsEn:Familiars;
            for(int i=0;i<4;i++)if(Choice(X,104,Width,4,i,(en?PactPagesEn:PactPages)[i],pactTab==i))pactTab=i;
            if(pactTab==0){
                int mode=state.Familiar;
                if(Choice(X,145,260,2,0,L("关闭","Off"),mode==0))ChoosePartner(0);
                if(Choice(X,145,260,2,1,L("跟随旧神","Match form"),mode==1))ChoosePartner(1);
                bool passive=state.Pact.Has(PactOptions.Passive);
                if(Choice(X+272,145,266,2,0,L("仅展示","Display only"),passive))SetPact(0,v[0]|1);
                if(Choice(X+272,145,266,2,1,L("自动战斗","Auto attack"),!passive,!multiplayer))SetPact(0,v[0]&~1);
                for(int i=0;i<5;i++){
                    int y=184+i*53;
                    bool active=mode==i+2 || mode==1 && (int)state.Fx.Form==10+i;
                    var rect=new Rect(X,y,Width,48);
                    Box(X,y,Width,48,8,active?Focused:Hover(rect)?Panel:Slate);
                    if(Event.current.type==EventType.Repaint){
                        var page=AstralArt.Portraits;float w=(float)page.height/5/page.width;
                        GUI.DrawTextureWithTexCoords(new Rect(X+7,y+1,46,46),page,new Rect(.25f-w/2,.8f-.2f*i,w,.2f));
                    }
                    Text(X+63,y,193,48,(en?FormsEn:FormsZh)[10+i]+"  ·  "+names[i],14,active?Accent:Ink,false,true);
                    Text(X+260,y,267,48,(en?SpellsEn:Spells)[i],13,Muted);
                    if(active)Box(X,y,Width,48,8,Accent,1);
                    if(Click(rect))ChoosePartner(i+2);
                }
                Text(X,455,Width,40,multiplayer?L("检测到 SSMP，使魔仅展示。","SSMP detected. Familiars stay cosmetic."):
                    mode==1 && (int)state.Fx.Form<10?L("等待旧神形态，也可点击上方单独召唤。","Choose an Old God form or select a familiar above."):
                    L("试装、打开编辑器或临时隐藏装扮时，使魔暂停攻击。","Combat pauses in this editor and while effects are hidden."),13,Muted,true);
                return;
            }
            if(Button(X+393,146,145,30,L("复原本页","Reset page"),false,true,13)){
                if(pactTab==3)v[0]=(v[0]&1)|PactOptions.Default[0];
                else for(int k=1;k<v.Length;k++)if((k<=2 || k>=7)==(pactTab==1))v[k]=PactOptions.Default[k];
                LocalChange();
            }
            Text(X,146,375,30,state.Familiar<2?(state.Familiar==0?L("未召唤","No familiar"):L("跟随旧神","Match form")):names[state.Familiar-2],15,Ink,false,true);
            if(pactTab==1){
                PactBar(1,X,192,258,L("大小","Size"));PactBar(2,X+280,192,258,L("透明","Alpha"));
                if(Choice(X,238,Width,2,0,L("原图","Original"),v[7]==0))SetPact(7,0);
                if(Choice(X,238,Width,2,1,L("随主色","Hero colors"),v[7]==1))SetPact(7,1);
                for(int i=0;i<8;i++){
                    int x=X+i*68;
                    if(Button(x,282,62,45,(en?FxConfig.ZoneBNamesEn:FxConfig.ZoneBNamesZh)[i],v[7]==i+2,true,13))SetPact(7,i+2);
                    for(int k=0;k<4;k++)Fill(x+7+k*12,318,12,4,RGB(FxConfig.ZoneBSwatches[i][k]));
                }
                if(v[7]!=0){
                    Text(X,348,Width,27,L("使魔与攻击特效 · 动态材质","Body and attack surface"),13,Muted);
                    for(int i=0;i<8;i++)if(Choice(X,380,Width,8,i,TextureName(i),v[8]==i))SetPact(8,i);
                    PactBar(9,X,435,258,L("流速","Rate"));PactBar(10,X+280,435,258,L("辉光","Glow"));
                }
            }else if(pactTab==2){
                for(int i=0;i<4;i++)if(Choice(X,194,Width,4,i,(en?PositionsEn:Positions)[i],v[5]==i))SetPact(5,i);
                PactBar(3,X,258,Width,L("活动","Fly"));PactBar(4,X,313,Width,L("索敌","Find"));PactBar(6,X,368,Width,L("攻速","Rate"));
                Text(X,425,Width,34,L("活动半径 ","Radius ")+(v[3]*.1f).ToString("0.0")+L("    索敌距离 ","    Range ")+(v[4]*.1f).ToString("0.0")+L("    攻速 ","    Speed ")+v[6]+"%",14,Muted,true);
            }else{
                PactFlag(X,196,262,PactOptions.Follow,L("跟随觉醒形态","Follow awakened form"));
                PactFlag(X+276,196,262,PactOptions.Chain,L("连击加速","Combo acceleration"));
                PactFlag(X,254,262,PactOptions.Ascend,L("显圣强化","Manifest attacks"));
                PactFlag(X+276,254,262,PactOptions.Judgement,L("神罚终结","Judgment finisher"));
                PactFlag(X,312,Width,PactOptions.Credit,L("使魔命中计入角色觉醒","Count familiar hits toward awakening"));
                Text(X,382,Width,31,L("进入神罚时触发一次终结技，终结技不会递归触发觉醒。","Finishers trigger on entry and cannot trigger another awakening."),13,Muted,true);
                Text(X,418,Width,31,L("在「觉醒」中选择触发条件，在试装中选择「觉醒」查看。","Set triggers in Phases. Try the phase cycle in the fitting room."),13,Muted,true);
            }
        }
        void ClearFinish(FxConfig fx,int at){for(int i=0;i<7;i++)fx.Design.V[at+i]=-1;}
        void DrawFinish(FxConfig fx){
            int row=finishRow,src=Palette.ReadAt(state.Current,Palette.Hero);
            var v=fx.Design.V;bool wing=row<AstralDesign.StagePaint;
            if(Button(X,104,74,30,L("返回","Back"),false,true,13)){finishRow=-1;return;}
            Text(X+80,104,113,30,wing?(en?FittingsEn:Fittings)[fit]:(en?LevelsEn:Levels)[phase],14,Ink,true,true);
            if(wing)Bar(fx,AstralDesign.Response+fit,X+198,108,217,L("响应","Gain"),0,200);
            else if(Button(X+200,104,208,30,phasePreview?L("结束预览","Exit preview"):L("预览此态","Preview phase"),phasePreview))phasePreview=!phasePreview;
            if(Button(X+426,104,112,30,L("全部跟随","Reset all"),false,true,13)){ClearFinish(fx,row);Changed();}
            int hue=wing?v[195+fit]:v[AstralDesign.Phase+10*phase+2];
            int Stop(int i)=>v[row+3+i]>=0?v[row+3+i]:hue>=0?FxConfig.ZoneBSwatches[hue][i]:state.Current[src+1+i];
            for(int i=0;i<4;i++){
                int x=X+i*136;
                if(Button(x,151,130,38,(en?EnglishStops:Labels)[i+1],finishStop==i,true,13))finishStop=i;
                Box(x+4,184,122,5,2,RGB(Stop(i)));
            }
            int rgb=Stop(finishStop);
            int r=Slider(810,X,205,Width,"R",rgb>>16,0,255,new Color32(249,119,135,255));
            int g=Slider(811,X,237,Width,"G",rgb>>8&255,0,255,new Color32(102,219,170,255));
            int b=Slider(812,X,269,Width,"B",rgb&255,0,255,new Color32(117,174,254,255));
            if(rgb!=(r<<16|g<<8|b)){
                if(v[row+3]<0)for(int i=0;i<4;i++)v[row+3+i]=Stop(i);
                SetDesign(fx,row+3+finishStop,r<<16|g<<8|b);
            }
            for(int i=0;i<8;i++)if(Choice(X,309,Width,8,i,(en?FxConfig.ZoneBNamesEn:FxConfig.ZoneBNamesZh)[i],false)){
                Array.Copy(FxConfig.ZoneBSwatches[i],0,v,row+3,4);state.Enabled=true;Changed();
            }
            for(int i=-1;i<8;i++)if(Choice(X,351,Width,9,i+1,i<0?L("跟随","Auto"):TextureName(i),v[row]==i))SetDesign(fx,row,i);
            for(int i=1;i<=2;i++){
                int index=row+i,x=X+(i-1)*276,old=v[index]<0?state.Current[src+5+i]:v[index];
                int value=Slider(812+i,x,405,262,i==1?L("流速","Rate"):L("辉光","Glow"),old,i==1?20:0,200,Accent);
                if(value!=old)SetDesign(fx,index,value);
                if(Button(x,449,262,32,i==1?L("跟随流速","Auto speed"):L("跟随辉光","Auto glow"),v[index]<0,true,13))SetDesign(fx,index,-1);
            }
            Footer(L("本页只调整当前部件或阶段，其他形态沿用各自配色。","Only the selected wing or phase is affected."));
        }
    }
}
