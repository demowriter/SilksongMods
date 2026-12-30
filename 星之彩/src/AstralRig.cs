using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace StarColor
{
    // Cards are small preview pages. Actual outfit pages are retained only while visible.
    internal static class AstralArt
    {
        static Texture2D presets,collection,myths;
        static Texture2D wings, ring, eye, sparks, particles, seal, sigils;
        static Texture2D omens,titans,orbits, dust, wisps, glints, veil;
        static readonly string[] Names = { "luna", "wyrm", "chronos", "wraith", "plume", "rlyeh", "gate", "chaos", "forest", "nucleus" };
        static readonly Texture2D[] costumes=new Texture2D[Names.Length];
        static int touched;
        static bool omensUsed,titansUsed;
        internal static Texture2D Omens=>Page(ref omens,"omens");
        internal static Texture2D Titans=>Page(ref titans,"titans");
        internal static Texture2D Dust => Page(ref dust,"dust");
        internal static Texture2D Veil => Page(ref veil,"veil");
        internal static Texture2D Orbits => Page(ref orbits,"orbits");
        internal static Texture2D Sparks(bool modern) => modern ? Page(ref glints,"glints") : Page(ref sparks,"sparks");
        internal static Texture2D Attire(AstralForm form)
        {
            int index=(int)form-(int)AstralForm.Luna;
            touched|=1<<index;
            return Page(ref costumes[index],Names[index]);
        }
        internal static Texture2D Trail(bool modern) => modern ? Page(ref wisps,"wisps") : Page(ref eye,"eye");

        static Texture2D Page(ref Texture2D tex, string file)
        {
            if (tex) return tex;
            var page = new Texture2D(2, 2, TextureFormat.RGBA32, file!="veil", true) {
                name = file, hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear
            };
            try {
                if (!page.LoadImage(FlowRenderer.Resource("astral."+file+".png"), true))
                    throw new InvalidDataException(file);
                return tex = page;
            } catch { Object.Destroy(page); throw; }
        }

        internal static Texture2D Preview(bool extended,bool myth=false) => myth ? Page(ref myths,"myths") : extended ? Page(ref collection,"collection") : Page(ref presets,"presets");
        internal static void ClosePreview()
        {
            Release(ref presets);
            Release(ref collection);
            Release(ref myths);
            if(!omensUsed)Release(ref omens);
            if(!titansUsed)Release(ref titans);
        }

        internal static Texture2D Get(int bit)
        {
            switch (bit) {
                case FxConfig.AuraEye: return Page(ref seal, "seal");
                case FxConfig.AuraSigil: return Page(ref sigils, "sigils");
                case FxConfig.ParticleMask: return Page(ref particles, "particles");
                case FxConfig.AuraWings: return Page(ref wings, "wings");
                case FxConfig.AuraHalo: return Page(ref ring, "ring");
                default: return Page(ref eye, "eye");
            }
        }

        static void Release(ref Texture2D tex)
        {
            if (tex) Object.Destroy(tex);
            tex=null;
        }
        internal static void Keep(FxConfig fx,AstralForm live=0)
        {
            int mask=fx?.AuraMask ?? 0;
            int old=fx!=null && !fx.NewArt ? mask : 0, modern=mask & ~old;
            if ((old & FxConfig.AstralMask)==0) Release(ref sparks);
            if ((old & FxConfig.ParticleMask)==0) Release(ref particles);
            if(fx!=null){
                if((mask&FxConfig.AuraWings)!=0 && (fx.Design.Shape(0,live)<AstralForm.Luna || fx.Design.Shape(1,live)<AstralForm.Luna))old|=FxConfig.AuraWings;
                if((mask&FxConfig.AuraEye)!=0 && fx.Design.Shape(3,live)<AstralForm.Luna)old|=FxConfig.AuraEye;
                if((mask&FxConfig.AuraHalo)!=0 && fx.Design.Shape(2,live)<AstralForm.Luna)old|=FxConfig.AuraHalo;
            }
            if ((old & FxConfig.AuraWings)==0) Release(ref wings);
            if ((old & FxConfig.AuraHalo)==0) Release(ref ring);
            if ((old & FxConfig.AuraEye)==0) Release(ref seal);
            if ((old & (FxConfig.AuraTrail|FxConfig.AuraEye))==0) Release(ref eye);
            if ((modern & FxConfig.AstralMask)==0) Release(ref glints);
            for(int i=0;i<costumes.Length;i++)if(fx==null || (touched&(1<<i))==0)Release(ref costumes[i]);
            touched=0;
            omensUsed=fx!=null && (fx.Design.V[132]&511)!=0;
            titansUsed=fx!=null && fx.Design.Special;
            if(!omensUsed)Release(ref omens);
            if(!titansUsed)Release(ref titans);
            if ((modern & FxConfig.AuraTrail)==0) Release(ref wisps);
            if ((modern & FxConfig.ParticleMask)==0 && (mask & (FxConfig.AuraStrike|FxConfig.AuraSteps))==0) Release(ref dust);
            if (fx==null || !fx.UsesRingPage(false)) Release(ref sigils);
            if (fx==null || !fx.UsesRingPage(true)) Release(ref orbits);
            if (fx==null || !fx.Border) Release(ref veil);
        }
    }

    // Draw only our own geometry. Do not register these meshes as hero/skill
    // sprites: the colour ramp is shared, but the ink treatment is independent.
    internal sealed class AstralRig : IDisposable
    {
        sealed class Layer : IDisposable
        {
            static readonly VertexAttributeDescriptor[] Layout = {
                new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
                new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2)
            };
            readonly GameObject obj;
            readonly MeshRenderer view;
            readonly Mesh mesh;
            readonly Material paint;
            readonly AstralStrip strip;
            int indices;
            Texture palette;
            internal Layer(Transform parent, string name, float depth, AstralStrip geometry,
                           Shader shader, int pass, Texture page, Texture flow)
            {
                strip = geometry;
                obj = new GameObject("StarColor_" + name);
                obj.transform.SetParent(parent, false);
                obj.transform.localPosition = new Vector3(0, 0, depth);
                mesh = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave };
                mesh.MarkDynamic();
                mesh.SetVertexBufferParams(strip.Vertices.Length, Layout);
                mesh.bounds = new Bounds(Vector3.zero, new Vector3(38, 38, .01f));
                obj.AddComponent<MeshFilter>().sharedMesh = mesh;
                view = obj.AddComponent<MeshRenderer>();
                view.shadowCastingMode = ShadowCastingMode.Off;
                view.receiveShadows = false;
                view.lightProbeUsage = LightProbeUsage.Off;
                view.reflectionProbeUsage = ReflectionProbeUsage.Off;
                paint = new Material(shader) { name = name, hideFlags = HideFlags.HideAndDontSave };
                Bind(pass,page);
                paint.SetTexture("_ShineTex", flow);
                view.sharedMaterial = paint;
                view.enabled = false;
            }
            internal void Bind(int pass, Texture page)
            {
                paint.SetTexture("_MainTex",page);
                paint.SetFloat("_ShineStrength",pass);
            }
            internal void Upload(Texture ramp, int layer, int sort, int order)
            {
                if (strip.Count == 0) { view.enabled = false; return; }
                if (palette != ramp) {
                    palette = ramp;
                    paint.SetTexture("_ShineTimelineTex", ramp);
                }
                if (obj.layer != layer) obj.layer = layer;
                if (view.sortingLayerID != sort) view.sortingLayerID = sort;
                if (view.sortingOrder != order) view.sortingOrder = order;
                mesh.SetVertexBufferData(strip.Vertices, 0, 0, strip.Count, 0, MeshUpdateFlags.DontRecalculateBounds);
                int used = strip.IndexCount;
                if (indices != used) {
                    mesh.SetIndices(strip.Indices, 0, used, MeshTopology.Triangles, 0, false);
                    indices = used;
                }
                view.enabled = true;
            }
            public void Dispose()
            {
                if (obj) { obj.SetActive(false); Object.Destroy(obj); }
                if (paint) Object.Destroy(paint);
                if (mesh) Object.Destroy(mesh);
            }
        }

        readonly AstralMotion motion = new AstralMotion();
        readonly Transform root;
        AssetBundle bundle;
        Shader shader;
        FxConfig configured;
        BoxCollider2D feet;
        int frame = -1, scene;
        Layer wings, ring, eye, wake, sparks, seal, sigil, orbits, spray, screen;
        internal bool Heavy, Hurt, Custom;
        Layer motes,otherWing,rear,front,visions;
        AstralForm currentForm;
        int configuredRevision=-1;
        Texture2D tinted;
        Color32[] tints;
        int lastTint=-2;
        bool previousClash;
        tk2dSpriteAnimator animator;
        internal bool Parry,Evade,Contact,Kill,Boss;
        internal float TargetX,TargetY;
        internal bool Observing=>configured!=null && configured.Design.Has(3);
        internal void Hit(float x,float y,bool killed,bool boss){
            if(Kill && !boss)return;
            TargetX=x;TargetY=y;Contact=true;Kill=killed;Boss=boss;
        }
        Texture StageRamp(Texture ramp,int tint){
            var design=configured.Design;
            bool mixed=design.V[195]>=0 || design.V[196]>=0;
            if(tint<0 && !mixed || !(ramp is Texture2D colors))return ramp;
            if(tint==lastTint && tinted)return tinted;
            if(tints==null || tint<0)tints=colors.GetPixels32();
            if(tint>=0)for(int i=16;i<tints.Length;i+=16){
                var swatch=FxConfig.ZoneBSwatches[tint];
                tints[i].a|=16;
                for(int n=0;n<4;n++){
                    int c=swatch[n];
                    tints[i+n]=tints[i+8+n]=new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,tints[i+n].a);
                }
            }
            for(int side=0;side<2;side++){
                int tone=design.V[195+side];if(tone<0)continue;
                tints[16].a|=16;
                for(int i=0;i<4;i++){
                    int rgb=FxConfig.ZoneBSwatches[tone][i],at=16+side*8+i;
                    tints[at]=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,tints[at].a);
                }
            }
            if(!tinted)tinted=new Texture2D(colors.width,colors.height,TextureFormat.RGBA32,false,true){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
            tinted.SetPixels32(tints);tinted.Apply(false,false);lastTint=tint;return tinted;
        }
        AstralParticles particles;
        AstralEcho echoes;
        float lastX, lastY;
        static readonly AstralParticles.Floor Terrain = Ground;
        static float? Ground(float x, float y, float nx, float ny)
        {
            var hit = Physics2D.Linecast(new Vector2(x,y), new Vector2(nx,ny), 1 << (int)GlobalEnums.PhysLayers.TERRAIN);
            return hit.collider ? hit.point.y : (float?)null;
        }

        void ClearHistory()
        {
            Heavy = Hurt = Custom = Contact = Kill = Boss = Parry = Evade = false;
            motion.ResetAction();
            motion.Wake.Clear();
            particles?.Clear();
            echoes?.Clear();
        }

        internal AstralRig(Transform host)
        {
            root = new GameObject("StarColor_Astral").transform;
            root.SetParent(host, false);
        }

        void Configure(FxConfig fx, Texture flow,AstralForm outfit)
        {
            if (!shader) {
                bundle = AssetBundle.LoadFromMemory(FlowRenderer.Resource("astral.bundle"));
                shader = bundle ? bundle.LoadAsset<Shader>("assets/astral.shader") : null;
                if (!shader || !shader.isSupported || shader.name != "StarColor/Astral")
                    throw new InvalidDataException("Astral shader unavailable");
            }
            var d=fx.Design;currentForm=outfit;
            if(configured!=fx || configuredRevision!=FlowRenderer.Revision){lastTint=-2;tints=null;}
            configuredRevision=FlowRenderer.Revision;
            int next=fx.AuraMask;
            bool modern=fx.NewArt;
            // Changing a colour, angle or preset rebinds existing meshes. No new draw objects per edit.
            void Set(ref Layer target, string label, float depth, AstralStrip strip, int pass, Texture page)
            {
                if (!page) { target?.Dispose(); target=null; }
                else if (target==null) target=new Layer(root,label,depth,strip,shader,pass,page,flow);
                else target.Bind(pass,page);
            }
            bool Has(int bits) => (next & bits)!=0;
            int Shift(int part)=>d.Shape(part,outfit)>=AstralForm.Luna?10:0;
            Texture Ornament(int bit,int oldPage,int part) => !Has(bit) || !d.Visible(part) ? null : Shift(part)!=0 ? AstralArt.Attire(d.Shape(part,outfit)) : AstralArt.Get(oldPage);
            Set(ref rear,"Omens",.047f,motion.Divine.Rear,0,(d.V[132]&511)!=0?AstralArt.Omens:null);
            Set(ref front,"Planets",-.004f,motion.Divine.Front,0,(d.V[132]&2)!=0?AstralArt.Omens:null);
            Set(ref visions,"Manifest",.049f,motion.Divine.Visions,0,d.Special?AstralArt.Titans:null);
            int offset=modern?10:0;
            Set(ref sparks,"Stardust",.026f,motion.Sparks,4,Has(FxConfig.AstralMask)?AstralArt.Sparks(modern):null);
            if (Has(FxConfig.ParticleMask)) particles ??= new AstralParticles();
            else particles=null;
            Set(ref motes,"Motes",.005f,particles?.Strip,5,particles==null?null:modern?AstralArt.Dust:AstralArt.Get(FxConfig.ParticleMask));
            if (!Has(FxConfig.AuraAfterimage) && (d.V[132]&64)==0 && !d.Has(2)) { echoes?.Dispose();echoes=null; }
            else echoes ??= new AstralEcho(root,shader,flow);
            Set(ref wings,"SixWings",.021f,motion.Wings,Shift(0),Ornament(FxConfig.AuraWings,FxConfig.AuraWings,0));
            Set(ref otherWing,"RightWing",.021f,motion.OtherWing,Shift(1),d.Separate?Ornament(FxConfig.AuraWings,FxConfig.AuraWings,1):null);
            Set(ref ring,"Crown",.032f,motion.Crown,1+Shift(2),Ornament(FxConfig.AuraHalo,FxConfig.AuraHalo,2));
            Set(ref sigil,"Sigil",.054f,motion.Sigil,7,fx.UsesRingPage(false)?AstralArt.Get(FxConfig.AuraSigil):null);
            Set(ref orbits,"Orbits",.053f,motion.Orbits,17,fx.UsesRingPage(true)?AstralArt.Orbits:null);
            Set(ref seal,"Seal",.013f,motion.Seal,8+Shift(3),Ornament(FxConfig.AuraEye,FxConfig.AuraEye,3));
            Set(ref eye,"Oracle",.012f,motion.Eye,2+Shift(3),Ornament(FxConfig.AuraEye,FxConfig.AuraTrail,3));
            if (!Has(FxConfig.AuraTrail)) motion.Wake.Clear();
            Set(ref wake,"Rift",.043f,motion.Wake.Strip,3+offset,Has(FxConfig.AuraTrail)?AstralArt.Trail(modern):null);
            Set(ref spray,"CastDust",-.006f,motion.Reactions.Spray,5,Has(FxConfig.AuraSteps|FxConfig.AuraStrike)?AstralArt.Dust:null);
            Set(ref screen,"Veil",-.01f,motion.Reactions.Veil,9,fx.Border?AstralArt.Veil:null);
            if (configured?.Form!=fx.Form) { particles?.Clear(); motion.Reactions.Clear(); motion.Wake.Clear(); }
            AstralArt.Keep(fx,outfit);
            configured=fx;
        }

        internal void Draw(HeroController hero, MeshRenderer body, MeshFilter filter, Rigidbody2D rb,
                           FxConfig fx, Texture ramp, Texture flow, int effects)
        {
            if (configured!=fx || configuredRevision!=FlowRenderer.Revision) {
                if(configured!=fx || currentForm!=fx.Form)ClearHistory();
                Configure(fx,flow,fx.Form);
                if (!feet)
                    feet=hero.GetComponent<BoxCollider2D>();
            }
            var cs = hero.cState;
            if (cs == null || cs.dead || cs.transitioning || cs.hazardDeath || cs.hazardRespawning ||
                cs.isInCutsceneMovement || (body && (!body.enabled || body.forceRenderingOff))) {
                if (root.gameObject.activeSelf) root.gameObject.SetActive(false);
                ClearHistory();
                return;
            }
            if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);
            var actor = hero.transform;
            int room = hero.gameObject.scene.handle;
            var pos = actor.position;
            if (room != scene || Mathf.Abs(pos.x-lastX)>6 || Mathf.Abs(pos.y-lastY)>6 || Time.deltaTime>.1f)
                ClearHistory();
            lastX = pos.x; lastY = pos.y; scene = room;
            Vector2 speed = rb ? rb.linearVelocity : Vector2.zero;
            bool mirrored = actor.lossyScale.x < 0;
            // The world path must not flip with the player when turning.
            root.localScale = new Vector3(mirrored ? -1 : 1, 1, 1);
            root.rotation = Quaternion.identity;
            var page = filter ? filter.sharedMesh : null;
            bool danger=false;
            if(fx.Design.Has(16|1))danger=Physics2D.OverlapCircle(pos,3.5f,1<<(int)GlobalEnums.PhysLayers.ENEMY_ATTACK);
            if(Observing && !animator)animator=hero.GetComponent<tk2dSpriteAnimator>();
            var clip=animator?animator.CurrentClip:null;
            bool clash=cs.parryAttack || clip!=null && (clip.name=="Parry Clash" || clip.name=="Parry Cross Slash");
            bool live=fx.Design.Has(1) && hero.playerData!=null;
            var pose = new AstralPose {
                Binding=cs.isBinding, Parry=Parry || clash && !previousClash, Evade=Evade, Danger=danger,
                Contact=Contact, Kill=Kill, Boss=Boss, TargetX=TargetX, TargetY=TargetY,
                Preview = Plugin.PreviewCue, Right=cs.facingRight, Sprint=cs.isSprinting, Hurt=Hurt, Custom=Custom,
                Foot=feet && feet.enabled ? feet.bounds.min.y-pos.y+.035f : -.73f,
                Skill=cs.casting,
                X = pos.x, Y = pos.y, Vx = speed.x, Vy = speed.y, Mirrored = mirrored,
                Top = page ? Mathf.Clamp(page.bounds.max.y, 1.15f, 2.35f) : 1.45f,
                Air = !cs.onGround, Jump2 = cs.doubleJumping, Dash = cs.dashing || cs.airDashing,
                Cast = cs.casting || cs.isBinding, Strike = cs.attacking,
                Charge = cs.nailCharging && hero.artChargeEffect && hero.artChargeEffect.activeSelf,
                Charged = cs.nailCharging && hero.artChargedEffect && hero.artChargedEffect.activeSelf, Heavy = Heavy,
                Critical = (effects & 2) != 0 || live && hero.IsHealthCritical(), Full = (effects & 4) != 0 || live && hero.playerData.silk>0 && hero.playerData.silk>=hero.playerData.CurrentSilkMax, Hit = (effects >> 3) / 255f
            };
            float dt = frame == Time.frameCount ? 0 : Time.deltaTime;
            float visualDt = pose.Preview!=0 && dt==0 && frame!=Time.frameCount ? Time.unscaledDeltaTime : dt;
            Heavy = Hurt = Custom = Contact = Kill = Boss = Parry = Evade = false;
            previousClash=clash;
            motion.Step(pose, fx, visualDt);
            if(currentForm!=motion.Divine.Form)Configure(fx,flow,motion.Divine.Form);
            ramp=StageRamp(ramp,motion.Divine.Hue);
            particles?.Step(pose, fx, dt, motion.Energy, Terrain, motion);
            motion.Divine.Dim(particles?.Strip,motion.Divine.Weight,fx.Design.Has(8));
            echoes?.Step(pose,dt,body,page,ramp,fx);
            frame = Time.frameCount;
            int layer = hero.gameObject.layer, sort = body ? body.sortingLayerID : 0, order = body ? body.sortingOrder : 0;
            wake?.Upload(ramp, layer, sort, order);
            int Order(int i)=>order+(fx.Design.Has(16) && motion.Divine.Safety<.91f?-1:fx.Design.Part(i,5));
            ring?.Upload(ramp,layer,sort,Order(2));
            otherWing?.Upload(ramp,layer,sort,Order(1));
            rear?.Upload(ramp,layer,sort,order-1);
            front?.Upload(ramp,layer,sort,danger?order-1:order+1);
            visions?.Upload(ramp,layer,sort,order-1);
            sigil?.Upload(ramp, layer, sort, order);
            orbits?.Upload(ramp,layer,sort,order);
            spray?.Upload(ramp,layer,sort,order+1);
            screen?.Upload(ramp,layer,sort,32000);
            seal?.Upload(ramp,layer,sort,Order(3));
            wings?.Upload(ramp,layer,sort,Order(0));
            eye?.Upload(ramp,layer,sort,Order(3));
            sparks?.Upload(ramp, layer, sort, order);
            motes?.Upload(ramp, layer, sort, order);
        }

        public void Dispose()
        {
            if(tinted)Object.Destroy(tinted);
            rear?.Dispose();front?.Dispose();visions?.Dispose();otherWing?.Dispose();
            wings?.Dispose(); ring?.Dispose(); eye?.Dispose(); wake?.Dispose(); sparks?.Dispose();
            motes?.Dispose(); echoes?.Dispose();
            sigil?.Dispose(); seal?.Dispose(); orbits?.Dispose(); spray?.Dispose(); screen?.Dispose();
            if (root) Object.Destroy(root.gameObject);
            AstralArt.Keep(null);
            if (bundle) bundle.Unload(true);
        }
    }
}
