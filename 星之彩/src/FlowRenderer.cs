using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace StarColor
{
    // One camera pass serves both profiles. The black-body override and all
    // creator hooks in the 2.1.1 plugin remain scoped to that equipped crest.
    public static class FlowRenderer
    {
        public const int Skill=0, Body=1, Hud=2, Glow=3, Mask=4, Eye=5;
        public const int Geometry=6, Stroke=7, Well=8, HeroEye=9;
        internal const int Skin=10, NativeHud=11, NativeMove=12, HudGlow=13, HudEffect=14;
        internal const int NativeSpool=15, Badge=16, RiftInk=17, RiftGlow=18;
        internal const int Orb=19, CrestSpool=20, SpoolGlow=21, BadgeGlow=22;
        internal const int Radial=23, ToolIcon=24, IconGlow=25;
        const int FollowHud=1, FollowMoves=2;
        const int Original=Palette.Original;
        // Wire order shared with Palette. Zero is always the overall colour.
        const int HeroPart=1, HealthPart=2, BadgePart=3, OrbPart=4, SilkPart=5, MovePart=6, IconPart=7;
        const int Parts=Palette.Parts, PartMask=Palette.PartMask, Fields=Palette.Fields, Header=Palette.Header;
        internal static int Tag(int role,int group)=>role|(group<<8);
        static int Untag(int role)=>role&255;
        sealed class Swatch
        {
            internal readonly Color32[] stops=new Color32[16];
            internal readonly Color[] ink=new Color[6];
            internal Texture2D tex;
            internal int mapping;
            internal void Release(){
                if(tex)Object.Destroy(tex);
                tex=null;
            }
            static Color32 FromRgb(int rgb,byte a)=>new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,a);
            internal void Upload(int[] values,int offset,int part,FxConfig fx){
                mapping=(uint)values[offset+10]<=3?values[offset+10]:0;
                for(int i=0;i<ink.Length;i++){
                    int rgb=values[offset+(i<4?i+1:i+4)];
                    stops[i]=FromRgb(rgb,255);
                    ink[i]=stops[i];
                }
                // Only a dedicated move swatch can opt into an outline.
                // The shared and hero palettes use the last texel for eye RGB.
                int accent=values[offset+11];
                bool outline=Palette.Move(part) && (accent&0x1000000)!=0;
                stops[6]=FromRgb(accent,(byte)(outline?0:255));
                int style=values[offset+5];
                stops[0].a=(byte)Palette.Primary(style);
                stops[7]=new Color32((byte)(Palette.Secondary(style)+1),(byte)Palette.Blend(style),
                    (byte)((values[12]&Palette.Cloak)!=0?255:0),(byte)(Palette.Hue(values[12])*255/360));
                stops[1].a=(byte)values[offset+6];
                stops[2].a=(byte)values[offset+7];
                stops[3].a=(byte)(mapping*85);

                // Texels 8..13 carry Dual-Zone Split Rendering parameters; texel 14 carries live body pose
                if(fx!=null && fx.SplitMode!=FxConfig.SplitOff){
                    var zb=fx.CurrentZoneB;
                    stops[8]=FromRgb(zb[0],(byte)fx.SplitMode);
                    stops[9]=FromRgb(zb[1],(byte)Mathf.RoundToInt(fx.SplitAngle*255f/360f));
                    stops[10]=FromRgb(zb[2],(byte)Mathf.RoundToInt((fx.SplitOffset+50)*255f/100f));
                    stops[11]=FromRgb(zb[3],(byte)Mathf.RoundToInt(fx.SplitSoftness*255f/100f));
                    stops[12]=FromRgb(zb[4],(byte)Mathf.RoundToInt(fx.SplitSeam*255f/100f));
                    stops[13]=new Color32((byte)fx.SplitZoneBStyle,(byte)(fx.SplitWorldLock?255:0),(byte)(fx.SplitApplyMoves?255:0),255);
                    stops[14]=posePacked;
                }else{
                    for(int i=8;i<16;i++)stops[i]=new Color32(0,0,0,0);
                    stops[14]=new Color32(128,128,128,128);
                }

                if(!tex){
                    tex=new Texture2D(stops.Length,1,TextureFormat.RGBA32,false,true);
                    tex.filterMode=FilterMode.Point;tex.wrapMode=TextureWrapMode.Clamp;
                }
                tex.SetPixels32(stops);
                tex.Apply(false,false);
            }
            internal void UpdatePose(Color32 packed){
                if(!tex)return;
                if(stops[14].r==packed.r && stops[14].g==packed.g && stops[14].b==packed.b && stops[14].a==packed.a)return;
                stops[14]=packed;
                tex.SetPixels32(stops);
                tex.Apply(false,false);
            }
        }
        static readonly Swatch[] swatches=new Swatch[Parts+1];
        // Row zero stays linked to the hero. Each attachment has a row of its
        // own, including its accent particles, in the very same vertex stream.
        static readonly Color32[] attachmentStops=new Color32[16*(1+FxConfig.Pieces.Length)];
        static Texture2D attachmentRamp;
        static void UpdateAttachments(FxConfig fx)=>UpdateAttachments(fx,ref attachmentRamp,null);
        static void UpdateAttachments(FxConfig fx,ref Texture2D attachmentRamp,Color32[] trial){
            if(fx==null || !fx.HasArt){
                if(attachmentRamp)Object.Destroy(attachmentRamp);
                attachmentRamp=null;
                return;
            }
            var source=trial??For(HeroPart).stops;
            var table=attachmentStops;
            Array.Copy(source,table,16);
            for(int i=0;i<fx.Paint.Length;i++){
                var paint=fx.Paint[i];
                int row=(i+1)*16;
                Array.Copy(source,0,table,row,16);
                if(paint.Style>=0)table[row].a=(byte)paint.Style;
                if(paint.Speed>=0)table[row+1].a=(byte)paint.Speed;
                if(paint.Glow>=0)table[row+2].a=(byte)paint.Glow;
                if(paint.Colors==null)continue;
                table[row].a|=16;
                for(int c=0;c<4;c++){
                    int rgb=paint.Colors[c];
                    var stop=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,table[row+c].a);
                    table[row+c]=table[row+8+c]=stop;
                }
            }
            if(!attachmentRamp)attachmentRamp=new Texture2D(16,1+fx.Paint.Length,TextureFormat.RGBA32,false,true){
                filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave
            };
            attachmentRamp.SetPixels32(table);
            attachmentRamp.Apply(false,false);
        }
        static int overrides;
        // One shared blade finish for inherited nail attacks. Explicit move and group swatches win.
        static readonly Swatch blade=new Swatch();
        static readonly int[] bladeStops=new int[Header];
        static void UpdateBlade(int[] values,FxConfig fx){
            if(fx==null || fx.Form<AstralForm.Rlyeh || (fx.AuraMask&FxConfig.AuraStrike)==0 ||
                Palette.Independent(values,MovePart) || fx.Paint[FxConfig.StrikeRow-1].Colors==null){
                blade.Release();return;
            }
            var paint=fx.Paint[FxConfig.StrikeRow-1];
            var rgb=paint.Colors;
            Array.Copy(rgb,0,bladeStops,1,4);
            // Dense nail pixels use the innermost stop. Reserve the dark colour for the contour.
            bladeStops[1]=rgb[2];
            bladeStops[5]=paint.Style<0?values[5]:paint.Style;
            bladeStops[6]=paint.Speed<0?values[6]:paint.Speed;
            bladeStops[7]=paint.Glow<0?values[7]:Math.Min(100,paint.Glow);
            bladeStops[8]=rgb[1];bladeStops[9]=rgb[2];
            bladeStops[11]=Palette.Outline|rgb[0]; // dark edge on the sprite's own alpha, including on white maps
            bladeStops[12]=values[12];
            blade.Upload(bladeStops,0,Palette.Basic,fx);
        }
        static Swatch For(int part){
            if(part>=Palette.Basic && part<=Palette.Down && blade.tex && (overrides&(1<<(part-1)))==0)return blade;
            while(part>0 && (overrides & (1<<(part-1)))==0)part=Palette.Parent(part);
            return swatches[part];
        }
        static readonly int[] ramp={0,4,1,2,5,3,0};
        static bool lowSpec,failed,watching,live,keepBody,crest;
        static Palette config;
        static FxConfig activeFx;
        internal static int Revision {get;private set;}
        static bool preview;
        static int[] applied;
        static HeroController observed;
        static int effects;
        static float hitAt=-100;
        static float poseCx,poseCy,poseLean,poseCurve;
        static Color32 posePacked=new Color32(128,128,128,128);
        static MeshFilter heroMesh;
        static Rigidbody2D heroRb;
        static HeroController poseHero;
        static byte PackSigned(float v,float maxAbs)=>(byte)Mathf.RoundToInt(Mathf.Clamp01(v/maxAbs*.5f+.5f)*255f);
        static void UpdateHeroPose(HeroController hero){
            if(!hero){posePacked=new Color32(128,128,128,128);return;}
            if(poseHero!=hero){
                poseHero=hero;
                heroMesh=hero.GetComponent<MeshFilter>();
                heroRb=hero.GetComponent<Rigidbody2D>();
                poseCx=poseCy=poseLean=poseCurve=0f;
            }
            float targetCx=0f,targetCy=0f;
            if(heroMesh && heroMesh.sharedMesh){
                var c=heroMesh.sharedMesh.bounds.center;
                targetCx=Mathf.Clamp(c.x,-1.2f,1.2f);
                targetCy=Mathf.Clamp(c.y,-1.2f,1.2f);
            }
            Vector2 vel=heroRb?heroRb.linearVelocity:Vector2.zero;
            float sign=hero.transform.lossyScale.x<0f?-1f:1f;
            float localVx=vel.x*sign;
            float targetLean=Mathf.Clamp(localVx*0.032f,-0.55f,0.55f);
            float targetCurve=Mathf.Clamp(-localVx*0.022f,-0.45f,0.45f);
            if(hero.cState!=null){
                if(hero.cState.dashing){
                    targetLean=Mathf.Clamp(localVx*0.045f,-0.75f,0.75f);
                    targetCurve=Mathf.Clamp(-localVx*0.032f,-0.65f,0.65f);
                }else if(!hero.cState.onGround){
                    // Subtle mid-air arc as Hornet rises and falls during jumps
                    targetLean+=Mathf.Clamp(vel.y*0.008f,-0.14f,0.14f)*(localVx>=0f?1f:-1f);
                    targetCurve+=Mathf.Clamp(-vel.y*0.014f,-0.25f,0.25f);
                }
            }
            float k=Mathf.Clamp01(Time.deltaTime*14f);
            poseCx=Mathf.Lerp(poseCx,targetCx,Mathf.Clamp01(Time.deltaTime*22f));
            poseCy=Mathf.Lerp(poseCy,targetCy,Mathf.Clamp01(Time.deltaTime*22f));
            poseLean=Mathf.Lerp(poseLean,targetLean,k);
            poseCurve=Mathf.Lerp(poseCurve,targetCurve,k);
            posePacked=new Color32(
                PackSigned(poseCx,1.5f),
                PackSigned(poseCy,1.5f),
                PackSigned(poseLean,0.95f),
                PackSigned(poseCurve,1.0f));
        }
        static bool WatchVeil => activeFx!=null && (activeFx.Design.Has(3) || activeFx.ScreenEnabled && activeFx.HurtScreen!=0);
        static void Damaged(){
            if(!live)return;
            if((scope&Palette.Pulse)!=0)hitAt=Time.time;
            if(WatchVeil)AuraEffects.Damaged(observed);
        }
        static void Listen(HeroController hero){
            if(ReferenceEquals(hero,observed))return;
            if(observed)observed.OnTakenDamage-=Damaged;
            observed=hero;
            hitAt=-100;
            if(observed)observed.OnTakenDamage+=Damaged;
        }
        static void Status(HeroController hero){
            Listen((scope&Palette.Pulse)!=0 || WatchVeil ? hero : null);
            effects=lowSpec?1:0;
            if((scope&(Palette.Critical|Palette.FullSilk|Palette.Pulse))==0)return;
            var pd=hero.playerData;
            if(pd==null || pd.health<=0)return;
            if((scope&Palette.Critical)!=0 && hero.IsHealthCritical())effects|=2;
            if((scope&Palette.FullSilk)!=0 && pd.silk>0 && pd.silk>=pd.CurrentSilkMax)effects|=4;
            if((scope&Palette.Pulse)!=0){
                float age=Time.time-hitAt;
                if(age>=0 && age<.44f)effects|=Mathf.RoundToInt(255*Mathf.Sin(age*(Mathf.PI/.44f)))<<3;
            }
        }
        static int scope;
        internal static bool OnSkin=>live && config.Enabled;
        internal static bool SkinHud=>OnSkin && (scope&FollowHud)!=0;
        internal static event Action IconChanged;
        internal static Color32 RingTint=>Color.Lerp(For(IconPart).ink[1],For(IconPart).ink[2],.68f);
        internal static bool SkinMoves=>OnSkin && (scope&FollowMoves)!=0;
        static Shader shader;
        static AssetBundle bundle;
        static Texture2D ribbon;
        static Material brush;
        static bool brushBound;
        static int mainTex,color,role,lite,timeline;
        static Camera painting;

        struct Target
        {
            public Renderer view;
            public GameObject owner;
            // A crest borrows the native hero and HUD. Keep both registrations
            // until the renderer actually dies. Zero means absent (Skill is 0).
            public int local,abyss;
        }
        struct Swap
        {
            public Renderer view;
            public Material before,after;
        }
        static readonly List<Target> targets=new List<Target>(96);
        static readonly Dictionary<Renderer,int> index=new Dictionary<Renderer,int>(96);
        static readonly List<Swap> swaps=new List<Swap>(48);
        static readonly List<Material> pool=new List<Material>(24);
        static readonly List<Renderer> impactParts=new List<Renderer>(8);
        static readonly Dictionary<(Material,int,Texture),Material> used=new Dictionary<(Material,int,Texture),Material>(24);
        static readonly Dictionary<Shader,bool> additive=new Dictionary<Shader,bool>();
        static int sweep;

        // Called from the 2.1.1 body controller only. Zero mix lets the mod
        // restore its own previous tint and invalidate lastTintMix on a toggle.
        public static bool SourceBody(bool original)=>original || (live && crest);
        public static float NativeMix(float amount)=>live && crest && !keepBody ? 0f : amount;
        // The transformed crest normally paints both available and unavailable
        // skill icons almost black. Recover the native brightness for this pass.
        public static Color SkillGlyph(Color ink,Color native)=>crest && SkinHud?native:ink;

        internal static bool Failed=>failed;
        internal static void ConfigureSkin(Palette palette,bool edit){
            config=palette;activeFx=palette?.Fx;
            preview=edit;
            applied=null;
            if(live)Tick();
        }
        static void Apply(int[] values){
            overrides=values.Length>Header?values[Header]&PartMask:0;
            var fx=activeFx;
            Revision++;
            for(int part=0;part<=Parts;part++){
                int offset=part==0?0:Header+1+(part-1)*Fields;
                if(part!=0 && (overrides & (1<<(part-1)))==0){
                    swatches[part]?.Release();
                    continue;
                }
                if(swatches[part]==null)swatches[part]=new Swatch();
                swatches[part].Upload(values,offset,part,fx);
            }
            UpdateBlade(values,config.HideArt?null:fx);
            UpdateAttachments(config.HideArt?null:fx);
            applied=values;
        }
        internal static byte[] Resource(string name){
            using(var stream=typeof(FlowRenderer).Assembly.GetManifestResourceStream(name)){
                if(stream==null)throw new FileNotFoundException(name);
                var bytes=new byte[stream.Length];
                int n=0,read;
                while(n<bytes.Length && (read=stream.Read(bytes,n,bytes.Length-n))>0)n+=read;
                if(n!=bytes.Length)throw new EndOfStreamException(name);
                return bytes;
            }
        }
        static void Start(){
            bundle=AssetBundle.LoadFromMemory(Resource("starcolor.bundle"));
            shader=bundle?bundle.LoadAsset<Shader>("assets/starcolor.shader"):null;
            if(!shader || !shader.isSupported || shader.name!="StarColor/Flow")throw new InvalidDataException("Unsupported StarColor shader");
            ribbon=new Texture2D(2,2,TextureFormat.RGBA32,false,true);
            if(!ImageConversion.LoadImage(ribbon,Resource("starcolor.png"),true))
                throw new InvalidDataException("StarColor texture");
            ribbon.wrapMode=TextureWrapMode.Repeat;ribbon.filterMode=FilterMode.Bilinear;
            timeline=Shader.PropertyToID("_ShineTimelineTex");
            mainTex=Shader.PropertyToID("_MainTex");color=Shader.PropertyToID("_Color");
            role=Shader.PropertyToID("_ShineStrength");lite=Shader.PropertyToID("_AmbientLerp");
            live=true;Camera.onPreCull+=Before;Camera.onPostRender+=After;
            Debug.Log("StarColor ready");
        }
        static void Stop(){
            AuraEffects.Clear();
            if(live){
                Camera.onPreCull-=Before;Camera.onPostRender-=After;
                live=false;IconChanged?.Invoke();
            }
            applied=null;Listen(null);effects=0;Restore();
            if(brush)Object.Destroy(brush);
            brush=null;brushBound=false;
            foreach(var m in pool)if(m)Object.Destroy(m);
            pool.Clear();additive.Clear();
            if(ribbon)Object.Destroy(ribbon);
            blade.Release();
            foreach(var s in swatches)s?.Release();
            UpdateAttachments(null);ReleaseTrial();
            ribbon=null;shader=null;
            if(bundle)bundle.Unload(true);
            bundle=null;
        }
        static void Fail(Exception e){
            failed=true;Stop();
            Debug.LogWarning("StarColor disabled, using original colours "+e);
        }
        internal static void Tick(){
            if(failed || config==null || (!config.Enabled && !live && !Plugin.Trying))return;
            // Also recover if a previous camera was disabled during rendering.
            if(used.Count!=0 || swaps.Count!=0)Restore();
            ClearBrush();
            string id=PlayerData.HasInstance?PlayerData.instance.CurrentCrestID:null;
            crest=CrestHooks.Ready && Palette.IsAbyss(id);
            var hero=HeroController.UnsafeInstance;
            if(config.Links.Count!=0)SkinLinks.Refresh(hero);
            string binding=config.ActiveBinding(id,CrestHooks.Ready,SkinLinks.Bound(config),preview);
            int[] values=config.Linked(binding)??config.Common;
            var fx=config.LinkedEffects(binding)??config.Fx;
            if(fx!=activeFx){activeFx=fx;applied=null;}
            bool trying=Plugin.Trying;
            if(trying && (!config.Enabled || values==null || values[0]==Original))values=config.Current;
            fx.Preview=Plugin.PreviewCue;
            fx.Pact=config.Pact;fx.Design.Familiar=config.Familiar;
            fx.Design.Quality=config.Quality;fx.Design.Budget=config.Budget;
            if(values==null || values[0]==Original || !hero){
                if(live)Stop();
                return;
            }
            scope=values[12];
            // The crest's original-appearance choice is scoped to the normal form.
            // Never tint its actor or foreground redraw, even with a shared palette.
            keepBody=crest && id=="VoidCrest" && CrestHooks.Appearance=="Original";
            lowSpec=crest && CrestHooks.LowSpec;
            Status(hero);
            if(fx!=null && fx.SplitMode!=FxConfig.SplitOff)
                UpdateHeroPose(hero);
            if(applied!=values)try{
                Apply(values);
                if(!live)Start();
                IconChanged?.Invoke();
            }catch(Exception e){Fail(e);}
            if(live && fx!=null){
                if(fx.SplitMode!=FxConfig.SplitOff){
                    For(HeroPart)?.UpdatePose(posePacked);
                    if(fx.SplitApplyMoves)For(MovePart)?.UpdatePose(posePacked);
                }
                if(trying){
                    var draft=Plugin.Trial;
                    var trial=draft.Effects;
                    trial.Preview=9;trial.Design.Studio=true;trial.StudioToken=Plugin.TrialToken;
                    trial.Pact=config.Pact;trial.Design.Familiar=(Plugin.StudioCommand(trial.StudioToken)&(512|2048))==0?config.Familiar:0;
                    trial.Design.Quality=config.Quality;trial.Design.Budget=config.Budget;
                    if(lastTrial!=trial.StudioToken || !trialRamp){
                        int at=Palette.ReadAt(draft.Colors,Palette.Hero);
                        trialSwatch.Upload(draft.Colors,at,HeroPart,trial);
                        UpdateAttachments(trial,ref trialRamp,trialSwatch.stops);lastTrial=trial.StudioToken;
                    }
                    AuraEffects.Sync(hero,trial,trialRamp,ribbon,0);
                }else{
                    ReleaseTrial();
                    AuraEffects.Sync(hero,config.HideArt?null:fx,attachmentRamp,ribbon,effects);
                }
            }
        }
        static void ReleaseTrial(){
            if(lastTrial<0 && !trialRamp && !trialSwatch.tex)return;
            trialSwatch.Release();UpdateAttachments(null,ref trialRamp,null);lastTrial=-1;
        }
        internal static void Suspend(){if(live)Stop();}
        internal static void Shutdown(){
            Stop();targets.Clear();index.Clear();config=null;failed=crest=false;
            if(watching)SceneManager.sceneUnloaded-=Unloaded;
            watching=false;
        }
        static void Unloaded(Scene scene){
            Restore();additive.Clear();
            ClearBrush();
            for(int i=targets.Count-1;i>=0;i--)if(!targets[i].view)Remove(i);
        }
        static void Remove(int i){
            int end=targets.Count-1;
            index.Remove(targets[i].view);
            if(i!=end){targets[i]=targets[end];index[targets[i].view]=i;}
            targets.RemoveAt(end);
        }
        // Called only for the creator's own renderers, never a scene-wide lookup.
        // Remember dormant instances so enabling the palette works on pooled skills.
        public static void Track(Renderer view,int kind){
            if(CrestHooks.Ready)Register(view,kind,false);
        }
        // Register pooled local effects at creation even if the player opens
        // the editor later. Never register the shared texture or material.
        internal static void Local(Renderer view,int kind)=>Register(view,kind,true);
        static void Register(Renderer view,int kind,bool local){
            if(failed || !view)return;
            if(!watching){SceneManager.sceneUnloaded+=Unloaded;watching=true;}
            if(index.TryGetValue(view,out int at)){
                var t=targets[at];
                if(t.view){
                    // A broad crest group can include the hero or HUD.
                    if(!local && Untag(kind)==Skill && (t.abyss!=0 || t.local!=0))return;
                    if(local)t.local=kind+1;else t.abyss=kind+1;
                    targets[at]=t;
                    return;
                }
                Remove(at);
            }
            // The original-colour setting has no render callback to prune
            // expired particles. Amortize this over creation, even in long rooms.
            for(int n=0;!live && n<2 && targets.Count>0;n++){
                if(sweep>=targets.Count)sweep=0;
                if(!targets[sweep].view)Remove(sweep);else sweep++;
            }
            index.Add(view,targets.Count);
            targets.Add(new Target{view=view,owner=view.gameObject,local=local?kind+1:0,abyss=local?0:kind+1});
        }
        public static void Sprite(tk2dBaseSprite sprite,int kind){
            if(sprite)Track(sprite.GetComponent<Renderer>(),kind);
        }
        public static void Particles(ParticleSystem particles,int kind){
            if(particles)Track(particles.GetComponent<ParticleSystemRenderer>(),kind);
        }
        public static void TrackAll(Renderer[] parts,int kind){
            if(parts!=null)foreach(var view in parts)Track(view,kind);
        }
        public static void ClawImpact(GameObject effect){
            if(!effect || failed || !CrestHooks.Ready)return;
            // This is the instantiated impact only. The parasite host is not
            // part of the effect, and its own children must never be tracked.
            effect.GetComponentsInChildren<Renderer>(true,impactParts);
            foreach(var view in impactParts)Track(view,Skill);
            impactParts.Clear();
        }
        internal static void Forget(Renderer view){
            if(ReferenceEquals(view,null) || !index.TryGetValue(view,out int at))return;
            var target=targets[at];
            if(target.abyss==0)Remove(at);
            else {target.local=0;targets[at]=target;}
        }
        static readonly Swatch trialSwatch=new Swatch();
        static Texture2D trialRamp;
        static int lastTrial=-1;
        internal static void PreviewPaint(ref Material dest,Material source,Texture page){
            if(!dest)dest=NewPaint();
            Bind(dest,source,page,Skin);
            dest.SetTexture(timeline,trialSwatch.tex);
            dest.SetFloat(lite,0);
        }
        static Material NewPaint(){
            var m=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
            m.SetTexture("_ShineTex",ribbon);
            return m;
        }
        static int Part(int kind){
            if(kind>255)return kind>>8;
            switch(kind){
                case Body:case Skin:case HeroEye:return HeroPart;
                case Hud:case Mask:case Eye:case HudGlow:case HudEffect:return HealthPart;
                case Badge:case BadgeGlow:return BadgePart;
                case Orb:return OrbPart;
                case NativeSpool:case CrestSpool:case SpoolGlow:return SilkPart;
                case ToolIcon:case IconGlow:return IconPart;
                default:return MovePart;
            }
        }
        static void Bind(Material dest,Material source,Texture page,int kind){
            dest.SetTexture(timeline,For(Part(kind)).tex);
            kind=Untag(kind);
            if(kind==HudGlow || kind==SpoolGlow || kind==BadgeGlow || kind==IconGlow)kind=Glow;
            else if(kind==HudEffect)kind=Skill;
            else if(kind==Orb || kind==CrestSpool)kind=Hud;
            dest.SetFloat(role,kind);
            dest.SetFloat(lite,effects);
            dest.SetColor(color,source.HasProperty(color)?source.GetColor(color):Color.white);
            dest.SetTexture(mainTex,page?page:Texture2D.whiteTexture);
        }
        static bool AtlasTarget(RenderTexture rt)=>
            rt.IsCreated() && rt.dimension==UnityEngine.Rendering.TextureDimension.Tex2D &&
            rt.depth==0 && rt.antiAliasing<=1 &&
            (rt.format==RenderTextureFormat.ARGB32 || rt.format==RenderTextureFormat.BGRA32 || rt.format==RenderTextureFormat.Default);
        static Material Paint(Material source,Shader original,int kind){
            // Poisoned tools use their own tint or hue shift as a state cue.
            if(kind==ToolIcon && (source.IsKeywordEnabled("RECOLOUR") || source.IsKeywordEnabled("CAN_HUESHIFT")))
                return source;
            var page=source.GetTexture(mainTex);
            // Skin loaders such as Stitchwork and Patchwork composite tk2d atlases
            // (and their vanilla backups) onto flat 2D ARGB32 RenderTextures.
            if(page is RenderTexture rt && !AtlasTarget(rt))return source;
            var key=(source,kind,page);
            if(used.TryGetValue(key,out var value))return value;
            if(used.Count==pool.Count)pool.Add(NewPaint());
            value=pool[used.Count];
            if(!additive.TryGetValue(original,out bool light)){
                string name=original.name;
                light=name.Contains("Additive") || name.Contains("Linear Dodge") || name.Contains("Approximate Screen");
                additive.Add(original,light);
            }
            Bind(value,source,page,light && Untag(kind)==Skill?Tag(Glow,kind>>8):kind);
            value.renderQueue=source.renderQueue;
            used.Add(key,value);
            return value;
        }
        static int Role(Target target){
            int kind=target.local-1;
            if(crest && target.abyss!=0 && (Untag(target.abyss-1)!=Skill || kind<0))kind=target.abyss-1;
            if(kind<0)return -1;
            if(kind==Body)return keepBody?-1:crest?Body:Skin;
            if(kind==HeroEye)return HeroEye;
            if(kind==NativeHud)return SkinHud?Hud:-1;
            if(Untag(kind)==NativeMove)return SkinMoves?Tag(Skill,kind>>8):-1;
            return (Palette.Move(Part(kind))?SkinMoves:SkinHud)?kind:-1;
        }
        // The split camera draws some actors again after onPostRender. Only
        // registered actors qualify, even when the command includes the room.
        public static Material Foreground(Renderer view){
            var source=view.sharedMaterial;
            if(!OnSkin || !source || !index.TryGetValue(view,out int at))return source;
            int kind=Role(targets[at]);
            if(kind<0)return source;
            return CommandPaint(source,kind);
        }
        public static Material Dust(Material source)=>crest && SkinMoves?CommandPaint(source,Tag(Stroke,Palette.Storm)):source;
        static void ClearBrush(){
            if(!brushBound)return;
            if(brush)brush.SetTexture(mainTex,null);
            brushBound=false;
        }
        static Material CommandPaint(Material source,int kind){
            if(!source || !source.HasProperty(mainTex))return source;
            var original=source.shader;
            if(!original || original==shader)return source;
            try{return Paint(source,original,kind);}
            catch(Exception e){Fail(e);return source;}
        }
        // Immediate GL draws reuse the same native material for both the room
        // and the spell. Never edit it or keep it in the renderer pool. Bind
        // the actual cel on each pass, even when its RGB is completely black.
        public static bool SkillPass(Material source,int pass,int kind,bool resolve){
            if(!source)return false;
            if(crest && SkinMoves && !resolve && pass==0 && source.HasProperty(mainTex)){
                try{
                    var page=source.GetTexture(mainTex);
                    // Clash uses a white quad for both the room wash and
                    // untextured geometry. Its individual strokes use Ink().
                    if(page is Texture2D && page && !(Untag(kind)==Skill && page==Texture2D.whiteTexture)){
                        if(!brush)brush=NewPaint();
                        Bind(brush,source,page,kind);
                        brushBound=true;
                        if(brush.SetPass(0))return true;
                    }
                }catch(Exception e){Fail(e);}
            }
            return source.SetPass(pass);
        }
        static void Before(Camera camera){
            if(!OnSkin || !camera || painting)return;
            if(used.Count!=0)Restore();
            int layers=camera.cullingMask;
            try{
                for(int i=targets.Count-1;i>=0;i--){
                    var t=targets[i];var r=t.view;
                    if(!r){Remove(i);continue;}
                    int kind=Role(t);
                    if(kind<0 || !r.enabled || (layers & (1<<t.owner.layer))==0 ||
                        !t.owner.activeInHierarchy || r.forceRenderingOff)continue;
                    var src=r.sharedMaterial;
                    if(!src || !src.HasProperty(mainTex))continue;
                    var original=src.shader;
                    if(!original || original==shader)continue;
                    var pass=Paint(src,original,kind);
                    if(pass==src)continue;
                    painting=camera;
                    swaps.Add(new Swap{view=r,before=src,after=pass});
                    r.sharedMaterial=pass;
                }
            }catch(Exception e){Fail(e);}
        }
        static void After(Camera camera){
            if(painting==camera)Restore();
        }
        static void Restore(){
            for(int i=swaps.Count-1;i>=0;i--){
                var s=swaps[i];
                if(s.view && s.view.sharedMaterial==s.after)s.view.sharedMaterial=s.before;
            }
            // Keep the small material pool but never retain a previous skin or a scene texture.
            for(int i=0;i<used.Count;i++)if(pool[i])pool[i].SetTexture(mainTex,null);
            swaps.Clear();used.Clear();painting=null;
        }

        // Authored GL strokes have no Renderer. Keep opacity, shadow hierarchy
        // and HDR intensity. Never call this for a screen grab or distortion mask.
        public static Color Ink(Color source)=>MoveInk(source,Palette.Arts);
        public static Color MoveInk(Color source,int group)=>SkinMoves?Tint(source,For(group)):source;
        public static Color32 MoveSpark(Color32 source,int group)=>(Color32)MoveInk(source,group);
        public static Color32 HudSpark(Color32 source)=>SkinHud?(Color32)Tint(source,For(HealthPart)):source;
        static Color Tint(Color source,Swatch swatch){
            if(source.a<=0)return source;
            var ink=swatch.ink;
            float v=Mathf.Max(source.r,Mathf.Max(source.g,source.b));
            float f=Mathf.Clamp01(v)*2.66f+.34f;
            int i=Mathf.Min(2,(int)f);
            Color c;
            if(swatch.mapping==1 || swatch.mapping==2){
                // Vertex-only strokes have no sprite coordinates. Use intensity
                // along the same cyclic colour sequence as the fragment shader.
                float phase=swatch.mapping==2?Time.time*swatch.stops[1].a*.00135f:0;
                float cycle=phase+.08f+.70f*Mathf.Clamp01(v);
                float pos=(cycle-(int)cycle)*6f;
                int j=Mathf.Min(5,(int)pos);
                c=Color.Lerp(ink[ramp[j]],ink[ramp[j+1]],pos-j);
            }else if(swatch.mapping==3 && i!=1){
                var mid=ink[i==0?4:5];
                float u=(f-i)*2;
                c=u<1?Color.Lerp(ink[i],mid,u):Color.Lerp(mid,ink[i+1],u-1);
            }else c=Color.Lerp(ink[i],ink[i+1],f-i);
            c*=Mathf.Max(1,v);
            c.a=source.a;
            return c;
        }
        public static Color32 Spark(Color32 source)=>SkinMoves?(Color32)Ink(source):source;
    }
}
