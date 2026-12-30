using System;
using static System.Math;

namespace StarColor
{
    // The optional tail carries per-wing / per-stage paint and motion response. Device tier stays local.
    internal sealed class AstralDesign
    {
        internal const int Start=101, Fit=101, Spread=129, Flags=131, Signs=132, Power=133, Ceiling=134,
            Phase=135, WingColor=195, Classic=197, WingPaint=197, StagePaint=211, Response=253, Fields=264, Awaken=1, Feedback=2, Fade=4, Protect=8, Danger=16, Avatar=32;
        internal static readonly int[][] Defaults = {
            new[]{0,-1,-1,66,0,38,45,-1,510,-1},new[]{1,-1,-1,95,62,90,83,-1,240,-1},
            new[]{2,-1,-1,111,84,171,129,-1,200,-1},new[]{3,-1,-1,145,100,-216,164,-1,95,-1},
            new[]{4,-1,2,121,96,138,133,2,290,-1},new[]{5,-1,-1,157,100,-260,195,3,125,-1}
        };
        static readonly int[] Low={-2,-150,-150,25,-180,-1,0}, High={14,150,150,175,180,1,100};
        static readonly int[] MinState={-1,-1,-1,0,-1,-300,0,-1,40,-1}, MaxState={15,14,7,160,100,300,200,5,1500,12};
        internal readonly int[] V=new int[Fields];
        internal int Quality, Familiar, Budget=100;
        internal float Gain(int part)=>V[Response+part]*.01f;
        internal bool Custom(int row){
            for(int j=row;j<row+7;j++)if(V[j]>=0)return true;
            return false;
        }
        internal bool WingPainted(int part)=>V[WingColor+part]>=0 || Custom(WingPaint+part*7);
        internal AstralDesign(){
            for(int i=Classic;i<Fields;i++)V[i]=i<Response?-1:100;
            V[WingColor]=V[WingColor+1]=-1;
            for(int i=Fit;i<Spread;i+=7){V[i]=-1;V[i+3]=100;}
            V[Spread]=V[Spread+1]=V[Power]=V[Ceiling]=100;
            for(int i=0;i<6;i++)Array.Copy(Defaults[i],0,V,Phase+i*10,10);
        }
        internal bool Read(int[] data,bool live=false){
            if(data==null || data.Length<Classic)return false;
            int length=data.Length>=Fields?Fields:Classic;
            for(int i=Start;i<length;i++){
                int n=data[i];
                if(i>=Response){if(n<0 || n>200)return false;continue;}
                if(i>=WingPaint){
                    int f=(i-WingPaint)%7;
                    if(n< -1 || n>(f==0?7:f<3?200:0xffffff) || f==1 && n!=-1 && n<20)return false;
                    if(f>3 && (n==-1)!=(data[i-1]==-1))return false;
                    continue;
                }
                if(i==Flags && live){if(n<0 || (n>>6&7)>4 || (n>>9&127)>100 || (n>>16)>6)return false;n&=63;}
                int k=(i-Fit)%7,j=(i-Phase)%10;
                if(i>=WingColor?n< -1 || n>7:i<Spread?n<Low[k] || n>High[k]:i>=Phase?n<MinState[j] || n>MaxState[j]:
                   n<0 || n>(i==Flags?63:i==Signs?1023:i==Ceiling?100:200))return false;
            }
            Array.Copy(data,Start,V,Start,length-Start);
            if(live){Quality=(V[Flags]>>6)&7;Budget=Max(15,(V[Flags]>>9)&127);Familiar=V[Flags]>>16;V[Flags]&=63;}
            return true;
        }
        internal bool Has(int mask)=>(V[Flags]&mask)!=0;
        internal bool Active=>V[Signs]!=0 || Has(Awaken|Feedback|Avatar);
        internal bool Clock=>Has(3|Avatar) || (V[Signs]&(1|2|16|32|64))!=0;
        internal bool Descend=>Has(Feedback|Avatar) || (V[Signs]&256)!=0;
        internal bool Relic=>Has(3) || (V[Signs]&128)!=0;
        internal bool Special=>Has(Awaken|Feedback|Avatar) || (V[Signs]&512)!=0;
        internal int Part(int i,int field=0)=>V[Fit+i*7+field];
        internal bool Visible(int i)=>Part(i)!=-2;
        internal AstralForm Shape(int i,AstralForm fallback)=>Part(i)<0?fallback:(AstralForm)Part(i);
        internal bool Studio;
        internal bool Separate=>Studio || Part(0)!=Part(1) || Part(0,5)!=Part(1,5);
        internal bool UsesRing(bool modern){
            if(!Has(Awaken))return false;
            for(int i=Phase+9;i<WingColor;i+=10)if(V[i]>=0 && (V[i]>=4)==modern)return true;
            return false;
        }
    }

