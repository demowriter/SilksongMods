using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace StarColor
{
    // Menu and live meshes share the decoded pages. The eye and the rift are
    // different UV islands on the same page. No PNGs are needed at startup.
    internal static class AstralArt
    {
        static Texture2D wings, ring, eye, sparks, particles, seal, sigils, presets;
        internal static Texture2D Sparks => Page(ref sparks, "astral.sparks.png");
        static bool preview;
        static int active;

        static Texture2D Page(ref Texture2D tex, string file)
        {
            if (tex) return tex;
            var page = new Texture2D(2, 2, TextureFormat.RGBA32, true, true) {
                name = file, hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear
            };
            try {
                if (!page.LoadImage(FlowRenderer.Resource(file), true))
                    throw new InvalidDataException(file);
                return tex = page;
            } catch { Object.Destroy(page); throw; }
        }

        internal static Texture2D Get(int bit)
        {
            switch (bit) {
                case FxConfig.AuraEye: return Page(ref seal, "astral.seal.png");
                case FxConfig.AuraSigil: return Page(ref sigils, "astral.sigils.png");
                case FxConfig.ParticleMask: return Page(ref particles, "astral.particles.png");
                case FxConfig.AuraWings: return Page(ref wings, "astral.wings.png");
                case FxConfig.AuraHalo: return Page(ref ring, "astral.ring.png");
                default: return Page(ref eye, "astral.eye.png");
            }
        }

        internal static Texture2D Preview(int bit)
        {
            preview = true;
            return Get(bit);
        }

        internal static Texture2D PresetPreview()
        {
            preview = true;
            return Page(ref presets, "astral.presets.png");
        }

        internal static void ClosePreview()
        {
            if (!preview) return;
            preview = false;
            if (presets) { Object.Destroy(presets); presets = null; }
            Keep(active);
        }

        internal static void Keep(int mask)
        {
            active = mask;
            if ((mask & FxConfig.AstralMask) == 0 && sparks) { Object.Destroy(sparks); sparks = null; }
            if (preview) return;
            if ((mask & FxConfig.ParticleMask) == 0 && particles) { Object.Destroy(particles); particles = null; }
            if ((mask & FxConfig.AuraWings) == 0 && wings) { Object.Destroy(wings); wings = null; }
            if ((mask & FxConfig.AuraHalo) == 0 && ring) { Object.Destroy(ring); ring = null; }
            if ((mask & FxConfig.AuraEye) == 0 && seal) { Object.Destroy(seal); seal = null; }
            if ((mask & FxConfig.AuraSigil) == 0 && sigils) { Object.Destroy(sigils); sigils = null; }
            if ((mask & (FxConfig.AuraTrail | FxConfig.AuraEye)) == 0 && eye) { Object.Destroy(eye); eye = null; }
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
                paint.SetTexture("_MainTex", page);
                paint.SetTexture("_ShineTex", flow);
                paint.SetFloat("_ShineStrength", pass);
                view.sharedMaterial = paint;
                view.enabled = false;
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
        int mask, frame = -1, scene;
        Layer wings, ring, eye, wake, sparks, seal, sigil;
        internal bool Heavy;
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
            Heavy = false;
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

        void Configure(int next, Texture flow)
        {
            if (!shader) {
                bundle = AssetBundle.LoadFromMemory(FlowRenderer.Resource("astral.bundle"));
                shader = bundle ? bundle.LoadAsset<Shader>("assets/astral.shader") : null;
                if (!shader || !shader.isSupported || shader.name != "StarColor/Astral")
                    throw new InvalidDataException("Astral shader unavailable");
            }
            int changed = next ^ mask;
            if ((next & FxConfig.AstralMask) == 0) { sparks?.Dispose(); sparks = null; }
            else if (sparks == null)
                sparks = new Layer(root, "Stardust", .026f, motion.Sparks, shader, 4, AstralArt.Sparks, flow);
            if ((next & FxConfig.ParticleMask) == 0) {
                motes?.Dispose(); motes = null; particles = null;
            } else if (motes == null) {
                particles = new AstralParticles();
                motes = new Layer(root, "Motes", .005f, particles.Strip, shader, 5, AstralArt.Get(FxConfig.ParticleMask), flow);
            }
            if ((next & FxConfig.AuraAfterimage) == 0) { echoes?.Dispose(); echoes = null; }
            else if (echoes == null) echoes = new AstralEcho(root, shader, flow);
            if ((changed & FxConfig.AuraWings) != 0) {
                wings?.Dispose(); wings = null;
                if ((next & FxConfig.AuraWings) != 0)
                    wings = new Layer(root, "SixWings", .021f, motion.Wings, shader, 0, AstralArt.Get(FxConfig.AuraWings), flow);
            }
            if ((changed & FxConfig.AuraHalo) != 0) {
                ring?.Dispose(); ring = null;
                if ((next & FxConfig.AuraHalo) != 0)
                    ring = new Layer(root, "Crown", .032f, motion.Crown, shader, 1, AstralArt.Get(FxConfig.AuraHalo), flow);
            }
            if ((changed & FxConfig.AuraSigil) != 0) {
                sigil?.Dispose(); sigil = null;
                if ((next & FxConfig.AuraSigil) != 0)
                    sigil = new Layer(root, "Sigil", .054f, motion.Sigil, shader, 7, AstralArt.Get(FxConfig.AuraSigil), flow);
            }
            if ((changed & FxConfig.AuraEye) != 0) {
                seal?.Dispose(); eye?.Dispose(); seal = eye = null;
                if ((next & FxConfig.AuraEye) != 0) {
                    seal = new Layer(root, "Seal", .013f, motion.Seal, shader, 8, AstralArt.Get(FxConfig.AuraEye), flow);
                    eye = new Layer(root, "Oracle", .012f, motion.Eye, shader, 2, AstralArt.Get(FxConfig.AuraTrail), flow);
                }
            }
            if ((changed & FxConfig.AuraTrail) != 0) {
                wake?.Dispose(); wake = null;
                motion.Wake.Clear();
                if ((next & FxConfig.AuraTrail) != 0)
                    wake = new Layer(root, "Rift", .043f, motion.Wake.Strip, shader, 3, AstralArt.Get(FxConfig.AuraTrail), flow);
            }
            AstralArt.Keep(mask = next);
        }

        internal void Draw(HeroController hero, MeshRenderer body, MeshFilter filter, Rigidbody2D rb,
                           FxConfig fx, Texture ramp, Texture flow, int effects)
        {
            int next = fx.AuraMask;
            if (next != mask) Configure(next, flow);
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
                Preview = Plugin.PreviewCue,
                X = pos.x, Y = pos.y, Vx = speed.x, Vy = speed.y, Mirrored = mirrored,
                Top = page ? Mathf.Clamp(page.bounds.max.y, 1.15f, 2.35f) : 1.45f,
                Air = !cs.onGround, Jump2 = cs.doubleJumping, Dash = cs.dashing,
                Cast = cs.casting || cs.isBinding, Strike = cs.attacking,
                Charge = cs.nailCharging && hero.artChargeEffect && hero.artChargeEffect.activeSelf,
                Charged = cs.nailCharging && hero.artChargedEffect && hero.artChargedEffect.activeSelf, Heavy = Heavy,
                Critical = (effects & 2) != 0, Full = (effects & 4) != 0, Hit = (effects >> 3) / 255f
            };
            float dt = frame == Time.frameCount ? 0 : Time.deltaTime;
            float visualDt = pose.Preview!=0 && dt==0 && frame!=Time.frameCount ? Time.unscaledDeltaTime : dt;
            Heavy = false;
            motion.Step(pose, fx, visualDt);
            particles?.Step(pose, fx, dt, motion.Energy, Terrain, motion);
            echoes?.Step(pose, dt, body, page, ramp, fx);
            frame = Time.frameCount;
            int layer = hero.gameObject.layer, sort = body ? body.sortingLayerID : 0, order = body ? body.sortingOrder : 0;
            wake?.Upload(ramp, layer, sort, order);
            ring?.Upload(ramp, layer, sort, order);
            sigil?.Upload(ramp, layer, sort, order);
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
            sigil?.Dispose(); seal?.Dispose();
            if (root) Object.Destroy(root.gameObject);
            AstralArt.Keep(0);
            if (bundle) bundle.Unload(true);
        }
    }
}
