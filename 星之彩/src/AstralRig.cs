using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace StarColor
{
    // Keep thumbnails separate from the active costume. Browsing all ten sets
    // must never decode their full resolution textures.
    internal static class AstralArt
    {
        static Texture2D presets, collection;
        static Texture2D wings, ring, eye, sparks, particles, seal, sigils;
        static Texture2D costume, orbits, dust, wisps, glints, veil;
        static readonly string[] Names = { "luna", "wyrm", "chronos", "wraith", "plume" };
        internal static Texture2D Dust => Page(ref dust,"dust");
        internal static Texture2D Veil => Page(ref veil,"veil");
        internal static Texture2D Orbits => Page(ref orbits,"orbits");
        internal static Texture2D Sparks(bool modern) => modern ? Page(ref glints,"glints") : Page(ref sparks,"sparks");
        internal static Texture2D Attire(AstralForm form)
        {
            string file=Names[(int)form-(int)AstralForm.Luna];
            if (costume && costume.name!=file) Release(ref costume);
            return Page(ref costume,file);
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

        internal static Texture2D Preview(bool extended) => extended ? Page(ref collection,"collection") : Page(ref presets,"presets");
        internal static void ClosePreview()
        {
            Release(ref presets);
            Release(ref collection);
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
        internal static void Keep(FxConfig fx)
        {
            int mask=fx?.AuraMask ?? 0;
            int old=fx!=null && !fx.NewArt ? mask : 0, modern=mask & ~old;
            if ((old & FxConfig.AstralMask)==0) Release(ref sparks);
            if ((old & FxConfig.ParticleMask)==0) Release(ref particles);
            if ((old & FxConfig.AuraWings)==0) Release(ref wings);
            if ((old & FxConfig.AuraHalo)==0) Release(ref ring);
            if ((old & FxConfig.AuraEye)==0) Release(ref seal);
            if ((old & (FxConfig.AuraTrail|FxConfig.AuraEye))==0) Release(ref eye);
            if ((modern & FxConfig.AstralMask)==0) Release(ref glints);
            if ((modern & (FxConfig.AuraWings|FxConfig.AuraHalo|FxConfig.AuraEye))==0) Release(ref costume);
            if ((modern & FxConfig.AuraTrail)==0) Release(ref wisps);
            if ((modern & FxConfig.ParticleMask)==0 && (mask & (FxConfig.AuraStrike|FxConfig.AuraSteps))==0) Release(ref dust);
            if (fx==null || !fx.UsesRingPage(false)) Release(ref sigils);
            if (fx==null || !fx.UsesRingPage(true)) Release(ref orbits);
            if (fx==null || !fx.ScreenEnabled) Release(ref veil);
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
        int layerKey = -1;
        AstralForm form;
        BoxCollider2D feet;
        int frame = -1, scene;
        Layer wings, ring, eye, wake, sparks, seal, sigil, orbits, spray, screen;
        internal bool Heavy, Hurt;
        Layer motes;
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
            Heavy = Hurt = false;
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

        void Configure(FxConfig fx, Texture flow)
        {
            if (!shader) {
                bundle = AssetBundle.LoadFromMemory(FlowRenderer.Resource("astral.bundle"));
                shader = bundle ? bundle.LoadAsset<Shader>("assets/astral.shader") : null;
                if (!shader || !shader.isSupported || shader.name != "StarColor/Astral")
                    throw new InvalidDataException("Astral shader unavailable");
            }
            int next=fx.AuraMask;
            bool modern=fx.NewArt;
            // Reuse meshes when switching pages. Color and angle edits do not rebind layers.
            void Set(ref Layer target, string label, float depth, AstralStrip strip, int pass, Texture page)
            {
                if (!page) { target?.Dispose(); target=null; }
                else if (target==null) target=new Layer(root,label,depth,strip,shader,pass,page,flow);
                else target.Bind(pass,page);
            }
            bool Has(int bits) => (next & bits)!=0;
            Texture Ornament(int bit,int oldPage) => !Has(bit) ? null : modern ? AstralArt.Attire(fx.Form) : AstralArt.Get(oldPage);
            int offset=modern?10:0;
            Set(ref sparks,"Stardust",.026f,motion.Sparks,4,Has(FxConfig.AstralMask)?AstralArt.Sparks(modern):null);
            if (Has(FxConfig.ParticleMask)) particles ??= new AstralParticles();
            else particles=null;
            Set(ref motes,"Motes",.005f,particles?.Strip,5,particles==null?null:modern?AstralArt.Dust:AstralArt.Get(FxConfig.ParticleMask));
            if (!Has(FxConfig.AuraAfterimage)) { echoes?.Dispose();echoes=null; }
            else echoes ??= new AstralEcho(root,shader,flow);
            Set(ref wings,"SixWings",.021f,motion.Wings,offset,Ornament(FxConfig.AuraWings,FxConfig.AuraWings));
            Set(ref ring,"Crown",.032f,motion.Crown,1+offset,Ornament(FxConfig.AuraHalo,FxConfig.AuraHalo));
            Set(ref sigil,"Sigil",.054f,motion.Sigil,7,fx.UsesRingPage(false)?AstralArt.Get(FxConfig.AuraSigil):null);
            Set(ref orbits,"Orbits",.053f,motion.Orbits,17,fx.UsesRingPage(true)?AstralArt.Orbits:null);
            Set(ref seal,"Seal",.013f,motion.Seal,8+offset,Ornament(FxConfig.AuraEye,FxConfig.AuraEye));
            Set(ref eye,"Oracle",.012f,motion.Eye,2+offset,Ornament(FxConfig.AuraEye,FxConfig.AuraTrail));
            if (!Has(FxConfig.AuraTrail)) motion.Wake.Clear();
            Set(ref wake,"Rift",.043f,motion.Wake.Strip,3+offset,Has(FxConfig.AuraTrail)?AstralArt.Trail(modern):null);
            Set(ref spray,"CastDust",-.006f,motion.Reactions.Spray,5,Has(FxConfig.AuraSteps|FxConfig.AuraStrike)?AstralArt.Dust:null);
            Set(ref screen,"Veil",-.01f,motion.Reactions.Veil,9,fx.ScreenEnabled?AstralArt.Veil:null);
            if (form!=fx.Form) { particles?.Clear(); motion.Reactions.Clear(); motion.Wake.Clear(); }
            AstralArt.Keep(fx);
            form=fx.Form;
            layerKey=fx.LayerKey;
        }

        internal void Draw(HeroController hero, MeshRenderer body, MeshFilter filter, Rigidbody2D rb,
                           FxConfig fx, Texture ramp, Texture flow, int effects)
        {
            if (layerKey!=fx.LayerKey) {
                Configure(fx,flow);
                if ((fx.AuraMask & (FxConfig.AuraGround|FxConfig.AuraSteps))!=0 && !feet)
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
            var pose = new AstralPose {
                Preview = Plugin.PreviewCue, Right=cs.facingRight, Sprint=cs.isSprinting, Hurt=Hurt,
                Foot=(fx.AuraMask & (FxConfig.AuraGround|FxConfig.AuraSteps))!=0 && feet && feet.enabled ? feet.bounds.min.y-pos.y+.035f : -.73f,
                Skill=cs.casting,
                X = pos.x, Y = pos.y, Vx = speed.x, Vy = speed.y, Mirrored = mirrored,
                Top = page ? Mathf.Clamp(page.bounds.max.y, 1.15f, 2.35f) : 1.45f,
                Air = !cs.onGround, Jump2 = cs.doubleJumping, Dash = cs.dashing || cs.airDashing,
                Cast = cs.casting || cs.isBinding, Strike = cs.attacking,
                Charge = cs.nailCharging && hero.artChargeEffect && hero.artChargeEffect.activeSelf,
                Charged = cs.nailCharging && hero.artChargedEffect && hero.artChargedEffect.activeSelf, Heavy = Heavy,
                Critical = (effects & 2) != 0, Full = (effects & 4) != 0, Hit = (effects >> 3) / 255f
            };
            float dt = frame == Time.frameCount ? 0 : Time.deltaTime;
            float visualDt = pose.Preview!=0 && dt==0 && frame!=Time.frameCount ? Time.unscaledDeltaTime : dt;
            Heavy = Hurt = false;
            motion.Step(pose, fx, visualDt);
            particles?.Step(pose, fx, dt, motion.Energy, Terrain, motion);
            echoes?.Step(pose, dt, body, page, ramp, fx);
            frame = Time.frameCount;
            int layer = hero.gameObject.layer, sort = body ? body.sortingLayerID : 0, order = body ? body.sortingOrder : 0;
            wake?.Upload(ramp, layer, sort, order);
            ring?.Upload(ramp, layer, sort, order);
            sigil?.Upload(ramp, layer, sort, order);
            orbits?.Upload(ramp,layer,sort,order);
            spray?.Upload(ramp,layer,sort,order+1);
            screen?.Upload(ramp,layer,sort,32000);
            seal?.Upload(ramp, layer, sort, order);
            wings?.Upload(ramp, layer, sort, order);
            eye?.Upload(ramp, layer, sort, order);
            sparks?.Upload(ramp, layer, sort, order);
            motes?.Upload(ramp, layer, sort, order);
        }

        public void Dispose()
        {
            wings?.Dispose(); ring?.Dispose(); eye?.Dispose(); wake?.Dispose(); sparks?.Dispose();
            motes?.Dispose(); echoes?.Dispose();
            sigil?.Dispose(); seal?.Dispose(); orbits?.Dispose(); spray?.Dispose(); screen?.Dispose();
            if (root) Object.Destroy(root.gameObject);
            AstralArt.Keep(null);
            if (bundle) bundle.Unload(true);
        }
    }
}
