using System;
using System.Runtime.InteropServices;
using StarColor;

static class AstralTests
{
    static void Check(bool ok, string label)
    {
        if (!ok) throw new Exception(label);
    }

    static void Geometry(AstralStrip layer)
    {
        Check(layer.Count <= layer.Vertices.Length && layer.Count % 2 == 0, "vertex count");
        for (int i=0; i<layer.Count; i++) {
            var v=layer.Vertices[i];
            Check(Math.Abs(v.X)<19 && Math.Abs(v.Y)<19, "bounds");
            Check(v.U>=0 && v.U<=1 && v.V>=0 && v.V<=1, "atlas bounds");
        }
        int n=layer.IndexCount;
        for(int i=0;i<n;i++) Check(layer.Indices[i]>=0 && layer.Indices[i]<layer.Count, "index");
    }

    static void ActionRhythm(){
        foreach(int hz in new[]{15,30,60,120,240}){
            var fx=new FxConfig{AuraMask=FxConfig.AuraEye|FxConfig.AuraWings,AuraActionBoost=true,Form=AstralForm.Rlyeh};
            var v=fx.Design.V;v[AstralDesign.Flags]=63;
            var m=new AstralMotion();var d=m.Divine;
            var p=new AstralPose{Top=1.42f,Foot=-.78f,Full=true,Right=true};
            void Advance(int count){for(int i=0;i<count;i++)m.Step(p,fx,1f/hz);}
            Advance(hz*4);
            Check(m.Seal.Vertices[0].Opacity<=46 && m.Sparks.Vertices[0].Opacity<=46,"closed seal and stored silk glint are faint");
            float opened=0,energy=0,rest=1;
            for(int n=1;n<=4;n++){
                p.Swing=true;Advance(1);p.Swing=false;
                p.Strike=true;Advance(hz/6);p.Strike=false;Advance(hz/8);
                Check(d.Flurry==n*.25f && m.Open>opened && m.Energy>energy && d.Rest<rest,"distinct swings gradually reveal outfit");
                Check(!d.Combat && d.State==0 && d.Resonance==0,"misses never build combat resonance");
                opened=m.Open;energy=m.Energy;rest=d.Rest;
            }
            Check(m.Open>.95f && m.Eye.Vertices[0].Opacity>150,"fourth swing reveals iris");
            Advance(hz*4);Check(m.Open<.01f && d.Rest>.97f && d.Flurry==0,"swing recovery");
            p.Strike=true;Advance(hz*2);Check(d.Flurry==0,"held animation is not a new swing");
            p.Strike=false;p.Charge=true;Advance(hz/3);p.Charge=false;Advance(hz);
            Check(m.Impact==0 && m.Open<.02f,"cancel does not create heavy");
            v[155]=10;p.Full=false;p.Dodging=true;Advance(1);
            Check(d.State==2 && !d.Combat,"dodge can trigger visual stage before a clash");
            Advance(hz);Check(d.State==0 && !d.Combat,"holding dodge is not another cue");
            p.Evade=true;Advance(1);Check(d.State==2 && d.Combat,"confirmed evade keeps combat response");
            p=default;m.ResetAction();p.Swing=p.Dodging=true;fx.AuraActionBoost=false;Advance(hz);
            Check(d.Flurry==0 && m.Open==0 && d.State==0,"disabled boost");
            fx.AuraActionBoost=true;p.Preview=3;Advance(hz);Check(d.Flurry==0 && m.Open==0,"preview ignores live attacks");
        }
    }

