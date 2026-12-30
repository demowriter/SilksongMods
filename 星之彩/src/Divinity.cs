using System;
using static System.Math;

namespace StarColor
{
    // Only these 96 fields are appended to the existing 101. Runtime state, preview and device tier never travel.
    internal sealed class AstralDesign
    {
        internal const int Start=101, Fit=101, Spread=129, Flags=131, Signs=132, Power=133, Ceiling=134,
            Phase=135, WingColor=195, Fields=197, Awaken=1, Feedback=2, Fade=4, Protect=8, Danger=16, Avatar=32;
        internal static readonly int[][] Defaults = {
            new[]{0,-1,-1,66,0,38,45,-1,510,-1},new[]{1,-1,-1,95,62,90,83,-1,240,-1},
            new[]{2,-1,-1,111,84,171,129,-1,200,-1},new[]{3,-1,-1,145,100,-216,164,-1,95,-1},
            new[]{4,-1,2,121,96,138,133,2,290,-1},new[]{5,-1,-1,157,100,-260,195,3,125,-1}
        };
        static readonly int[] Low={-2,-150,-150,25,-180,-1,0}, High={14,150,150,175,180,1,100};
        static readonly int[] MinState={-1,-1,-1,0,-1,-300,0,-1,40,-1}, MaxState={11,14,7,160,100,300,200,5,1500,12};
        internal readonly int[] V=new int[Fields];
        internal int Quality;
        internal AstralDesign(){
            V[WingColor]=V[WingColor+1]=-1;
            for(int i=Fit;i<Spread;i+=7){V[i]=-1;V[i+3]=100;}
            V[Spread]=V[Spread+1]=V[Power]=V[Ceiling]=100;
            for(int i=0;i<6;i++)Array.Copy(Defaults[i],0,V,Phase+i*10,10);
        }
        internal bool Read(int[] data,bool live=false){
            if(data==null || data.Length<Fields)return false;
            for(int i=Start;i<Fields;i++){
                int n=data[i];
                if(i==Flags && live){if(n<0 || n>255)return false;n&=63;}
                int k=(i-Fit)%7,j=(i-Phase)%10;
                if(i>=WingColor?n< -1 || n>7:i<Spread?n<Low[k] || n>High[k]:i>=Phase?n<MinState[j] || n>MaxState[j]:
                   n<0 || n>(i==Flags?63:i==Signs?1023:i==Ceiling?100:200))return false;
            }
            Array.Copy(data,Start,V,Start,Fields-Start);
            if(live){Quality=V[Flags]>>6;V[Flags]&=63;}
            return true;
        }
        internal bool Has(int mask)=>(V[Flags]&mask)!=0;
        internal bool Active=>V[Signs]!=0 || Has(Awaken|Feedback|Avatar);
        internal bool Special=>Has(Awaken|Feedback|Avatar) || (V[Signs]&512)!=0;
        internal int Part(int i,int field=0)=>V[Fit+i*7+field];
        internal bool Visible(int i)=>Part(i)!=-2;
        internal AstralForm Shape(int i,AstralForm fallback)=>Part(i)<0?fallback:(AstralForm)Part(i);
        internal bool Separate=>Part(0)!=Part(1) || Part(0,5)!=Part(1,5);
        internal bool UsesRing(bool modern){
            if(!Has(Awaken))return false;
            for(int i=Phase+9;i<WingColor;i+=10)if(V[i]>=0 && (V[i]>=4)==modern)return true;
            return false;
        }
    }

