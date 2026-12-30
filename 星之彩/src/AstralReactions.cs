using System;
using static System.Math;

namespace StarColor
{
    // Event particles use their own bounded budget so a standing aura cannot starve an attack.
    internal sealed class AstralReactions
    {
        const int Limit=40;
        struct Speck
        {
            internal int Source, Cell;
            internal float X,Y,Dx,Dy,Angle,Spin,Age,Life,Size,Zone;
        }
        readonly Speck[] pool = new Speck[Limit];
        internal readonly AstralStrip Spray = new AstralStrip(Limit,1);
        internal readonly AstralStrip Veil = new AstralStrip(1,1) { Row=FxConfig.ScreenRow };
        int count, serial, lastMask;
        bool attacking, casting;
        float travel, lastX, lastY, hit, slash, rush, recovery;
        internal int ScreenMode { get; private set; }
        internal void Clear()
        {
            count=serial=lastMask=Spray.Count=Veil.Count=ScreenMode=0;
            attacking=casting=false;
            travel=hit=slash=rush=recovery=0;
        }

        void Emit(AstralPose p, FxConfig fx, bool attack, bool fast, float dx, float dy,float amount=1,bool hitPoint=false)
        {
            if(amount<=0)return;
            int style=attack ? fx.Strike : fx.Steps;
            float power=fx.AuraIntensity*.01f*amount;
            int n=attack ? Min(17,Max(3,(int)((p.Heavy?13:8)*power))) : 1;
            float scale=fx.AuraScale*.01f;
            float direction=attack ? (p.Right?1:-1) : (p.Vx<0?-1:1);
            for (int j=0;j<n;j++) {
                if (count==Limit && !attack) return;
                // At capacity, replace an older sample. A held attack never queues more volleys.
                int index=count<Limit ? count++ : serial%Limit;
                float u=(++serial*.618034f)%1, v=(serial*.414214f)%1;
                float fan=(j+.5f)/n-.5f;
                float angle=fan*(p.Heavy ? 4.15f : 2.66f)+.44f+(u-.5f)*.29f;
                float speed=(2.7f+4.8f*v)*(p.Heavy?1.34f:1);
                int cell=style==0 ? 2 : style==1 ? 6+serial%2 : style==2 ? 3+serial%3 : style==3 ? 8 : 0;
                bool ripple=style==4 && !attack && !p.Air;
                if (ripple) cell=1;
                ref var s=ref pool[index];
                s=new Speck {
                    Source=attack ? FxConfig.AuraStrike : FxConfig.AuraSteps, Cell=cell,
                    X=hitPoint?p.TargetX:p.X+(attack ? .56f*direction : dx-.15f*direction),
                    Y=hitPoint?p.TargetY:p.Y+(attack ? .21f : dy+(p.Air ? .15f : p.Foot)+(ripple?0:.08f+.24f*u)),
                    Dx=attack ? direction*speed*(float)Cos(angle) : ripple?0:-direction*(fast?2.9f:1.3f)*v,
                    Dy=attack ? speed*(float)Sin(angle) : ripple ? 0 : .73f+u*(fast?2.5f:1.37f),
                    Life=(style==3?.14f:style==1?.63f:.39f)+.18f*u,
                    Angle=style==2 || ripple ? 0 : v*6.28f,
                    Spin=ripple?0:style==2?.19f:(u-.5f)*8,
                    Size=scale*(attack?.23f:.16f)*(.75f+.62f*v)*(p.Heavy?1.44f:1),
                    Zone=fx.SplitMode==0 ? 0 : u
                };
            }
        }