    static void Repose(){
        static float Extent(AstralMotion motion){
            float limit=0;
            for(int j=0;j<motion.Wings.Count;j++)limit=Math.Max(limit,Math.Abs(motion.Wings.Vertices[j].X));
            return limit;
        }
        foreach(int hz in new[]{15,30,60,120,240})for(int kind=1;kind<=5;kind++){
            float dt=1f/hz;
            var fx=new FxConfig{AuraMask=FxConfig.AuraWings|FxConfig.AuraEye|FxConfig.AuraHalo,
                AuraActionBoost=true,Form=(AstralForm)(9+kind)};
            var v=fx.Design.V;v[AstralDesign.Flags]=63;v[AstralDesign.Signs]=1;
            var m=new AstralMotion();var d=m.Divine;var pet=new FamiliarFlight();
            var p=new AstralPose{Top=1.42f,Foot=-.78f,Full=true,Vy=-1,Right=true};
            void Advance(int frames){
                for(int i=0;i<frames;i++){
                    m.Step(p,fx,dt);pet.Set(fx.Pact,d.State,d.Resonance,d.Sleep);
                    pet.Advance(kind,p,dt,false,0,0);
                }
            }
            Advance(4*hz);float closed=Extent(m);
            Check(d.State==0 && m.Eye.Count==0 && m.Seal.Count==4 && d.Mechanism.Count==0,"full silk at rest seals all eyes");
            Check(d.Rest>.98f && d.Sleep>.98f && closed<1.7f && d.Density<.21f,"wings and particles settle on the ground");
            Check(pet.Nap>.98f && pet.Body.Count==4 && pet.Ascension.Count==0,"companion settles");
            Check(Math.Abs(pet.X-p.X)>3.35f,"sleep outside the mantle");
            pet.Advance(kind,p,dt,true,2,0);Check(pet.Nap==0 && pet.Casting,"target wakes resting familiar");
            p.Critical=true;Advance(hz);Check(d.State==0 && m.Open<.01f,"low health does not pin wrath");
            p.Critical=false;p.Vx=6;Advance(hz);Check(d.Sleep<.01f && d.Rest>.48f && m.Open<.01f,"walking carries closed wings");
            p.Dash=true;Advance(hz/4);Check(m.Open>.3f,"brief dash glance");p.Dash=false;p.Vx=0;
            p.Focus=true;p.LookX=7;Advance(hz);Check(d.State==0,"distant gaze stays at rest");
            p.LookX=3;Advance(hz);Check(d.State==1 && m.Open>.6f && d.Mechanism.Count>0,"nearby threat opens satellites");
            float alert=Extent(m);Check(alert>closed*1.32f,"alert visibly unfolds the wings");
            p.Charged=true;Advance(hz);float drawn=Extent(m);
            Check(drawn<alert && m.Open>.89f,"charge coils feathers around the iris");
            p.Charged=false;p.Heavy=p.Contact=true;Advance(1);p.Heavy=p.Contact=false;Advance(hz/7);
            Check(d.State==3 && m.Open>.98f && Extent(m)>drawn*1.6f,"full silk heavy attack blooms");
            p.Critical=true;Advance(1);Check(d.State==4,"combat wrath remains available");
            p.Focus=false;Advance(8*hz);
            Check(d.State==0 && d.Sleep>.98f && m.Open<.01f && Extent(m)<1.7f && d.Mechanism.Count==0,"return after combat with critical and full silk");
            p.Critical=false;v[165]=12;Advance(hz);Check(d.State==3 && m.Open>.99f,"explicit full silk trigger stays literal");
            v[165]=3;p.Preview=3;Advance(hz);Check(d.State==0 && d.Rest>.95f && m.Open<.01f,"idle preview");
            p.Preview=6;Advance(hz);Check(d.State==3 && d.Rest<.01f && m.Open>.98f,"forced stage preview");
            p.Preview=0;v[138]=0;Advance(4*hz);Check(Extent(m)<1.6f,"zero spread folds instead of leaving a horizontal bar");
            v[138]=120;Advance(2*hz);Check(Extent(m)>closed*1.5f,"custom idle spread is respected");
            v[138]=66;m.ResetAction();Check(d.Sleep==0 && d.Rest==0 && !d.OldGod,"transition has no stale sleep");
            Advance(hz);long initial=GC.GetAllocatedBytesForCurrentThread();Advance(hz*3);
            Check(GC.GetAllocatedBytesForCurrentThread()==initial,"old god and sleeping companion steady-state allocations");
            fx.Form=AstralForm.Luna;Advance(hz);Check(d.State==3 && d.Sleep==0 && d.Rest==0,"other sets keep full silk behavior");
        }
        Console.WriteLine("PASS 5 Old Gods at 15-240 Hz: fold, gaze, charge, release, disengage, nap, explicit overrides, previews, no hot-loop allocation");
    }