    // Fixed-capacity, purely visual state machine. Contact is supplied only after the game accepts damage.
    internal sealed partial class Divinity
    {
        internal readonly AstralStrip Rear=new AstralStrip(40,1),Front=new AstralStrip(12,1),Visions=new AstralStrip(28,1);
        internal int State=-1, Hue=-1, Ring=-1, Screen=-1;
        internal AstralForm Form;
        internal float Spread=1, Eye=-1, Spin=1, Density=1, Bind, Battle, Gaze, Weight=1, Safety=1;
        internal bool Combat,Reflect;
        internal bool OldGod;
        internal float Rest, Sleep, Flurry;
        // Visual rhythm only. Never feed swings into hit count, resonance or familiar attacks.
        float swingWindow;
        int swings;
        float still,attention;
        float life, chain, wrath, doom, riposte, avoided, slain, heavy, blast, jump, land, dash, strike, tx, ty, tearX, tearY, time, budget=1;
        float lag, lagY, pursuit, pursuitY;
        int hits;
        bool wasDash,wasJump,wasAir,wasStrike;
        internal void Reset(){
            life=chain=wrath=doom=riposte=avoided=slain=heavy=blast=jump=land=dash=strike=Bind=Battle=Gaze=lag=lagY=pursuit=pursuitY=0;
            hits=0;wasDash=wasJump=wasAir=wasStrike=Combat=OldGod=false;
            swings=0;swingWindow=Flurry=still=attention=Rest=Sleep=0;
            State=Hue=Ring=Screen=-1;Spread=Spin=Density=Weight=Safety=budget=1;Eye=-1;
            Rear.Count=Front.Count=Visions.Count=0;ResetPlay();
        }
        static float Ease(float a,float b,float speed,float dt)=>a+(b-a)*(1-(float)Exp(-dt*speed));
        static float C(float t)=>(float)Cos(t);
        static float S(float t)=>(float)Sin(t);
        static float Clamp(float n)=>Min(1,Max(0,n));
        bool Condition(int n,AstralPose p){
            switch(n){
                case 0:return true;
                case 1:return life>0 || attention>0;
                case 2:return chain>0 && hits>=3;
                // The combined preset reacts to silk in combat. A manually bound Full (12) stays literal.
                case 3:return riposte>0 || p.Full && (!OldGod || life>0);
                case 4:return wrath>0 || p.Critical && (!OldGod || life>0);
                case 5:return doom>0;
                case 6:return p.Charged;
                case 7:return riposte>0;
                case 8:return heavy>0;
                case 9:return p.Binding;
                case 10:return avoided>0;
                case 11:return slain>0;
                case 12:return p.Full;
                case 13:return blast>0;
                case 14:return jump>0;
                case 15:return land>0;
                default:return false;
            }
        }
        // Rest folds the individual feathers. Sleep is the slower settling of the whole ornament.
        void Settle(AstralPose p,bool resting,float dt){
            if(!OldGod){still=Rest=Sleep=0;return;}
            bool forced=p.Preview==3;
            bool quiet=forced || resting && !p.Charge && !p.Charged && !p.Binding && !p.Cast &&
                !p.Strike && !p.Custom && !p.Skill && strike<=0 && heavy<=0 && !p.Dash;
            // Grounded bodies may retain a downward velocity on slopes.
            bool stopped=quiet && (forced || !p.Air && !p.Sprint && Abs(p.Vx)<.18f);
            still=stopped?Min(3,still+dt):0;
            float depth=forced || stopped && p.Rehearsal?1:Clamp((still-1.1f)/1.35f);
            Sleep=Ease(Sleep,depth*depth*(3-2*depth),stopped?5:14,dt);
            float target=!quiet?0:stopped?.69f+.31f*Sleep:p.Air?.16f:.55f;
            if(resting && Flurry>0 && !p.Cast && !p.Binding && !p.Skill && !p.Dash && heavy<=0)
                target=(p.Air?.16f:.69f)*(1-Flurry);
            if(resting && (p.Charge || p.Charged) && heavy<=0)target=.74f;
            Rest=Ease(Rest,target,target<Rest?19:forced?12:5,dt);
        }
        internal void Step(AstralPose p,FxConfig fx,float dt){
            var d=fx.Design;var v=d.V;
            time+=dt;
            bool real=p.Preview==0 || p.Rehearsal;
            bool combat=real && d.Has(AstralDesign.Feedback|AstralDesign.Awaken);
            bool attack=p.Strike || p.Skill || p.Custom;
            if(!fx.AuraActionBoost || p.Preview!=0){swings=0;swingWindow=Flurry=0;}
            else {
                swingWindow=Max(0,swingWindow-dt);
                if(swingWindow<=0)swings=0;
                // The hook and the animation edge may arrive in adjacent frames.
                if(p.Swing && swingWindow<.68f){swings=Min(4,swings+1);swingWindow=.75f;}
                Flurry=swings*.25f*Min(1,swingWindow/.32f);
            }
            OldGod=fx.Form>=AstralForm.Rlyeh && d.Has(AstralDesign.Awaken);
            // Reuse the existing gaze query. Proximity wakes the eye but doesn't count as a hit.
            bool near=OldGod && p.Preview==0 && !p.Rehearsal && p.Focus && p.LookX*p.LookX+p.LookY*p.LookY<20.25f;
            attention=!OldGod || p.Rehearsal || p.Preview!=0?0:near?.42f:Max(0,attention-dt);
            if(chain<=0)hits=0;
            chain=Max(0,chain-dt);life=Max(0,life-dt);doom=Max(0,doom-dt);
            heavy=Max(0,heavy-dt);riposte=Max(0,riposte-dt);avoided=Max(0,avoided-dt);slain=Max(0,slain-dt);
            blast=Max(0,blast-dt);wrath=Max(0,wrath-dt);jump=Max(0,jump-dt);land=Max(0,land-dt);
            dash=Max(0,dash-dt);strike=Max(0,strike-dt);
            if(combat){
                if(p.Contact){
                    if(chain<1.12f)hits=Min(99,hits+1);
                    chain=1.2f;life=3.6f;tx=p.TargetX;ty=p.TargetY;blast=.32f;
                    if(p.Kill)slain=.72f;
                    if(p.Boss)doom=1.65f;
                }
                if(p.Danger)life=Max(life,.78f);
                if(p.Hurt){life=3.6f;if(p.Critical)wrath=1.2f;}
                if(p.Parry){riposte=.58f;life=3.6f;}
                if(p.DodgeStart || p.Evade)avoided=.44f;
                if(p.Evade)life=3.6f;
                if(p.Heavy)heavy=.56f;
                if(p.Jump2 && !wasJump){jump=.39f;airX=p.X;airY=p.Y+p.Foot;}
                if(!p.Air && wasAir)land=.34f;
            }
            if(real && p.Dash && !wasDash){tearX=p.X;tearY=p.Y;dash=.49f;}
            if(attack && !wasStrike || p.Heavy)strike=.3f;
            wasDash=p.Dash;wasStrike=attack;wasJump=p.Jump2;wasAir=p.Air;
            int state=-1;
            if(d.Has(AstralDesign.Awaken))for(int n=5;n>=0;n--){if(Condition(v[135+10*n],p)){state=n;break;}}
            if(p.Preview>=3 && p.Preview<=8)state=p.Preview-3;
            if(state!=State || p.Boss || (state==3 && p.Parry))phaseAge=0;
            phaseAge+=dt;
            State=state;int offset=135+10*Max(0,state);
            Settle(p,state==0 && v[offset]==0 && life<=0 && attention<=0,dt);
            float speed=state<0?12:3000f/v[offset+8];
            Form=state>=0 && v[offset+1]>=0?(AstralForm)v[offset+1]:fx.Form;
            Hue=state>=0?v[offset+2]:-1;Ring=state>=0?v[offset+9]:-1;Screen=state>=0?v[offset+7]:-1;
            Spread=Ease(Spread,state<0?1:v[offset+3]*.01f,speed,dt);
            Eye=state<0 || v[offset+4]<0?-1:v[offset+4]*.01f;
            Spin=Ease(Spin,(state<0?1:v[offset+5]*.01f)*(1-.68f*Sleep),speed,dt);

            Bind=Ease(Bind,combat && p.Binding?1:0,combat && p.Binding?9:17,dt);
            Combat=life>0;Battle=Ease(Battle,Combat?1:0,7,dt);
            float lookX=p.Focus?p.LookX:chain>0?tx-p.X:0,lookY=p.Focus?p.LookY:chain>0?ty-p.Y:0;
            Gaze=Ease(Gaze,Max(-1,Min(1,lookX*.45f)),11,dt);
            GazeY=Ease(GazeY,Max(-1,Min(1,lookY*.4f)),10,dt);
            Follow(p,fx,dt);
            lag=Ease(lag,-p.Vx*.051f,6,dt);lagY=Ease(lagY,-p.Vy*.035f,6,dt);
            pursuit=Ease(pursuit,-p.Vx*.071f,4,dt);pursuitY=Ease(pursuitY,-p.Vy*.06f,4,dt);
            if(!p.Rehearsal && d.Quality==0 && dt>0)budget=Max(.44f,Min(1,budget+dt*(dt>.025f?-.95f:dt<.019f?.29f:0)));
            else if(d.Quality!=0)budget=d.Quality==4?d.Budget*.01f:d.Quality==1?1:d.Quality==2?.76f:.44f;
            Density=Ease(Density,(state<0?1:v[offset+6]*.01f)*budget*(1+.31f*Resonance)*(1-.72f*Sleep),speed,dt);
            Weight=v[134]*.01f*(d.Has(4)?1-.42f*Battle:1);
            Safety=d.Has(16)?1-.7f*Max(Battle,p.Hurt || p.Danger?1:0):1;
            Reflect=(v[132]&64)!=0 && !p.Air;
            Draw(p,fx,combat && d.Has(2));
        }
        // Each quad samples a separate hand-finished illustration on a transparent atlas.
        static void Tile(AstralStrip batch,int cell,int row,float x,float y,float radius,float angle,float alpha,float power=0,float aspect=1){
            if(alpha<.008f || batch.Count>=batch.Vertices.Length)return;
            batch.Row=row;int first=batch.Count;
            batch.Quad(x,y,radius,angle,.5f,power,Clamp(alpha),(cell%3+.5f)/3,(2-cell/3+.5f)/3,.164f);
            if(aspect!=1)for(int i=first;i<batch.Count;i++)batch.Vertices[i].Y=y+(batch.Vertices[i].Y-y)*aspect;
        }
        internal void Adjust(AstralStrip strip,int first,int end,int part,FxConfig fx,float anchorX,float anchorY){
            var d=fx.Design;
            float dx=d.Part(part,1)*.01f+lag*d.Part(part,6)*.01f,dy=d.Part(part,2)*.01f+lagY*d.Part(part,6)*.01f;
            float rot=d.Part(part,4)*.017453293f,scale=d.Part(part,3)*.01f;
            if(part==3){dx+=Gaze*.095f;dy+=GazeY*.09f;}
            if(dx==0 && dy==0 && rot==0 && scale==1 && d.Visible(part))return;
            float c=C(rot)*scale,s=S(rot)*scale;
            for(int i=first;i<end;i++){
                ref var v=ref strip.Vertices[i];
                if(!d.Visible(part)){v.Opacity=0;continue;}
                float x=v.X-anchorX,y=v.Y-anchorY;
                v.X=anchorX+dx+c*x-s*y;v.Y=anchorY+dy+c*y+s*x;
            }
        }
        internal void Dim(AstralStrip strip,float alpha,bool center,float strikeFloor=0){
            if(strip==null || alpha>=1 && !center)return;
            for(int j=0;j<strip.Count;j++){
                ref var v=ref strip.Vertices[j];
                float fade=center?.32f+.68f*Clamp((Abs(v.X)+Abs(v.Y-.28f)*.42f-.24f)*.89f):1;
                float level=strikeFloor>0 && v.Z==FxConfig.StrikeRow*.0005f?Max(alpha,strikeFloor):alpha;
                v.Opacity=(byte)(v.Opacity*Clamp(level*fade));
            }
        }
    }
}
