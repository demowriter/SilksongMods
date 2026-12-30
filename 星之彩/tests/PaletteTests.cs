using System;
using System.IO;
using System.Linq;
using StarColor;

static class PaletteTests
{
    static int checks;
    static void Require(bool valid,string message){
        if(!valid)throw new Exception(message);
        checks++;
    }
    static void TestLooks(string path){
        var p=new Palette{Quality=3};
        var h=new LookHistory();h.Start(p);
        for(int i=0;i<15;i++){
            AstralPresets.Equip(p,(AstralForm)i);h.Record(p);
            if(p.Fx.Form>=AstralForm.Rlyeh){
                var layers=p.Fx.Paint;
                Require(layers.Length==10 && layers.All(layer=>layer.Colors?.Length==4),"complete Old God finishes "+i);
                Require(layers[FxConfig.WingRow-1].Colors[1]!=layers[FxConfig.StrikeRow-1].Colors[1],"distinct blade and wings "+i);
                var phases=p.Fx.Design.V;
                Require(phases[AstralDesign.Phase+36]==118 && phases[AstralDesign.Phase+56]==136,"peak particle limits "+i);
            }
            int k=p.AddSlot(new Look(p.Current,p.Fx,"外观 "+i));
            Require(k==i && p.Slots[k].Effects.Form==(AstralForm)i,"dynamic look "+i);
            var code=Palette.ShareLook(p.Current,p.Fx);
            Require(Palette.ImportLook(code,out var v,out var fx) && fx.Design.Quality==0 &&
                fx.Serialize()==p.Fx.Serialize() && v.SequenceEqual(p.Current),"full look "+i);
        }
        p.Slots[11].Favorite=true;
        p.Link("skin/Test",p.Current,p.Fx);p.LoadSlot(11);p.Link("Hunter",p.Current,p.Fx);
        p.Fx.Design.V[101]=1;
        Require(p.LinkedEffects("Hunter").Design.V[101]==-1 && p.Slots[11].Effects.Design.V[101]==-1,"snapshot isolation");
        Require(p.ActiveBinding("Hunter",false,"skin/Test",false)=="Hunter" && p.ActiveBinding("Witch",false,"skin/Test",false)=="skin/Test" &&
            p.ActiveBinding("Hunter",false,"skin/Test",true)==null,"crest, skin, editing priority");
        p.MoveSlot(11,4);p.DeleteSlot(1);p.Save(path);var disk=Palette.Read(path);
        Require(disk.Serialize()==p.Serialize() && disk.Slots[3].Name=="外观 11" && disk.Slots[3].Favorite && disk.Quality==3,"paging and ordering");
        Require(disk.LinkedEffects("Hunter").Form==AstralForm.Gate && disk.LinkedEffects("skin/Test").Form==AstralForm.Nucleus,"binding art persistence");
        Require(Palette.ImportLook(Palette.Share(p.Current),out _,out var legacy) && legacy==null,"old code preserves FX");
        string good=Palette.ShareLook(p.Current,p.Fx);
        foreach(string bad in new[]{good+"#",good.Substring(0,good.IndexOf('.')+1),new string('X',Palette.CodeLimit+1),"StarColor-3:AA.AA"})
            Require(!Palette.ImportLook(bad,out _,out _),"invalid full code");
        h.Step(p,true);Require(p.Fx.Form==AstralForm.Forest && p.Quality==3 && p.Slots.Count==14,"undo excludes library and quality");
        h.Step(p,false);Require(p.Fx.Form==AstralForm.Nucleus,"redo");
        for(int i=0;i<30;i++){p.Fx.Design.V[195]=i%8;h.Record(p);}
        int steps=0;while(h.CanUndo){h.Step(p,true);steps++;}
        Require(steps==24,"history bound");h.Record(p);Require(!h.CanRedo,"redo invalidation");
        var device=new Palette{Quality=4,Budget=44,Familiar=6};
        device.Pact.V[0]=PactOptions.Passive|PactOptions.Ascend;device.Pact.V[1]=130;
        device.Pact.V[3]=32;device.Pact.V[4]=70;device.Pact.V[6]=100;
        AstralPresets.Equip(device,AstralForm.Rlyeh);
        Require(device.Pact.V[3]==32 && device.Pact.V[4]==70 && device.Pact.V[6]==100,"equipping leaves custom pet behavior intact");
        var design=device.Fx.Design.V;
        design[AstralDesign.Phase+20]=15;
        string extended=Palette.ShareLook(device.Current,device.Fx);
        Require(extended.StartsWith("StarColor-4:") && Palette.ImportLook(extended,out _,out _),"extended triggers work without custom finish");
        design[AstralDesign.WingPaint]=6;design[AstralDesign.Response+10]=175;
        device.SaveSlot(0);device.Save(path);var saved=Palette.Read(path);
        Require(saved.Pact.V.SequenceEqual(device.Pact.V) && saved.Familiar==6 && saved.Quality==4 && saved.Budget==44,"device settings persist");
        Require(saved.Fx.Serialize()==device.Fx.Serialize() && saved.Slots[0].Effects.Serialize()==saved.Fx.Serialize(),"264-field local save");
        string exported=Palette.ShareLook(saved.Current,saved.Fx);
        Require(Palette.ImportLook(exported,out var palette,out var effects) && effects.Design.Familiar==0 && effects.Pact.V.SequenceEqual(PactOptions.Default),"share excludes local pact");
        var consume=new Palette{Familiar=2};consume.Pact.V[0]=1;consume.LoadLook(palette,effects);
        Require(consume.Familiar==2 && consume.Pact.V[0]==1 && exported==Palette.ShareLook(consume.Current,consume.Fx),"import cannot enable a pet");
        Require(!Palette.ImportLook(exported.Replace("StarColor-4:","StarColor-3:"),out _,out _),"reject malformed prefix");
        var current=p.Fx.Serialize().Split(',');
        Require(FxConfig.Parse(string.Join(",",current.Take(196))).AuraMask==0,"partial extension rejected");
        current[195]="9";Require(FxConfig.Parse(string.Join(",",current)).AuraMask==0,"bad wing");
    }
    static void Main(){
        AstralTests.Run();
        PactTests.Run();
        var s=new Palette();
        Require(!s.Enabled && s.Common==Palette.Off && s.Crest==null,"defaults");
        Require(Palette.Presets.Length==12 && Palette.Presets.Select(x=>x[5]).Distinct().Count()==8,"catalogue");
        for(int i=0;i<Palette.Presets.Length;i++){
            s.Select(i,0);
            Require(s.Common.SequenceEqual(Palette.Presets[i]),"fresh preset "+i);
            Require(Palette.Valid(s.Current) && Palette.CardFor(s.Current[0])==i,"preset "+i);
            s.Write(Palette.Silk,2,0xff1234);
            Require(Palette.ReadAt(s.Current,Palette.Icons)==Palette.Offset(Palette.Silk),"follow silk");
            s.Write(Palette.Icons,3,0x112233);
            Require(s.Current[Palette.Offset(Palette.Icons)+2]==0xff1234,"fork from silk");
            s.Write(Palette.Silk,2,0xabcdef);
            Require(s.Current[Palette.Offset(Palette.Icons)+2]==0xff1234,"isolation");
            s.Reset(Palette.Icons);
            Require(Palette.ReadAt(s.Current,Palette.Icons)==Palette.Offset(Palette.Silk),"reset icon");
            s.Reset(Palette.Silk);
            Require(s.Current.Length==13 && Palette.ReadAt(s.Current,Palette.Icons)==0,"fallback");
            s.Write(Palette.Moves,11,Palette.Outline);
            s.Write(Palette.Hero,11,0x14);
            Require(s.Current[85]==Palette.Outline && s.Current[25]==0x14,"black outline and eyes");
            s.Current[12]=i%4;
            var encoded=Palette.Encode(s.Current);
            Require(s.Current.SequenceEqual(Palette.Parse(encoded)),"round trip");
            for(int part=1;part<=7;part++)s.Write(part,10,(i+part)%4);
            Require(Palette.Valid(s.Current) && (s.Current[13]&127)==127,"all enabled");
            if(i<4)s.SaveSlot(i);
        }
        for(int i=0;i<4;i++){
            s.CrestSlot=i+1;
            Require(s.Crest.SequenceEqual(s.Slots[i].Colors),"equip crest");
            s.LoadSlot(i);
            int main=s.Current[2];
            s.Write(0,2,0x010101);
            Require(s.Crest[2]==main && s.Crest!=s.Current,"slot is a snapshot");
            s.LoadSlot(i);
            Require(s.Current[2]==main && s.Current[12]==i,"restore full slot");
        }
        s.CrestSlot=5;
        Require(s.Crest==Palette.Off && s.Common!=Palette.Off,"original on crest");
        s.Enabled=false;
        Require(s.Crest==null && s.Common==Palette.Off,"master switch");
        s.Enabled=true;
        foreach(var item in new[]{(0,19),(1,-1),(5,8),(6,201),(6,19),(7,101),(10,4),(12,4),(13,127),(25,1<<24),(85,1<<25)}){
            var copy=(int[])s.Current.Clone();
            copy[item.Item1]=item.Item2;
            Require(!Palette.Valid(copy) && Palette.Parse(Palette.Encode(copy))==null,"reject field "+item);
        }
        Require(Palette.Parse("1,2,3")==null && Palette.Parse(new string('a',1400))==null,"bad input");
        var p=new Palette{Enabled=true,Language=2};
        p.Select(3,Palette.Moves);
        Require(Palette.ReadAt(p.Current,Palette.Storm)==Palette.Offset(Palette.Moves),"inherited attack style");
        p.Select(6,Palette.Arts);
        Require(Palette.ReadAt(p.Current,Palette.Storm)==Palette.Offset(Palette.Arts),"inherited Silk Skill");
        p.Write(Palette.Storm,11,Palette.Outline|0x112233);
        Require(p.Current[Palette.Offset(Palette.Storm)+2]==Palette.Presets[6][2],"fork inherited skill");
        p.Reset(Palette.Arts);
        Require(Palette.Independent(p.Current,Palette.Storm) && Palette.ReadAt(p.Current,Palette.Dart)==Palette.Offset(Palette.Moves),"reset family");
        Require(AttackFamily.Classify("Super Jump Needle Throw",15)==Palette.Claw &&
            AttackFamily.Classify("ParryDash Dmg",8)==Palette.Parry && AttackFamily.Classify("Silk Charge DashBurst",8)==Palette.Dart &&
            AttackFamily.Classify("Dash Slash",8)==Palette.Dash && AttackFamily.Abyss("VoidSpearArt/Draw")==Palette.Spear,"skill names");
        for(int a=0;a<8;a++)for(int b=-1;b<8;b++){
            int mix=Palette.Mix(a,b,99);
            p.Write(0,5,mix);
            Require(Palette.Valid(p.Current) && Palette.Primary(mix)==a && Palette.Secondary(mix)==(a==b?-1:b)
                && Palette.Blend(mix)==(a==b || b<0?0:99),"mix "+a+"/"+b);
        }
        foreach(int bad in new[]{8,72,16,16|100<<7,0x110000,-1}){
            p.Write(0,5,bad);
            Require(!Palette.Valid(p.Current),"bad mix "+bad);
        }
        p.Write(0,5,Palette.Mix(0,7,1));
        for(int part=1;part<=Palette.Parts;part++)p.Select(part%12,part);
        p.Current[12]=3|Palette.Cloak|Palette.Critical|Palette.FullSilk|Palette.Pulse|(359<<8);
        string share=Palette.Share(p.Current);
        Require(Palette.Import(" "+share+"\n").SequenceEqual(p.Current),"share roundtrip");
        foreach(string junk in new[]{null,"StarColor-2:!",new string('x',8000),"StarColor-2:MTAx",share.Replace("-2:","-1:")})
            Require(Palette.Import(junk)==null,"invalid share");
        p.Current[12]+=256;
        Require(!Palette.Valid(p.Current),"reject hue 360");
        p.Current[12]-=256;
        p.Link("Hunter",p.Current);
        p.Write(0,2,12345);
        Require(p.Resolve("Hunter",true,false)[2]!=12345 && p.Resolve("Hunter",true,true)[2]==12345,"edit isolation");
        p.Link("VoidCrestV1",Palette.Off);
        Require(p.Resolve("VoidCrestV2",true,false)==Palette.Off || p.Resolve("VoidCrestV2",true,false)[0]==Palette.Original,"shared forms");
        Require(p.Resolve("VoidCrest",false,false)==p.Current && p.Resolve("Wanderer",true,false)==p.Current,"no plugin or link");
        p.Enabled=false;
        Require(p.Resolve("Hunter",true,false)==Palette.Off,"master switch overrides link");
        p.Enabled=true;
        Require(!Palette.ValidKey("crest\nname") && !Palette.ValidKey(new string('z',121)),"bad key");
        string path=Path.Combine(Path.GetTempPath(),"StarColor-"+Guid.NewGuid()+".pal");
        try{
            s.Save(path);
            string previous=s.Serialize();
            s.CrestSlot=0;
            s.Save(path);
            Require(Palette.Read(path).Serialize()==s.Serialize() && Palette.Read(path+".bak").Serialize()==previous,"save and backup");
            p.Save(path);
            Require(Palette.Read(path).Serialize()==p.Serialize(),"bindings and options persist");
            var old=new Palette{Enabled=true,CrestSlot=1};
            old.Write(7,1,0x234567);
            var card=old.Current.Take(98).ToArray();
            card[13]=0x50410040;
            var lines=old.Serialize().Replace("\r","").TrimEnd().Split('\n');
            lines[0]="StarColor 1";lines[1]="0,1,1";lines[2]=lines[14]=Palette.Encode(card);
            File.WriteAllLines(path,lines);
            var migrated=Palette.Read(path);
            Require(migrated.Fx.SplitMode==0 && migrated.Fx.AuraMask==0,"legacy fx defaults");
            p.Fx.SplitMode=FxConfig.SplitLinear;p.Fx.SplitAngle=45;p.Fx.SplitOffset=-15;p.Fx.SplitSoftness=12;
            p.Fx.SplitSeam=50;p.Fx.SplitWorldLock=true;p.Fx.SplitApplyMoves=true;p.Fx.ApplyZoneBPreset(2);
            p.Fx.AuraMask=FxConfig.AuraDrip|FxConfig.AuraFlame;p.Fx.AuraIntensity=140;p.Fx.AuraScale=110;
            p.Fx.Paint[FxConfig.WingRow-1].CopyColors(Palette.Presets[7],0);
            p.Fx.Paint[FxConfig.EyeRow-1].Style=4;
            p.Fx.Paint[FxConfig.HaloRow-1].Glow=83;
            p.Fx.Sigil=2; p.Fx.SigilSize=116; p.Fx.SigilOpacity=71; p.Fx.Form=AstralForm.Tide;
            p.Save(path);
            var reloaded=Palette.Read(path);
            Require(reloaded.Fx.Serialize()==p.Fx.Serialize(),"fx roundtrip");
            Require(migrated.Current.Length==Palette.Full && migrated.Current[Palette.Offset(7)+1]==0x234567 &&
                migrated.Resolve("VoidCrest",true,false).SequenceEqual(migrated.Current) && migrated.Language==0,"legacy upgrade");
            AstralPresets.Equip(p,AstralForm.Chronos);
            p.Fx.Paint[FxConfig.ScreenRow-1].Colors[2]=0x104382;
            p.Fx.Ground=2; p.Fx.InnerSize=77; p.Fx.HurtScreen=5;
            p.Save(path);
            var full=Palette.Read(path);
            Require(full.Fx.Serialize()==p.Fx.Serialize() && full.Current.SequenceEqual(p.Current),"extended FX on disk");
            Require(full.Linked("Hunter").SequenceEqual(p.Linked("Hunter")),"crest snapshot after outfit change");
            Require(Palette.Read(path+".bak").Fx.Serialize()==reloaded.Fx.Serialize(),"previous outfit backed up");
            TestLooks(path);
            File.WriteAllText(path,"corrupt");
            bool rejected=false;
            try{Palette.Read(path);}catch(InvalidDataException){rejected=true;}
            Require(rejected,"reject incomplete file");
        }finally{
            File.Delete(path);
            File.Delete(path+".bak");
            File.Delete(path+".tmp");
        }
        Console.WriteLine("PASS "+checks+" palette checks");
    }
}