    // Fixed-capacity, purely visual state machine. Contact is supplied only after the game accepts damage.
    internal sealed class Divinity
    {
        internal readonly AstralStrip Rear=new AstralStrip(40,1),Front=new AstralStrip(12,1),Visions=new AstralStrip(28,1);
        internal int State=-1, Hue=-1, Ring=-1, Screen=-1;
        internal AstralForm Form;
        internal float Spread=1, Eye=-1, Spin=1, Density=1, Bind, Battle, Gaze, Weight=1, Safety=1;
        internal bool Combat,Reflect;
        float life, chain, manifest, wrath, doom, riposte, avoided, slain, heavy, blast, jump, land, dash, strike, tx, ty, tearX, tearY, time, budget=1;
        float lag, lagY, pursuit, pursuitY;
        int hits;
        bool wasDash,wasJump,wasAir,wasStrike,wasBind,wasFull,wasCharged;
        internal void Reset(){
            life=chain=manifest=wrath=doom=riposte=avoided=slain=heavy=blast=jump=land=dash=strike=Bind=Battle=Gaze=lag=lagY=pursuit=pursuitY=0;
            hits=0;wasDash=wasJump=wasAir=wasStrike=wasBind=wasFull=wasCharged=Combat=false;
            State=Hue=Ring=Screen=-1;Spread=Spin=Density=Weight=Safety=budget=1;Eye=-1;
            Rear.Count=Front.Count=Visions.Count=0;
        }
        static float Ease(float a,float b,float speed,float dt)=>a+(b-a)*(1-(float)Exp(-dt*speed));
        static float C(float t)=>(float)Cos(t);
        static float S(float t)=>(float)Sin(t);
        static float Clamp(float n)=>Min(1,Max(0,n));
        bool Condition(int n,AstralPose p){
            switch(n){
                case 0:return true;
                case 1:return life>0;
                case 2:return chain>0 && hits>=3;
                case 3:return manifest>0 || p.Charged;
                case 4:return p.Critical || wrath>0;
                case 5:return doom>0;
                case 6:return p.Charged;
                case 7:return riposte>0;
                case 8:return heavy>0;
                case 9:return p.Binding;
                case 10:return avoided>0;
                case 11:return slain>0;
                default:return false;
            }
        }
        internal void Step(AstralPose p,FxConfig fx,float dt){
            var d=fx.Design;var v=d.V;
            time+=dt;
            bool real=p.Preview==0;
            bool combat=real && d.Has(AstralDesign.Feedback|AstralDesign.Awaken);
            bool attack=p.Strike || p.Skill || p.Custom;
            if(chain<=0)hits=0;
            chain=Max(0,chain-dt);life=Max(0,life-dt);manifest=Max(0,manifest-dt);doom=Max(0,doom-dt);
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
                if(p.Parry || p.Evade){riposte=.58f;life=3.6f;if(p.Evade)avoided=.44f;}
                if(p.Heavy)heavy=.56f;
                if((p.Full && !wasFull) || p.Charged && !wasCharged || p.Parry || p.Evade || p.Heavy)manifest=.74f;
                if(p.Jump2 && !wasJump)jump=.39f;
                if(!p.Air && wasAir)land=.34f;
                if(!p.Binding && wasBind)manifest=Max(manifest,.28f);
            }
            if(real && p.Dash && !wasDash){tearX=p.X;tearY=p.Y;dash=.49f;}
            if(attack && !wasStrike || p.Heavy)strike=.3f;
            wasBind=p.Binding;wasDash=p.Dash;wasStrike=attack;wasJump=p.Jump2;wasAir=p.Air;wasCharged=p.Charged;wasFull=p.Full;
            int state=-1;
            if(d.Has(AstralDesign.Awaken))for(int n=5;n>=0;n--){if(Condition(v[135+10*n],p)){state=n;break;}}
            if(p.Preview>=3 && p.Preview<=8)state=p.Preview-3;
            State=state;int offset=135+10*Max(0,state);
            float speed=state<0?12:3000f/v[offset+8];
            Form=state>=0 && v[offset+1]>=0?(AstralForm)v[offset+1]:fx.Form;
            Hue=state>=0?v[offset+2]:-1;Ring=state>=0?v[offset+9]:-1;Screen=state>=0?v[offset+7]:-1;
            Spread=Ease(Spread,state<0?1:v[offset+3]*.01f,speed,dt);
            Eye=state<0 || v[offset+4]<0?-1:v[offset+4]*.01f;
            Spin=Ease(Spin,state<0?1:v[offset+5]*.01f,speed,dt);

