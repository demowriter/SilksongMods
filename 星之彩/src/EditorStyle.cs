using UnityEngine;

namespace StarColor
{
    public sealed partial class Plugin
    {
        Texture2D gallery;
        static readonly Color32 Edge=new Color32(66,73,100,255), Slate=new Color32(27,31,51,255),
            Lilac=new Color32(199,191,255,255), Dim=new Color32(117,131,162,255);
        void LoadGallery(){
            using(var source=typeof(Plugin).Assembly.GetManifestResourceStream("editor.png")){
                if(source==null)return;
                var bytes=new byte[source.Length];
                int i=0,n;
                while(i<bytes.Length && (n=source.Read(bytes,i,bytes.Length-i))>0)i+=n;
                gallery=new Texture2D(2,2,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
                gallery.LoadImage(bytes,true);
            }
        }
        static void Box(float x,float y,float w,float h,float radius,Color c,float line=0){
            if(Event.current.type!=EventType.Repaint || w<=0 || h<=0)return;
            GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,c,line,radius);
        }
        static bool Click(Rect region){
            if(!GUI.Button(region,GUIContent.none,GUIStyle.none))return false;
            GUI.FocusControl(null);
            return true;
        }
        static bool Hover(Rect r)=>r.Contains(Event.current.mousePosition);
        void Brand(){
            if(Event.current.type==EventType.Repaint && gallery)
                GUI.DrawTextureWithTexCoords(new Rect(14,12,29,29),gallery,new Rect(0,0,96f/720f,.25f));
            Text(48,7,91,38,L("星之彩","StarColor"),en?17:19,Ink,false,true);
        }
        bool PresetCard(int x,int y,int k,bool selected){
            var r=new Rect(x,y,74,40);
            bool over=Hover(r);
            if(selected || over)Box(x-2,y-2,78,44,8,selected?Accent:Lilac,1.4f);
            if(gallery && Event.current.type==EventType.Repaint)
                GUI.DrawTextureWithTexCoords(r,gallery,new Rect(k%4*.25f,.75f-(k/4)*.25f,.25f,.25f));
            else Box(x,y,74,40,6,Panel);
            Text(x+7,y-1,66,40,NameAt(k),en?12:14,Color.white,false,true);
            if(selected)Box(x+62,y+5,6,6,3,Color.white);
            return Click(r);
        }
        bool Navigation(int i,int key){
            int x=141+81*i;var r=new Rect(x,5,77,45);
            bool on=tab==key;
            if(Hover(r))Box(x,10,77,32,7,Panel);
            Text(x,4,77,44,(en?EnglishTabs:Tabs)[key],14,on?Lilac:Muted,true,on);
            if(on)Box(x+15,50,47,3,1.5f,Lilac);
            return Click(r);
        }
        static readonly Color32 Track=new Color32(22,27,46,255), MintBase=new Color32(32,64,75,255);
        // Related choices share a quiet track. Reserve the full button style for commands.
        bool Choice(int x,int y,int width,int count,int i,string label,bool selected,bool available=true,bool mint=false){
            if(i==0)Box(x,y,width,30,8,Track);
            float w=(float)width/count;
            var r=new Rect(x+i*w,y,w,30);
            bool hot=available && Hover(r);
            if(selected || hot)Box(r.x+2,y+2,w-4,26,6,selected?(mint?MintBase:Focused):Stroke);
            Text(r.x,y-1,w,31,label,13,!available?Dim:selected?(mint?Accent:Lilac):hot?Ink:Muted,true,selected);
            return available && Click(r);
        }
        bool Toggle(int x,int y,bool on,string label=null){
            int w=label==null?40:83;
            var r=new Rect(x,y,w,32);
            if(label!=null)Text(x,y,44,32,label,13,on?Ink:Muted,true);
            x+=w-38;
            Box(x,y+6,37,20,10,on?Accent:Hover(r)?Dim:Edge);
            Box(x+(on?20:3),y+9,14,14,7,on?Night:Ink);
            return Click(r);
        }
        bool SwatchButton(float x,float width,int key,bool auto){
            var rect=new Rect(x,130,width,60);
            bool selected=key==stop;
            if(selected || Hover(rect))Box(x-1,128,width+2,61,8,selected?Focused:Panel);
            if(selected)Box(x-1,128,width+2,61,8,Lilac,1.3f);
            Box(x+4,133,width-8,29,5,RGB(Value(auto?3:key)));
            Text(x,161,width,26,StopName(key),13,selected?Ink:Muted,true,selected);
            return Click(rect);
        }
    }
}
