// StarColor / Astral. Same D3D11 binding layout as Flow, drawn on our own
// dynamic meshes. Never rewrite the player's vertex colours, UVs or materials.
struct Varying {
    float4 pos : SV_POSITION;
    float4 data : COLOR0;        // zone B weight, action envelope, span, opacity
    float2 uv : TEXCOORD0;
    float3 sky : TEXCOORD1;
    float4 shade : TEXCOORD2;
    float4 core : TEXCOORD3;
    float4 light : TEXCOORD4;
    float4 glint : TEXCOORD5;
};
#ifdef VERTEX
cbuffer Clock : register(b1) {float4 clockTime : packoffset(c0);}
cbuffer ObjectData : register(b2) {float4x4 model : packoffset(c0);}
cbuffer Frame : register(b3) {float4x4 vp : packoffset(c17);}
Texture2D<float4> stops : register(t0);
SamplerState nearestStop : register(s0);
float4 atStop(float n){return stops.SampleLevel(nearestStop,float2((n+.5)/16.,.5),0);}
Varying vsMain(float4 position : POSITION, float4 vertexColor : COLOR0, float2 uv : TEXCOORD0){
    Varying v;
    float4 world=mul(model,float4(position.xyz,1.));
    v.pos=mul(vp,world);
    v.data=vertexColor;
    v.uv=uv;
    float4 a=atStop(0), b=atStop(1), c=atStop(2), d=atStop(3);
    float zone=vertexColor.x;
    v.shade=float4(lerp(a.rgb,atStop(8).rgb,zone),0.);
    v.core=float4(lerp(b.rgb,atStop(9).rgb,zone),0.);
    v.light=float4(lerp(c.rgb,atStop(10).rgb,zone),c.a*2.55);
    v.glint=float4(lerp(d.rgb,atStop(11).rgb,zone),0.);
    v.sky=float3(world.xy*float2(.052,.121),clockTime.y*b.a*2.55);
    return v;
}
#else
cbuffer PassInfo : register(b0) {float role : packoffset(c5.x); float life : packoffset(c5.y);}
Texture2D<float4> atlas : register(t0);
Texture2D<float4> flow : register(t1);
SamplerState atlasSampler : register(s0);
SamplerState flowSampler : register(s1);
float4 psMain(Varying v) : SV_Target {
    // 0 = wings, 1 = crown, 2 = eye, 3 = wake, 4 = sparks. Native blend is
    // One / OneMinusSrcAlpha. Keep depth in the dark parts even on pale maps.
    float t=v.sky.z;
    float span=v.data.b, pulse=v.data.g;
    float2 p=v.uv;
    // Preserve a dark slit even when the iris is only a few pixels high.
    if(role==2.) {
        float x=p.x-.5;
        p.x-=x*(1.-smoothstep(.018,.132,abs(x)))*.41;
    }
    float2 drift=float2(-.103,.049)*t;
    float3 fog=flow.Sample(flowSampler,float2(p.x,3.*p.y)+drift).rgb;
    float3 stars=flow.Sample(flowSampler,v.sky.xy-drift*.32).rgb;
    // The wake flows from its right-hand root into the older samples.
    // Its art shares a page with the eye; warp only the inside of its band.
    if(role==3.) {
        p.y+=.017*(fog.r-.33)*sin(18.*p.x+5.*t)*span;
        p.x+=.021*sin(16.*p.y+2.7*t)*p.x*(1.-p.x)*4.;
    }
    float4 src=atlas.Sample(atlasSampler,p);
    if(role==6.) {
        float ink=saturate(dot(src.rgb,float3(.26,.48,.26)));
        float3 spectral=lerp(v.core.rgb,v.light.rgb,ink);
        spectral+=v.glint.rgb*(.8*stars.b+.25*ink);
        float cover=src.a*life*.55*smoothstep(.03,.31,life+stars.r*.31);
        return float4(spectral*cover,cover*.65);
    }
    if(role==5.) {
        float2 local=frac(p*3.);
        float2 edge=abs(local-.5);
        float mask=1.-smoothstep(.414,.50,max(edge.x,edge.y));
        bool fire=p.y>1./3. && p.y<2./3.;
        if(fire) {
            float flame=sin(9.*local.y-9.*t+span*3.);
            p.x+=mask*local.y*(flame*.012+(fog.r-.3)*.038);
            src=atlas.Sample(atlasSampler,p);
        }
        float n=saturate(src.g*.76+src.b*.24);
        float3 tint=lerp(v.shade.rgb,v.core.rgb,smoothstep(.08,.6,n));
        tint=lerp(tint,v.light.rgb,smoothstep(.48,.88,n));
        tint=lerp(tint,v.glint.rgb,smoothstep(.81,1.,n));
        float3 light=lerp(tint,src.rgb,.16)*(1.+v.light.a*(.17+.27*pulse+.54*stars.b));
        float cover=mask*src.a*v.data.a;
        return float4(light*cover,cover*(fire?.38:.71));
    }
    if(role==4.) {
        float2 edge=abs(frac(p*2.)-.5);
        float cover=src.a*v.data.a*(1.-smoothstep(.43,.49,max(edge.x,edge.y)));
        float3 tint=lerp(v.light.rgb,v.glint.rgb,smoothstep(.61,.98,src.g));
        bool crystal=p.x>.5 && p.y>.5;
        float3 luminous=lerp(src.rgb,tint,.69)*src.b*(1.+v.light.a*(.36+.31*pulse));
        return float4(cover*luminous,cover*(crystal?.78:.17));
    }
    float value=dot(src.rgb,float3(.26,.48,.26));
    float peak=max(src.b,max(src.r,src.g));
    float chroma=peak-min(src.b,min(src.r,src.g));
    float veil=smoothstep(.03,.37,chroma)*smoothstep(.025,.27,value);
    float wave=.5+.5*sin(8.*span-3.4*t+fog.r*1.7);
    float sweep=wave*wave*wave*wave;
    float energy=(.20+.80*pulse);
    float shine=v.light.a;
    float dust=saturate(stars.b*1.9+fog.b*.86);
    float glow=shine*(.14+.45*energy);
    float n=saturate(value*.84+peak*.16+veil*((fog.r-.35)*.24+fog.g*.24+sweep*.08));
    float3 dark=lerp(float3(.008,.008,.033),v.shade.rgb,.39);
    float3 chromatic=lerp(dark,v.core.rgb,smoothstep(.07,.53,n));
    chromatic=lerp(chromatic,v.light.rgb,smoothstep(.43,.77,n));
    chromatic=lerp(chromatic,v.glint.rgb,smoothstep(.72,.98,n));
    // Keep the original silver setting and the small antique gold inlays.
    // The stained glass takes the palette, with some original nebula colour.
    float3 color=lerp(src.rgb,chromatic,.33+.55*veil);
    color+=veil*src.rgb*.22;
    float coverage=src.a;
    if(role==1.){
        float2 q=p-.5;
        float2 ray=float2(cos(t*1.7),sin(t*1.7));
        float beam=smoothstep(.81,1.,abs(dot(q,ray))/max(.01,length(q)));
        color+=v.light.rgb*(beam+.24)*(.25+.72*pulse)*value*shine;
    }else if(role==2.){
        float iris=1.-smoothstep(.04,.23,abs(p.x-.5));
        color+=v.glint.rgb*iris*smoothstep(.21,.79,n)*(.14+pulse*.32)*shine;
        color*=1.-iris*(1.-smoothstep(.16,.37,n))*.72;
    }else if(role==3.){
        float erosion=smoothstep(.40,1.,span);
        coverage*=1.-smoothstep(.89,1.,span);
        coverage*=smoothstep(.0,.34,1.-erosion*1.12+fog.r*.44);
        color+=v.light.rgb*(fog.g*.63+stars.b)*glow;
    }else{
        color+=v.light.rgb*(.55*energy+.25)*sweep*smoothstep(.22,.78,n)*shine;
    }
    color+=v.glint.rgb*(dust*veil+.3*smoothstep(.8,1.,n))*glow;
    float alpha=saturate(coverage*v.data.a);
    return float4(color*alpha,alpha);
}
#endif
