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
        static bool portraits,petActive;
        internal static Texture2D Portraits{get{portraits=true;return Familiars;}}
        static Texture2D wings, ring, eye, sparks, particles, seal, sigils;
        static Texture2D omens,titans,orbits, dust, wisps, glints, veil;
        static readonly string[] Names = { "luna", "wyrm", "chronos", "wraith", "plume", "rlyeh", "gate", "chaos", "forest", "nucleus" };
        static readonly Texture2D[] costumes=new Texture2D[Names.Length];
        static int touched;
        static bool omensUsed,titansUsed;
        static Texture2D pact,familiars,spells,orrery,descent,relic;
        internal static Texture2D Pact=>Page(ref pact,"pact");
        internal static Texture2D Familiars=>Page(ref familiars,"familiars");
        internal static Texture2D Spells=>Page(ref spells,"spells");
        internal static Texture2D Orrery=>Page(ref orrery,"orrery");
        internal static Texture2D Descent=>Page(ref descent,"descent");
        internal static Texture2D Relic=>Page(ref relic,"relic");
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
            portraits=false;if(!petActive)Release(ref familiars);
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
            petActive=fx!=null && fx.NeedsPartner;
            if(!petActive){if(!portraits)Release(ref familiars);Release(ref spells);Release(ref pact);}
            if(fx==null || !fx.Design.Clock)Release(ref orrery);
            if(fx==null || !fx.Design.Descend)Release(ref descent);
            if(fx==null || !fx.Design.Relic)Release(ref relic);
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
    internal sealed partial class AstralRig : IDisposable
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
            internal readonly Mesh mesh;
            internal readonly Material paint;
            internal readonly AstralStrip strip;
            int indices,renderQueue=3000;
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
                mesh.bounds = new Bounds(Vector3.zero, new Vector3(38, 38, .02f));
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
            internal void Upload(Texture ramp, int layer, int sort, int order, int queue=3000)
            {
                if (strip.Count == 0) { view.enabled = false; return; }
                if (queue != renderQueue) paint.renderQueue=renderQueue=queue;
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
        Texture flowMap;
        FxConfig configured;
        int configuredRevision=-1,configuredToken=-1;
        BoxCollider2D feet;
        int frame = -1, scene;
        Layer wings, ring, eye, wake, sparks, seal, sigil, orbits, spray, screen;
        internal bool Heavy, Hurt, Custom;
        int lastAttackCount;
        // Adjacent slashes need not clear attacking for a rendered frame. Harpoon
        // queues also advance the native count, so consume them without firing.
        bool ReadSwing(HeroControllerStates state){
            bool changed=state.attacking && lastAttackCount!=state.attackCount;
            lastAttackCount=state.attackCount;
            return changed;
        }
        Layer companion,spell,rite;
        int bodyPass;
        bool raised;
        internal bool IgnoreCompanionHit(GameObject source)=>source && root && source==root.gameObject &&
            (configured==null || !configured.Pact.Has(PactOptions.Credit) || pet==null || pet.Flight.Finisher);
        AstralFamiliar pet;
        bool petFailed;
        AstralStudio studio;
        Layer motes,otherWing,rear,front,visions,mechanism,dream,impacts;
        internal int Family,ArtId;
        AstralForm currentForm;
        Texture2D tinted;
        readonly Color32[] tints=new Color32[16*15];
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
            Family=ArtId=0;Heavy = Hurt = Custom = Contact = Kill = Boss = Parry = Evade = false;
            pet?.Clear();senseIn=0;maskDirty=true;motion.ResetAction();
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
            flowMap=flow;var d=fx.Design;currentForm=outfit;
            if(configured!=fx || configuredRevision!=FlowRenderer.Revision){baseRamp=null;lastTint=-2;maskDirty=true;}
            int next=fx.AuraMask;
            bool modern=fx.NewArt;
            // Changing a colour, angle or preset rebinds existing meshes. No new draw objects per edit.
            void Set(ref Layer target, string label, float depth, AstralStrip strip, int pass, Texture page)
            {
                if (!page) { target?.Dispose(); target=null; return; }
                if (target==null) target=new Layer(root,label,depth,strip,shader,pass,page,flow);
                else target.Bind(pass,page);
                // Echoes use this material field for lifetime on a separate material. On an ornament
                // it requests highlight compression only for the overlapping back layers of an Old God.
                bool back=depth>0 && pass!=12 && pass!=18;
                target.paint.SetFloat("_AmbientLerp",outfit<AstralForm.Rlyeh?0:back?1:.25f);
            }
            bool Has(int bits) => (next & bits)!=0;
            int Shift(int part)=>d.Shape(part,outfit)>=AstralForm.Luna?10:0;
            Texture Ornament(int bit,int oldPage,int part) => !Has(bit) || !d.Visible(part) ? null : Shift(part)!=0 ? AstralArt.Attire(d.Shape(part,outfit)) : AstralArt.Get(oldPage);
            if(configured?.Companion!=fx.Companion)petFailed=false;
            if(!fx.NeedsPartner)pet=null;
            else pet??=new AstralFamiliar();
            raised=pet!=null && pet.Flight.AscendedBody;
            bodyPass=fx.Pact.Tint==0?20:21;
            Set(ref companion,"Familiar",-.003f,pet?.Flight.Body,bodyPass,pet==null?null:raised?AstralArt.Pact:AstralArt.Familiars);
            Set(ref spell,"Miracle",-.005f,pet?.Flight.Magic,bodyPass,pet!=null?AstralArt.Spells:null);
            Set(ref rite,"Pact",-.006f,pet?.Flight.Ascension,bodyPass,pet!=null?AstralArt.Pact:null);
            Set(ref mechanism,"Orrery",.046f,motion.Divine.Mechanism,0,d.Clock?AstralArt.Orrery:null);
            Set(ref dream,"Threshold",.048f,motion.Divine.Dream,0,d.Descend?AstralArt.Descent:null);
            Set(ref impacts,"Relics",.006f,motion.Divine.Impacts,0,d.Relic?AstralArt.Relic:null);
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
            bool reflect=(d.V[132]&64)!=0;
            Set(ref reflectedLeft,"Pool",.058f,lake,Shift(0),reflect?Ornament(FxConfig.AuraWings,FxConfig.AuraWings,0):null);
            Set(ref reflectedRight,"PoolR",.058f,lakeRight,Shift(1),reflect && d.Separate?Ornament(FxConfig.AuraWings,FxConfig.AuraWings,1):null);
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
            configured=fx;configuredRevision=FlowRenderer.Revision;configuredToken=fx.StudioToken;
        }

        internal void Draw(HeroController hero, MeshRenderer body, MeshFilter filter, Rigidbody2D rb,
                           FxConfig fx, Texture ramp, Texture flow, int effects)
        {
            if (configured!=fx || configuredRevision!=FlowRenderer.Revision || configuredToken!=fx.StudioToken) {
                if(configured!=fx || currentForm!=fx.Form || configuredToken!=fx.StudioToken)ClearHistory();
                Configure(fx,flow,fx.Form);
                if (!feet)
                    feet=hero.GetComponent<BoxCollider2D>();
            }
            bool showing=fx.Preview>=9;
            if(!showing && studio!=null){studio.Dispose();studio=null;ClearHistory();}
            var cs = hero.cState;
            if (cs == null || cs.dead || cs.transitioning || cs.hazardDeath || cs.hazardRespawning ||
                cs.isInCutsceneMovement || (body && (!body.enabled || body.forceRenderingOff))) {
                if (root.gameObject.activeSelf) root.gameObject.SetActive(false);
                ClearHistory();
                return;
            }
            if(root.gameObject.activeSelf==showing)root.gameObject.SetActive(!showing);
            var actor = hero.transform;
            int room = UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle;
            var pos = actor.position;
            if (!showing && (room != scene || Mathf.Abs(pos.x-lastX)>6 || Mathf.Abs(pos.y-lastY)>6 || Time.deltaTime>.1f))
                ClearHistory();
            lastX = pos.x; lastY = pos.y; scene = room;
            Vector2 speed = rb ? rb.linearVelocity : Vector2.zero;
            bool mirrored = actor.lossyScale.x < 0;
            // The world path must not flip with the player when turning.
            // Some rooms place opaque scenery only a few thousandths behind the hero. Keep the
            // relative depth of the painted planes inside that gap, without disabling terrain depth.
            root.localScale = new Vector3(mirrored ? -1 : 1, 1, .015f);
            root.rotation = Quaternion.identity;
            var page = filter ? filter.sharedMesh : null;
            bool danger=Sense(pos,fx);
            if((showing || Observing) && !animator)animator=hero.GetComponent<tk2dSpriteAnimator>();
            var clip=animator?animator.CurrentClip:null;
            bool clash=cs.parryAttack || clip!=null && (clip.name=="Parry Clash" || clip.name=="Parry Cross Slash");
            bool live=fx.Design.Has(1) && hero.playerData!=null;
            var pose = new AstralPose {
                Focus=hasFocus,LookX=look.x,LookY=look.y,ArtFamily=Family,ArtId=ArtId,
                Binding=cs.isBinding, Parry=Parry || clash && !previousClash, Evade=Evade, Danger=danger,
                Contact=Contact, Kill=Kill, Boss=Boss, TargetX=TargetX, TargetY=TargetY,
                Preview = fx.Preview, Right=cs.facingRight, Sprint=cs.isSprinting, Hurt=Hurt, Custom=Custom,
                Foot=feet && feet.enabled ? feet.bounds.min.y-pos.y+.035f : -.73f,
                Skill=cs.casting,
                X = pos.x, Y = pos.y, Vx = speed.x, Vy = speed.y, Mirrored = mirrored,
                Top = page ? Mathf.Clamp(page.bounds.max.y, 1.15f, 2.35f) : 1.45f,
                Air = !cs.onGround, Jump2 = cs.doubleJumping, Dash = cs.dashing || cs.airDashing,
                Cast = cs.casting || cs.isBinding, Strike = cs.attacking, Swing=ReadSwing(cs), Dodging=cs.evading,
                Charge = cs.nailCharging && hero.artChargeEffect && hero.artChargeEffect.activeSelf,
                Charged = cs.nailCharging && hero.artChargedEffect && hero.artChargedEffect.activeSelf, Heavy = Heavy,
                Critical = (effects & 2) != 0 || live && hero.IsHealthCritical(), Full = (effects & 4) != 0 || live && hero.playerData.silk>0 && hero.playerData.silk>=hero.playerData.CurrentSilkMax, Hit = (effects >> 3) / 255f
            };
            float dt = frame == Time.frameCount ? 0 : Time.deltaTime;
            float visualDt = pose.Preview!=0 && dt==0 && frame!=Time.frameCount ? Time.unscaledDeltaTime : dt;
            Family=ArtId=0;Heavy = Hurt = Custom = Contact = Kill = Boss = Parry = Evade = false;
            previousClash=clash;
            if(showing){
                if(!animator)animator=hero.GetComponent<tk2dSpriteAnimator>();
                if(studio==null){studio=new AstralStudio();ClearHistory();}
                if(frame==Time.frameCount || !studio.Next(fx.StudioToken,ref pose,ref visualDt))return;
                dt=visualDt;
            }
            motion.Step(pose, fx, visualDt);
            if(currentForm!=motion.Divine.Form)Configure(fx,flow,motion.Divine.Form);
            if(pet!=null && !petFailed && frame!=Time.frameCount){
                try{
                    pet.Step(hero,root.gameObject,fx,pose,visualDt,motion.Divine);
                    if(raised!=pet.Flight.AscendedBody){
                        raised=pet.Flight.AscendedBody;
                        companion.Bind(bodyPass,raised?AstralArt.Pact:AstralArt.Familiars);
                    }
                }
                catch(Exception e){
                    pet.Clear();petFailed=true;
                    Debug.LogWarning("StarColor familiar stopped. "+e);
                }
            }
            ramp=StageRamp(ramp,motion.Divine.Hue);
            particles?.Step(pose, fx, dt, motion.Energy, showing?null:Terrain, motion);
            motion.Divine.Dim(particles?.Strip,motion.Divine.Weight,fx.Design.Has(8));
            if(!showing)echoes?.Step(pose,dt,body,page,ramp,fx);
            MirrorWings(motion.Divine.Reflect,pose.Foot,fx);
            frame = Time.frameCount;
            int layer = hero.gameObject.layer, sort = body ? body.sortingLayerID : 0, order = body ? body.sortingOrder : 0;
            companion?.Upload(ramp,layer,sort,order+1);
            spell?.Upload(ramp,layer,sort,order);
            rite?.Upload(ramp,layer,sort,order+1);
            wake?.Upload(ramp, layer, sort, order);
            // Match the actor's transparent queue. Never push default wings down an entire sorting
            // order during combat: their local Z already places them behind the hero.
            var actorPaint=body?body.sharedMaterial:null;
            int queue=actorPaint?actorPaint.renderQueue:3000;
            if(queue<=2500 || queue>3500)queue=3000;
            int Order(int i)=>order+(fx.Design.Has(16) && motion.Divine.Safety<.91f?Math.Min(0,fx.Design.Part(i,5)):fx.Design.Part(i,5));
            reflectedLeft?.Upload(ramp,layer,sort,order,queue);
            reflectedRight?.Upload(ramp,layer,sort,order,queue);
            ring?.Upload(ramp,layer,sort,Order(2),queue);
            otherWing?.Upload(ramp,layer,sort,Order(1),queue);
            mechanism?.Upload(ramp,layer,sort,order,queue);
            dream?.Upload(ramp,layer,sort,order,queue);
            impacts?.Upload(ramp,layer,sort,order,queue);
            rear?.Upload(ramp,layer,sort,order,queue);
            front?.Upload(ramp,layer,sort,danger?order-1:order+1);
            visions?.Upload(ramp,layer,sort,order,queue);
            sigil?.Upload(ramp, layer, sort, order,queue);
            orbits?.Upload(ramp,layer,sort,order,queue);
            spray?.Upload(ramp,layer,sort,order+1);
            screen?.Upload(ramp,layer,sort,32000);
            seal?.Upload(ramp,layer,sort,Order(3),queue);
            wings?.Upload(ramp,layer,sort,Order(0),queue);
            eye?.Upload(ramp,layer,sort,Order(3),queue);
            sparks?.Upload(ramp, layer, sort, order,queue);
            motes?.Upload(ramp, layer, sort, order);
            if(showing)studio.Render(this,body,page,animator,pose);
        }

        public void Dispose()
        {
            if(tinted)Object.Destroy(tinted);
            reflectedLeft?.Dispose();reflectedRight?.Dispose();
            companion?.Dispose();spell?.Dispose();rite?.Dispose();
            studio?.Dispose();mechanism?.Dispose();dream?.Dispose();impacts?.Dispose();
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
