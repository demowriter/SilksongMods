using UnityEngine;
using System;

namespace StarColor
{
    internal sealed partial class AstralRig
    {
        // Four closest protected colliders plus the hero. Reuse the same query for gaze and danger.
        readonly Collider2D[] near = new Collider2D[24];
        readonly float[] distances = new float[4];
        readonly Color32[] masks = new Color32[5];
        Vector2 look;
        bool hasFocus,maskDirty,dangerCached;
        float senseIn;
        int finish=-2;
        static byte Quantize(float n)=> (byte)Mathf.Clamp(Mathf.RoundToInt(n*255),0,255);
        static Color32 Area(float x,float y,float w,float h)=>new Color32(Quantize(.5f+x/16),Quantize(.5f+y/16),Quantize(w/5),Quantize(h/5));
        bool Sense(Vector2 position,FxConfig fx){
            var d=fx.Design;
            bool protect=d.Has(16) && fx.Preview==0;
            if(!maskDirty && (senseIn-=Time.unscaledDeltaTime)>0)return dangerCached;
            senseIn=.05f;
            hasFocus=dangerCached=false;look=Vector2.zero;
            for(int i=0;i<4;i++){distances[i]=float.MaxValue;masks[i+1]=default;}
            // Include the cloak and head, not just the narrow collision body.
            masks[0]=!d.Has(AstralDesign.Protect)?default:fx.Form>=AstralForm.Rlyeh?
                Area(0,.25f,.56f,1.01f):Area(0,.22f,.33f,.72f);
            if(fx.Preview==0 && (protect || d.Has(1) || (d.V[132]&1)!=0)){
                float nearest=81;
                var filter=new ContactFilter2D{useTriggers=true};
                int attack=(int)GlobalEnums.PhysLayers.ENEMY_ATTACK;
                filter.SetLayerMask((1<<attack)|(1<<(int)GlobalEnums.PhysLayers.ENEMIES));
                int count=Physics2D.OverlapCircle(position,8f,filter,near);
                for(int i=0;i<count;i++){
                    var c=near[i];near[i]=null;
                    if(!c || !c.enabled)continue;
                    var box=c.bounds;var delta=(Vector2)box.center-position;
                    bool missile=c.gameObject.layer==attack;
                    var size=box.extents;
                    float distance=(c.ClosestPoint(position)-position).sqrMagnitude;
                    if(missile && distance<12.25f)dangerCached=true;
                    if(!missile && distance<nearest){
                        // Scenery also occupies the enemy layer. Use this scan for the idle gaze.
                        bool watch=fx.Form>=AstralForm.Rlyeh && d.Has(AstralDesign.Awaken);
                        var actor=watch?c.GetComponentInParent<HealthManager>():null;
                        if(!watch || actor && actor.isActiveAndEnabled && !actor.isDead && actor.hp>0){
                            hasFocus=true;look=delta;nearest=distance;
                        }
                    }
                    if(!protect || distance>30 || size.x>5 || size.y>5)continue;
                    float score=distance*(missile?.44f:1);
                    int n=3;if(score>=distances[n])continue;
                    while(n>0 && score<distances[n-1]){distances[n]=distances[n-1];masks[n+1]=masks[n];n--;}
                    distances[n]=score;
                    float pad=missile?.36f:.07f;
                    masks[n+1]=Area(delta.x,delta.y,size.x+pad,size.y+pad);
                }
            }
            for(int i=0;i<5;i++){
                var a=masks[i];var b=tints[208+i];
                if(a.r!=b.r || a.g!=b.g || a.b!=b.b || a.a!=b.a)maskDirty=true;
            }
            return dangerCached;
        }
        void Finish(int row,int field,int hue,bool wrath){
            var v=configured.Design.V;
            bool custom=v[field+3]>=0;
            for(int n=0;n<4;n++){
                int at=row*16+n;
                Color32 c=tints[at];
                if(custom || hue>=0){
                    int rgb=custom?v[field+3+n]:FxConfig.ZoneBSwatches[hue][n];
                    c.r=(byte)(rgb>>16);c.g=(byte)(rgb>>8);c.b=(byte)rgb;
                }
                if(n<3 && v[field+n]>=0)c.a=(byte)(v[field+n]+(n==0?c.a&16:0));
                else if(wrath && n==0)c.a=(byte)((c.a&16)|1);
                if(n==0 && (custom || hue>=0))c.a|=16;
                tints[at]=c;
                if(custom || hue>=0)tints[at+8]=c;
            }
        }
        Color32[] baseRamp;
        Texture StageRamp(Texture ramp,int tint){
            if(!(ramp is Texture2D colors))return ramp;
            var d=configured.Design;int state=motion.Divine.State;
            if(lastTint!=tint || finish!=state || !tinted){
                Array.Copy(baseRamp??=colors.GetPixels32(),tints,176);
                if(state>=0)for(int r=1;r<=10;r++)Finish(r,AstralDesign.StagePaint+7*state,tint,state==4);
                for(int i=0;i<2;i++){
                    Array.Copy(tints,16,tints,176+16*i,16);
                    Finish(11+i,AstralDesign.WingPaint+i*7,d.V[195+i],false);
                }
                var pet=configured.Pact;
                for(int i=0;i<4;i++){
                    var c=tints[i];
                    if(pet.Tint>=2){
                        int rgb=FxConfig.ZoneBSwatches[pet.Tint-2][i];
                        c.r=(byte)(rgb>>16);c.g=(byte)(rgb>>8);c.b=(byte)rgb;
                    }
                    c.a=(byte)(i==0?16+pet.V[8]:i==1?pet.V[9]:i==2?pet.V[10]:0);
                    tints[224+i]=tints[232+i]=c;
                }
                lastTint=tint;finish=state;maskDirty=true;
            }
            if(!tinted)tinted=new Texture2D(16,15,TextureFormat.RGBA32,false,true){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
            if(maskDirty){
                Array.Copy(masks,0,tints,208,5);tinted.SetPixels32(tints);tinted.Apply(false,false);maskDirty=false;
            }
            return tinted;
        }
        Layer reflectedLeft,reflectedRight;
        readonly AstralStrip lake=new AstralStrip(6,18),lakeRight=new AstralStrip(3,18);
        void MirrorWings(bool enabled,float foot,FxConfig fx){
            void Mirror(AstralStrip src,AstralStrip dst){
                dst.Count=enabled?src.Count:0;
                for(int i=0;i<dst.Count;i++){
                    var v=src.Vertices[i];float depth=Mathf.Max(0,v.Y-foot);
                    v.Y=foot-.34f*depth;v.X+=.054f*Mathf.Sin(v.Y*23+Time.unscaledTime*4);
                    v.Opacity=(byte)(v.Opacity*.39f*Mathf.Clamp01(1-depth*.24f)*fx.Design.V[133]*.01f);
                    dst.Vertices[i]=v;
                }
            }
            if(reflectedLeft!=null)Mirror(motion.Wings,lake);
            if(reflectedRight!=null)Mirror(motion.OtherWing,lakeRight);
        }
    }
}