    static void Myths(){
        var fx=new FxConfig{AuraMask=65535,Form=AstralForm.Gate};
        fx.Design.V[131]=63;fx.Design.V[132]=1023;fx.Design.V[101]=10;fx.Design.V[108]=4;
        fx.Design.Quality=2;
        foreach(int hz in new[]{30,60,120,240}){
            var m=new AstralMotion();float dt=1f/hz;
            var p=new AstralPose{Top=1.4f,Foot=-.8f,Right=true};var d=m.Divine;
            for(int n=0;n<hz;n++)m.Step(p,fx,dt);
            Check(d.State==0 && m.Open==0 && m.OtherWing.Count==114 && d.Reflect,"idle / asymmetry / mirror");
            p.Strike=true;m.Step(p,fx,dt);
            Check(d.State==0 && m.Reactions.Spray.Count<=12,"whiff does not grant a hit");
            p.Strike=false;p.TargetX=2;
            for(int h=0;h<3;h++){
                p.Contact=true;m.Step(p,fx,dt);p.Contact=false;
                Check(d.State==(h==2?2:1),"three actual strikes");
                for(int n=0;n<hz/6;n++)m.Step(p,fx,dt);
            }
            p.Parry=true;m.Step(p,fx,dt);p.Parry=false;
            Check(d.State==3 && d.Visions.Count>0,"counter ascends");
            p.Critical=true;m.Step(p,fx,dt);Check(d.State==4 && d.Hue==2,"wrath overrides counter");
            p.Contact=p.Kill=p.Boss=true;m.Step(p,fx,dt);Check(d.State==5,"boss takes priority");
            p=new AstralPose{Binding=true,Top=1.4f};for(int n=0;n<hz;n++)m.Step(p,fx,dt);
            Check(d.Bind>.98f,"clasp while binding");
            p.Preview=4;m.Step(p,fx,dt);Check(d.State==1 && !d.Combat,"preview isolation");
            p.Preview=0;m.Step(p,fx,dt);Check(d.State==0 && !d.Combat,"reset on exit");
            for(int n=0;n<15;n++){
                fx.Form=(AstralForm)n;fx.Design.V[101]=n;fx.Design.V[108]=14-n;fx.Design.V[115]=(n+3)%15;
                p.Dash=p.Air=p.Jump2=p.Evade=n%2==0;p.Binding=false;m.Step(p,fx,dt);
                Geometry(m.Wings);Geometry(m.OtherWing);Geometry(d.Visions);Geometry(d.Rear);Geometry(d.Front);Geometry(m.Sparks);
            }
            long first=GC.GetAllocatedBytesForCurrentThread();
            for(int n=0;n<720;n++){p.Dash=n%13==0;p.Contact=n%9==0;p.Heavy=n%17==0;m.Step(p,fx,dt);}
            Check(first==GC.GetAllocatedBytesForCurrentThread(),"myth traces allocate no managed memory");
            m.ResetAction();Check(d.State<0 && !d.Combat && d.Visions.Count==0,"scene cleanup");
        }
        Console.WriteLine("PASS 15 mixed forms, 10 omens, 6 phases, 4 frame rates, real vs missed hits, parry, bind, boss, preview and allocation limits");
    }

