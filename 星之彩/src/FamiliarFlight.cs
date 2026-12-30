using System;
using static System.Math;

namespace StarColor
{
    // Device-local, deliberately outside transferable looks. An imported colour scheme cannot turn combat on.
    internal sealed class PactOptions
    {
        internal const int Passive=1, Credit=2, Follow=4, Ascend=8, Judgement=16, Chain=32;
        internal const int Count=11;
        internal static readonly int[] Default={60,100,100,46,105,0,150,0,0,100,100};
        internal static readonly int[] Low={0,45,15,14,30,0,50,0,0,20,0};
        internal static readonly int[] High={63,175,100,50,110,3,175,9,7,200,200};
        internal readonly int[] V=(int[])Default.Clone();
        internal bool Read(int[] raw,int offset){
            if(raw==null || offset<0 || raw.Length-offset<Count)return false;
            for(int k=0;k<Count;k++)if(raw[k+offset]<Low[k] || raw[k+offset]>High[k])return false;
            Array.Copy(raw,offset,V,0,Count);return true;
        }
        internal bool Has(int flag)=>(V[0]&flag)!=0;
        internal float Size=>V[1]*.01f;
        internal float Alpha=>V[2]*.01f;
        internal float Leash=>V[3]*.1f;
        internal float Search=>V[4]*.1f;
        internal int Anchor=>V[5];
        internal float Rate=>V[6]*.01f;
        internal int Tint=>V[7];
    }

