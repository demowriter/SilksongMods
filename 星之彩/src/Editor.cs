using System;
using System.Globalization;
using UnityEngine;

namespace StarColor
{
    public sealed partial class Plugin
    {
        const int W=746,H=546, X=190, Right=728, Width=Right-X;
        static readonly Color32 Night=new Color32(13,16,30,253), Panel=new Color32(29,35,56,255),
            Stroke=new Color32(50,57,82,255), Accent=new Color32(124,229,224,255),
            Focused=new Color32(57,51,96,255), Ink=new Color32(236,242,250,255),
            Muted=new Color32(159,179,204,255), Warm=new Color32(255,201,129,255);
        static readonly string[] Tabs={"组件细调","配置开关","我的方案","自动绑定","分块特效"};
        static readonly string[] EnglishTabs={"Editor","Options","Profiles","Bindings","Split/FX"};
        bool pickingMove;
        static readonly string[] Groups={"星空","焰光","清辉"};
        static readonly int[] Cards={0,3,5,11,1,2,7,9,4,6,8,10};
        static readonly int[] MoveGroups={Palette.Moves,8,9,10,11,12,13,14,15,16,17,18,19,20,21};
        static readonly string[] Labels={"","暗部","主色","流光","星芒","","","","辅助暗","辅助亮","","眼睛"};
        static readonly string[] LayerNames={"","内层","主体","外层","高光","","","","内晕","余辉","","描边"};
        Font font;
        GUIStyle caption,field;
        Texture2D hueMap,svMap,spectrum;
        int tab,part,stop=2,drag,confirm=-1;
        float hue,sat,val,paintedHue=-1;
        string hex;
        bool moved,dockLeft;
        Vector2 corner,grab;
        static Color32 RGB(int rgb)=>new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
        static int Packed(Color32 c)=>(c.r<<16)|(c.g<<8)|c.b;
        static int At(int[] v,int p,int key)=>v[Palette.ReadAt(v,p)+key];
        int Value(int key)=>At(state.Current,part,key);
        bool HasOwn=>Palette.Independent(state.Current,part);
        bool ShowExtra=>Palette.Move(part) || (CrestHooks.Ready && (part==0 || part==Palette.Hero));
        bool Outlined=>Palette.Move(part) && Palette.ReadAt(state.Current,part)>0 && (Value(11)&Palette.Outline)!=0;
        void ResetEditor(){
            if(stop==11 && !ShowExtra || Value(10)==0 && (stop==8 || stop==9))stop=2;
            int rgb=stop==11 && Palette.Move(part) && !Outlined?Value(3):Value(stop);
            if(EditingPiece)rgb=state.Fx.Paint[fxPiece].Color(fxStop,state.Current);
            hex=(rgb&0xffffff).ToString("X6");
            Color.RGBToHSV(RGB(rgb),out hue,out sat,out val);
            drag=0;
            confirm=-1;
        }
        void SetColor(int rgb){
            if(EditingPiece){
                var paint=state.Fx.Paint[fxPiece];
                if(paint.Colors==null)paint.CopyColors(state.Current,Palette.ReadAt(state.Current,Palette.Hero));
                paint.Colors[fxStop]=rgb;
            }else{
                if(stop==11 && Palette.Move(part))rgb|=Palette.Outline;
                state.Write(part,stop,rgb);
            }
            hex=(rgb&0xffffff).ToString("X6");
            Changed();
        }
        void MakeEditor(){
            if(caption!=null)return;
            LoadGallery();
            font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei UI","Microsoft YaHei","SimHei","Noto Sans CJK SC","Arial"},16);
            caption=new GUIStyle(GUIStyle.none){font=font?font:GUI.skin.label.font,wordWrap=false,richText=false,clipping=TextClipping.Clip};
            field=new GUIStyle(caption){fontSize=15,alignment=TextAnchor.MiddleCenter};
            field.normal.textColor=field.focused.textColor=field.hover.textColor=field.active.textColor=Ink;
            hueMap=new Texture2D(1,180,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            for(int i=0;i<180;i++)hueMap.SetPixel(0,i,Color.HSVToRGB(i/179f,1,1));
            hueMap.Apply(false,true);
            spectrum=new Texture2D(360,1,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            for(int i=0;i<360;i++)spectrum.SetPixel(i,0,Color.HSVToRGB(i/360f,.82f,.96f));
            spectrum.Apply(false,true);
            svMap=new Texture2D(2,2,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            paintedHue=-1;
        }
        void DisposeEditor(){
            if(gallery)Destroy(gallery);
            if(font)Destroy(font);
            if(hueMap)Destroy(hueMap);
            if(spectrum)Destroy(spectrum);
            if(svMap)Destroy(svMap);
            DisposeFxUi();
        }
        static void Fill(float x,float y,float w,float h,Color tint){
            if(Event.current.type!=EventType.Repaint)return;
            Color old=GUI.color;
            GUI.color=tint;
            GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
            GUI.color=old;
        }
        void Text(float x,float y,float w,float h,string s,int size,Color color,bool center=false,bool bold=false){
            if(Event.current.type!=EventType.Repaint)return;
            caption.alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
            caption.fontSize=size;caption.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
            caption.normal.textColor=color;
            GUI.Label(new Rect(x,y,w,h),s,caption);
        }
        bool Button(float x,float y,float w,float h,string title,bool active=false,bool usable=true,int size=14){
            Rect rect=new Rect(x,y,w,h);
            bool hot=usable && rect.Contains(Event.current.mousePosition);
            Box(x,y,w,h,6,active?Focused:hot?Stroke:usable?Panel:Slate);
            if(active)Box(x,y,w,h,6,new Color32(123,111,194,235),1);
            Text(x,y,w,h,title,size,!usable?Dim:active?Lilac:Ink,true,active);
            return usable && Click(rect);
        }
        bool Drag(Rect rect,int id,out Vector2 t){
            var ev=Event.current;
            var p=ev.mousePosition;
            t=new Vector2(Mathf.Clamp01((p.x-rect.x)/rect.width),Mathf.Clamp01((p.y-rect.y)/rect.height));
            if(ev.type==EventType.MouseDown && ev.button==0 && rect.Contains(p)){
                drag=id;GUI.FocusControl(null);grab=p;
            }
            if(drag!=id || (ev.type!=EventType.MouseDown && ev.type!=EventType.MouseDrag))return false;
            ev.Use();
            return true;
        }
        int Slider(int id,int x,int y,int width,string name,int value,int min,int max,Color color){
            Text(x,y,38,24,name,13,Muted);
            var track=new Rect(x+35,y,width-76,24);
            float w=track.width*(value-min)/(max-min);
            Box(track.x,y+10,track.width,4,2,Stroke);
            Box(track.x,y+10,w,4,2,color);
            Box(track.x+w-7,y+5,14,14,7,Night);
            Box(track.x+w-5.5f,y+6.5f,11,11,5.5f,Ink);
            Box(track.x+w-3.5f,y+8.5f,7,7,3.5f,color);
            Text(track.xMax+6,y,36,24,value.ToString(),13,Ink,true);
            return Drag(track,id,out var t)?Mathf.RoundToInt(Mathf.Lerp(min,max,t.x)):value;
        }
        static void Strip(float x,float y,float w,float h,int[] v,int p){
            int offset=Palette.ReadAt(v,p);
            var order=v[offset+10]==0?Palette.Four:Palette.Order;
            float bar=w/order.Length;
            for(int i=0;i<order.Length;i++)Fill(x+bar*i,y,bar+.3f,h,RGB(v[offset+order[i]]));
        }
        void DrawCards(){
            Text(18,60,156,26,part==0?L("整体预设","Global presets"):PartName(part)+L("预设",""),15,Ink,false,true);
            for(int group=0;group<3;group++){
                int y=91+group*122;
                Fill(en?92:54,y+10,en?75:113,1,Stroke);
                Text(18,y,160,20,(en?EnglishGroups:Groups)[group],12,Muted);
                for(int n=0;n<4;n++){
                    int k=Cards[group*4+n],a=14+82*(n%2),b=y+24+46*(n/2);
                    bool selected=part==0?state.Index==k:HasOwn && Value(0)==Palette.Presets[k][0];
                    if(PresetCard(a,b,k,selected)){
                        state.Select(k,part);ResetEditor();Changed();return;
                    }
                }
            }
            if(Button(18,460,153,34,part==0?L("还原预设基色","Reset base"):L("跟随","Use ")+PartName(Palette.Parent(part)),part>0 && !HasOwn,true,13)){
                state.Reset(part);ResetEditor();Changed();
            }
            Text(18,502,153,28,L("拖动标题移动面板","Drag title to move"),12,Muted,true);
        }
        void DrawPicker(){
            const int y=202;
            if(paintedHue!=hue){
                paintedHue=hue;
                svMap.SetPixel(0,0,Color.black);svMap.SetPixel(1,0,Color.black);
                svMap.SetPixel(0,1,Color.white);svMap.SetPixel(1,1,Color.HSVToRGB(hue,1,1));svMap.Apply(false,false);
            }
            var box=new Rect(X,y,189,124);
            var bar=new Rect(X+199,y,16,124);
            if(Event.current.type==EventType.Repaint){
                GUI.DrawTextureWithTexCoords(box,svMap,new Rect(.25f,.25f,.5f,.5f));
                GUI.DrawTexture(bar,hueMap);
            }
            bool edited=false;
            if(Drag(box,1,out var pos)){sat=pos.x;val=1-pos.y;edited=true;}
            if(Drag(bar,2,out pos)){hue=1-pos.y;edited=true;}
            Color32 current=Color.HSVToRGB(hue,sat,val);
            float cx=box.x+sat*box.width,cy=box.y+(1-val)*box.height;
            Box(cx-7,cy-7,14,14,7,Color.black,1.5f);Box(cx-6,cy-6,12,12,6,Color.white,1.8f);
            Box(bar.x-2,y+bar.height*(1-hue)-2,bar.width+4,5,2,Ink,1.6f);
            if(edited)SetColor(Packed(current));
            const int right=X+234;
            Box(right,y,52,30,6,current);
            Box(right+58,y,95,30,6,Panel);
            Text(right+64,y,14,30,"#",14,Muted);
            GUI.SetNextControlName("star-hex");
            string typed=GUI.TextField(new Rect(right+76,y,74,30),hex,7,field);
            if(typed!=hex){
                hex=typed.Trim().TrimStart('#');
                if(hex.Length==6 && int.TryParse(hex,NumberStyles.HexNumber,CultureInfo.InvariantCulture,out int rgb)){
                    SetColor(rgb);Color.RGBToHSV(RGB(rgb),out hue,out sat,out val);
                    current=RGB(rgb);
                }
            }
            if(!EditingPiece && stop==11 && Palette.Move(part)){
                if(Button(right+159,y,142,30,Outlined?L("独立描边","Custom line"):L("自动描边","Auto line"),Outlined)){
                    if(Outlined){state.Write(part,11,0);Changed();ResetEditor();}
                    else SetColor(Packed(current));
                }
            }else if(Button(right+159,y,142,30,L("复制色值","Copy hex"))){GUIUtility.systemCopyBuffer="#"+hex;Notify(L("色值已复制","Color copied"));}
            int r=Slider(3,right,y+38,301,"R",current.r,0,255,new Color32(249,119,135,255));
            int g=Slider(4,right,y+68,301,"G",current.g,0,255,new Color32(102,219,170,255));
            int b=Slider(5,right,y+98,301,"B",current.b,0,255,new Color32(117,174,254,255));
            if(r!=current.r || g!=current.g || b!=current.b){
                int rgb=(r<<16)|(g<<8)|b;
                SetColor(rgb);Color.RGBToHSV(RGB(rgb),out hue,out sat,out val);
            }
        }
        void DrawEditor(){
            DrawCards();
            bool move=Palette.Move(part);
            for(int i=0;i<=Palette.Icons;i++){
                bool on=i==Palette.Moves?move:part==i;
                if(!Choice(X,64,Width,8,i,PartName(i),on))continue;
                if(i==Palette.Moves){
                    pickingMove=!move || !pickingMove;
                    if(!move)part=i;
                }else{part=i;pickingMove=false;}
                ResetEditor();return;
            }
            if(pickingMove){
                Text(X,108,Width,28,L("选择招式分组","Attack groups"),16,Ink,false,true);
                var row=MoveGroups;
                for(int i=0;i<row.Length;i++){
                    int k=row[i], x=X+i%3*182,y=148+i/3*61;
                    if(Button(x,y,174,53,k==Palette.Moves?L("全部招式","All attacks"):PartName(k),k==part)){
                        part=k;pickingMove=false;ResetEditor();return;
                    }
                    Strip(x+9,y+45,156,3,state.Current,k);
                    if(Palette.Independent(state.Current,k))Fill(x+5,y+6,5,5,Accent);
                }
                Footer(L("亮点表示独立配色，点击分组继续编辑。","A dot marks a custom palette. Pick a group to edit."));
                return;
            }
            string scope=part==0?NameAt(state.Index):HasOwn?L("独立配色","Custom"):L("跟随","From ")+PartName(Palette.Parent(part));
            int indent=move?156:0;
            if(move && Button(X,100,146,27,(part==Palette.Moves?L("全部招式","All attacks"):PartName(part))+"  ▾",true,true,13)){
                pickingMove=true;return;
            }
            bool muted=(move && (state.Current[12]&2)==0) || (!move && part>1 && (state.Current[12]&1)==0);
            Text(X+indent,99,Width-indent,28,scope+(muted?L("  ·  同步已关闭","  ·  Sync is off"):
                move?L("  ·  亮度分层","  ·  Tone layers"):L("  ·  点击色块编辑","  ·  Select a color to edit")),13,muted?Warm:Muted);
            var keys=Value(10)==0?Palette.Four:Palette.Order;
            int n=keys.Length+(ShowExtra?1:0);
            float step=(Width+5f)/n;
            for(int i=0;i<n;i++){
                int key=i<keys.Length?keys[i]:11;
                float x=X+i*step;
                bool auto=move && key==11 && !Outlined;
                if(SwatchButton(x,step-5,key,auto)){stop=key;ResetEditor();}
            }
            DrawPicker();
            int mat=Value(5), first=Palette.Primary(mat),second=Palette.Secondary(mat),blend=Palette.Blend(mat);
            for(int row=0;row<2;row++){
                int y=338+35*row;
                Text(X,y,56,30,row==0?L("主材质","Base"):L("副材质","Mix"),13,row==0?Lilac:second<0?Muted:Accent);
                for(int k=0;k<8;k++){
                    if(!Choice(X+60,y,Width-60,8,k,TextureName(k),(row==0?first:second)==k,row==0 || first!=k,row==1))continue;
                    state.Write(part,5,row==0?Palette.Mix(k,second,blend):Palette.Mix(first,second==k?-1:k,blend==0?50:blend));
                    Changed();return;
                }
            }
            if(second>=0){
                int v=Slider(8,X,409,Width-102,L("混合","Mix"),blend,1,99,Accent);
                if(v!=blend){state.Write(part,5,Palette.Mix(first,second,v));Changed();}
                if(Button(Right-94,408,94,25,L("关闭混合","Clear mix"),false,true,13)){state.Write(part,5,first);Changed();}
            }else Text(X+60,407,Width-60,26,L("选择副材质即可混合，再点一次关闭。","Pick a second material to mix. Click it again to clear."),13,Muted);
            Text(X,441,63,30,L("渐变","Mode"),13,Muted);
            for(int k=0;k<4;k++)if(Choice(X+60,441,Width-60,4,k,ModeName(k),Value(10)==k)){
                state.Write(part,10,k);ResetEditor();Changed();
            }
            int speed=Slider(6,X,477,264,L("速度","Rate"),Value(6),20,200,Accent);
            int shine=Slider(7,X+280,477,264,L("亮纹","Glow"),Value(7),0,100,Accent);
            if(speed!=Value(6) || shine!=Value(7)){
                state.Write(part,6,speed);state.Write(part,7,shine);Changed();
            }
            bool linked=state.Linked(Equipped())!=null;
            Footer(linked?L("正在预览当前编辑，收起时恢复纹章绑定。","Editing preview. Crest binding resumes when closed."):
                part==Palette.Icons?L("图标默认跟随丝轴，保留冷却与禁用状态。","Icons follow the spool by default. Cooldowns stay visible."):
                L("修改即时生效，收起时自动保存。","Live preview. Close to save your changes."));
        }
        void Footer(string note){
            int start=tab==0?X:20;
            Fill(start,509,Right-start,1,Stroke);
            string error=FlowRenderer.Failed?L("着色器载入失败，已恢复原色","Shader unavailable. Original colors restored."):Warning();
            bool edit=!studioOpen && (tab==0 || tab==1 || tab==4);
            if(edit){
                for(int i=0;i<2;i++)if(Button(605+63*i,512,60,27,i==0?L("撤销","Undo"):L("重做","Redo"),false,i==0?history.CanUndo:history.CanRedo,13)){
                    history.Step(state,i==0);ResetEditor();dirty=true;Apply();
                }
            }
            Text(start,513,(edit?599:Right)-start,26,error??(Time.unscaledTime<noticeUntil?notice:null)??note,13,error==null?Muted:Warm);
        }
        void SwitchTab(int next){
            CloseStudio(false);finishRow=-1;
            fxCue=0;phasePreview=false;isSkin=false;editName=null;
            if(next!=4)AstralArt.ClosePreview();
            tab=next;pickingMove=false;pending=null;notice=null;crestKey=null;ResetEditor();Apply();
        }
        void DrawWindow(){
            Box(0,0,W,H,13,Night);
            Box(0,0,W,H,13,Edge,1.3f);
            Brand();
            int[] navOrder={0,4,1,3,2};
            for(int i=0;i<navOrder.Length;i++){
                if(Navigation(i,navOrder[i])){SwitchTab(navOrder[i]);return;}
            }
            if(Button(476,12,61,32,state.Language==0?L("自动","Auto"):state.Language==1?"中文":"EN",false,true,13)){
                state.Language=(state.Language+1)%3;RefreshLanguage();dirty=true;confirm=-1;notice=null;
            }
            if(!studioOpen && Toggle(541,11,state.Enabled,L("调色","Dye"))){
                state.Enabled=!state.Enabled;Changed();
            }
            if(Button(636,12,92,32,shortcut.Value+L("  收起","  Close"),false,true,13)){Show(false);return;}
            Fill(18,54,W-36,1,Stroke);
            if(studioOpen)DrawStudio();
            else if(tab==0){Fill(179,65,1,462,Stroke);DrawEditor();}
            else if(tab==4)DrawFxTab();
            else if(tab==1)DrawOptions();
            else if(tab==3)DrawCrests();
            else DrawSlots();
            if(Drag(new Rect(0,0,119,54),10,out _)){
                corner+=Event.current.mousePosition-grab;moved=true;
            }
        }
        void OnGUI(){
            if(!visible)return;
            var matrix=GUI.matrix;
            var oldDepth=GUI.depth;
            var oldColor=GUI.color;
            try{
                MakeEditor();
                GUI.depth=-9000;GUI.color=Color.white;
                // Keep the actor visible beside the editor on wide displays.
                float scale=Mathf.Min(1.5f,Mathf.Min(Screen.width*.444f/W,Screen.height/760f));
                scale=Mathf.Min(Mathf.Max(scale,.92f),Mathf.Min((Screen.width-12f)/W,(Screen.height-12f)/H));
                if(scale<=0)return;
                float width=Screen.width/scale,height=Screen.height/scale;
                if(!moved)corner=dockLeft
                    ?new Vector2(14,Mathf.Min(height-H-8,Mathf.Max((height-H)/2,height*.22f)))
                    :new Vector2(Mathf.Max(6,width-W-14),(height-H)/2);
                corner.x=Mathf.Clamp(corner.x,0,width-W);corner.y=Mathf.Clamp(corner.y,0,height-H);
                GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
                GUI.BeginGroup(new Rect(corner.x,corner.y,W,H));
                try{DrawWindow();}
                finally{GUI.EndGroup();}
                if(Event.current.rawType==EventType.MouseUp){
                    if(pendingDrag){history.Record(state);pendingDrag=false;}
                    drag=0;
                }
            }catch(ExitGUIException){throw;}
            catch(Exception ex){Logger.LogError(ex);Show(false);}
            finally{GUI.matrix=matrix;GUI.depth=oldDepth;GUI.color=oldColor;}
        }
    }
}