    public static void Run()
    {
        Repose();
        ActionRhythm();
        Myths();
        Check(Marshal.SizeOf<AstralVertex>()==24 && Marshal.OffsetOf<AstralVertex>("U").ToInt32()==16, "D3D11 stream");
        var fx=FxConfig.Parse("#FX:5,264,0,26,45,0,0,3,2,88,105,100,1");
        Check(fx.AuraMask==88 && fx.SplitMode==5, "old settings");
        Check(FxConfig.Parse("#FX:5,264,0,26,45,0,0,3,2,88,105,100,1,0").AuraMask==88, "retired style keeps selections");
        Check(FxConfig.Parse("#FX:0,0,0,8,35,0,0,0,0,128,100,100,1,1").AuraMask==
              (FxConfig.AuraEye|FxConfig.AuraHalo), "old crown carries its eye");
        PieceTest();
        NewOutfits();
        OutfitTest();
        fx.EquipAstral();
        Check(fx.AuraMask==(FxConfig.AstralMask|FxConfig.AuraSigil) && fx.SplitMode==0 && fx.AuraActionBoost, "astral preset");
        foreach(int fps in new[]{30,60,120,240}) {
            float dt=1f/fps;
            ParticleTest(dt, fps);
            var m=new AstralMotion();
            var p=new AstralPose{Top=1.5f};
            fx.EquipAstral();
            for(int i=0;i<fps;i++)m.Step(p,fx,dt);
            Check(m.Wake.Strip.Count==0 && m.Open==0 && m.Seal.Count==4 && m.Eye.Count==0, "idle seal");
            Check(m.Wings.Count==228 && m.Crown.Count==4 && m.Sparks.Count==112 && m.Sigil.Count==4, "full meshes");
            p.Charge=true;
            for(int i=0;i<fps/3;i++)m.Step(p,fx,dt);
            Check(m.Open>.22f && m.Open<.75f && m.Energy>.8f, "charge");
            p.Charge=false;
            for(int i=0;i<fps;i++)m.Step(p,fx,dt);
            Check(m.Impact==0 && m.Eye.Count==0 && m.Sigil.Count==4, "cancel reseals without detonation");
            p.Charged=true;
            for(int i=0;i<fps/2;i++)m.Step(p,fx,dt);
            Check(m.Open>.9f && m.Eye.Count==26 && m.Seal.Count==0, "charged gaze");
            float width=Math.Abs(m.Eye.Vertices[0].X);
            p.Charged=false; p.Heavy=true; m.Step(p,fx,dt); p.Heavy=false;
            Check(m.Impact==1 && m.Sigil.Count==8 && Math.Abs(m.Eye.Vertices[0].X)>width*1.25f,"nail art expands");
            for(int i=0;i<fps;i++)m.Step(p,fx,dt);
            Check(m.Impact==0 && m.Eye.Count==0 && m.Seal.Count==4,"recover to seal");
            p.Air=p.Jump2=true;
            for(int i=0;i<fps/12;i++)m.Step(p,fx,dt);
            Check(m.Energy>.7f, "double jump");
            p.Jump2=false;
            fx.SplitMode=FxConfig.SplitLinear;
            fx.SplitWorldLock=false;
            p.Mirrored=true;
            m.Step(p,fx,dt);
            Check(m.Wings.Vertices[0].Zone==255 && m.Wings.Vertices[38].Zone==0, "local split");
            fx.SplitWorldLock=true;
            m.Step(p,fx,dt);
            Check(m.Wings.Vertices[0].Zone==0 && m.Wings.Vertices[38].Zone==255, "world split");
            for(int i=0;i<fps*3;i++){
                p.Vx=i<fps?18:-18;
                p.Vy=3*(float)Math.Cos(i*dt*10);
                p.X+=dt*p.Vx;p.Y+=dt*p.Vy;
                p.Dash=i%fps<fps/4;
                fx.AuraScale=i<fps?50:200;
                m.Step(p,fx,dt);
                Geometry(m.Wings);Geometry(m.Crown);Geometry(m.Eye);Geometry(m.Wake.Strip);Geometry(m.Sparks);
                Geometry(m.Sigil);Geometry(m.Seal);
                if(i==fps-1) Check(m.Wake.Strip.Count>=6 && m.Wake.Strip.Vertices[2].X<0,"right wake");
            }
            Check(m.Wake.Strip.Count>=6 && m.Wake.Strip.Vertices[2].X>0,"left wake");
            p.X+=30;m.Step(p,fx,dt);
            Check(m.Wake.Strip.Count==0, "teleport");
            for(int i=0;i<fps;i++){p.X+=12*dt;m.Step(p,fx,dt);}
            for(int i=0;i<fps;i++)m.Step(p,fx,dt);
            Check(m.Wake.Strip.Count==0,"stop");
            fx.AuraActionBoost=false;p.Cast=p.Heavy=true;p.Hit=1;p.Critical=p.Full=p.Strike=true;
            for(int i=0;i<fps;i++)m.Step(p,fx,dt);
            Check(m.Energy<.01f && m.Impact==0 && m.Eye.Count==0, "boost disabled");
            long memory=GC.GetAllocatedBytesForCurrentThread();
            for(int i=0;i<1200;i++){p.X+=12*dt;m.Step(p,fx,dt);}
            Check(GC.GetAllocatedBytesForCurrentThread()==memory,"per-frame managed geometry allocation");
            fx.AuraMask=FxConfig.AuraHalo;m.Step(p,fx,dt);
            Check(m.Wake.Strip.Count==0 && m.Crown.Count==4 && m.Eye.Count+m.Seal.Count+m.Wings.Count+m.Sigil.Count==0,"halo only");
            fx.AuraMask=FxConfig.AuraEye; m.Step(p,fx,dt);
            Check(m.Crown.Count==0 && m.Seal.Count==4 && m.Sparks.Count==4,"eye only");
            fx.AuraMask=FxConfig.AuraSigil;
            for (int i=0;i<4;i++){
                fx.Sigil=i; fx.SigilSize=155; m.Step(p,fx,dt);
                Geometry(m.Sigil);
                var v=m.Sigil.Vertices[0];
                Check(m.Sigil.Count==4 && m.Sparks.Count==0 && (v.U>.49f)==(i%2==1) && (v.V>.49f)==(i<2),"sigil atlas");
            }
        }
        Console.WriteLine("PASS Astral 30/60/120/240 Hz, config, pose, masks, mesh, no managed allocations in motion loop");
    }

