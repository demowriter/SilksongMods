// Windows D3D11. Positions and colours come from the active sprite, including
// flip, damage flash and per-renderer alpha. Output is premultiplied.
struct Varying {
    float4 position : SV_POSITION;
    float4 vertex : COLOR0;
    float4 uv : TEXCOORD0;
    float3 ribbon : TEXCOORD1;
    nointerpolation float4 shade : TEXCOORD2;
    nointerpolation float4 core : TEXCOORD3;
    nointerpolation float4 light : TEXCOORD4;
    nointerpolation float4 glint : TEXCOORD5;
    nointerpolation float4 under : TEXCOORD6;
    nointerpolation float4 flare : TEXCOORD7;
    nointerpolation float4 accent : TEXCOORD8;
    nointerpolation float4 mix : TEXCOORD9;
    nointerpolation float4 splitShade : TEXCOORD10;
    nointerpolation float4 splitCore : TEXCOORD11;
    nointerpolation float4 splitLight : TEXCOORD12;
    nointerpolation float4 splitGlint : TEXCOORD13;
};
#ifdef VERTEX
cbuffer Draw : register(b0) {float4 tint : packoffset(c2);}
cbuffer Clock : register(b1) {float4 clockTime : packoffset(c0);}
cbuffer ObjectData : register(b2) {float4x4 model : packoffset(c0);}
cbuffer Frame : register(b3) {float4x4 vp : packoffset(c17);}
cbuffer Sprite : register(b4) {float4 renderer : packoffset(c0); float2 flip : packoffset(c1);}
Texture2D<float4> stops : register(t0);
SamplerState nearestStop : register(s0);
float4 stopAt(float n){return stops.SampleLevel(nearestStop,float2((n+.5)/16.,.5),0);}
Varying vsMain(float4 position : POSITION, float4 vertexColor : COLOR0, float2 uv : TEXCOORD0){
    Varying v;
    float4 local=float4(position.xy*flip,position.z,1.);
    v.position=mul(vp,mul(model,local));
    v.vertex=vertexColor*renderer*tint;
    float4 a=stopAt(0),b=stopAt(1),c=stopAt(2),e=stopAt(3);
    float4 s0=stopAt(8),s1=stopAt(9),s2=stopAt(10),s3=stopAt(11),s4=stopAt(12),s5=stopAt(13),pose=stopAt(14);
    v.shade=float4(a.rgb,s0.a);
    v.core=float4(b.rgb,s1.a);
    v.light=float4(c.rgb,s2.a);
    v.glint=float4(e.rgb,s3.a);
    v.ribbon=float3(local.xy,clockTime.y*(b.a*2.55));
    v.under=float4(stopAt(4).rgb,floor(a.a*255.+.5)+e.a*.75);
    v.flare=float4(stopAt(5).rgb,c.a*2.55);
    v.accent=stopAt(6);
    v.mix=stopAt(7);
    v.splitShade=float4(s0.rgb,s4.a);
    v.splitCore=float4(s1.rgb,s5.r);
    // Body-anchored head-to-feet spine coordinates (with real-time run/jump/dash lean & curve)
    float2 pc=(pose.xy*2.-1.)*1.5;
    float lean=(pose.z*2.-1.)*.95;
    float2 rel=local.xy-pc;
    float2 bodySplit=float2(rel.x-lean*rel.y,rel.y);
    float facing=(model[0].x<0.?-1.:1.);
    float2 worldSplit=float2(rel.x*facing,rel.y);
    bool lockWorld=s5.g>.5;
    v.uv=float4(uv,lockWorld?worldSplit:bodySplit);
    v.splitLight=float4(s2.rgb,lockWorld?.5:pose.w);
    v.splitGlint=float4(s3.rgb,s5.b);
    return v;
}
#else
cbuffer PassInfo : register(b0) {
    float role : packoffset(c5.x);
    float status : packoffset(c5.y);
    float4 flashColor : packoffset(c6);
    float flashAmount : packoffset(c7);
}
Texture2D<float4> atlas : register(t0);
Texture2D<float4> flow : register(t1);
SamplerState atlasSampler : register(s0);
SamplerState flowSampler : register(s1);
float2 atlasSize(){
    uint w,h;
    atlas.GetDimensions(w,h);
    return float2(w,h);
}
float sat(float x){return clamp(x,0.,1.);}
float peak(float3 x){return max(x.r,max(x.g,x.b));}
float insideEdge(Varying input,float alpha,float width){
    float2 dx=ddx(input.uv.xy)*width,dy=ddy(input.uv.xy)*width;
    float side=min(min(atlas.Sample(atlasSampler,input.uv.xy+dx).a,atlas.Sample(atlasSampler,input.uv.xy-dx).a),
                   min(atlas.Sample(atlasSampler,input.uv.xy+dy).a,atlas.Sample(atlasSampler,input.uv.xy-dy).a));
    return sat((alpha-side)*1.4);
}
float3 spectrum(Varying input,float phase){
    // Join the sixth stop back to the first, including across the animation loop.
    float u=frac(phase)*6.;
    float3 c=lerp(input.shade.rgb,input.under.rgb,sat(u));
    c=lerp(c,input.core.rgb,sat(u-1.));
    c=lerp(c,input.light.rgb,sat(u-2.));
    c=lerp(c,input.flare.rgb,sat(u-3.));
    c=lerp(c,input.glint.rgb,sat(u-4.));
    return lerp(c,input.shade.rgb,sat(u-5.));
}
// Effects have an ordered interior, rim and glints. Never wrap the last
// highlight back to the darkest colour as on a repeating costume pattern.
float3 layers(Varying input,float u,bool six){
    if(!six){
        float3 c=lerp(input.shade.rgb,input.core.rgb,smoothstep(.02,.43,u));
        c=lerp(c,input.light.rgb,smoothstep(.40,.72,u));
        return lerp(c,input.glint.rgb,smoothstep(.78,1.,u));
    }
    float3 c=lerp(input.shade.rgb,input.under.rgb,smoothstep(0.,.22,u));
    c=lerp(c,input.core.rgb,smoothstep(.18,.43,u));
    c=lerp(c,input.light.rgb,smoothstep(.40,.65,u));
    c=lerp(c,input.flare.rgb,smoothstep(.62,.84,u));
    return lerp(c,input.glint.rgb,smoothstep(.82,1.,u));
}
// Both layers sample the same anchored sprite space, using separate material motion.
float4 surface(float style,float2 q,float t,float2 local,float2 p,bool body,float value,float lite){
    float2 base=q;
    if(style==1.){
        // Vertical convection. The atlas is never displaced outside its cel.
        q=body?float2(local.y*.33,local.x*.88):float2(p.y*.003,p.x*.009);
        float curl=sin(13.*q.y+q.x*6.-2.7*t);
        q.y+=.044*curl+.026*sin(q.x*18.-3.9*t+curl);
        q.x-=t*.28;
    }else if(style==2.){
        // Stable facets, with a moving glint. Alpha holds a tiled edge map.
        q=body?float2(local.x*.22,local.y*.65):p*float2(.0023,.0069);
    }else if(style==4.){
        // Keep the branching paths still while the discharge travels through them.
        q=body?float2(local.x*.16,local.y*.49):p*float2(.00165,.005);
    }else if(style==5.){
        q=base*float2(.66,.87)+float2(.047*t,.061*t);
        q+=float2(.041,.075)*sin(base.yx*float2(6.,11.)+float2(1.5,-1.9)*t);
    }else if(style==6.){
        q=base*float2(1.21,1.72)+float2(.082,-.19)*t;
    }else if(style==7.){
        q=base+float2(.031,-.055)*t;
    }else{
        q.x-=t*.113;
        q.y+=.036*sin(q.x*6.2831853+t*1.57);
    }
    float4 stream=flow.Sample(flowSampler,q);
    float streak=stream.g,energy=stream.r;
    float star=stream.b*(.55+.45*sin(4.8*t+q.y*37.0));

    if(style==1.){
        float wick=.5+.5*sin(33.*q.y+q.x*7.+3.6*stream.r+t*2.4);
        energy=sat(.92*energy+.19*wick+.13*streak);
        if(lite<.5){
            float3 spark=flow.Sample(flowSampler,q*float2(1.39,1.68)+float2(-t*.15+stream.r*.07,.37)).rgb;
            energy=sat(.78*energy+.42*spark.r);
            streak=max(streak,spark.g*wick);
            star=max(star,1.8*spark.b*wick);
        }
    }else if(style==2.){
        float edge=smoothstep(.86,.99,stream.a);
        float sweep=.5+.5*cos(23.*q.x-5.*q.y-2.6*t+1.3*stream.r);
        float sheen=sweep*sweep*sweep;
        energy=.10+.40*stream.a+.23*sheen+.21*stream.r;
        streak=edge*(.23+.77*sheen);
        star=max(stream.b*sheen,edge*smoothstep(.78,1.,sheen));
    }else if(style==3.){
        float curtain=sin(14.*base.x+5.7*base.y+2.1*stream.r-1.64*t);
        float wave=sin(19.*base.x-4.*base.y+2.8*stream.r-2.9*t);
        float band=1.-smoothstep(.03,.55,abs(curtain+.21));
        energy=sat(.22+.44*stream.r+.33*band+.13*wave);
        streak=max(.57*streak,band*(.43+.39*wave));
        star=max(star*1.65,band*max(0.,wave-.65));
    }else if(style==4.){
        float charge=.5+.5*sin(13.*q.x-6.*q.y+stream.r*2.1-4.7*t);
        float arc=smoothstep(.91,.996,stream.a);
        float front=smoothstep(.58,.98,charge);
        energy=sat(.08+.45*stream.r+.31*charge*stream.a+.24*arc*front);
        streak=arc*(.27+.73*front);
        star=max(star*charge,arc*smoothstep(.86,.99,charge));
    }else if(style==5.){
        // Two counter-moving wave fronts refract the same tiled field.
        float tide=sin(11.*base.x+3.*base.y-2.1*t+stream.r*2.);
        float crossWave=sin(8.*base.y-4.*base.x+1.7*t+stream.a*3.);
        float crest=1.-smoothstep(.02,.35,abs(tide+.52*crossWave));
        float caustic=smoothstep(.75,.99,stream.a)*(.58+.42*crossWave);
        energy=sat(.32+.22*stream.r+.15*tide+.20*crest+.20*caustic);
        streak=max(.68*crest,caustic);
        star=max(star,crest*caustic);
    }else if(style==6.){
        float gleam=.5+.5*cos(11.*base.x+5.*base.y+stream.r*2.-2.2*t);
        float dust=stream.b;
        if(lite<.5){
            // Parallax only on the full quality path.
            float2 drift=base*float2(2.23,3.48)+float2(.055,-.12)*t;
            dust=max(dust,flow.Sample(flowSampler,drift).b*.76);
        }
        energy=sat(.13+.38*stream.r+.34*gleam+.14*stream.a);
        streak=stream.g*(.43+.57*gleam);
        star=sat(dust*(1.6+3.1*gleam));
    }else if(style==7.){
        // A single expanding corona on the body. Repeat it seamlessly on large canvases.
        float radius=body?length(local):length(sin(p*.008))*1.62;
        float phase=cos(8.*radius-3.1*t+.92*stream.r);
        float edge=smoothstep(.80,1.,phase);
        energy=sat(.23+.31*stream.r+.19*phase+.23*edge);
        streak=max(edge*(.56+.44*stream.a),.42*stream.g);
        star=max(star,edge*stream.g);
    }else if(body && lite<.5){
        // A second, slower current keeps fine stars visible on the small mask
        // even when the broad ribbon is passing through a dark section.
        float2 fine=float2(q.x*1.87+t*.149+.36,q.y*1.26-q.x*.62+.31);
        float3 flecks=flow.Sample(flowSampler,fine).rgb;
        float lit=smoothstep(.065,.5,value);
        streak=max(streak,.72*flecks.g*lit);
        star=max(star,sat(2.2*flecks.b)*lit*(.72+.28*sin(3.1*t+fine.x*53.)));
    }
    return float4(energy,streak,star,stream.r);
}
float fabric(float3 src,float hue){
    float3 key=saturate(abs(frac(hue+float3(0.,.666667,.333333))*6.-3.)-1.);
    float low=min(src.r,min(src.g,src.b));
    float diff=peak(src)-low;
    float3 chroma=(src-low)/max(diff,.0001);
    return (1.-smoothstep(.32,.87,peak(abs(chroma-key)))) * smoothstep(.045,.2,diff);
}
// Signed distance for all 8 split patterns (negative = Zone A, positive = Zone B, 0 = glowing seam)
float splitDist(float mode,float2 sc,float ang,float off,float t,float energy){
    float2 dir=float2(cos(ang),sin(ang)), perp=float2(-dir.y,dir.x);
    float u=dot(sc,dir), v=dot(sc,perp);
    if(mode<1.5)return u-off; // 1: Linear (any angle + ratio via off)
    if(mode<2.5)return u-off+sin(v*5.2-t*2.4+energy*2.5)*.16; // 2: Animated wave erosion
    if(mode<3.5)return length(sc)-(.58+off*.42); // 3: Radial core/rim
    if(mode<4.5){ // 4: Band / 3-part sash (Zone B stripe across center, thickness & position via off)
        float halfW=.26+abs(off)*.22;
        return halfW-abs(u-off*.55);
    }
    if(mode<5.5){ // 5: Cross / 4-quadrant checkerboard
        float ax=u-off*.65, ay=v;
        return (ax*ay>=0.?1.:-1.)*min(abs(ax),abs(ay));
    }
    if(mode<6.5){ // 6: Diamond / Harlequin grid (density responds to off)
        float freq=1.8+sat((off+1.1)/2.2)*2.2;
        float2 g=abs(frac(float2(u,v)*freq)-.5)*2.;
        return (g.x+g.y-1.)*.35;
    }
    if(mode<7.5){ // 7: Jagged lightning zigzag split
        float zz=(abs(frac(v*2.1)-.5)*4.-1.)*.22;
        return u-off+zz;
    }
    // 8: Organic ink-blotch / corruption patches (off controls Zone B coverage ratio from ~10% to ~90%)
    float n1=sin(u*3.7+v*2.3+t*.6)*.5+.5;
    float n2=cos(u*2.1-v*4.3-t*.45)*.5+.5;
    float field=energy*.55+n1*.25+n2*.20;
    return field-(.50-off*.36);
}
float4 psMain(Varying input) : SV_Target {
    float4 src=atlas.Sample(atlasSampler,input.uv.xy);
    float a=sat(src.a*input.vertex.a);
    if(role==9.){
        // The eye mask supplies coverage and animation, including blink/fade.
        // Keep a contrasting inner edge even when a bright stripe crosses the face.
        float3 eyeColor=input.accent.rgb;
        float luminance=dot(eyeColor,float3(.2126,.7152,.0722));
        float3 border=luminance>.42?float3(.014,.021,.06):float3(.92,.98,1.);
        float3 eye=lerp(eyeColor,border,insideEdge(input,src.a,.95));
        return float4(eye*a,a);
    }
    bool skin=role==10.;
    bool body=role==1. || skin;
    bool spool=role==15.;
    bool badge=role==16.;
    bool icon=role==24.;
    bool hud=role==2. || spool || badge || icon;
    bool additive=role==3. || role==18.;
    bool mask=role==4.;
    bool eye=role==5.;
    bool mesh=role==6.;
    bool well=role==8.;
    bool stroke=role==7. || well;
    bool solid=(mesh || stroke) && atlasSize().x<=4;
    float t=input.ribbon.z;
    // Anchor the stream to the character across cel changes. Atlas space keeps it
    // continuous across the independently animated silk strips and small HUD sprites.
    float2 p=input.uv.xy*atlasSize();
    // Spear ribbons have only position and vertex colour. Canvas art uses
    // LoadOrtho, including solid shock waves with no varying UV. A fixed
    // canvas coordinate also keeps the flow steady across animated cells.
    if(mesh && solid)p=input.ribbon.xy*100.;
    if(stroke)p=input.ribbon.xy*float2(1800.,1000.);
    float2 q=body ? float2(input.ribbon.y*.35+input.ribbon.x*.14,input.ribbon.x*.62-input.ribbon.y*.16)
                : float2(p.x*.0034+p.y*.0012,p.y*.0076-p.x*.0018);
    if(hud || mask){q*=1.28;t*=.56;}
    float style=floor(input.under.a);
    float mapping=floor(frac(input.under.a)*4.+.5);
    float details=input.flare.a;
    float value=peak(src.rgb);
    int fx=(int)(status+.5);
    float lite=fx&1;
    bool critical=body && (fx&2)!=0;
    bool bright=(fx&4)!=0;
    float pulse=body?(fx>>3)/255.:0.;
    if(critical)style=1.;
    float4 sampleA=surface(style,q,t,input.ribbon.xy,p,body,value,lite);
    // Only pay for a second set of texture lookups on a mixed component.
    [branch] if(input.mix.x>.001 && !critical){
        float nextStyle=round(input.mix.x*255.)-1.;
        float4 sampleB=surface(nextStyle,q,t,input.ribbon.xy,p,body,value,lite);
        sampleA=lerp(sampleA,sampleB,sat(input.mix.y*2.55));
    }
    float energy=sampleA.x, streak=sampleA.y, star=sampleA.z;
    if(bright){
        star=sat(max(star*1.65,streak*streak*.68));
        streak=sat(streak*1.26);
        energy+=.055;
    }
    // A dark void vertex is a dye, not an opacity. Preserve the original alpha
    // and all texture detail, including completely black tendril silhouettes.
    streak*=details;
    star*=details;
    if(!body && !hud && !mask && !eye){
        // Layer by the source cel's own pigment and coverage. The colour
        // supplied by the animator still describes brightness on white quads.
        // Animated frames can occupy unrelated regions of the same atlas.
        float v=peak(input.vertex.rgb);
        float brightness=solid?v:peak(src.rgb*input.vertex.rgb);
        float tone=solid?sat(v):.56*dot(src.rgb,float3(.299,.587,.114))+.44*value;
        float detail=.65*tone+.35*min(1.,brightness);
        float u=.11+.49*detail+.14*src.a+.13*(1.-src.a)*tone;
        // An alpha-only sprite needs visible modelling even when all RGB is black.
        u+=.17*src.a*(1.-smoothstep(0.,.25,tone));
        float edge=0.;
        if(lite<.5 && !solid && !additive)edge=insideEdge(input,src.a,1.05);
        u+=.16*edge+.18*smoothstep(.72,1.,detail);
        // The last swatch texel carries an optional RGB stroke on moves only.
        // Use the original coverage, never the mesh boundary or an animated
        // colour gradient. Black-backed additive art encodes coverage in RGB.
        float contour=0.;
        float coverage=additive?src.a*value:src.a;
        bool outlined=input.accent.a<.5 && !solid;
        if(outlined){
            float slope=fwidth(coverage);
            if(lite<.5 && additive)edge=insideEdge(input,src.a,1.45);
            contour=max(smoothstep(.06,.74,edge),
                smoothstep(.03,.32,slope)*smoothstep(.08,.55,coverage));
        }
        float motion=energy-.46;
        float highlight=max(star,sat(streak*1.7-.92));
        float heat=.14;
        bool disk=false,radial=false;
        // Rift tiles 22 and 2 share a centre even when the mesh is sliced,
        // mirrored, or drawn as a partial fan. UVs are in the full 1920 atlas.
        if(role==17. || role==18.){
            float2 tile=float2(input.uv.x,1.-input.uv.y)*1920.;
            float2 inner=(tile-float2(1680.,1840.))/75.5;
            float2 outer=(tile-float2(1600.,320.))/315.5;
            if(role==17. && max(abs(inner.x),abs(inner.y))<=1.01){
                disk=true;
                float r=length(inner);
                u=.47*smoothstep(.04,1.,r);
                // Follow the full disk even when a fan or one half is drawn.
                if(outlined)contour=smoothstep(.915,.958,r);
            }else if(role==18. && max(abs(outer.x),abs(outer.y))<=1.01){
                radial=true;
                float r=length(outer);
                u=.53+.26*smoothstep(.48,1.,r)+.17*tone+.18*smoothstep(.82,1.,tone);
                heat=.07;
            }
        }else if(well){
            // The 2.1.1 dark disk uses 11 columns by 12 rows. Refraction,
            // absorption, jets and foreground actors are separate passes.
            disk=true;
            u=.48*smoothstep(.015,.48,length(frac(input.uv.xy*float2(11.,12.))-.5));
        }else if(role==23.){
            // Full-frame vortex sprites, never a packed animation page.
            radial=true;
            u=.58*smoothstep(.02,.50,length(input.uv.xy-.5))+.40*detail;
        }
        if(disk){
            heat=.07;
            highlight*=.10;
        }
        // Keep a stable centre and bright rim even in flowing mode. Advance
        // the intermediate colours along the same source contours instead.
        if(mapping==2.)u+=.155*sin(u*9.4-2.15*t+motion)*sat(4.*u*(1.-u));
        if(mapping!=1.)u+=heat*motion;
        u+=heat*(.61*streak+.52*highlight);
        float3 dye=layers(input,u,mapping!=0.);
        if(!solid && !disk && !radial){
            // White blades can have almost no dark pixels. Separate their
            // dense interior from the translucent fringe, keeping the glints.
            float density=coverage*(.77+.23*tone);
            float shine=smoothstep(.86,1.,density)*smoothstep(.78,1.,detail);
            float inside=smoothstep(.48,.90,density)*(1.-.88*shine);
            float outside=1.-smoothstep(.36,.73,density);
            dye=lerp(dye,input.light.rgb,.62*outside);
            dye=lerp(dye,input.shade.rgb,.76*inside);
        }
        dye*=max(.55,1.+motion*.18+.10*streak);
        dye=lerp(dye,input.glint.rgb,sat(highlight*.65));
        float mSplitMode=floor(input.shade.a*255.+.5);
        [branch] if(mSplitMode>.5 && input.splitGlint.a>.5){
            float2 sc=input.ribbon.xy;
            float ang=input.core.a*6.2831853;
            float off=(input.light.a*2.-1.)*1.2;
            float d=splitDist(mSplitMode,sc,ang,off,t,energy);
            float soft=max(.01,input.glint.a*.85);
            float sm=smoothstep(-soft,soft,d);
            float3 dyeB=lerp(input.splitShade.rgb,input.splitCore.rgb,smoothstep(.02,.43,u));
            dyeB=lerp(dyeB,input.splitLight.rgb,smoothstep(.40,.72,u));
            dyeB=lerp(dyeB,input.splitGlint.rgb,smoothstep(.78,1.,u));
            dye=lerp(dye,dyeB,sm);
            if(input.splitShade.a>.01){
                float sw=.028+input.splitShade.a*.06;
                float seam=exp(-pow(d/sw,2.))*input.splitShade.a;
                dye=lerp(dye,lerp(input.glint.rgb,input.splitGlint.rgb,.5),sat(seam));
            }
        }
        if(outlined)dye=lerp(dye,input.accent.rgb,contour);
        if(additive)a*=value*max(.13,v);
        return float4(dye*a,additive?0.:a);
    }
    float power=.11+.61*energy+.23*value+.22*streak;
    if(body)power=(power+.13*streak)*(.30+.70*smoothstep(.035,.39,value));
    // Ordinary cels include faces, eyes and inked clothing in the same page.
    // Retain the painted value structure even on high-saturation costumes.
    float tone=.68*dot(src.rgb,float3(.299,.587,.114))+.32*value;
    if(skin)power=.05+.69*tone+.28*energy+.15*streak;
    // Filled silk and the bind flash are nearly white across the entire cel.
    // Leave room for the palette colour even at the top of the value range.
    if(spool)power=(.10+.34*energy+.53*value)*(.42+.58*sqrt(value));
    else if(hud)power=(.12+.48*energy+.63*value)*(.43+.57*sqrt(value));
    if(mask)power*=.46;
    if(badge || icon)power=.06+.61*tone+.27*energy+.09*streak;
    float3 dye=lerp(input.shade.rgb,input.core.rgb,sat(power*1.64));
    dye=lerp(dye,input.light.rgb,sat((power-.61)*1.95+streak*.25));
    if(mapping==3.){
        dye=lerp(input.shade.rgb,input.under.rgb,smoothstep(.02,.28,power));
        dye=lerp(dye,input.core.rgb,smoothstep(.22,.53,power));
        dye=lerp(dye,input.light.rgb,smoothstep(.44,.75,power));
        dye=lerp(dye,input.flare.rgb,smoothstep(.68,.91,power));
        dye=lerp(dye,input.glint.rgb,smoothstep(.84,1.1,power));
    }
    // Sample only inside the existing silhouette. No expanded quads, readbacks
    // or outlines on the exterior of packed sprites.
    if(lite<.5 && !skin){
        float rim=insideEdge(input,src.a,1.15);
        dye=lerp(dye,input.light.rgb,rim);
        star=max(star,sat(rim*1.45-.65));
    }
    float hot=max(star,sat(streak*2.-1.2));
    if(badge || icon)hot=.34*hot+.44*smoothstep(.79,.97,tone);
    else if(spool)hot=.32*hot+.39*smoothstep(.875,.97,value);
    else if(hud)hot=max(hot,smoothstep(.75,1.,value));
    if(mask)hot*=.4;
    if(eye){
        // The HUD cutout contains both a dark shell and the white eye pair.
        dye=lerp(input.shade.rgb,input.core.rgb,.35*sampleA.w);
        dye=lerp(dye,input.light.rgb,smoothstep(.14,.73,value));
        hot=smoothstep(.61,.94,value);
    }
    if(mapping==1. || mapping==2.){
        // Colour placement stays independent of material motion. Use local
        // coordinates across pose changes and atlas pixels on the HUD/skills.
        float band=body?.5+dot(input.ribbon.xy,float2(.154,.29)):dot(p,float2(.0034,.0017));
        if(mapping==2.)band+=input.ribbon.z*.135;
        float3 hue=spectrum(input,band);
        float lum=smoothstep(.03,.85,power);
        if(eye)lum=.1+.9*smoothstep(.14,.73,value);
        dye=hue*(.12+.88*lum);
        dye=lerp(dye,lerp(hue,1.0,.65),sat(hot));
    }else dye=lerp(dye,input.glint.rgb,sat(hot));
    if(skin){
        // A dark area with dark, opaque neighbours can carry a dim current.
        // Thin outlines next to a lighter face or transparency stay sharp.
        float dark=0.;
        if(lite<.5){
            float2 x=ddx(input.uv.xy)*2.1,y=ddy(input.uv.xy)*2.1;
            float4 l=atlas.Sample(atlasSampler,input.uv.xy-x),r=atlas.Sample(atlasSampler,input.uv.xy+x);
            float4 b=atlas.Sample(atlasSampler,input.uv.xy-y),u=atlas.Sample(atlasSampler,input.uv.xy+y);
            float nearLight=peak(max(max(l.rgb,r.rgb),max(b.rgb,u.rgb)));
            float coverage=min(min(l.a,r.a),min(b.a,u.a));
            dark=coverage*(1.-smoothstep(.06,.32,nearLight));
        }
        float weight=smoothstep(.025,.22,tone);
        float shine=smoothstep(.64,1.,tone);
        float3 detail=lerp(src.rgb,dye,.84);
        detail*=.61+.55*tone;
        detail=lerp(detail,src.rgb,.48*shine);
        float3 shadow=lerp(src.rgb,dye,dark*(.27+.31*energy+.31*hot));
        dye=lerp(shadow,detail,weight);
    }
    // ToolHudIcon supplies white when usable and 32% grey otherwise.
    // Scale the finished colour, including highlights, without changing alpha.
    if(body){
        float bSplitMode=floor(input.shade.a*255.+.5);
        [branch] if(bSplitMode>.5 && !critical){
            float curve=(input.splitLight.a*2.-1.)*.38;
            float2 sc=float2(input.uv.z+curve*input.uv.w*input.uv.w,input.uv.w);
            float ang=input.core.a*6.2831853;
            float off=(input.light.a*2.-1.)*1.1;
            float d=splitDist(bSplitMode,sc,ang,off,t,energy);
            float soft=max(.008,input.glint.a*.85);
            float sm=smoothstep(-soft,soft,d);
            float styleB=floor(input.splitCore.a*255.+.5);
            float eB=energy, sB=streak, stB=star;
            [branch] if(abs(styleB-style)>.5){
                float4 sampB=surface(styleB,q,t,input.ribbon.xy,p,true,value,lite);
                eB=sampB.x; sB=sampB.y*details; stB=sampB.z*details;
            }
            float pB=(.11+.61*eB+.23*value+.22*sB)*(.30+.70*smoothstep(.035,.39,value));
            if(skin)pB=.05+.69*tone+.28*eB+.15*sB;
            float3 dyeB=lerp(input.splitShade.rgb,input.splitCore.rgb,sat(pB*1.64));
            dyeB=lerp(dyeB,input.splitLight.rgb,sat((pB-.61)*1.95+sB*.25));
            float hotB=max(stB,sat(sB*2.-1.2));
            dyeB=lerp(dyeB,input.splitGlint.rgb,sat(hotB));
            if(skin){
                float wSkin=smoothstep(.025,.22,tone);
                float shSkin=smoothstep(.64,1.,tone);
                float3 detB=lerp(src.rgb,dyeB,.86);
                detB*=.61+.55*tone;
                detB=lerp(detB,src.rgb,.42*shSkin);
                dyeB=lerp(lerp(src.rgb,dyeB,.45),detB,wSkin);
            }
            dye=lerp(dye,dyeB,sm);
            if(input.splitShade.a>.01){
                float sw=.024+input.splitShade.a*.055;
                float seam=exp(-pow(d/sw,2.))*input.splitShade.a*(.85+.15*sin(t*6.+sc.y*8.));
                dye=lerp(dye,lerp(input.glint.rgb,input.splitGlint.rgb,.5),sat(seam));
            }
        }
        if(critical){
            float heat=sat(.08+energy*.70+value*.26+streak*.4);
            float3 flame=lerp(float3(.105,.004,.04),float3(1.,.018,.06),smoothstep(.05,.59,heat));
            flame=lerp(flame,float3(1.,.54,.065),smoothstep(.59,1.,heat));
            flame=lerp(flame,float3(1.,.95,.78),sat(hot));
            dye=lerp(dye,flame,.91*(skin?smoothstep(.03,.22,tone)*(1.-.63*smoothstep(.77,.99,tone)):1.));
        }
        dye=lerp(dye,lerp(input.glint.rgb,1.,.46),pulse*.68);
        if(input.mix.z>.5){
            float3 original=src.rgb*(skin?input.vertex.rgb:float3(1.,1.,1.));
            dye=lerp(original,dye,fabric(src.rgb,input.mix.w));
        }
    }
    if(icon)dye*=input.vertex.rgb;
    if(spool){
        // SilkChunk fades the vertex tint for moss, acid and maggots.
        // Keep those status colours legible over the ordinary white silk.
        float tint=peak(input.vertex.rgb)-min(input.vertex.r,min(input.vertex.g,input.vertex.b));
        dye=lerp(dye,src.rgb*input.vertex.rgb,smoothstep(.025,.20,tint));
    }
    // Preserve the existing damage and invulnerability pulse on the hero.
    if(body && peak(flashColor.rgb)>.04)
        dye=lerp(dye,flashColor.rgb,sat(flashAmount));
    return float4(dye*a,a);
}

#endif
