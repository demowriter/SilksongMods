using System;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace StarColor
{
    internal sealed partial class AstralRig
    {
        // Only the hero mesh and the selected layers enter this transparent target.
        // Never capture the frame buffer, move the real hero or play an animation on it.
        sealed class AstralStudio : IDisposable
        {
            readonly AstralRehearsal clock=new AstralRehearsal();
            CommandBuffer buffer;
            RenderTexture target;
            Texture2D reader;
            Material ink,natural;
            readonly EchoSample[] samples={new EchoSample(),new EchoSample(),new EchoSample()};
            Material mirror;
            float gap,delta;int next;
            sealed class EchoSample {
                internal Mesh Shape;internal Material Paint;
                internal float X,Y,Life;
            }
            static Material EchoMaterial(AstralRig rig){
                var m=new Material(rig.shader){hideFlags=HideFlags.HideAndDontSave};
                m.SetFloat("_ShineStrength",6);return m;
            }
            // Draw a snapshot of the actual sampled animation frame, never the live actor's current frame.
            void Echoes(AstralRig rig,Mesh actor,Texture sheet,AstralPose p){
                var fx=rig.configured;
                if(focus!=0 && focus!=6)return;
                if((fx.Design.V[132]&64)!=0 && !p.Air){
                    if(!mirror)mirror=EchoMaterial(rig);
                    mirror.SetTexture("_MainTex",sheet);mirror.SetTexture("_ShineTimelineTex",rig.tinted);
                    mirror.SetTexture("_ShineTex",rig.flowMap);mirror.SetFloat("_AmbientLerp",.49f);
                    buffer.DrawMesh(actor,Matrix4x4.TRS(new Vector3(0,p.Y+1.42f*p.Foot,0),Quaternion.identity,new Vector3(-1,-.42f,1)),mirror,0,0);
                }
                if((fx.AuraMask&FxConfig.AuraAfterimage)==0)return;
                gap-=delta;
                foreach(var e in samples){
                    if(e.Life<=0 || (e.Life-=delta)<=0 || !e.Paint)continue;
                    e.Paint.SetFloat("_AmbientLerp",e.Life/.26f);
                    buffer.DrawMesh(e.Shape,Matrix4x4.TRS(new Vector3(e.X-p.X,e.Y,0),Quaternion.identity,new Vector3(-1,1,1)),e.Paint,0,0);
                }
                if(gap>0 || !(p.Dash || p.Vx*p.Vx+p.Vy*p.Vy>54) || actor!=sprite || !sprite)return;
                var s=samples[next];next=(next+1)%samples.Length;gap=Mathf.Max(.043f,7.1f/fx.AuraIntensity);
                if(!s.Paint){s.Paint=EchoMaterial(rig);s.Shape=Object.Instantiate(sprite);s.Shape.hideFlags=HideFlags.HideAndDontSave;}
                s.Shape.vertices=points;s.Shape.uv=uv;s.X=p.X;s.Y=p.Y;s.Life=.26f;
                s.Paint.SetTexture("_MainTex",sheet);s.Paint.SetTexture("_ShineTimelineTex",rig.tinted);s.Paint.SetTexture("_ShineTex",rig.flowMap);
            }
            Mesh sprite;
            readonly Vector3[] points=new Vector3[4];
            readonly Vector2[] uv=new Vector2[4];
            int token,command,focus;
            float elapsed;
            bool error;
            internal bool Next(int request,ref AstralPose pose,ref float dt){
                elapsed+=Time.unscaledDeltaTime;
                if(request!=token){foreach(var slot in samples)slot.Life=0;gap=0;error=false;elapsed=.08f;token=request;}
                if(error || elapsed<1f/30)return false;
                try{
                    command=Plugin.StudioCommand(token);
                    if(command<0)return false;
                    focus=(command>>4)&15;
                    dt=Mathf.Min(.099f,elapsed)*((command&256)==0?1:.35f);elapsed=0;
                    delta=dt;clock.Step(command&15,dt,ref pose);
                    if(focus==8)pose.Danger=true;
                    return true;
                }catch(Exception ex){Failed(ex);return false;}
            }
            void Failed(Exception ex){error=true;Plugin.StudioFailed(token);Debug.LogWarning("StarColor preview: "+ex);}
            void Ensure(int w,int h){
                if(target && target.width==w && target.height==h)return;
                ReleaseTarget();
                target=new RenderTexture(w,h,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear){hideFlags=HideFlags.HideAndDontSave};
                if(!target.Create())throw new InvalidOperationException("preview target");
                if((command&1024)!=0)reader=new Texture2D(w,h,TextureFormat.RGBA32,false,true){hideFlags=HideFlags.HideAndDontSave};
                buffer??=new CommandBuffer{name="StarColor fitting room"};
            }
            Mesh Shape(tk2dSpriteAnimator anim,Mesh fallback,ref Texture texture){
                if(!anim || !anim.Library)return fallback;
                var clip=anim.Library.GetClipByName(clock.Clip);
                if(clip?.frames==null || clip.frames.Length==0){
                    clip=anim.Library.GetClipByName(clock.Act==2?"Run":clock.Act==7?"Slash":"Idle");
                    if(clip?.frames==null || clip.frames.Length==0)return fallback;
                }
                var f=clip.frames[Mathf.Clamp((int)(clock.Progress*clip.frames.Length),0,clip.frames.Length-1)];
                if(f==null || !f.spriteCollection)return fallback;
                var col=f.spriteCollection.inst?f.spriteCollection.inst:f.spriteCollection;
                if(col.spriteDefinitions==null || (uint)f.spriteId>=col.spriteDefinitions.Length)return fallback;
                var def=col.spriteDefinitions[f.spriteId];
                if(def?.positions?.Length!=4 || def.uvs?.Length!=4)return fallback;
                Texture sheet=null;
                if(!sheet && def.materialInst)sheet=def.materialInst.mainTexture;
                if(!sheet && def.material)sheet=def.material.mainTexture;
                if(!sheet)return fallback;
                // Respect a skin's replacement sheet when sampling frames on the same atlas.
                if(!texture || !anim.Sprite || !anim.Sprite.Collection || anim.Sprite.Collection.inst!=col ||
                    anim.Sprite.GetCurrentSpriteDef()?.materialId!=def.materialId)texture=sheet;
                for(int i=0;i<4;i++){points[i]=def.positions[i];uv[i]=def.uvs[i];}
                if(!sprite){
                    sprite=new Mesh{name="StarColor pose",hideFlags=HideFlags.HideAndDontSave};sprite.MarkDynamic();
                    sprite.vertices=points;sprite.triangles=new[]{0,2,1,1,2,3};
                    sprite.colors32=new[]{new Color32(255,255,255,255),new Color32(255,255,255,255),new Color32(255,255,255,255),new Color32(255,255,255,255)};
                }else sprite.vertices=points;
                sprite.uv=uv;return sprite;
            }
            void Draw(Layer layer,int group,Matrix4x4 transform){
                if(layer==null || layer.strip.Count==0 || focus!=0 && focus!=group)return;
                buffer.DrawMesh(layer.mesh,transform,layer.paint,0,0);
            }
            void Ornaments(AstralRig rig,Matrix4x4 local,bool foreground){
                var d=rig.configured.Design;
                if((d.Part(2,5)>0)==foreground)Draw(rig.ring,3,local);
                if((d.Part(0,5)>0)==foreground)Draw(rig.wings,1,local);
                if((d.Part(1,5)>0)==foreground)Draw(rig.otherWing,2,local);
                if((d.Part(3,5)>0)==foreground){Draw(rig.seal,4,local);Draw(rig.eye,4,local);}
            }
            internal void Render(AstralRig rig,MeshRenderer body,Mesh mesh,tk2dSpriteAnimator anim,AstralPose p){
                if(!body || !mesh || !body.sharedMaterial)return;
                var previous=RenderTexture.active;
                try{
                    bool thumb=(command&512)!=0,save=(command&1024)!=0;
                    int w=save?1440:thumb?160:720,h=save?960:thumb?112:480;
                    Ensure(w,h);
                    var source=body.sharedMaterial;Texture skin=source.mainTexture;
                    var actor=Shape(anim,mesh,ref skin);
                    if(!actor || !skin)return;
                    FlowRenderer.PreviewPaint(ref ink,source,skin);
                    buffer.Clear();buffer.SetRenderTarget(target);
                    buffer.ClearRenderTarget(true,true,Color.clear);
                    float height=clock.Act==11?5.55f:focus==8?2.74f:3.86f;
                    float width=height*w/h;
                    var view=Matrix4x4.Ortho(-width,width,-height+1.1f,height+1.1f,-20,20);
                    buffer.SetViewProjectionMatrices(Matrix4x4.identity,GL.GetGPUProjectionMatrix(view,true));
                    var local=Matrix4x4.Translate(new Vector3(0,p.Y,0));
                    Draw(rig.reflectedLeft,6,local);Draw(rig.reflectedRight,6,local);
                    Draw(rig.sigil,5,local);Draw(rig.orbits,5,local);Draw(rig.visions,7,local);
                    Draw(rig.rear,7,local);Draw(rig.dream,7,local);Draw(rig.mechanism,7,local);Draw(rig.wake,6,local);
                    Echoes(rig,actor,skin,p);
                    Ornaments(rig,local,false);Draw(rig.sparks,6,local);
                    if(focus!=8){
                        var model=local*Matrix4x4.Scale(new Vector3(-1,1,1));
                        if((command&2048)!=0){
                            if(!natural || natural.shader!=source.shader){
                                if(natural)Object.Destroy(natural);
                                natural=new Material(source){hideFlags=HideFlags.HideAndDontSave};
                            }
                            natural.mainTexture=skin;
                        }
                        buffer.DrawMesh(actor,model,(command&2048)==0?ink:natural,0,0);
                    }
                    Ornaments(rig,local,true);
                    Draw(rig.impacts,7,local);Draw(rig.front,7,local);Draw(rig.motes,6,local);
                    Draw(rig.spray,6,local);Draw(rig.companion,8,local);Draw(rig.spell,8,local);Draw(rig.rite,8,local);Draw(rig.screen,6,local);
                    Graphics.ExecuteCommandBuffer(buffer);RenderTexture.active=target;
                    if(save){
                        reader.ReadPixels(new Rect(0,0,w,h),0,0,false);
                        var pixels=reader.GetPixels32();
                        for(int i=0;i<pixels.Length;i++){
                            var c=pixels[i];int a=c.a;
                            pixels[i]=a==0?default:new Color32((byte)Math.Min(255,c.r*255/a),(byte)Math.Min(255,c.g*255/a),
                                (byte)Math.Min(255,c.b*255/a),c.a);
                        }
                        reader.SetPixels32(pixels);reader.Apply(false,false);
                    }
                    Plugin.StudioFrame(target,token,save?reader:null,thumb);
                }catch(Exception ex){Failed(ex);}
                finally{RenderTexture.active=previous;}
            }
            void ReleaseTarget(){
                if(target){Plugin.ReleaseFrame(target);target.Release();Object.Destroy(target);}if(reader)Object.Destroy(reader);
                reader=null;target=null;
            }
            public void Dispose(){
                buffer?.Release();buffer=null;
                foreach(var s in samples){if(s.Paint)Object.Destroy(s.Paint);if(s.Shape)Object.Destroy(s.Shape);}
                if(mirror)Object.Destroy(mirror);
                ReleaseTarget();if(natural)Object.Destroy(natural);if(ink)Object.Destroy(ink);if(sprite)Object.Destroy(sprite);
            }
        }
    }
}