    static void OutfitTest()
    {
        var state = new Palette();
        for (int card=0; card<state.Cards.Length; card++) {
            state.Select(card,0);
            state.Write(Palette.Hero,2,0x123400+card);
        }
        state.SaveSlot(0);
        state.Link("test",state.Current);
        var fx = state.Fx;
        fx.SplitApplyMoves = true;
        int sigils=0, patterns=0;
        for (int i=1; i<=4; i++) {
            var form=(AstralForm)i;
            AstralPresets.Equip(state,form);
            int fullSet=FxConfig.AstralMask | FxConfig.AuraSigil;
            Check(state.Enabled && fx.Form==form && (fx.AuraMask&fullSet)==fullSet &&
                  (fx.AuraMask&FxConfig.ParticleMask)!=0 && fx.AuraActionBoost && fx.SplitApplyMoves,"complete outfit");
            Check(fx.SplitMode!=0 && (patterns&(1<<fx.SplitMode))==0,"distinct split");
            patterns|=1<<fx.SplitMode;
            sigils|=1<<fx.Sigil;
            for(int index=0;index<fx.Paint.Length;index++) {
                var piece=fx.Paint[index];
                if (index < 5) Check(piece.Colors?.Length==4 && piece.Style>=0 && piece.Glow>0 && piece.Speed>0,"authored piece");
                else Check(piece.Colors==null && piece.Style==-1 && piece.Speed==-1 && piece.Glow==-1,"classic outfit resets new layers");
            }
            string saved=fx.Serialize();
            Check(fx.Clone().Serialize()==saved,"outfit round trip");
            var fields=saved.Split(',');
            string legacy=string.Join(",",fields,0,52);
            Check(FxConfig.Parse(string.Join(",",fields,0,53)).Serialize()==saved,"1.2.4 profile retains form and colors");
            Check(FxConfig.Parse(legacy).Form==AstralForm.Astral &&
                  FxConfig.Parse(legacy+",99").Form==AstralForm.Astral,"legacy or unknown formation");
            fx.Paint[0].Colors[1]=0;
            fx.SigilOpacity=10;
            fx.AuraMask=0;
            AstralPresets.Equip(state,form);
            Check(fx.Serialize()==saved,"restore preset without leaking edits");
            foreach (int fps in new[]{30,60,120,240}) {
                var motion=new AstralMotion();
                var particles=new AstralParticles();
                var pose=new AstralPose { Top=1.6f };
                float dt=1f/fps;
                for (int j=0;j<fps*3;j++) {
                    pose.Charged=j>=fps/2 && j<fps;
                    pose.Heavy=j==fps;
                    pose.Dash=j>=2*fps;
                    pose.Vx=pose.Dash?17:0;
                    pose.X+=pose.Vx*dt;
                    motion.Step(pose,fx,dt);
                    particles.Step(pose,fx,dt,motion.Energy,null,motion);
                    Check(motion.Crown.Count==(form==AstralForm.Tempest?8:4),"orbit count");
                    if(j==fps)Check(motion.Sigil.Count==8 && motion.Eye.Count>0,"impact flare");
                    Geometry(motion.Wings); Geometry(motion.Crown); Geometry(motion.Sparks);
                    Geometry(motion.Sigil); Geometry(motion.Wake.Strip); Geometry(particles.Strip);
                }
                long before=GC.GetAllocatedBytesForCurrentThread();
                for (int j=0;j<500;j++) {
                    pose.X+=pose.Vx*dt;
                    motion.Step(pose,fx,dt);
                    particles.Step(pose,fx,dt,motion.Energy,null,motion);
                }
                Check(GC.GetAllocatedBytesForCurrentThread()==before,"outfit motion and particle allocations");
                fx.AuraMask^=FxConfig.AuraWings;
                motion.Step(pose,fx,dt);
                for (int j=0;j<fps;j++) particles.Step(pose,fx,dt,0,null,motion);
                Check(motion.Wings.Count==0 && particles.Strip.Count>0,"independent emitter without wings");
                fx.AuraMask^=FxConfig.AuraWings;
            }
        }
        Check(sigils==15,"distinct sigils");
        AstralPresets.Equip(state,AstralForm.Astral);
        var baseline=new FxConfig { SplitApplyMoves=true };
        baseline.EquipAstral();
        Check(fx.Serialize()==baseline.Serialize() && state.Index==3,"clean return to Astral");
        for (int i=0;i<state.Cards.Length;i++)
            Check(state.Cards[i][Palette.Offset(Palette.Hero)+2]==0x123400+i,"leave hero edits intact");
        Check(Palette.Encode(state.Slots[0].Colors)==Palette.Encode(state.Cards[state.Cards.Length-1]) &&
              Palette.Encode(state.Linked("test"))==Palette.Encode(state.Slots[0].Colors),"profiles and links intact");
        Console.WriteLine("PASS four outfits, independent colors, legacy saves, 30/60/120/240 Hz and no per-frame allocations");
    }

