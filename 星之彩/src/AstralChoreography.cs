using static System.Math;

namespace StarColor
{
    // Each batch samples an illustrated atlas. Appendages deform the painted pixels, never draw outlines.
    internal sealed partial class Divinity
    {
        internal readonly AstralStrip Mechanism=new AstralStrip(104,1),Dream=new AstralStrip(40,1),Impacts=new AstralStrip(56,1);
        internal float Resonance,ContactWave,Contract,GazeY;
        internal bool Wrath=>State==4;
        float phaseAge,windup,crush,counter,sidestep,airX,airY,trailX,trailY,artTime,artAngle;
        int family,variation;
        struct Feather {internal float X,Y,Age,Wind;internal bool Live;}
        readonly Feather[] falling=new Feather[6];
        float featherClock;
        int featherIndex;
        void ResetPlay(){
            Mechanism.Count=Dream.Count=Impacts.Count=0;
            Resonance=ContactWave=Contract=GazeY=phaseAge=windup=crush=counter=sidestep=artTime=featherClock=0;
            tx=ty=tearX=tearY=airX=airY=trailX=trailY=heavyX=heavyY=killX=killY=0;
            family=variation=featherIndex=0;
            System.Array.Clear(falling,0,falling.Length);
        }
        void Follow(AstralPose p,FxConfig fx,float dt){
            bool on=fx.Design.Has(3);
            Resonance=Ease(Resonance,on && chain>0?Clamp(hits/6f):0,chain>0?13:4,dt);
            windup=Ease(windup,on && (p.Charge||p.Charged)?1:0,7,dt);
            crush=Max(0,crush-dt);counter=Max(0,counter-dt);sidestep=Max(0,sidestep-dt);
            artTime=Max(0,artTime-dt);
            if(on && p.Parry)counter=.4f;
            if(on && (p.DodgeStart || p.Evade)){sidestep=p.Evade?.34f:.24f;trailX=p.X;trailY=p.Y;}
            if(on && p.Contact && heavy>0){crush=.42f;heavyX=tx;heavyY=ty;}
            if(p.Kill){killX=tx;killY=ty;}

            if(p.Custom && p.ArtFamily>0){family=p.ArtFamily;variation=p.ArtId;artAngle=(variation%7-3)*.17f;artTime=.49f;}
            Contract=Clamp(counter*4);
            ContactWave=Clamp(crush*3);
        }
        // One 3x3 atlas tile bent along an animated spine. The eight strips share their edge coordinates.
        static void Tendril(AstralStrip sheet,int cell,float x,float y,float angle,float height,float width,float bend,float phase,float light,float alpha){
            const int n=8;
            if(sheet.Count+4*n>sheet.Vertices.Length || alpha<.01f || height<.02f)return;
            float u=(cell%3+.5f)/3,v=(2-cell/3+.5f)/3;
            sheet.Row=1;
            float sn=S(angle),cs=C(angle),ax=x,ay=y;
            for(int k=0;k<n;k++){
                float lo=k/(float)n,hi=(k+1)/(float)n;
                float drift=bend*hi*(S(phase-4.3f*hi)+.53f*S(phase+1.9f*hi));
                float bx=x+height*hi*sn+drift*cs,by=y+height*hi*cs-drift*sn;
                for(int z=0;z<2;z++){
                    float f=z==0?lo:hi;
                    int j=sheet.Count;
                    sheet.Pair(z==0?ax:bx,z==0?ay:by,cs*width,-sn*width,u,v-.164f,v+.164f,.5f,light,f,alpha);
                    sheet.Vertices[j].U=u-.164f;sheet.Vertices[j+1].U=u+.164f;
                    sheet.Vertices[j].V=sheet.Vertices[j+1].V=v-.164f+.328f*f;
                }
                ax=bx;ay=by;
            }
        }
        void Draw(AstralPose p,FxConfig fx,bool events){
            int m=fx.Design.V[132];Rear.Count=Front.Count=Visions.Count=0;
            Mechanism.Count=Dream.Count=Impacts.Count=0;
            float a=fx.Design.V[133]*.01f*(1-.24f*Rest-.41f*Sleep),t=time,b=Battle,sign=p.Right?1:-1;
            int copies=budget<.4f?1:budget<.6f?2:budget<.9f?3:5;
            if((m&2)!=0)for(int i=0;i<Min(copies,4);i++){
                float z=t*(.79f+.083f*i)+i*1.73f,spin=i*1.94f+.23f*S(t*.43f);
                float x=(2.72f-1.77f*Rest)*C(z),y=(.89f-.56f*Rest)*S(z),c=C(spin),s=S(spin);
                float px=x*c-y*s,py=.55f+.75f*(y*c+x*s),vx=-2.72f*S(z),vy=.89f*C(z);
                float tangent=(float)Atan2(.75f*(vy*c+vx*s),vx*c-vy*s);
                Tile(Mechanism,6,2,px-.51f*C(tangent),py-.51f*S(tangent),.92f,tangent,a*.73f,b);
                Tile(S(z)>0?Front:Rear,1,2,px,py,.36f+.15f*S(z),t*.44f,a*.94f,b);
            }
            if((m&4)!=0)for(int i=-copies/2;i<=copies/2;i++){
                float angle=i*.6f+.28f*S(t*.8f), thrust=Clamp(strike*5-i*.062f);
                float x=(2.42f-1.31f*Rest)*S(angle),y=.25f+(2.5f-1.27f*Rest)*C(angle);
                Tile(Rear,2,1,x+(sign*(1.56f+.42f*(i+2))-x)*thrust,y+(.49f+i*.44f-y)*thrust,.93f,-angle*(1-thrust)-sign*1.57f*thrust,a,thrust);
            }
            if((m&16)!=0)for(int i=0;i<Min(copies,4);i++){
                float side=i%2==0?1:-1,uncoil=Clamp(heavy*2.8f);
                Tendril(Mechanism,8,side*.83f,-.42f,side*(.44f+.54f*(i/2)+.11f*S(t)+uncoil*.28f),
                    2.24f+b*.46f+uncoil*1.04f-1.25f*Rest,.84f+.2f*b-.32f*Rest,.53f-.33f*uncoil,t*2.83f+i*1.6f,b,a*.91f);
            }
            if((m&32)!=0){
                float v=t+.45f*Resonance;
                Tile(Mechanism,0,5,0,.45f,3.32f,-v*.048f,a*.72f,b);
                Tile(Mechanism,1,6,0,.45f,2.21f,v*.25f,a*.86f,b);
                for(int i=0;i<3;i++){
                    float x=(i-1)*.8f;
                    Tile(Mechanism,3,2,x,.45f+.32f*Abs(x),.5f,v*(i==1?.72f:-.72f),a*.7f,b);
                }
                for(int i=0;i<2;i++){
                    float h=i==1?-v*.87f:-v*.087f+1.54f,r=i==1?2.12f:1.49f;
                    Tile(Mechanism,2,2,-.096f*r*S(h),.45f+.096f*r*C(h),r,h,a,.76f);
                }
            }
            if(Reflect){
                Tile(Rear,6,7,0,p.Foot,2.14f,0,a*.75f,b,.51f);
                for(int j=0;j<2;j++){
                    float wave=(t*1.37f+j*.5f)%1;
                    Tile(Mechanism,7,7,-p.Vx*.07f*wave,p.Foot-.13f*wave,.62f+1.77f*wave,0,a*(1-wave)*Clamp(Abs(p.Vx)*.26f+land*4),b,.65f);
                }
            }
            if((m&128)!=0){
                float charge=Clamp(strike*4),x=-sign*1.47f+pursuit+sign*charge*2.37f,y=1.32f+.26f*S(t*2.63f)+pursuitY+.27f*charge;
                float angle=.29f+.57f*S(t*(Abs(p.Vx)>2?17:9))+.65f*charge;
                for(int i=-1;i<=1;i+=2)Tile(Impacts,7,2,x+i*.32f*C(angle),y+.31f*S(angle),.48f,i==1?angle:3.14f-angle,a,.6f);
                Tile(Impacts,6,8,x,y,.57f+.06f*S(t*4),-.13f*sign+.36f*sign*charge,a,charge);
                if(charge>0)Tile(Impacts,1,8,x+sign*.37f,y,.53f,0,a*charge,1);
            }
            if((m&256)!=0 && dash>0){
                float split=S(dash*6.41f),x=tearX-p.X,y=tearY-p.Y;
                Tile(Dream,5,4,x,y,1.73f*split,.17f*sign+.13f*S(14*t),a*split,1,1/Max(.25f,split));
                Tile(Dream,6,4,x,y,1.91f*split,.18f*sign,a*Clamp(dash*5),1,1/Max(.25f,split));
            }
            if((m&512)!=0)for(int i=0;i<copies;i++){
                float f=(t*.36f+i*.391f)%1,angle=i*2.4f+t*.47f+f*1.65f;
                float rim=fx.SigilSize*fx.AuraScale*.0001f*2.46f;
                float radius=rim*(1-.71f*f*f)+.48f*S(f*3.14f);
                Tile(Visions,5+i%3,5,radius*C(angle),.31f+.06f*S(t*1.15f)+radius*S(angle)+2.54f*f,.32f,.51f*S(t+i)+angle*.17f,a*S(f*3.14f),b);
            }
            if(fx.Design.Has(32) && (State==3 || State==5))Arrive(p);
            if(events)Feedback(p,fx,copies);
        }
        // Summons unfold in three beats: an anticipation, a reveal, then a dissipating remnant.
        void Arrive(AstralPose p){
            int id=(int)Form%5;
            float duration=State==5?1.65f:.74f;
            float f=!p.Rehearsal && p.Preview>=3 && p.Preview<=8?.48f+.24f*S(time*2):Clamp(phaseAge/duration);
            if(f>=1)return;
            float rise=Clamp(f*3.4f),release=Clamp((f-.33f)*1.5f),a=rise*Clamp((1-f)*2.4f),large=State==5?1.19f:1;
            float scale=large*(2.09f+.61f*rise+.48f*release),y=2.17f+rise*.62f+release*.54f;
            float turn=f*3.14159f;
            switch(id){
                case 0:
                    Tile(Dream,0,5,0,.22f,large*(1+3.17f*rise),turn*1.46f,a*.75f,1,.49f+.24f*release);
                    for(int j=0;j<4;j++){
                        float side=j%2==0?-1:1,k=Clamp(f*4.7f-j*.37f);
                        Tendril(Mechanism,8,side*(.8f+j*.38f),-.61f,side*(.71f-.46f*k),k*(3.9f-j*.28f),.91f,.62f,turn*2+j,.9f,a*.79f);
                    }
                    Tile(Mechanism,4,3,0,y+1.24f,1.23f,0,a,.84f,rise);
                    Tile(Mechanism,5,3,Gaze*.27f,y+1.24f,.46f,0,a,1,rise);
                    break;
                case 1:
                    for(int j=0;j<3;j++){
                        float k=Clamp(f*5-j*.5f);
                        Tile(Dream,1,5,0,y-.56f,(3.42f-j*.75f)*k,(j==1?-1:1)*turn*(.28f+j*.18f),a*.64f,1);
                    }
                    for(int j=0;j<7;j++){
                        float z=turn*1.31f+j*.8976f,k=S(turn);
                        Tile(Rear,1,2,3.23f*C(z)*(1-k)+(j-3)*.91f*k,y+2.16f*S(z)*(1-k)+k*1.58f,.44f,turn,a,1);
                    }
                    break;
                case 2:
                    for(int j=-2;j<=2;j++){
                        float angle=j*.61f,open=S(turn)*3.08f;
                        Tile(Dream,2,3,open*S(angle),y-.35f+open*.51f*C(angle),.92f+.19f*C(j+turn*4),-angle*.45f,a*(.56f+.37f*C(j+turn*5)),1);
                    }
                    scale*=.9f+.08f*S(turn*5);break;
                case 3:
                    for(int dir=-1;dir<2;dir+=2)Tendril(Dream,7,dir*.62f,-.61f,dir*.46f,4.93f*rise,1.27f,.22f,turn+dir,.9f,a*.89f);
                    for(int j=0;j<10;j++){
                        float angle=j*.6283f+.34f*turn,k=Clamp((f-.09f)*4-j*.083f);
                        Tile(Dream,3,2,2*k*S(angle),y-.48f+1.87f*k*C(angle),1.19f*k,-angle,a*.79f,1);
                    }
                    break;
                default:
                    float implosion=Clamp(f*2.95f),outward=Clamp((f-.39f)*3.3f);
                    float radius=3.88f-3.16f*implosion+3.7f*outward;
                    Tile(Dream,4,2,0,y-1,radius,-turn*2.14f,a,1);
                    for(int j=0;j<7;j++){
                        float z=turn*2.6f+j*.8976f;
                        Tile(Mechanism,6,2,radius*C(z),y-1+radius*.68f*S(z),.84f,z+1.91f,a*.87f,1);
                    }
                    scale*=.54f+outward*.62f;break;
            }
            Tile(Visions,id,3,0,y,scale,0,a*.82f,1);
            if(release>0)Tile(Dream,8,2,0,.86f,large*(1.12f+release*4.22f),-turn,a*(1-release)*.79f,1,.81f);
        }
        void Feedback(AstralPose p,FxConfig fx,int copies){
            float t=time,sign=p.Right?1:-1;
            if(blast>0){
                float f=1-blast/.32f;
                Tile(Impacts,0,9,tx-p.X,ty-p.Y,.35f+f*1.14f,-sign*.4f,1-f,1);
                Tile(Visions,8,9,tx-p.X,ty-p.Y,.37f+1.24f*f,t,(1-f)*.7f,1);
            }
            if(crush>0){
                float k=crush/.42f;
                Tile(Dream,8,9,heavyX-p.X,heavyY-p.Y,.57f+3.6f*(1-k),k,k,1);
                Tile(Impacts,2,9,heavyX-p.X,heavyY-p.Y,1.02f+1.67f*(1-k),-k,k,1);
            }
            if(slain>0)for(int i=0;i<copies;i++){
                float f=Clamp(slain/.72f+i*.032f);
                Tile(Visions,5+i%3,9,(killX-p.X)*f+.61f*S(8*f+i),(killY-p.Y)*f+S(f*3.14f)*(1+i*.35f),.23f,t+i,S(f*3.14f),1);
            }
            if(riposte>0)Tile(Visions,8,2,0,.34f,2.97f-3*riposte,-t,riposte*1.86f,1);
            if(counter>0)Tile(Impacts,1,2,sign*.61f,.47f,1.24f+counter*2.28f,.38f,counter*3,1);
            if(sidestep>0)Tile(Impacts,2,4,trailX-p.X,trailY-p.Y,1.91f-3.27f*sidestep,t,sidestep*2.9f,1);
            if(jump>0){
                Tile(Impacts,5,7,airX-p.X,airY-p.Y,2.71f-3.23f*jump,t,jump*2.3f,1,.34f);
                Tile(Visions,(int)Form%5,7,airX-p.X,airY-p.Y+.19f,1.25f,0,jump*1.91f,1,.61f);
            }
            if(land>0)Tile(Visions,8,7,0,p.Foot,2.61f-3.2f*land,t,land*2.5f,1,.34f);
            if(windup>.08f){
                for(int j=0;j<copies+2;j++){
                    float k=1-((t*1.41f+j*.162f)%1),r=k*2.46f,z=j*2.4f+t*2.15f;
                    Tile(Mechanism,6,3,r*C(z),p.Top+.53f+r*.65f*S(z),.56f*k,z+2.88f,windup*S(k*3.14f),1);
                }
            }
            if(artTime>0){
                float k=artTime/.49f,f=1-k,z=variation*.63f;
                if(family==1)Tile(Impacts,1,9,sign*(.68f+1.82f*f),.46f,1.52f,artAngle+sign*f,k,1);
                else if(family==2)Tile(Dream,8,9,sign*(.75f+f),.4f,.66f+f*2.55f,artAngle-2*f,k,1,.65f+.16f*S(z));
                else if(family==3)for(int j=0;j<3;j++)Tile(Impacts,3,9,sign*(.51f+f*1.87f),.14f+j*.29f,1.49f,sign*(artAngle+j*.29f),k,1);
            }
        }
        float heavyX,heavyY,killX,killY;
        void Watch(AstralPose p,float open,float a){
            float t=time,b=Battle,sight=OldGod?open*open*(3-2*open):1;
            if(sight<.008f)return;
            int copies=budget<.4f?1:budget<.6f?2:budget<.9f?3:5;
            for(int i=0;i<copies;i++){
                float z=t*(1.33f+i*.071f)+i*2.52f,o=Clamp((S(z)+.3f)*2.4f)*sight;
                float x=(i%2==0?1:-1)*(2.08f+.51f*C(z)),y=.35f+i*.6f+.21f*S(z),r=.43f+.055f*(i%3)+.07f*b;
                if(o<=0)continue;
                float aimX=p.Focus?Clamp((p.LookX-x)*.23f+.5f)*2-1:.77f*S(z*1.58f+i),aimY=p.Focus?Clamp((p.LookY-y)*.21f+.5f)*2-1:.45f*C(z);
                Tile(Mechanism,4,3,x,y,r,0,a*o,.4f,.1f+.9f*o);
                Tile(Mechanism,5,3,x+r*aimX*.36f,y+r*aimY*.19f,r*(.4f-.105f*Contract),.1f*z,a*o,1,o);
            }
        }
        // Use the final skinned vertices, including the user's mixed shapes, offsets and spread.
        internal void Attach(AstralMotion motion,FxConfig fx,AstralPose p,float dt){
            int m=fx.Design.V[132];float a=fx.Design.V[133]*.01f*(1-.62f*Sleep);
            if((m&1)!=0)Watch(p,motion.Open,a);
            if((m&8)!=0){
                featherClock-=dt;
                if(featherClock<=0){
                    int j=featherIndex++%falling.Length;bool right=j%2==0;
                    if(!fx.Design.Visible(right?1:0))right=!right;
                    float x=right?1:-1,y=.69f;
                    if(motion.Wings.Count>0 && fx.Design.Visible(right?1:0))motion.WingPoint(right,j%3,.69f+.053f*(j%4),out x,out y);
                    falling[j]=new Feather{Live=true,X=p.X+x,Y=p.Y+y,Wind=.16f*p.Vx+(right?.34f:-.34f)};
                    featherClock=(.33f+.73f*Sleep)/Max(.34f,budget);
                }
                for(int j=0;j<falling.Length;j++){
                    ref var q=ref falling[j];if(!q.Live)continue;
                    q.Age+=dt;if(q.Age>=1.85f){q.Live=false;continue;}
                    q.X+=dt*(q.Wind+.49f*S(4*q.Age+j));q.Y-=dt*(1.24f+.31f*C(5*q.Age));
                    Tile(Rear,3,1,q.X-p.X,q.Y-p.Y,.36f,S(q.Age*4+j)*.84f,a*S(q.Age*1.69f));
                }
            }
            if(motion.Wings.Count==0 || Resonance<.01f)return;
            for(int j=0;j<6;j++){
                float alpha=Clamp(Resonance*6-j);
                if(alpha<=0 || !fx.Design.Visible(j%2))continue;
                motion.WingPoint(j%2==1,j/2,.18f,out float x,out float y);
                motion.WingPoint(j%2==1,j/2,.92f,out float u,out float v);
                Tile(Impacts,3,1,(x+u)*.5f,(y+v)*.5f,.58f*(float)Sqrt((x-u)*(x-u)+(y-v)*(y-v)),(float)Atan2(v-y,u-x),alpha*.74f,1);
            }
        }
    }
}
