using static System.Math;

namespace StarColor
{
    internal sealed partial class FamiliarFlight
    {
        // Every image is sampled from the contract atlas. Time is measured from the same
        // cast start as the hit tests, so visual density never changes damage.
        void IdleEffects(float x,float y){
            float r=settings.Size;
            if(Kind==1)Divine(1,x-side*.34f*r,y-.15f*r,.43f*r,2.54f*side+.27f*S(t*2),.65f,side);
            if(Kind==2)Divine(2,x,y,.86f*r,t*.73f,.48f);
            if(Kind==3)Divine(4,x,y,.63f*r,-.3f*side,fade*(1-fade));
            if(Kind==4){
                float a=t*.76f%1;Divine(6,x-.62f*side,y-.4f,.26f*r*a,t,.68f*S(a*3.14159f));
            }
            if(Kind==5)for(int i=0;i<4;i++){
                float a=(t*.51f+i*.25f)%1,z=i*2.14f+a*4,orb=(1-a)*r*1.21f;
                Divine(8,x+orb*C(z),y+orb*S(z),.11f*r,z,S(a*3.14159f));
            }
        }
        void Exalted(float x,float y,float dx,float dy,float s,float angle,float tail,float[] times){
            for(int i=0;i<times.Length;i++){
                float d=s-times[i],q=Sat(1+d/.31f),u=Sat(q*4)*Sat(1-d*3.6f)*tail;
                if(u<.005f)continue;
                float j=i-(times.Length-1)*.5f;
                if(Kind==1)Divine(1,x+.67f*j,y-1+q,1.32f*q,.38f*j,u);
                else if(Kind==2){
                    Divine(2,dx+side*.55f,dy+j*.79f,.43f,s*4,u);
                    Divine(3,dx+(x-dx)*q,dy+(y-dy)*q+j*.79f*(1-q),.82f,angle-.15f*j*side,u);
                }else if(Kind==3){
                    float z=i*2.513f+q*.52f;
                    Divine(4,x+C(z)*1.74f,y+S(z)*1.74f,.42f,z*.1f,u);
                    Divine(5,x+(1-q)*1.74f*C(z),y+(1-q)*1.74f*S(z),.7f,z+3.14159f,u);
                }else if(Kind==4){
                    Spell(6,x+.73f*j,y-.9f+q,1.15f*q,-.21f*j,u);
                    Divine(6,x+.73f*j,y,.68f*q,s+j,u*q);
                }else Divine(7,x+1.25f*C(j*2.09f)*(1-q),y+1.25f*S(j*2.09f)*(1-q),.77f*q,-s*4,u);
            }
        }
        void Judgement(float x,float y,float s,float tail){
            float open=Sat(s*4.2f),power=open*tail;
            if(Kind==1)Divine(0,x,y+1.55f,1.43f*open,0,power);
            if(Kind==4)Divine(6,x,y-.25f,(.38f+1.91f*Sat(s/.94f))*open,-.6f*s,power);
            if(Kind==5){
                float q=Sat(s/.92f),r=(.68f+2.19f*S(q*3.14159f))*open;
                Divine(7,x,y,r,2.9f*s,power*Sat((1-s)*7));
                for(int i=0;i<5;i++){
                    float z=i*1.25664f+s*4,l=(1-q)*2.4f;
                    Divine(7,x+l*C(z),y+l*S(z),.45f*q+.18f,-z,power*(1-q));
                }
                if(s>.85f)Divine(8,x,y,3.24f*Sat((s-.85f)*6),.41f*s,tail);
                return;
            }
            var times=Final[Kind];
            for(int i=0;i<times.Length;i++){
                float d=s-times[i],f=Sat(1+d/.32f),u=Sat(f*4)*Sat(1-d*3)*tail;
                if(u<=0)continue;
                float j=i-(times.Length-1)*.5f;
                if(Kind==1){
                    for(int n=-1;n<=1;n+=2)Divine(1,x+n*(.53f+.47f*i),y-1.67f+f*1.82f,1.76f*f,n*(.31f+.16f*j),u,n);
                    Spell(1,x,y-.39f,1.86f*f,0,u*f);
                }else if(Kind==2){
                    float z=j*.63f+(side<0?3.14159f:0);
                    Divine(2,x-2.55f*C(z),y-2.55f*S(z),.95f,s*4,u);
                    float at=2.85f*f-2.55f;
                    Divine(3,x+at*C(z),y+at*S(z),1.27f,z,u*f,1.86f);
                }else if(Kind==3){
                    float z=i*2.618f;
                    Divine(4,x+2.1f*C(z),y+2.1f*S(z),.64f,-.12f*j,u);
                    Divine(5,x+(1-f)*2.1f*C(z),y+(1-f)*2.1f*S(z),1.25f,z+3.14159f,u);
                }else{
                    for(int n=-1;n<=1;n+=2)Spell(6,x+n*(.54f+.36f*i),y-1.36f+f,1.55f*f,-n*.38f,u);
                    if(d>0)Divine(6,x,y,1.6f+d*3,s*1.8f,u);
                }
            }
        }
    }
}