    static void NewOutfits() {
        var state=new Palette();
        int[] ids={0,4,9,8,13};
        for (int i=5;i<10;i++) {
            AstralPresets.Equip(state,(AstralForm)i);
            var outfit=state.Fx;
            string saved=outfit.Serialize();
            Check(outfit.ScreenEnabled && (outfit.AuraMask&0xffc0)==0xffc0 && state.Current[0]==ids[i-5],"complete second collection");
            Check(saved.Split(',').Length==AstralDesign.Classic && outfit.Clone().Serialize()==saved,"new profile round trip");
            Check(FxConfig.Parse(saved.Substring(0,saved.LastIndexOf(','))).AuraMask==0,"partial extension cannot activate legacy attachments");
            foreach (var paint in outfit.Paint) Check(paint.Colors?.Length==4 && paint.Style>=0,"all ten paints authored");
            int key=outfit.LayerKey;
            outfit.Paint[7].Colors[0]=0;
            Check(outfit.Paint[3].Colors[0]!=0 && outfit.LayerKey==key,"editing a color is independent and preserves live meshes");
            outfit.Inner=0;
            Check(key!=outfit.LayerKey,"mixed atlas rebinds in place");
            key=outfit.LayerKey;
            outfit.Form=AstralForm.Astral;
            Check(key!=outfit.LayerKey,"new art changes binding even without changing mask");
            key=outfit.LayerKey;
            outfit.IdleScreen=outfit.HurtScreen=outfit.FastScreen=outfit.StrikeScreen=0;
            Check(!outfit.ScreenEnabled && key!=outfit.LayerKey,"empty veil unloads its texture");
            AstralPresets.Equip(state,(AstralForm)i);
            Check(outfit.Serialize()==saved,"re-equip restores all fields");
        }
        AstralPresets.Equip(state,AstralForm.Astral);
        var old=new FxConfig(); old.EquipAstral();
        Check(state.Fx.Serialize()==old.Serialize(),"classic preset clears extra layers");
        for(int i=5;i<=9;i++) foreach (int fps in new[]{30,60,120,240}) {
            float dt=1f/fps;
            var fx=new FxConfig {Form=(AstralForm)i,AuraMask=FxConfig.AstralMask|FxConfig.Rings|FxConfig.Reactions,
                Sigil=i-1, Inner=10, Ground=12, Steps=i-5, Strike=i-5, IdleScreen=1, StrikeScreen=3,
                FastScreen=5, HurtScreen=4, AuraIntensity=200};
            var m=new AstralMotion(); var rx=m.Reactions;
            var p=new AstralPose{Top=1.6f,Foot=-.71f,X=60,Right=true};
            m.Step(p,fx,dt);
            Check(fx.NewArt && fx.UsesRingPage(true) && !fx.UsesRingPage(false) && m.Orbits.Count==12 && m.Sigil.Count==0,"three rings, one atlas");
            Check(m.Orbits.Vertices[0].Z==FxConfig.SigilRow*.0005f && m.Orbits.Vertices[4].Z==FxConfig.InnerRow*.0005f &&
                m.Orbits.Vertices[8].Z==FxConfig.GroundRow*.0005f && Math.Abs((m.Orbits.Vertices[8].Y+m.Orbits.Vertices[11].Y)*.5f-p.Foot)<.001f,"floor anchor and paints");
            for(int k=0;k<3;k++){
                var v=m.Wings.Vertices[(2-k)*76];
                Check(v.V>1-(k+1)*200/1024f && v.V<1-k*200/1024f,"wing outside assigned art");
            }
            Check(rx.ScreenMode==1 && rx.Veil.Count==4 && rx.Veil.Vertices[0].Span==1 && rx.Spray.Count==0,"idle screen");
            p.Air=p.Sprint=true;p.Vx=18;p.X+=1;m.Step(p,fx,dt);
            Check(m.Orbits.Count==8 && rx.Spray.Count>=4 && rx.ScreenMode==5,"sprint and jump");
            p.Air=false;p.Heavy=true;p.Strike=true;p.Vx=0;m.Step(p,fx,dt);
            Check(m.Orbits.Count==20 && rx.Spray.Count>=32 && rx.ScreenMode==3,"land and attack");
            int burst=rx.Spray.Count;
            p.Heavy=false;p.Hurt=true;m.Step(p,fx,dt);
            Check(rx.Spray.Count==burst && rx.ScreenMode==4 && rx.Veil.Count==4 && rx.Veil.Vertices[3].Span==4,"single hit overlay wins");
            p.Hurt=p.Sprint=false;
            for(int k=0;k<fps;k++)m.Step(p,fx,dt);
            Check(rx.Spray.Count==0 && rx.ScreenMode==1 && m.Orbits.Count==12,"held attack cannot emit forever");
            p.Skill=true;m.Step(p,fx,dt);Check(rx.Spray.Count>0 && rx.ScreenMode==3,"silk skill");
            p.X+=54;m.Step(p,fx,dt);Check(rx.Spray.Count==0 && rx.ScreenMode==1,"teleport clears bursts");
            p.Skill=p.Strike=false;fx.Inner=1;m.Step(p,fx,dt);
            Check(m.Orbits.Count==8 && m.Sigil.Count==4 && fx.UsesRingPage(false),"legacy inner, new outer");
            fx.AuraMask=0;m.Step(p,fx,dt);
            Check(rx.Spray.Count+rx.Veil.Count+m.Orbits.Count+m.Sigil.Count==0 && !fx.ScreenEnabled,"mask clears every layer");
            fx.AuraMask=FxConfig.AstralMask|FxConfig.Rings|FxConfig.Reactions;
            p.Sprint=true;p.Vx=19;p.Preview=2;
            for(int k=0;k<fps;k++)m.Step(p,fx,dt);
            Check(rx.Spray.Count==0 && rx.ScreenMode==3,"editor does not emit repeated attacks");
            p.Preview=0;
            for(int k=0;k<3*fps;k++){
                p.X+=dt*p.Vx;p.Heavy=k%8==0;p.Air=k%35>20;
                m.Step(p,fx,dt);
                Geometry(m.Wings);Geometry(m.Eye);Geometry(m.Crown);Geometry(m.Sparks);Geometry(m.Sigil);
                Geometry(m.Orbits);Geometry(rx.Spray);Geometry(rx.Veil);
            }
            long before=GC.GetAllocatedBytesForCurrentThread();
            for(int k=0;k<600;k++){ p.Heavy=k%7==0;p.X+=dt*p.Vx;m.Step(p,fx,dt); }
            Check(GC.GetAllocatedBytesForCurrentThread()==before && rx.Spray.Count<=160,"action pool is bounded and allocation-free");
        }
        Console.WriteLine("PASS dual rings, landing, movement, slash, skill, hurt priority, preview, transitions and 40-particle cap");
    }
    static void PieceTest()
    {
        var fx=new FxConfig { Sigil=3, SigilSize=130, SigilOpacity=81, AuraMask=FxConfig.AuraHalo };
        var source=Palette.Presets[0];
        for(int i=0;i<fx.Paint.Length;i++) {
            var paint=fx.Paint[i];
            Check(paint.Color(1,source)==source[2],"follow color");
            paint.CopyColors(Palette.Presets[i+1],0);
            paint.Style=i%8; paint.Speed=25+i; paint.Glow=i;
        }
        var other=fx.Clone();
        Check(other.Serialize()==fx.Serialize() && other.AuraMask==FxConfig.AuraHalo,"standalone crown round trip");
        other.Paint[2].Colors[0]=0x010101;
        Check(fx.Paint[2].Colors[0]!=other.Paint[2].Colors[0] && other.Paint[0].Colors[0]==Palette.Presets[1][1],"paint isolation");
        other.Paint[2].Colors=null;
        Check(other.Paint[2].Color(3,source)==source[4] && other.Paint[2].Style==2,"surface independent from color");
        other.Reset();
        Check(other.Serialize()==new FxConfig().Serialize(),"full FX reset");
        var m=new AstralMotion();fx.EquipAstral();m.Step(new AstralPose{Top=1.4f},fx,1f/60f);
        Check(m.Wings.Vertices[0].Z==.0005f && m.Crown.Vertices[0].Z==.001f && m.Seal.Vertices[0].Z==.0015f,
            "component palette rows");
        Check(m.Sparks.Vertices[0].Z==m.Crown.Vertices[0].Z && m.Sparks.Vertices[36].Z==m.Seal.Vertices[0].Z &&
            m.Sparks.Vertices[40].Z==m.Wings.Vertices[0].Z,"accent particles follow owner");
        fx.AuraActionBoost=false;
        var preview=new AstralPose{Top=1.4f,Preview=1};
        for(int i=0;i<45;i++)m.Step(preview,fx,1f/60f);
        Check(m.Open>.9f && m.Impact==0 && !fx.AuraActionBoost,"preview charge only");
        preview.Preview=2;
        for(int i=0;i<45;i++)m.Step(preview,fx,1f/60f);
        Check(m.Impact==1 && m.Sigil.Count==8,"hold preview while editing");
        preview.Preview=-1; preview.Heavy=preview.Charged=true;
        m.Step(preview,fx,1f/60f);
        Check(m.Eye.Count==0 && m.Seal.Count==4 && m.Impact==0,"preview idle during paused art");
        preview.Preview=0;
        m.Step(preview,fx,0);
        Check(m.Open==0 && m.Eye.Count==0 && m.Seal.Count==4 && m.Impact==0,"exit preview on pause");
    }

