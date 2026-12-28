using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static Mono.Cecil.Cil.OpCodes;
using static StarColor.FlowRenderer;

namespace StarColor
{
    // Constant names and draw sites belong to Abyss Crest 2.1.1 only.
    // The same selector runs on a private validation copy and on a live
    // ILContext. MonoMod handles branch sizes on the final emitted copy.
    internal sealed class CrestBindings
    {
        static readonly Dictionary<string,int> fields=Fields();
        static Dictionary<string,int> Fields(){
            var fields=new Dictionary<string,int>();
            void Mark(int role,string owner,string names){
                foreach(var name in names.Split(' '))fields.Add(owner+"."+name,role);
            }
            Mark(body,"ChargeEffectVoid","mesh counterBody skinBody sceneSprite");
            Mark(body,"ChargeEffectVoid/GrabCloak","source");
            Mark(body,"ChargeEffectVoid/SkinLayer","body");
            Mark(skill,"ChargeEffectVoid","tauntThread readyBurst readyParticles bindArms wraps hem limbs breath windingLayer motes");
            Mark(skill,"ChargeEffectVoid/GrabCloak","cloth");
            Mark(skill,"Controller/ReadVoidForm","particles");
            Mark(skill,"VoidFrames","display");
            Mark(skill,"AnimationFixV5","strand curl turn castArt");
            Mark(skill,"AnimatorFix","lash");
            Mark(skill,"CloakWhip","source art");
            Mark(skill,"WhipReturn","art");
            Mark(skill,"AnimatorFixV4","wake");
            Mark(skill,"AnimatorFixV4/RushTrail","sprite");
            Mark(skill,"SlashTint/Drawing","sprite");
            Mark(skill,"VoidEntry","shade gust");
            Mark(skill,"VoidArtwork","sleeve");
            Mark(skill,"DownSpikeVoid","column rim marker trail");
            Mark(skill,"DownSpikeVoid/Aftershock","arc wash edgeL edgeR");
            Mark(skill,"ShriekAttack","top bottom rays");
            Mark(skill,"VoidScream/余影","image");
            Mark(skill,"SurfaceClip/Layer","source output");
            Mark(skill,"VoidSilk","sprites sprite");
            Mark(body,"VoidSilk","counterBody");
            Mark(skill,"VoidTendril","needle thread flick ringFace");
            Mark(skill,"VoidTendrilArt","output");
            Mark(skill,"VoidSpear","needle parts");
            Mark(geometry,"VoidSpearArt","output");
            Mark(skill,"SpellArt","wake");
            Mark(skill,"VoidWaveProjectile","sprite blast curl");
            Mark(skill,"VoidTide","sprayL sprayR drops");
            Mark(skill,"WaveMask","ripple");
            Mark(skill,"WaveMask/Bead","image");
            Mark(skill,"VoidCoilArt","output");
            Mark(skill,"CoilWake","shock");
            Mark(skill,"VoidDartArt","burst soak");
            Mark(geometry,"ParasiteInk","output");
            Mark(skill,"VoidBladeArt","original mantle");
            // ParasiteThreads.sprite is the host enemy sampled by MapBody.
            Mark(skill,"VoidCastMantle","output threads");
            Mark(skill,"VoidAerial","wings loose under hem surface emitter");
            Mark(skill,"VoidAerial/SoarArms","output");
            Mark(skill,"VoidAerial/Filaments","output");
            Mark(skill,"VoidSiphonArt","streak winding cinch slash");
            Mark(skill,"VoidSiphonArt/ShrineHit","flash");
            Mark(skill,"VoidSiphonArt/FinishSpray/Layer","live");
            Mark(skill,"VoidDartArt/<Shed>d__45","<chips>5__7");
            Mark(skill,"VoidWraith/Plane","output");
            Mark(Badge,"VoidHud","plate");
            Mark(Orb,"VoidSpool","dial");
            Mark(spool,"VoidSpool","reserve");
            Mark(ToolIcon,"VoidSpool","sweepingGlyph");
            Mark(spool,"VoidSpool/Surface","renderer splash");
            Mark(SpoolGlow,"VoidSpool","silkLight");
            Mark(IconGlow,"VoidSpool","halo");
            Mark(spool,"VoidReserveFace","face");
            Mark(mask,"VoidMask","face");
            Mark(eye,"VoidMask","eyes");
            Mark(hud,"VoidMask","board fractured boardRenderer");
            Mark(glow,"VoidMask","washFlash washRays");
            Mark(HudEffect,"VoidMaskInk","drips litDrips");
        return fields;
        }
        readonly HashSet<string> found=new HashSet<string>();
        readonly Dictionary<string,MethodReference> hooks=new Dictionary<string,MethodReference>();
        readonly SilkPasses211 spells;
        int views,strokes,glyphs,bodyGates;
        const int skill=Skill,body=Body,hud=Hud,mask=Mask,glow=HudGlow,eye=Eye,
            heroEye=HeroEye,geometry=Geometry,spool=CrestSpool;
        internal static string TypePath(TypeReference t)=>t.DeclaringType==null?t.Name:TypePath(t.DeclaringType)+"/"+t.Name;
        internal CrestBindings(ModuleDefinition module){
            foreach(var name in new[]{"Sprite","Particles","TrackAll","Track","Ink","Spark","MoveInk","MoveSpark","SkillGlyph","HudSpark",
                "SkillPass","Dust","Foreground","ClawImpact","SourceBody","NativeMix"})
                hooks[name]=module.ImportReference(typeof(FlowRenderer).GetMethod(name));
            spells=new SilkPasses211(hooks,skill,Stroke,Well);
        }
        int Total=>views+strokes+glyphs+bodyGates+spells.Count;
        internal int Rewrite(string owner,string name,MethodDefinition m){
            var il=m.Body.GetILProcessor();
            int before=Total;
            if(owner=="ChargeEffectVoid"){
                if(name=="DrawGlow" || name=="TintBody"){
                    var arg=m.Parameters.Last();
                    if(arg.ParameterType.MetadataType!=MetadataType.Single)throw new InvalidDataException("Changed body mix");
                    var first=m.Body.Instructions[0];
                    il.InsertBefore(first,il.Create(Ldarg,arg));
                    il.InsertBefore(first,il.Create(Call,hooks["NativeMix"]));
                    il.InsertBefore(first,il.Create(Starg,arg));
                    bodyGates++;
                }
                if(name=="get_OriginalBody"){
                    foreach(var ret in m.Body.Instructions.Where(i=>i.OpCode==Ret).ToArray()){
                        ret.OpCode=Call;ret.Operand=hooks["SourceBody"];
                        il.InsertAfter(ret,il.Create(Ret));
                    }
                    bodyGates++;
                }
            }
            int group=AttackFamily.Abyss(owner);
            int Grouped(int role)=>role==skill || role==geometry?Tag(role,group):role;
            spells.Bind(owner,name,m);
            void Insert(Instruction at,params Instruction[] sequence){
                foreach(var op in sequence){il.InsertAfter(at,op);at=op;}
            }
            foreach(var i in m.Body.Instructions.ToArray()){
                if(i.OpCode==Stfld && i.Operand is FieldReference f){
                    string key=TypePath(f.DeclaringType)+"."+f.Name;
                    if(!fields.TryGetValue(key,out int kind) || i.Previous.OpCode==Ldnull)continue;
                    var hook=f.FieldType.Name switch{
                        "tk2dSprite"=>"Sprite", "ParticleSystem"=>"Particles",
                        "Renderer[]" or "SpriteRenderer[]"=>"TrackAll",
                        "Renderer" or "MeshRenderer" or "ParticleSystemRenderer" or "LineRenderer" or "SpriteRenderer"=>"Track",
                        _=>throw new InvalidDataException("Unexpected Abyss art field "+f)
                    };
                    // Keep the existing branch target, including assignments
                    // reached via a null-conditional expression.
                    i.OpCode=Dup;i.Operand=null;
                    Insert(i,il.Create(Ldc_I4,Grouped(kind)),il.Create(Call,hooks[hook]),il.Create(Stfld,f));
                    found.Add(key);views++;
                    continue;
                }
                if(i.Operand is not MethodReference call)continue;
                if(call is GenericInstanceMethod g && g.GenericArguments.Count==1){
                    var site=owner+"."+name;
                    string art=g.GenericArguments[0].Name;
                    bool make=call.Name is "AddComponent" or "Instantiate";
                    if(art=="GameObject" && call.Name=="Instantiate" && site=="ParasiteBurst.BreakOpen"){
                        Insert(i,il.Create(Dup),il.Create(Call,hooks["ClawImpact"]));views++;
                    }else if((art=="SpriteRenderer" && make && site is "VoidAerial.Surface" or "VoidSurge.<LoadWave>g__Layer|27_0"
                        or "VoidSpool.Begin" or "VoidSpool.Reclaim" or "VoidClashArt/Echoes..ctor") ||
                       (art=="SpriteRenderer" && call.Name=="GetComponent" && site is "VoidSeed.Spawn" or "WallBolt.Fire"
                        or "Controller.SetupBindEffects" or "FsmFix.Erupt") ||
                       (art=="MeshRenderer" && call.Name=="GetComponent" && site is "ChargeEffectVoid.DrawTrail" or "VoidClashArt/Echoes..ctor") ||
                       (art=="ParticleSystem" && call.Name=="Instantiate" && site is "VoidImpact.Create" or "VoidTide.Overhang")){
                        int kind=owner=="VoidSpool"?spool:skill;
                        Insert(i,il.Create(Dup),il.Create(Ldc_I4,Grouped(kind)),il.Create(Call,hooks[art=="ParticleSystem"?"Particles":"Track"]));
                        views++;
                    }else if(art=="SpriteRenderer" && make && site is "ChargeEffectVoid.ShowEyes" or "VoidHud.Shine"){
                        // ShowEyes draws a pair of standalone alpha masks. The HUD
                        // mask also contains its shell and keeps the original Eye pass.
                        Insert(i,il.Create(Dup),il.Create(Ldc_I4,owner=="VoidHud"?BadgeGlow:heroEye),il.Create(Call,hooks["Track"]));
                        views++;
                    }else if(art=="tk2dSprite" && call.Name=="GetComponent" && site=="ChargeEffectVoid.Awake"){
                        // The first entry is the hero (already registered as Body), then both charge rings.
                        Insert(i,il.Create(Dup),il.Create(Ldc_I4,Grouped(skill)),il.Create(Call,hooks["Sprite"]));
                        views++;
                    }else if(art=="Renderer" && call.Name=="GetComponentsInChildren" && site is "VoidStorm.Launch" or "VoidTide.Init"){
                        Insert(i,il.Create(Dup),il.Create(Ldc_I4,Grouped(skill)),il.Create(Call,hooks["TrackAll"]));
                        views++;
                    }
                }
                bool spark=call.Name=="set_startColor" && call.DeclaringType.Name=="EmitParams" &&
                    (owner is "ChargeEffectVoid" or "VoidMask" or "WaveMask" || owner.StartsWith("VoidDartArt/"));
                // Only untextured vertex art. Never dye the room samples
                // or the colour channels carrying a refraction coordinate.
                bool colour=call.DeclaringType.FullName=="UnityEngine.GL" && call.Name=="Color" &&
                    ((owner=="VoidDartArt" && name=="V") || (owner=="VoidFieldArt" && name=="Wind"));
                bool hit=owner=="VoidSilkTickDamageVisual" && name=="Apply" && call.DeclaringType.Name=="MinMaxGradient" &&
                    call.Name==".ctor" && call.Parameters.Count==1 && call.Parameters[0].ParameterType.FullName=="UnityEngine.Color";
                // Only the completed transformation constructs this near-black
                // sprite tint. Its alpha comes from the saved native icon colour.
                // Leave the ring's Image.color and the separate zap sprite alone.
                if(owner=="VoidSpool" && name=="ShadeSkill" && i.OpCode==Newobj &&
                    call.DeclaringType.FullName=="UnityEngine.Color" &&
                    i.Next.Operand is MethodReference setter && setter.Name=="set_color" &&
                    setter.DeclaringType.Name=="SpriteRenderer" &&
                    i.Previous.Operand is FieldReference alpha && alpha.Name=="a" &&
                    (i.Previous.Previous.OpCode==Ldloc_2 || i.Previous.Previous.Operand is VariableDefinition {Index:2}) && m.Body.Variables[2].VariableType.FullName=="UnityEngine.Color"){
                    Insert(i,il.Create(Ldloc_2),il.Create(Call,hooks["SkillGlyph"]));glyphs++;
                }else if(call.DeclaringType.Name=="ParasiteThreads" && call.Name=="get_Liquid"){
                    Insert(i,il.Create(Ldc_I4,group),il.Create(Call,hooks["MoveInk"]));strokes++;
                }else if(spark || colour || hit){
                    var original=il.Create(i.OpCode,call);
                    if(spark && owner=="VoidMask"){
                        i.OpCode=Call;i.Operand=hooks["HudSpark"];
                        Insert(i,original);
                    }else{
                        i.OpCode=Ldc_I4;i.Operand=group;
                        Insert(i,il.Create(Call,hooks[spark?"MoveSpark":"MoveInk"]),original);
                    }
                    strokes++;
                }else if(owner=="VoidClashArt" && call.DeclaringType.Name==owner && call.Name=="Tint"
                         && name is "Band" or "Feather" or "Oval" or "Wedge" or "TraceProfile"){
                    if(call.Parameters.Count!=2 || call.Parameters[1].ParameterType.MetadataType!=MetadataType.Single)
                        throw new InvalidDataException("Unexpected clash tint");
                    var strength=new VariableDefinition(m.Module.TypeSystem.Single);
                    m.Body.Variables.Add(strength);
                    i.OpCode=Stloc;i.Operand=strength;
                    Insert(i,il.Create(Ldc_I4,group),il.Create(Call,hooks["MoveInk"]),il.Create(Ldloc,strength),il.Create(Call,call));strokes++;
                }
            }
            return Total-before;
        }
        internal string Verify(){
            spells.Verify();
            if(views!=135 || strokes!=32 || spells.Count!=22 || glyphs!=1 || bodyGates!=3 || !found.SetEquals(fields.Keys))
                throw new InvalidDataException("Incomplete rendering bindings: "+string.Join(", ",fields.Keys.Except(found)));
            return $"Abyss 2.1.1: {views} renderers, {strokes} strokes, {spells.Count} pass sites, {glyphs} icon, {bodyGates} body gates";
        }
        // 2.1.1 draws four of the silk arts inside camera callbacks. A shared
        // material can draw a captured room, a mask and a visible cel in one frame.
        sealed class SilkPasses211
        {
            const int Native=-1;
            readonly Dictionary<string,int[]> passes=new();
            readonly Dictionary<string,MethodReference> hooks;
            int bound,foreground,dust,creature;
            public int Count=>bound+foreground+dust+creature;