    // Shared combat and rehearsal clock. Hit events and painted frames always advance on the same cast clock.
    internal sealed partial class FamiliarFlight
    {
        internal readonly AstralStrip Body=new AstralStrip(1,1),Magic=new AstralStrip(16,1),Ascension=new AstralStrip(36,1);
        internal int Kind, Beat;
        internal float X,Y,AimX,AimY;
        internal bool Casting=>cast>=0;
        internal bool Finisher=>mode==2;
        internal bool CeremonyOnly {get;private set;}
        internal int Power=>Beat==0?0:Finisher?FinalDamage[Kind]:(mode==1?EmpoweredDamage:NormalDamage)[Kind][Beat-1];
        internal float Radius=>Finisher?(Kind==5?2.85f:2.15f):Kind==5?1.95f:Kind==4?1.22f:Beat==1?.92f:1.45f;
        internal int Mode=>mode;
        // A judgement belongs to a combat session, not the currently visible pet or atlas.
        internal sealed class JudgementClock {
            float next;
            bool active;
            internal bool Enter(bool requested,bool allowed,float now){
                bool start=requested && !active && allowed && now>=next;
                active=requested;
                if(start)next=now+3.8f;
                return start;
            }
        }
        readonly JudgementClock rehearsal=new JudgementClock();
        float t,cast=-1,rest,side=1,combo,flash,fade=1,localTime,sleep;
        internal float Nap {get;private set;}
        int state=-1,last=-1,mode;
        bool suppress,empower;
        static readonly PactOptions basic=new PactOptions();
        PactOptions settings=basic;
        static readonly float[][] Beats={null,new[]{.34f,.56f},new[]{.48f,.71f},new[]{.39f,.54f,.69f},new[]{.53f,.77f},new[]{.91f}};
        static readonly float[][] Ascended={null,new[]{.23f,.41f,.59f},new[]{.34f,.49f,.64f,.79f},new[]{.31f,.45f,.59f,.73f,.87f},new[]{.34f,.52f,.76f},new[]{.47f,.65f,.83f}};
        static readonly float[][] Final={null,new[]{.37f,.57f,.79f},new[]{.50f,.68f,.86f},new[]{.29f,.42f,.55f,.68f,.81f,.94f},new[]{.42f,.66f,.94f},new[]{.92f}};
        // The faster default cycle trades damage per volley for more frequent hits. Judgement is a separate cooldown.
        static readonly int[][] NormalDamage={null,new[]{3,2},new[]{3,4},new[]{2,2,2},new[]{3,5},new[]{10}};
        static readonly int[][] EmpoweredDamage={null,new[]{2,3,3},new[]{3,2,3,3},new[]{2,2,2,2,2},new[]{4,4,4},new[]{4,5,5}};
        static readonly int[] FinalDamage={0,7,8,4,9,31};
        static readonly float[] Interval={0,1.48f,1.77f,1.85f,2.10f,2.44f};
        internal static int Choose(int selection,AstralForm form)=>selection==1?Max(0,(int)form-9):Max(0,selection-1);
        internal void Reset(){Kind=0;Body.Count=Magic.Count=Ascension.Count=0;cast=-1;t=rest=flash=Nap=0;Beat=mode=0;last=-1;AscendedBody=CeremonyOnly=empower=false;}
        internal void Cancel(){cast=-1;rest=Max(.18f,rest);Beat=mode=0;Magic.Count=Ascension.Count=0;AscendedBody=CeremonyOnly=false;}
        internal void Set(PactOptions options,int phase,float resonance,float quiet=0){
            settings=options;state=phase;sleep=quiet;
            combo=options.Has(PactOptions.Chain)?Sat(resonance):0;suppress=false;
        }
        internal void Suppress(){suppress=true;}
        internal void MoveTo(float x,float y){
            if(x==X && y==Y)return;
            for(int i=0;i<Body.Count;i++){Body.Vertices[i].X+=x-X;Body.Vertices[i].Y+=y-Y;}
            X=x;Y=y;
        }
        static float Sat(float x)=>Max(0,Min(1,x));
        static float C(float n)=>(float)Cos(n);
        static float S(float n)=>(float)Sin(n);
        void Sprite(AstralStrip layer,int cell,int grid,float x,float y,float r,float angle,float alpha,float width=1){
            if(alpha<=.005f || r<=0 || layer.Count+4>layer.Vertices.Length)return;
            float u=(cell%grid+.5f)/grid,v=1-(cell/grid+.5f)/grid,h=.497f/grid,dx=C(angle)*r,dy=S(angle)*r;
            layer.Pair(x-dx*width,y-dy*width,-dy,dx,u-h,v-h,v+h,0,.6f,0,Sat(alpha)*settings.Alpha);
            layer.Pair(x+dx*width,y+dy*width,-dy,dx,u+h,v-h,v+h,0,.6f,1,Sat(alpha)*settings.Alpha);
        }
        void Spell(int cell,float x,float y,float r,float angle,float alpha,float width=1)=>Sprite(Magic,cell,3,x,y,r,angle,alpha,width);
        void Divine(int cell,float x,float y,float r,float angle,float alpha,float width=1)=>Sprite(Ascension,cell,4,x,y,r,angle,alpha,width);
        internal void Target(AstralPose p){
            float shake=flash*S(t*67)*.09f;
            Divine(14,2.32f+shake,.26f,.73f+.14f*flash,shake,.77f+flash);
        }
        void Roam(AstralPose p,out float x,out float y){
            float behind=p.Right?-1:1;
            fade=1;
            switch(Kind){
                case 1:x=behind*(2.17f+.42f*S(t*1.21f));y=1.23f+.53f*S(t*1.83f);break;
                case 2:x=2.43f*C(t*1.28f);y=1.89f+.31f*S(t*1.28f)+x*.17f;break;
                case 3:
                    float phase=t*.85f;fade=Sat(Abs(C(phase))*5);
                    x=behind*(C(phase)>0?1:-1)*(1.91f+.32f*S(phase*3));y=1.41f+.42f*C(t*2.4f);break;
                case 4:x=behind*(1.72f+.57f*S(t*2.1f));y=p.Air?.73f:p.Foot+.57f+.21f*Abs(S(4.2f*t));break;
                default:x=behind*(1.87f+.68f*S(.87f*t));y=1.64f+.29f*C(t*1.64f);break;
            }
            // Scale the actual resting path with the slider as well as applying the hard tether.
            float reach=settings.Leash;
            x*=reach*.34f; y+=(reach-3.2f)*(Kind==4 && !p.Air?0:.24f);
            if(settings.Anchor==1)x=-Abs(x);else if(settings.Anchor==2)x=Abs(x);
            else if(settings.Anchor==3){x*=.21f;y=reach*.82f+.17f*C(t*1.74f);}
        }
        internal int Advance(int kind,AstralPose p,float dt,bool target,float ax,float ay,
                             JudgementClock live=null,float now=0){
            Body.Count=Magic.Count=Ascension.Count=0;
            if(kind<1 || kind>5){Reset();return 0;}
            if(kind!=Kind){Reset();Kind=kind;side=p.Right?1:-1;X=p.X-settings.Leash*.74f*side;Y=p.Y+1.48f;rest=.28f/settings.Rate;}
            dt=Max(0,Min(dt,.1f));t+=dt;rest-=dt;localTime+=dt;flash=Max(0,flash-dt*5);
            int row=settings.Tint==0?0:14;Body.Row=Magic.Row=Ascension.Row=row;
            float dx=X-p.X,dy=Y-p.Y;
            bool punish=(live??rehearsal).Enter(state==5,settings.Has(PactOptions.Judgement) && !suppress,
                                                  live==null?localTime:now);
            bool awake=state==3 && settings.Has(PactOptions.Ascend);
            if(awake && last!=3 && !suppress){empower=true;if(!Finisher && Casting)Cancel();}
            if(!awake && !Casting)empower=false;
            if(suppress)empower=false;
            if(!target && Casting && !CeremonyOnly)Cancel();
            if(punish || (target && !Casting && (rest<=0 || empower))){
                mode=punish?2:awake || empower?1:0;empower=false;
                CeremonyOnly=!target;cast=0;Beat=0;
                rest=Interval[kind]/(settings.Rate*(1+.16f*combo));
                if(punish)rest=Max(rest,1.45f);
                AimX=target?ax:p.Kill?p.TargetX:p.X+side*1.87f;AimY=target?ay:p.Kill?p.TargetY:p.Y;
            }
            last=state;
            if(target && !CeremonyOnly && (!Casting || (kind<4 && !Finisher) || cast<.24f)){AimX=ax;AimY=ay;}
            float dir=target?(ax>X?1:-1):p.Right?1:-1;
            if(!Casting || cast<.1f)side=dir;
            Roam(p,out float tx,out float ty);
            // A nearby target wakes the pet immediately, including while its owner remains still.
            Nap=target || Casting?0:sleep;
            if(Nap>0){
                float perch=settings.Anchor==3?0:settings.Anchor==1?-1:settings.Anchor==2?1:p.Right?-1:1;
                float y=settings.Anchor==3?settings.Leash*.81f:kind==4?p.Foot+.44f:.62f+.095f*kind;
                tx+=Nap*(perch*(settings.Leash*.68f+.42f*settings.Size)-tx);ty+=Nap*(y+.055f*S(t*1.48f)-ty);
                fade+=(.78f-fade)*Nap;
            }
            if(target){
                fade=1;
                float reach=settings.Leash,dirX=ax-p.X;
                float lead=Max(0,Abs(dirX)-(kind==1?1.25f:2.6f));
                // Stand off to the side when a target is on top of the hero. Never aim the pet at the hero's chest.
                float flank=lead<reach*.53f?(dx<0?-1:1):dirX<0?-1:1;
                tx=flank*Min(reach*.88f,Max(reach*.68f,lead));
                ty=Max(kind==1?.63f:1.65f,Min(2.45f,ay-p.Y+.45f));
            }
            float ease=1-(float)Exp(-dt*(target?8:kind==3?24:5));
            dx+=(tx-dx)*ease;dy+=(ty+.12f*S(t*5)*(1-Nap)-dy)*ease;
            // Cross over the hero while turning, even if the two poses are on opposite sides.
            float clearance=Min(2.75f,settings.Leash*.71f);
            if(Abs(dx)<clearance)dy=Max(dy,clearance-dx*dx/clearance);
            float tether=Min(1,settings.Leash/(float)Sqrt(dx*dx+dy*dy+.0001f));
            X=p.X+(dx*=tether);Y=p.Y+(dy*=tether);
            if(Casting)cast+=dt*(Finisher?1:settings.Rate);
            int hit=0;var times=(Finisher?Final:mode==1?Ascended:Beats)[kind];
            if(Casting && Beat<times.Length && cast>=times[Beat]){hit=++Beat;flash=1;}
            if(Casting && cast>times[times.Length-1]+.32f){cast=-1;mode=0;CeremonyOnly=false;}
            bool ready=Casting && cast<times[times.Length-1]+.05f;
            float h=(kind==2?.66f:.60f)*(1+.031f*S(t*4.8f)+.09f*combo)*settings.Size;
            h*=1-Nap*(.19f+.031f*S(t*1.48f));
            float center=dx+(ready?side*(kind==1?.44f:.36f):0);
            if(awake || mode!=0){
                Sprite(Body,8+kind,4,center,dy,h*(1.54f+.12f*flash),.075f*S(t*3),fade,side);
            }else{
                float u=ready?.75f:.25f,v=1-(kind-.5f)/5;
                float nod=.022f*S(3*t)*(1-Nap)-Nap*side*.066f;
                for(int i=-1;i<=1;i+=2)Body.Pair(center+i*h*2,dy+i*nod,0,h,u+side*i*.249f,v-.099f,v+.099f,0,ready?.65f:0,i<0?0:1,settings.Alpha*fade);
            }
            AscendedBody=awake || mode!=0;
            if(!Casting){
                if(Nap<.99f){
                    IdleEffects(center,dy);
                    if(Nap>0)for(int i=0;i<Ascension.Count;i++)
                        Ascension.Vertices[i].Opacity=(byte)(Ascension.Vertices[i].Opacity*(1-Nap));
                }
                return hit;
            }
            float a=AimX-p.X,b=AimY-p.Y,s=cast;
            float angle=(float)Atan2(b-dy,a-dx),tail=Sat((times[times.Length-1]+.32f-s)*4);
            if(Finisher)Judgement(a,b,s,tail);
            else if(mode==1)Exalted(a,b,dx,dy,s,angle,tail,times);
            else Normal(a,b,dx,dy,s,angle,tail,times);
            return hit;
        }
        internal bool AscendedBody {get;private set;}
        void Normal(float a,float b,float dx,float dy,float s,float angle,float fade,float[] times){
            int kind=Kind;
            if(kind==1){
                float length=(float)Sqrt((a-dx)*(a-dx)+(b-dy)*(b-dy))*Sat(s/.34f);
                Spell(0,dx+C(angle)*length*.5f,dy+S(angle)*length*.5f,.66f,angle,Sat(s*9)*Sat((.55f-s)*6),Max(.65f,length/.99f));
                Spell(1,a+side*(s-.52f),b,1.02f,0,Sat((s-.28f)*6)*fade,side);
            }else if(kind==2 || kind==3){
                if(kind==2)Spell(2,dx+side,dy,.69f,s*5,Sat(s*6)*fade);
                for(int i=0;i<times.Length;i++){
                    float f=(s-times[i]+.33f)/.33f;
                    if(f<0 || f>1.45f)continue;
                    float arc=(kind==2?.24f:.95f)*(i%2==0?1:-1),q=Sat(f);
                    Spell(kind==2?3:4,dx+(a-dx)*q,dy+(b-dy)*q+S(q*3.14159f)*arc,.64f,angle+arc*C(q*3.14159f)*side*.63f,Sat(f*5)*Sat((1.45f-f)*3));
                }
                if(kind==3)Spell(5,a,b,.58f+s*.51f,angle,Sat((s-.37f)*5)*fade);
            }else if(kind==4){
                float q=Sat(s/.53f);Spell(7,a,b-.46f,.74f+.51f*q,0,Sat(s*7)*fade);
                Spell(6,a,b-1+q,1.17f*q,.07f*S(t*11),Sat(s*4)*fade);
                Spell(7,a,b,.65f+1.7f*(s-.49f),0,Sat((s-.5f)*6)*fade);
            }else{
                float f=Sat(s/.91f);Spell(8,a,b,.34f+.93f*f*f,s*3,Sat(s*5)*fade);
                Spell(2,a,b,1.98f-1.32f*f,-s*6,Sat(s*5)*fade);
                if(s>.9f)Spell(8,a,b,.65f+(s-.9f)*6,s*4,fade);
            }
        }
    }
}
