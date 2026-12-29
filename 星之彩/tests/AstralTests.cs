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

    public static void Run()
    {
        Check(Marshal.SizeOf<AstralVertex>()==24 && Marshal.OffsetOf<AstralVertex>("U").ToInt32()==16, "D3D11 stream");
        var fx=FxConfig.Parse("#FX:5,264,0,26,45,0,0,3,2,88,105,100,1");
        Check(fx.AuraMask==88 && fx.SplitMode==5, "old settings");
        Check(FxConfig.Parse("#FX:5,264,0,26,45,0,0,3,2,88,105,100,1,0").AuraMask==88, "retired style keeps selections");
        Check(FxConfig.Parse("#FX:0,0,0,8,35,0,0,0,0,128,100,100,1,1").AuraMask==
              (FxConfig.AuraEye|FxConfig.AuraHalo), "old crown carries its eye");
        PieceTest();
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
            foreach (var piece in fx.Paint)
                Check(piece.Colors?.Length==4 && piece.Style>=0 && piece.Glow>0 && piece.Speed>0,"authored piece");
            string saved=fx.Serialize();
            Check(fx.Clone().Serialize()==saved,"outfit round trip");
            string legacy=saved.Substring(0,saved.LastIndexOf(','));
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
        Check(Palette.Encode(state.Slots[0])==Palette.Encode(state.Cards[state.Cards.Length-1]) &&
              Palette.Encode(state.Linked("test"))==Palette.Encode(state.Slots[0]),"profiles and links intact");
        Console.WriteLine("PASS four outfits, independent colors, legacy saves, 30/60/120/240 Hz and no per-frame allocations");
    }

    static void PieceTest()
    {
        var fx=new FxConfig { Sigil=3, SigilSize=130, SigilOpacity=81, AuraMask=FxConfig.AuraHalo };
        var source=Palette.Presets[0];
        for(int i=0;i<fx.Paint.Length;i++) {
            var paint=fx.Paint[i];
            Check(paint.Color(1,source)==source[2],"follow color");
            paint.CopyColors(Palette.Presets[i+1],0);
            paint.Style=i; paint.Speed=25+i; paint.Glow=i;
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
