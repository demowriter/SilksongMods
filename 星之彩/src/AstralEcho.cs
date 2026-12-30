using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace StarColor
{
    // Cache just the current tk2d pose. Never clone or read back the skin texture.
    internal sealed class AstralEcho : IDisposable
    {
        sealed class Frame
        {
            internal Mesh mesh;
            internal MeshRenderer view;
            internal MeshFilter filter;
            internal Material ink;
            internal Vector3 origin;
            internal float life;
        }
        readonly Frame[] frames = new Frame[3];
        readonly List<Vector3> points = new List<Vector3>(16);
        readonly List<Vector2> uv = new List<Vector2>(16);
        readonly List<Color32> colors = new List<Color32>(16);
        readonly List<int> triangles = new List<int>(24);
        readonly Transform root;
        readonly Shader shader;
        readonly Texture flow;
        float cooldown;
        Frame mirror;
        int next;
        bool disabled;

        internal AstralEcho(Transform parent, Shader shader, Texture flow)
        {
            root = parent; this.shader = shader; this.flow = flow;
        }

        Frame Create()
        {
            var go = new GameObject("StarColor_Echo");
            go.transform.SetParent(root, false);
            var mesh = new Mesh { name = "StarColor_Echo", hideFlags = HideFlags.HideAndDontSave };
            mesh.MarkDynamic();
            var filter=go.AddComponent<MeshFilter>();filter.sharedMesh=mesh;
            var view = go.AddComponent<MeshRenderer>();
            view.shadowCastingMode = ShadowCastingMode.Off;
            view.receiveShadows = false;
            view.enabled = false;
            var ink = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            ink.SetFloat("_ShineStrength", 6);
            ink.SetTexture("_ShineTex", flow);
            view.sharedMaterial = ink;
            return new Frame { mesh = mesh, view = view, ink = ink,filter=filter };
        }

        void Capture(Mesh mesh, MeshRenderer body, Texture ramp,bool fracture)
        {
            var material = body.sharedMaterial;
            if (!material || !material.HasProperty("_MainTex")) return;
            var page = material.GetTexture("_MainTex");
            if (!page || !mesh || !mesh.isReadable || mesh.vertexCount > 512 || mesh.subMeshCount == 0) return;
            mesh.GetVertices(points);
            mesh.GetUVs(0, uv);
            mesh.GetTriangles(triangles, 0);
            if (points.Count == 0 || uv.Count != points.Count || triangles.Count == 0) return;
            var matrix = body.localToWorldMatrix;
            for (int i = 0; i < points.Count; i++) {
                var point = matrix.MultiplyVector(points[i]);
                point.z = 0;
                points[i] = point;
            }
            var f = frames[next] ?? (frames[next] = Create());
            next = (next+1) % frames.Length;
            f.origin = body.transform.position + Vector3.forward * .018f;
            f.view.gameObject.layer = body.gameObject.layer;
            f.view.sortingOrder = body.sortingOrder;
            f.view.sortingLayerID = body.sortingLayerID;
            f.mesh.Clear();
            f.mesh.SetVertices(points);
            f.mesh.SetUVs(0, uv);
            if (colors.Count != points.Count) {
                colors.Clear();
                for (int i=0; i<points.Count; i++) colors.Add(new Color32(0,0,0,255));
            }
            f.mesh.SetColors(colors);
            f.mesh.SetTriangles(triangles, 0);
            f.ink.SetFloat("_ShineStrength",fracture?16:6);
            f.ink.SetTexture("_MainTex", page);
            f.ink.SetTexture("_ShineTimelineTex", ramp);
            f.ink.SetFloat("_AmbientLerp", 1);
            f.view.transform.position = f.origin;
            f.life = .26f;
            f.view.enabled = true;
        }

        static void Hide(Frame f)
        {
            f.view.enabled = false;
            f.ink.SetTexture("_MainTex", null);
            f.life = 0;
        }

        internal void Clear()
        {
            foreach (var f in frames) if (f != null && f.life > 0) Hide(f);
            if(mirror!=null)Hide(mirror);
            cooldown = 0;
        }

        internal void Step(AstralPose p, float dt, MeshRenderer body, Mesh mesh, Texture ramp, FxConfig fx)
        {
            if (disabled || dt <= 0 || !body) return;
            try {
                foreach (var f in frames) {
                    if (f == null || f.life <= 0) continue;
                    f.life -= dt;
                    if (f.life <= 0) { Hide(f); continue; }
                    f.view.transform.position = f.origin;
                    f.ink.SetFloat("_AmbientLerp", f.life/.26f);
                }
                if((fx.Design.V[132]&64)!=0 && !p.Air && mesh && body.sharedMaterial && body.sharedMaterial.HasProperty("_MainTex")){
                    var f=mirror??=Create();
                    // Reuse the live sprite mesh and skin atlas, mirrored around the collision foot.
                    if(f.filter.sharedMesh!=mesh)f.filter.sharedMesh=mesh;
                    f.view.gameObject.layer=body.gameObject.layer;
                    f.view.sortingOrder=body.sortingOrder-1;f.view.sortingLayerID=body.sortingLayerID;
                    f.view.transform.localPosition=new Vector3(0,1.42f*p.Foot,.035f);
                    f.view.transform.localScale=new Vector3(p.Mirrored?-1:1,-.42f,1);
                    f.ink.SetTexture("_MainTex",body.sharedMaterial.GetTexture("_MainTex"));
                    f.ink.SetTexture("_ShineTimelineTex",ramp);f.ink.SetFloat("_AmbientLerp",.49f);
                    f.view.enabled=true;
                }else if(mirror!=null && mirror.view.enabled)Hide(mirror);
                cooldown -= dt;
                if (p.Evade && fx.Design.Has(2) || (fx.AuraMask&FxConfig.AuraAfterimage)!=0 && cooldown <= 0 && (p.Dash || p.Vx*p.Vx+p.Vy*p.Vy > 54)) {
                    cooldown = Mathf.Max(.043f, 7.1f/fx.AuraIntensity);
                    Capture(mesh, body, ramp,p.Evade);
                }
            } catch (Exception ex) {
                disabled = true;
                Clear();
                Debug.LogWarning("StarColor echo disabled for this mesh. " + ex);
            }
        }

        public void Dispose()
        {
            if(mirror!=null){if(mirror.view)Object.Destroy(mirror.view.gameObject);Object.Destroy(mirror.ink);Object.Destroy(mirror.mesh);}
            foreach (var f in frames) if (f != null) {
                if (f.view) { f.view.enabled = false; Object.Destroy(f.view.gameObject); }
                Object.Destroy(f.mesh);
                Object.Destroy(f.ink);
            }
        }
    }
}
