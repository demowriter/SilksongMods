using System;
using static System.Math;

namespace StarColor
{
    // Independent virtual clock. Never call Play, change a Rigidbody, or synthesize input.
    internal sealed class AstralRehearsal
    {
        internal string Clip {get;private set;}="Idle";
        internal float Progress {get;private set;}
        internal int Act {get;private set;}
        float age,x;
        int selected=-1;
        static readonly float[] Length={0,1.4f,1.08f,1.15f,.78f,.77f,1.24f,1.07f,.94f,1.04f,1.32f,4.9f};
        internal void Step(int choice,float dt,ref AstralPose pose){
            if(choice<0 || choice>=Length.Length)choice=0;
            if(selected!=choice){age=x=0;selected=choice;Act=Max(1,choice);}
            if(age>=Length[Act]){age-=Length[Act];if(choice==0)Act=Act%11+1;}
            float old=age;age+=dt;
            float f=Min(1,age/Length[Act]);
            bool At(float t)=>old<t && age>=t;
            var p=new AstralPose{Rehearsal=true,Right=true,Top=1.43f,Foot=-.78f,Focus=true,LookX=2.2f,LookY=.36f};
            Progress=f;Clip="Idle";
            switch(Act){
                case 2:Clip="Sprint";p.Sprint=true;p.Vx=10;Progress=f*3%1;break;
                case 3:
                    p.Jump2=f>.41f && f<.71f;p.Air=f<.91f;
                    Clip=!p.Air?"Land":p.Jump2?"Double Jump":f<.41f?"Airborne":"Fall";
                    Progress=!p.Air?(f-.91f)/.09f:p.Jump2?(f-.41f)/.30f:f<.41f?f/.41f:(f-.71f)/.2f;
                    p.Y=p.Air?1.1f*(float)Sin(f*PI/.91f):0;p.Vy=5*(float)Cos(f*PI/.91f);p.Vx=3;break;
                case 4:Clip="Dash";p.Dash=f<.65f;p.Vx=p.Dash?18:0;break;
                case 5:Clip="Slash";p.Strike=f<.62f;p.Contact=At(.22f);break;
                case 6:Clip="Charge Up";p.Charge=f<.65f;p.Charged=!p.Charge;Progress=Min(1,f*1.45f);break;
                case 7:Clip=f<.28f?"UpSlash":"Slash_Charged";p.Charged=f<.28f;p.Strike=f>=.28f && f<.78f;
                    p.Heavy=At(.30f);p.Contact=At(.43f);Progress=Max(0,(f-.28f)/.72f);break;
                case 8:Clip="Recoil";p.Hurt=At(.12f);p.Hit=Max(0,1-f*1.7f);p.Critical=true;break;
                case 9:Clip=f<.34f?"Parry Stance":"Parry Clash";p.Danger=f<.37f;p.Parry=At(.36f);break;
                case 10:Clip="BindCharge Ground";p.Binding=p.Cast=f<.74f;break;
                case 11:
                    // Show all six phases without depending on any real boss or health event.
                    p.Preview=3+Min(5,(int)(f*6));p.Contact=At(1.72f)||At(1.9f)||At(2.14f)||At(4.10f);
                    p.Heavy=At(2.5f);p.Critical=p.Preview==7;p.Kill=p.Boss=At(4.10f);p.Full=p.Preview==6;
                    break;
            }
            x+=p.Vx*dt;p.X=x;p.TargetX=x+1.85f;p.TargetY=p.Y+.15f;pose=p;
        }
    }
}
