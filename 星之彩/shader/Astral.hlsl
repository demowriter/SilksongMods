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
    float2 localXY : TEXCOORD6;
    nointerpolation float4 zones[5] : TEXCOORD7;
};
#ifdef VERTEX
cbuffer Clock : register(b1) {float4 clockTime : packoffset(c0);}
cbuffer ObjectData : register(b2) {float4x4 model : packoffset(c0);}
cbuffer Frame : register(b3) {float4x4 vp : packoffset(c17);}
Texture2D<float4> stops : register(t0);
SamplerState nearestStop : register(s0);
float4 atStop(float n,float y){return stops.SampleLevel(nearestStop,float2((n+.5)/16.,y),0);}
Varying vsMain(float4 position : POSITION, float4 vertexColor : COLOR0, float2 uv : TEXCOORD0){
    Varying v;
    float layer=clamp(round(position.z*2000.),0.,14.);
    float row=(layer+.5)/15.;
    v.localXY=position.xy;
    [unroll] for(int i=0;i<5;i++)v.zones[i]=layer==10.?0.:atStop(i,13.5/15.);
    float4 world=mul(model,float4(position.xy,0.,1.));
    // D3D11 clip space, no Vulkan Y inversion. Row 10 is the screen veil.
    v.pos=layer==10. ? float4(position.xy,1.,1.) : mul(vp,world);
    v.data=vertexColor;
    v.uv=uv;
    float4 a=atStop(0,row), b=atStop(1,row), c=atStop(2,row), d=atStop(3,row);
    float zone=vertexColor.x;
    v.shade=float4(lerp(a.rgb,atStop(8,row).rgb,zone),round(a.a*255.));
    v.core=float4(lerp(b.rgb,atStop(9,row).rgb,zone),0.);
    v.light=float4(lerp(c.rgb,atStop(10,row).rgb,zone),c.a*2.55);
    v.glint=float4(lerp(d.rgb,atStop(11,row).rgb,zone),0.);
    v.sky=float3(world.xy*float2(.052,.121),clockTime.y*b.a*2.55);
    return v;
}
#else
cbuffer PassInfo : register(b0) {float passRole : packoffset(c5.x); float life : packoffset(c5.y);}
Texture2D<float4> atlas : register(t0);
Texture2D<float4> flow : register(t1);
SamplerState atlasSampler : register(s0);
SamplerState flowSampler : register(s1);
// A material is sampled in the space of the ornament, independent of
// the hero's animation UVs. R/G/B/A = cloud, streak, stars, facet distance.
float filaments(float style,float2 q,float t,float4 field,float dust) {
    float phase=field.r*3.+q.x*11.+q.y*4.;
    if(style==1.) {
        float heat=.5+.5*sin(q.y*22.-t*5.+sin(phase)*2.);
        return saturate(field.g*.7+heat*heat*(field.r+.25)+dust*.5);
    }
    if(style==2.) {
        float flash=pow(saturate(.5+.5*cos(phase*2.-t*2.8)),4.);
        return smoothstep(.84,.99,field.a)*(.27+.73*flash)+flash*.36;
    }
    if(style==3.) {
        float aurora=sin(phase+q.y*3.-t*1.8)+.28*sin(17.*q.x-t*3.);
        return .64*(1.-smoothstep(.04,.59,abs(aurora)))+.39*dust;
    }
    if(style==4.) {
        float arc=smoothstep(.88,.996,field.a);
        return arc*(.15+1.31*smoothstep(.14,.94,sin(phase-t*5.)))+.17*field.g;
    }
    if(style==5.) {
        float ripple=sin(phase-2.1*t)+.52*sin(12.*q.y+t*1.7+field.a*3.);
        return .68*(1.-smoothstep(.02,.42,abs(ripple)))+.37*field.g;
    }
    if(style==6.)return saturate(2.*field.b+dust*.42+field.g*.28+.16*cos(phase-2.*t));
    if(style==7.)return pow(saturate(.5+.5*cos(28.*length(q-.5)-t*3.5+field.r)),5.)*.82;
    return saturate(dust*1.2+field.b*1.7);
}
float4 border(Varying v,float2 p,float t,float style) {
    float2 q=p-.5;
    float edge=max(abs(q.x),abs(q.y));
    if (edge<=.21) return float4(0.,0.,0.,0.);
    float mode=round(v.data.b*255.);
    float4 field=flow.Sample(flowSampler,p*float2(2.,1.2)+float2(.033,-.14)*t);
    float2 ripple=field.rg-float2(.38,.24);
    float2 weight=4.*p*(1.-p);
    if (mode==1.) p+=weight*q*.14*sin(t*2.1);
    if (mode==2.) p+=weight*(.077*ripple+.038*sin(p.yx*9.+float2(1.,-1.4)*t));
    if (mode==3.) p+=weight*(.038*sin(p.yx*12.-3.*t+field.r*1.3)+.027*ripple);
    if (mode==4.) p+=weight*q*(v.data.g*.23-.075)+weight*ripple*.016;
    if (mode==5.) p+=weight*(float2(q.x*(.12+.12*field.r),.022*ripple.y)+.021*sin(p.yx*9.-t*8.));
    // One large idle panel and four independent paintings in one page.
    float2 dims=mode==1.?float2(1024.,448.):float2(512.,288.);
    float2 start=mode==1.?float2(0.,576.):float2(fmod(mode-2.,2.)*512.,mode<4.?288.:0.);
    float2 uv=(start+.5+saturate(p)*(dims-1.))/1024.;
    float4 src=atlas.Sample(atlasSampler,uv);
    if (src.a<.004) return float4(0.,0.,0.,0.);
    float n=dot(src.rgb,float3(.26,.48,.26));
    float3 ink=lerp(v.shade.rgb,v.core.rgb,smoothstep(.04,.54,n));
    ink=lerp(ink,v.light.rgb,smoothstep(.38,.87,n));
    ink=lerp(ink,v.glint.rgb,smoothstep(.8,1.,n));
    float ember=filaments(style,p,t,field,field.b);
    float a=src.a*v.data.a*smoothstep(.21,.34,edge)*(mode==1.?(.73+.27*sin(2.1*t)) : 1.);
    return float4((lerp(ink,src.rgb,.1)+.62*v.light.a*ember*v.light.rgb)*a,a*.72);
}
// Echoes use life as a fade timer. Ornaments use the same material slot for
// the original treatment (0), foreground (.25) and rear highlight compression (1).
float4 finish(float4 color){
    if(life>.5){
        float peak=max(color.r,max(color.g,color.b));
        float shoulder=max(0.,peak-.64*color.a);
        color.rgb*=1.-.92*shoulder/max(.0001,peak+.32*color.a);
    }
    return color;
}
float4 psMain(Varying v) : SV_Target {
    if(passRole!=9. && passRole!=6. && passRole!=16.){
        float visibility=1.;
        [unroll] for(int i=0;i<5;i++){
            float4 zone=v.zones[i];
            if(zone.w==0.)continue;
            float2 offset=abs(v.localXY-(zone.xy*16.-8.));
            float2 delta=offset-zone.zw*5.;
            float edge=smoothstep(-.12,.46,max(delta.x,delta.y));
            float floorAlpha=i==0?.35:.11;
            if(i==0 && life>0.){
                float2 q=offset/(zone.zw*5.+float2(.18,.14));
                edge=smoothstep(.32,1.85,dot(q,q));
                floorAlpha=life>.5?.065:.21;
            }
            visibility=min(visibility,lerp(floorAlpha,1.,edge));
        }
        v.data.a*=visibility;
    }
    if(passRole==20.){
        float4 pet=atlas.Sample(atlasSampler,v.uv);
        return float4(pet.rgb*(1.+v.data.g*.34),1.)*(pet.a*v.data.a);
    }
    bool modern=passRole>=10.;
    float role=passRole-(modern?10.:0.);
    // 0 = wings, 1 = crown, 2 = eye, 3 = wake, 4 = sparks. Native blend is
    // One / OneMinusSrcAlpha. Keep depth in the dark parts even on pale maps.
    float t=v.sky.z;
    float span=v.data.b, pulse=v.data.g;
    float2 p=v.uv;
    // Preserve a dark slit even when the iris is only a few pixels high.
    if(role==2.) {
        float x=p.x-.5;
        p.x-=x*(1.-smoothstep(.018,.132,abs(x)))*(.48-.78*pulse);
    }
    float2 drift=float2(-.103,.049)*t;
    float style=fmod(round(v.shade.a),16.);
    bool own=v.shade.a>15.;
    if (role==9.) return border(v,p,t,style);
    float2 uv=role==7. ? frac(p*(modern?3.:2.)) : p;
    float2 fieldUV=float2(uv.x,3.*uv.y)+drift;
    if(style==2. || style==4.)fieldUV=uv*float2(.71,1.83);
    if(style==1.)fieldUV=uv.yx*float2(.48,1.64)+float2(-.26*t,.044*sin(t*2.+uv.y*11.));
    if(style==6.)fieldUV=uv*float2(1.82,3.47)+float2(.082,-.19)*t;
    float4 field=flow.Sample(flowSampler,fieldUV);
    if(passRole==21.){
        float4 pet=atlas.Sample(atlasSampler,v.uv);
        float level=dot(pet.rgb,float3(.26,.48,.26));
        float3 ink=lerp(v.shade.rgb,v.core.rgb,smoothstep(.04,.48,level));
        ink=lerp(ink,v.light.rgb,smoothstep(.38,.84,level));
        ink=lerp(ink,v.glint.rgb,smoothstep(.78,1.,level));
        float flash=filaments(style,uv,t,field,field.b)*smoothstep(.13,.78,level);
        ink+=v.light.a*(.46*v.glint.rgb*flash+ink*v.data.g*.33);
        return float4(ink,1.)*(pet.a*v.data.a);
    }
    float3 fog=field.rgb;
    float3 stars=flow.Sample(flowSampler,v.sky.xy-drift*.32).rgb;
    // The wake flows from its right-hand root into the older samples.
    // Its art shares a page with the eye; warp only the inside of its band.
    if(role==3.) {
        p.y+=.017*(fog.r-.33)*sin(18.*p.x+5.*t)*span;
        p.x+=.021*sin(16.*p.y+2.7*t)*p.x*(1.-p.x)*4.;
    }
    float2 sampleUV=p;
    if (modern) {
        // 3 wing rows, then a 424px crown and two 600x212 eye frames.
        if (role==1.) sampleUV=p*424./1024.;
        if (role==2.) sampleUV=float2(424.+600.*p.x,212.+212.*(p.y-.482)/.518)/1024.;
        if (role==8.) sampleUV=float2(424.+600.*p.x,212.*p.y)/1024.;
        if (role==3.) sampleUV.y=.04+.92*(p.y-.096)/.331;
    }
    float4 src=atlas.Sample(atlasSampler,sampleUV);
    if(role==6.) {
        float ink=saturate(dot(src.rgb,float3(.26,.48,.26)));
        float3 spectral=lerp(v.core.rgb,v.light.rgb,ink);
        spectral+=v.glint.rgb*(.8*stars.b+.25*ink);
        float cover=src.a*life*.55*smoothstep(.03,.31,life+stars.r*.31);
        if(passRole==16.){
            float fracture=stars.b*.43+field.a*.34+field.g*.23;
            cover*=smoothstep(.63,.81,life+fracture);
            spectral+=v.glint.rgb*max(0.,1.-abs(life+fracture-.81)*9.);
        }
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
        return finish(float4(light*cover,cover*(fire?.38:.71)));
    }
    if(role==4.) {
        float2 edge=abs(frac(p*2.)-.5);
        float cover=src.a*v.data.a*(1.-smoothstep(.43,.49,max(edge.x,edge.y)));
        float3 tint=lerp(v.light.rgb,v.glint.rgb,smoothstep(.61,.98,src.g));
        bool crystal=p.x>.5 && p.y>.5;
        float3 luminous=lerp(src.rgb,tint,own?1.:.69)*src.b*(1.+v.light.a*(.36+.31*pulse));
        return finish(float4(cover*luminous,cover*(crystal?.78:.17)));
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
    float3 color=lerp(src.rgb,chromatic,own?(modern?.87:.97):.33+.55*veil);
    if(!own)color+=veil*src.rgb*.22;
    float coverage=src.a;
    if(role==7.) {
        float2 edge=abs(uv-.5);
        coverage*=1.-smoothstep(.467,.5,max(edge.x,edge.y));
        color=lerp(color,chromatic,.47)*(.77+.39*pulse);
    }else if(role==1.){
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
    float shimmer=filaments(style,uv,t,field,dust)*smoothstep(.11,.48,value);
    color+=lerp(v.light.rgb,v.glint.rgb,shimmer)*shimmer*(.36+.54*energy)*shine;
    color+=v.glint.rgb*(dust*veil+.3*smoothstep(.8,1.,n))*glow;
    float alpha=saturate(coverage*v.data.a);
    return finish(float4(color*alpha,alpha));
}
#endif