            Bind=Ease(Bind,combat && p.Binding?1:0,combat && p.Binding?9:17,dt);
            Combat=life>0;Battle=Ease(Battle,Combat?1:0,7,dt);
            Gaze=Ease(Gaze,chain>0?Max(-1,Min(1,(tx-p.X)*.45f)):0,11,dt);
            lag=Ease(lag,-p.Vx*.051f,6,dt);lagY=Ease(lagY,-p.Vy*.035f,6,dt);
            pursuit=Ease(pursuit,-p.Vx*.071f,4,dt);pursuitY=Ease(pursuitY,-p.Vy*.06f,4,dt);
            if(d.Quality==0 && dt>0)budget=Max(.44f,Min(1,budget+dt*(dt>.025f?-.95f:dt<.019f?.29f:0)));
            else if(d.Quality!=0)budget=d.Quality==1?1:d.Quality==2?.76f:.44f;
            Density=Ease(Density,(state<0?1:v[offset+6]*.01f)*budget,speed,dt);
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
        void Draw(AstralPose p,FxConfig fx,bool events){
            var d=fx.Design;int m=d.V[132];Rear.Count=Front.Count=Visions.Count=0;
            float a=d.V[133]*.01f, t=time, b=Battle, sign=p.Right?1:-1, foot=p.Foot;
            int copies=budget<.6f?2:budget<.9f?3:5;
            if((m&1)!=0)for(int i=0;i<copies;i++){
                float z=t*1.9f+i*2.52f,o=Clamp((S(z)+.3f)*2.4f);
                if(o>0)Tile(Rear,0,3,(i%2==0?1:-1)*(2.35f+.47f*C(z))+Gaze*.22f,.34f+i*.59f,.48f+.16f*b,.12f*S(z),a*o*.95f,o,.08f+.92f*o);
            }
            if((m&2)!=0)for(int i=0;i<Min(copies,4);i++){
                float z=t*(.87f+.09f*i)+i*1.73f;
                Tile(S(z)>0?Front:Rear,1,2,2.63f*C(z),.42f+.69f*S(z)+.52f*C(z*1.3f),.39f+.13f*S(z),t*.44f,a*.94f,b);
            }
            if((m&4)!=0)for(int i=-copies/2;i<=copies/2;i++){
                float angle=i*.56f+.23f*S(t*.8f);
                Tile(Rear,2,1,2.42f*S(angle)+sign*strike*2.1f,.22f+2.55f*C(angle),.96f,-angle*(1-strike*3)-sign*strike*5.02f,a,3*strike);
            }
            if((m&8)!=0)for(int i=0;i<=copies;i++){
                float f=(t*.43f+i*.382f)%1;
                Tile(Rear,3,1,(i%2==0?1:-1)*(1.3f+S(f*4+i))+.53f*lag,2.46f-3.53f*f,.33f,S(t+i)*.85f,a*S(f*3.14159f));
            }
            if((m&16)!=0)for(int i=0;i<Min(copies,4);i++){
                int side=i%2==0?1:-1;
                float flex=S(t*1.86f+i*1.3f);
                Tile(Rear,4,1,side*(1.68f+.27f*flex),.26f+.45f*(i/2)+.19f*C(t+i),1.46f+.35f*b,-side*(.61f+.33f*flex+b*.21f),a*.92f,b);
            }
            if((m&32)!=0)Tile(Rear,5,5,0,.53f,3.2f,-t*.12f,a*.65f,b);
            if(Reflect)Tile(Rear,6,7,0,foot,2.13f,0,a*.89f,b,.61f+.04f*S(t*3));
            if((m&128)!=0)Tile(Rear,7,8,-sign*1.52f+pursuit,1.33f+.33f*S(t*2.63f)+pursuitY,.64f+.1f*S(t*4),-.13f*sign+.18f*S(t*2),a,b);
            if((m&256)!=0 && dash>0)Tile(Rear,8,4,tearX-p.X,tearY-p.Y,1.97f,sign*.28f,a*Clamp(dash*3),1,S(dash*6.41f));
            if((m&512)!=0)for(int i=0;i<copies;i++){
                float f=(t*.42f+i*.391f)%1,angle=i*2.4f+t*.4f;
                Tile(Visions,5+i%3,5,2.5f*C(angle),-.38f+3.55f*f,.32f,.15f*S(t+i),a*S(f*3.14f),b);
            }
            float arrival=State==5?(p.Preview!=0?1:Clamp(doom*2.4f)):State==3?Clamp(Max(heavy*2.1f,manifest*1.37f)):0;
            if(State==3 && p.Preview!=0)arrival=.85f;
            if(d.Has(32) && arrival>0){
                // Delay the rear light during the bloom so the iris remains legible.
                Weight*=1-.10f*arrival;
            }
            if(d.Has(32) && arrival>0){
                int deity=((int)Form)%5;
                float birth=1-arrival, r=2.65f+birth*.81f;
                Tile(Visions,deity,3,0,2.84f+birth*.72f,r,0,arrival*.78f,1);
                Tile(Visions,8,2,0,.18f,1.98f+birth*3.2f,t*.7f,arrival*.69f,1,.88f);
            }
            if(!events)return;
            if(blast>0){
                float f=1-blast/.32f;
                Tile(Visions,8,9,tx-p.X,ty-p.Y,(.41f+1.17f*f)*(heavy>0?1.65f:1),t,1-f,1);
            }
            if(slain>0)for(int i=0;i<copies;i++){
                float f=Clamp(slain/.72f+i*.032f);
                Tile(Visions,5+i%3,9,(tx-p.X)*f+.61f*S(8*f+i), (ty-p.Y)*f+S(f*3.14f)*(1+i*.35f),.23f,t+i,S(f*3.14f),1);
            }
            if(riposte>0)Tile(Visions,8,2,0,.34f,2.97f-3*riposte,-t,riposte*1.86f,1);
            if(jump+land>0)Tile(Visions,8,7,0,foot,2.61f-3.2f*Max(jump,land),t,(jump+land)*2.5f,1,.34f);
        }
        internal void Adjust(AstralStrip strip,int first,int end,int part,FxConfig fx,float anchorX,float anchorY){
            var d=fx.Design;
            float dx=d.Part(part,1)*.01f+lag*d.Part(part,6)*.01f,dy=d.Part(part,2)*.01f+lagY*d.Part(part,6)*.01f;
            float rot=d.Part(part,4)*.017453293f,scale=d.Part(part,3)*.01f;
            if(part==3)dx+=Gaze*.14f;
            if(dx==0 && dy==0 && rot==0 && scale==1 && d.Visible(part))return;
            float c=C(rot)*scale,s=S(rot)*scale;
            for(int i=first;i<end;i++){
                ref var v=ref strip.Vertices[i];
                if(!d.Visible(part)){v.Opacity=0;continue;}
                float x=v.X-anchorX,y=v.Y-anchorY;
                v.X=anchorX+dx+c*x-s*y;v.Y=anchorY+dy+c*y+s*x;
            }
        }
        internal void Dim(AstralStrip strip,float alpha,bool center){
            if(strip==null || alpha>=1 && !center)return;
            for(int j=0;j<strip.Count;j++){
                ref var v=ref strip.Vertices[j];
                float fade=center?.32f+.68f*Clamp((Abs(v.X)+Abs(v.Y-.28f)*.42f-.24f)*.89f):1;
                v.Opacity=(byte)(v.Opacity*Clamp(alpha*fade));
            }
        }
    }
}
