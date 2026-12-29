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
        Check(FxConfig.Parse(fx.Serialize().TrimEnd('1') + "0").AuraMask==88, "retired style keeps selections");
        fx.EquipAstral();
        Check(fx.AuraMask==448 && fx.SplitMode==0 && fx.AuraActionBoost, "astral preset");
        foreach(int fps in new[]{30,60,120,240}) {
            float dt=1f/fps;
            ParticleTest(dt, fps);
            var m=new AstralMotion();
            var p=new AstralPose{Top=1.5f};
            fx.EquipAstral();
            for(int i=0;i<fps;i++)m.Step(p,fx,dt);
            Check(m.Wake.Strip.Count==0 && m.Open<.4f, "idle");
            Check(m.Wings.Count==228 && m.Eye.Count==26 && m.Crown.Count==4 && m.Sparks.Count==108, "full meshes");
            p.Charge=true;
            for(int i=0;i<fps/3;i++)m.Step(p,fx,dt);
            Check(m.Open>.9f && m.Energy>.8f, "charge");
            p.Charge=false;
            for(int i=0;i<fps;i++)m.Step(p,fx,dt);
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
                if(i==fps-1) Check(m.Wake.Strip.Count>=6 && m.Wake.Strip.Vertices[2].X<0,"right wake");
            }
            Check(m.Wake.Strip.Count>=6 && m.Wake.Strip.Vertices[2].X>0,"left wake");
            p.X+=30;m.Step(p,fx,dt);
            Check(m.Wake.Strip.Count==0, "teleport");
            for(int i=0;i<fps;i++){p.X+=12*dt;m.Step(p,fx,dt);}
            for(int i=0;i<fps;i++)m.Step(p,fx,dt);
            Check(m.Wake.Strip.Count==0,"stop");
            fx.AuraActionBoost=false;p.Cast=true;p.Hit=1;p.Critical=p.Full=p.Strike=true;
            for(int i=0;i<fps;i++)m.Step(p,fx,dt);
            Check(m.Energy<.01f, "boost disabled");
            long memory=GC.GetAllocatedBytesForCurrentThread();
            for(int i=0;i<1200;i++){p.X+=12*dt;m.Step(p,fx,dt);}
            Check(GC.GetAllocatedBytesForCurrentThread()==memory,"per-frame managed geometry allocation");
            fx.AuraMask=FxConfig.AuraHalo;m.Step(p,fx,dt);
            Check(m.Wake.Strip.Count==0,"unequip");
        }
        Console.WriteLine("PASS Astral 30/60/120/240 Hz, config, pose, masks, mesh, no managed allocations in motion loop");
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