    static void ParticleTest(float dt, int fps)
    {
        var fx=new FxConfig{AuraIntensity=200,AuraScale=200,AuraMask=FxConfig.ParticleMask,SplitMode=1};
        var pool=new AstralParticles();
        var p=new AstralPose();
        AstralParticles.Floor floor=(x,y,nx,ny) => ny < -.65f ? -.65f : (float?)null;
        int cells=0;
        for (int i=0; i<fps*4; i++) {
            p.Vx=i<fps ? 8 : i<fps*2 ? -8 : 0;
            p.X+=p.Vx*dt;
            pool.Step(p,fx,dt,1,floor);
            Geometry(pool.Strip);
            for(int v=0;v<pool.Strip.Count;v+=4) {
                var a=pool.Strip.Vertices[v];
                cells|=1 << ((int)Math.Round(a.U*3)+3*(2-(int)Math.Round(a.V*3)));
            }
        }
        Check(cells==511,"all particle cells including floor splash");
        long before=GC.GetAllocatedBytesForCurrentThread();
        for(int i=0;i<fps*3;i++) pool.Step(p,fx,dt,1,floor);
        Check(GC.GetAllocatedBytesForCurrentThread()==before,"particle allocations");
        p.X+=20;
        pool.Step(p,fx,0,0,floor);
        Check(pool.Strip.Count==0,"teleport clears particles");
        for(int i=0;i<fps;i++) pool.Step(p,fx,dt,0,null);
        fx.AuraMask=0; pool.Step(p,fx,0,0,null);
        Check(pool.Strip.Count==0,"particle switch clears active batch");
    }
}