        internal void Step(AstralPose p, FxConfig fx, float dt,Divinity aura=null)
        {
            int mask=fx.AuraMask & FxConfig.Reactions;
            if (!fx.Border) mask &= ~FxConfig.AuraScreen;
            if (mask==0) { if (lastMask!=0) Clear(); return; }
            float dx=p.X-lastX,dy=p.Y-lastY;
            if ((lastMask!=0 && (Abs(dx)>6 || Abs(dy)>6)) || dt<0 || dt>.1f) { Clear();dt=0; }
            if (lastMask==0 || dt==0) dx=dy=0;
            lastX=p.X;lastY=p.Y;
            // A held input that crosses a scene boundary is not a new attack.
            bool strike=p.Heavy || p.Custom || p.Swing || (lastMask!=0 && ((p.Strike && !attacking) || (p.Skill && !casting)));
            attacking=p.Strike;casting=p.Skill;
            bool fast=p.Dash || p.Sprint || Abs(p.Vx)>11;
            if ((lastMask & mask & FxConfig.AuraSteps)==0) travel=0;
            if ((lastMask & mask & FxConfig.AuraScreen)==0) hit=slash=rush=0;
            lastMask=mask;
            // A held editor pose is a preview, never a stream of real attack events.
            recovery=Max(0,recovery-dt);
            if (p.Preview!=0 || (recovery>0 && !p.Heavy)) strike=false;
            if (strike) recovery=.065f; // An original slash and its custom follow-up can arrive on adjacent frames.
            float density=aura?.Density??1;
            bool contact=fx.Design.Has(2) && p.Contact && p.Preview==0;
            if ((mask & FxConfig.AuraStrike)!=0 && density>.02f){
                if(contact)Emit(p,fx,true,fast,0,0,density*fx.Design.Gain(9)*(p.Kill?1.6f:1.14f),true);
                else if(strike){
                    // Keep the first swipe visible while the idle particle budget is still recovering.
                    float amount=fx.Form>=AstralForm.Rlyeh?Max(.46f,density*.58f):density*(fx.Design.Has(2)?.36f:1);
                    Emit(p,fx,true,fast,0,0,amount*fx.Design.Gain(9));
                }
            }
            if (density>.02f && (mask & FxConfig.AuraSteps)!=0 && p.Preview==0 && (fast || !p.Air) && Abs(dx)>.0001f) {
                float distance=(float)Sqrt(dx*dx+dy*dy);
                float stride=(fx.Steps==4?.98f:fast?.30f:.56f)/Max(.23f,density*fx.AuraIntensity*.01f);
                travel+=distance;
                for (int i=0;i<5 && travel>=stride;i++) {
                    travel-=stride;
                    float back=Min(1,travel/distance);
                    Emit(p,fx,false,fast,-dx*back,-dy*back,fx.Design.Gain(8));
                }
                if (travel>=stride) travel%=stride;
            }
            Spray.Count=0;
            for (int i=count-1;i>=0;i--) {
                ref var s=ref pool[i];
                s.Age+=dt;
                if (s.Age>=s.Life || (mask&s.Source)==0) { pool[i]=pool[--count]; continue; }
                float t=s.Age/s.Life;
                float ease=s.Age*(1-.46f*t);
                float x=s.X-p.X+s.Dx*ease,y=s.Y-p.Y+s.Dy*ease;
                if (s.Cell!=1) y-=s.Age*s.Age*1.35f;
                float r=s.Size*(s.Cell==1 ? 1.8f+3*t : s.Cell==8 ? 2.5f : 1.08f-.44f*t);
                float a=s.Angle+s.Spin*s.Age;
                float alpha=Min(1,1.38f*(1-t))*(s.Cell==8 && t>.32f && t<.5f?.27f:1);
                Spray.Row=s.Source==FxConfig.AuraSteps ? FxConfig.StepsRow : FxConfig.StrikeRow;
                Spray.Quad(x,y,r,a,s.Zone,1-t,alpha,(s.Cell%3+.5f)/3,(2-s.Cell/3+.5f)/3,.163f);
            }
            Veil.Count=ScreenMode=0;
            if ((mask & FxConfig.AuraScreen)==0) return;
            hit=p.Hurt ? 1 : Max(0,hit-dt*1.92f);
            slash=strike ? (p.Heavy?1:.78f) : Max(0,slash-dt*2.82f);
            rush=Max(0,Min(1,rush+dt*(fast?10:-4.6f)));
            // One composited layer. Never stack fullscreen passes for concurrent events.
            int mode=fx.IdleScreen;
            float amp=mode==0?0:.38f*(1-.56f*(aura?.Sleep??0));
            if (rush>0 && fx.FastScreen!=0) { mode=fx.FastScreen;amp=.86f*rush; }
            if (slash>0 && fx.StrikeScreen!=0) { mode=fx.StrikeScreen;amp=slash; }
            if (hit>0 && fx.HurtScreen!=0) { mode=fx.HurtScreen;amp=hit; }
            if (p.Preview==2) { mode=fx.StrikeScreen;amp=1; }
            if(aura!=null && aura.Screen>=0 && hit==0){mode=aura.Screen;amp=Max(amp,.42f);}
            if (mode==0 || amp<=0) return;
            ScreenMode=mode;
            // Tag the screen pass with the last palette row. These positions are clip space.
            float coverage=fx.ScreenOpacity*.01f*amp*(mode==fx.IdleScreen && hit+slash+rush==0?1:fx.Design.Gain(10));
            Veil.Pair(-1,0,0,1,0,0,1,0,amp,mode/255f,coverage);
            Veil.Pair(1,0,0,1,1,0,1,0,amp,mode/255f,coverage);
        }
    }
}