            public SilkPasses211(Dictionary<string,MethodReference> hooks,int skill,int stroke,int well){
                this.hooks=hooks;
                // Preserve the first disk refraction and the captured room in Accrete.
                passes["VoidLens.Ink"]=new[]{Native,well,stroke};
                passes["VoidLens.Accrete"]=new[]{Native,stroke};
                passes["VoidLens.Emission"]=new[]{stroke};
                passes["VoidLens.JetCel"]=new[]{stroke};
                passes["VoidLens.ShockInk"]=new[]{stroke};
                passes["VoidClashArt.Use"]=new[]{skill};
                passes["VoidDartArt.Mouths"]=new[]{stroke};
                // Rune's GPU grid, depth, held actors and focus lens remain native.
                foreach(var name in new[]{"DrawSurface","<Erupt>g__DrawBand|71_0","Undertow","Funnel",
                    "DrawRim","Surface","Infall","Lip"})
                    passes["VoidFieldArt."+name]=new[]{stroke};
                passes["VoidFieldArt/LipCache.Replay"]=new[]{stroke};
                passes["VoidFieldArt/NativeVoid/Pose.Branch"]=new[]{stroke};
                passes["VoidFieldArt/NativeVoid/Pose.Draw"]=new[]{stroke};
            }

            public void Bind(string owner,string name,MethodDefinition m){
                string site=owner+"."+name;
                var il=m.Body.GetILProcessor();
                if(site=="InkWash.DrawForeground"){
                    var read=m.Body.Instructions.Single(i=>i.Operand is MethodReference {Name:"get_sharedMaterial"});
                    read.OpCode=Call;read.Operand=hooks["Foreground"];foreground++;
                    return;
                }
                if(site=="VoidLens/DustMesh.Draw"){
                    var read=m.Body.Instructions.Single(i=>i.OpCode==Ldfld && i.Operand is FieldReference {Name:"material"});
                    il.InsertAfter(read,il.Create(Call,hooks["Dust"]));dust++;

                    return;
                }
                if(site=="VoidFieldArt/NativeVoid/Pose.DrawCachedStrip"){
                    // The GPU creature pass still needs its depth shader. Only its
                    // first GL.Color is the GPU shade. The fallback uses Pose.Draw.
                    var colors=m.Body.Instructions.Where(i=>i.Operand is MethodReference
                        {Name:"Color",DeclaringType.FullName:"UnityEngine.GL"}).ToArray();
                    if(colors.Length!=2)throw new InvalidDataException("Unexpected rune shades");
                    var tint=colors[0];
                    il.InsertAfter(tint,il.Create(Call,(MethodReference)tint.Operand));
                    il.InsertAfter(tint,il.Create(Call,hooks["MoveInk"]));
                    tint.OpCode=Ldc_I4;tint.Operand=Palette.Rune;creature++;

                    return;
                }
                if(!passes.TryGetValue(site,out var roles))return;
                passes.Remove(site);
                var calls=m.Body.Instructions.Where(i=>i.Operand is MethodReference
                    {Name:"SetPass",DeclaringType.FullName:"UnityEngine.Material"}).ToArray();
                if(calls.Length!=roles.Length)throw new InvalidDataException("Unexpected passes in "+site);
                bool mixed=site is "VoidLens.JetCel" or "VoidLens.ShockInk";
                if(mixed && m.Parameters.Last().ParameterType.MetadataType!=MetadataType.Boolean)
                    throw new InvalidDataException("Missing absorption flag in "+site);
                for(int k=0;k<calls.Length;k++){
                    if(roles[k]==Native)continue;
                    var call=calls[k];
                    if(call.Previous.OpCode!=Ldc_I4_0)throw new InvalidDataException("Unexpected pass in "+site);
                    // Keep the branch target and the original bool result on stack.
                    call.OpCode=Ldc_I4;call.Operand=Tag(roles[k],AttackFamily.Abyss(owner));
                    var resolve=mixed?il.Create(Ldarg,m.Parameters.Last()):il.Create(Ldc_I4_0);
                    il.InsertAfter(call,resolve);
                    il.InsertAfter(resolve,il.Create(Call,hooks["SkillPass"]));bound++;
                }

            }
            public void Verify(){
                if(passes.Count!=0 || foreground!=1 || dust!=1 || creature!=1)
                    throw new InvalidDataException("Missing silk draw sites "+string.Join(", ",passes.Keys));

            }
        }
    }
}
