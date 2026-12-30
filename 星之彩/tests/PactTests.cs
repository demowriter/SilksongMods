using System;
using StarColor;

static class PactTests
{
    static void Check(bool ok,string condition){if(!ok)throw new Exception(condition);}
    static void Pace(){
        foreach(int hz in new[]{15,30,60,120,240})for(int k=1;k<=5;k++){
            var pet=new FamiliarFlight();var options=new PactOptions();
            Check(Math.Abs(options.Leash-4.6f)<.001f && Math.Abs(options.Search-10.5f)<.001f && options.Rate==1.5f,"device defaults");
            pet.Set(options,0,0);
            int total=0,count=0;
            var pose=new AstralPose{Right=true};
            for(int i=0;i<hz*60;i++){
                int beat=pet.Advance(k,pose,1f/hz,true,2,0);
                if(beat==1)count++;
                if(beat>0)total+=pet.Power;
                if(i>hz)Check(pet.X*pet.X+pet.Y*pet.Y>6.2f,"close target keeps companion off the player");
            }
            double before=60/new[]{1,1.48,1.77,1.85,2.10,2.44}[k];
            Check(count>before*1.36 && count<before*1.55,"faster volley "+k+" at "+hz);
            Check(Math.Abs(total/(before*new[]{0,8,10,9,12,15}[k])-1)<.12,"damage budget "+k+" at "+hz);
            if(hz==60)Console.WriteLine($"Pet {k} at 60Hz / 60s: {count} volleys, {total} damage");
        }
    }
    static void JudgmentCooldown(){
        var pet=new FamiliarFlight();var clock=new FamiliarFlight.JudgementClock();
        var pose=new AstralPose{Right=true};var options=new PactOptions();
        bool Attempt(int kind,int phase,float now){
            pet.Set(options,phase,0);
            pet.Advance(kind,pose,1f/60,true,2,0,clock,now);
            return pet.Finisher;
        }
        Check(Attempt(1,5,0),"first judgment");
        pet.Reset();Attempt(2,0,1);
        Check(!Attempt(2,5,1.2f),"changing companion must respect judgment cooldown");
        pet.Reset();Attempt(2,0,3.7f);
        Check(Attempt(2,5,3.81f),"next judgment after cooldown");
    }
    public static void Run(){
        Pace();JudgmentCooldown();
        var options=new PactOptions();var sample=new AstralPose{Right=true};
        var expected=new[]{new[]{5,7,6,8,10},new[]{8,11,10,12,14},new[]{21,24,24,27,31}};
        foreach(int hz in new[]{15,30,60,120,240})for(int k=1;k<=5;k++)for(int mode=0;mode<3;mode++){
            var f=new FamiliarFlight();int total=0;
            f.Set(options,mode==0?0:mode==1?3:5,0);
            for(int i=0;i<hz*(mode==2?1.26f:.93f);i++){
                if(f.Advance(k,sample,1f/hz,true,2,0)!=0)total+=f.Power;
                Check(f.X*f.X+f.Y*f.Y<=options.Leash*options.Leash+.001f,"leash");
            }
            Check(total==expected[mode][k-1],"damage at "+hz+" / "+k+" / "+mode);
            f.Cancel();Check(!f.Finisher && !f.AscendedBody && !f.Casting,"cancel clears form and finisher");
        }
        var d=new FxConfig();d.Design.V[131]=1;
        var stage=new Divinity();
        stage.Step(new AstralPose{Heavy=true,Evade=true,Charged=true},d,.01f);
        Check(stage.State!=3,"dodge or heavy counted as parry");
        stage.Step(new AstralPose{Parry=true},d,.01f);Check(stage.State==3,"parry");
        for(int i=0;i<360;i++)stage.Step(new AstralPose{Full=true},d,1f/60);
        Check(stage.State==3,"held full silk");
        stage.Step(sample,d,.03f);Check(stage.State!=3,"silk spent");
        Console.WriteLine("PASS familiar attacks and cancellation, 15–240 Hz, distinct silk and counter signals");
    }
}
