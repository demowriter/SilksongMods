using System;
using StarColor;

static class PactTests
{
    static void Check(bool ok,string condition){if(!ok)throw new Exception(condition);}
    public static void Run(){
        var options=new PactOptions();var sample=new AstralPose{Right=true};
        var expected=new[]{new[]{8,10,9,12,15},new[]{12,16,15,18,21},new[]{21,24,24,27,31}};
        foreach(int hz in new[]{15,30,60,120,240})for(int k=1;k<=5;k++)for(int mode=0;mode<3;mode++){
            var f=new FamiliarFlight();int total=0;
            f.Set(options,mode==0?0:mode==1?3:5,0);
            for(int i=0;i<hz*1.26f;i++){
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
