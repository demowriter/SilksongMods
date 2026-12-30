using System;
using System.IO;
using System.Text;
using BepInEx;
using UnityEngine;

namespace StarColor
{
    public sealed partial class Plugin
    {
        string crestKey,notice;
        int[] pending;
        FxConfig pendingFx;
        int selectedSlot,slotPage,linkPage,skinChoice;
        string editName;
        bool isSkin,starsOnly;
        readonly System.Collections.Generic.List<int> stars=new System.Collections.Generic.List<int>();
        void ShowFavorites(bool on){
            stars.Clear();
            if(on)for(int i=0;i<state.Slots.Count;i++)if(state.Slots[i]?.Favorite==true)stars.Add(i);
            starsOnly=stars.Count>0;
            if(on && !starsOnly)Notify(L("暂无收藏方案","No favorite looks yet"));
            SelectSlot(starsOnly?stars[0]:0);
        }
        string SlotTitle(int i){
            var item=state.Slots[i];
            if(item==null)return L("空位","Empty");
            return (item.Favorite?"★ ":"")+(string.IsNullOrEmpty(item.Name)?L("方案 ","Look ")+(i+1):item.Name);
        }
        void SelectSlot(int i){
            selectedSlot=i;slotPage=(starsOnly?stars.IndexOf(i):i)/4;editName=state.Slots[i]?.Name??"";confirm=-1;
            GUI.FocusControl(null);
        }
        void SaveLibrary(){dirty=true;Flush();confirm=-1;}
        string LookName(FxConfig fx)=>fx==null?L("仅配色","Colors only"):!fx.HasArt?L("无装扮","No outfit"):(en?ComboTitlesEn:ComboTitlesZh)[(int)fx.Form];
        float noticeUntil;
        void Notify(string message){notice=message;noticeUntil=Time.unscaledTime+4;}
        string Equipped(){
            if(!PlayerData.HasInstance)return null;
            string id=PlayerData.instance.CurrentCrestID;
            return Palette.IsAbyss(id) && !CrestHooks.Ready?null:Palette.CrestKey(id);
        }
        void Option(int x,int y,int bit,string name,string hint){
            bool on=(state.Current[12]&bit)!=0;
            Box(x,y,346,70,9,Slate);
            Text(x+13,y+4,236,30,name,15,Ink,false,true);
            Text(x+13,y+34,323,28,hint,13,Muted);
            if(Toggle(x+288,y+4,on)){
                state.Current[12]^=bit;Changed();
            }
        }
        void DrawOptions(){
            Text(20,67,700,34,NameAt(state.Index)+L("  /  同步与状态效果","  /  Sync and reactions"),18,Ink,false,true);
            Option(20,111,1,L("同步血条","Recolor HUD"),L("血条、纹章、缚丝球、丝轴与图标","Health, crest, Bind orb, spool and icons"));
            Option(380,111,2,L("同步招式","Recolor attacks"),L("按招式分组控制可见特效","Includes individual attack palettes"));
            Option(20,192,Palette.Critical,L("残血流焰","Critical flames"),L("进入游戏判定的濒危状态时燃起红焰","Red flames at critical health"));
            Option(380,192,Palette.FullSilk,L("满丝星光","Full Silk sparkle"),L("灵丝蓄满时强化材质高光","Brighter glints while Silk is full"));
            Option(20,273,Palette.Pulse,L("受击脉冲","Hit pulse"),L("受伤时叠加短暂的材质亮纹","Brief glow after taking damage"));
            Option(380,273,Palette.Cloak,L("仅斗篷","Cloak only"),L("角色只染选定色相，保留面具与暗部","Filter by the original cloak color"));
            int flags=state.Current[12], h=Palette.Hue(flags);
            Text(20,361,706,31,L("斗篷原始色相","Original cloak hue"),16,Ink,false,true);
            var hueStrip=new Rect(23,402,630,20);
            if(Event.current.type==EventType.Repaint)GUI.DrawTexture(hueStrip,spectrum);
            float point=hueStrip.x+h/359f*hueStrip.width;
            Box(point-5,398,10,28,4,Night,2);
            Box(point-4,399,8,26,4,Ink,2);
            Text(662,393,63,38,h+"°",16,Ink,true,true);
            int next=Drag(hueStrip,9,out var pos)?Mathf.RoundToInt(pos.x*359):h;
            if(next!=h){
                state.Current[12]=(flags&~Palette.ClothHueMask)|(next<<8)|Palette.Cloak;Changed();
            }
            Text(21,439,702,38,L("原版选红色（0°）。换肤后按布料原色调整，其他相近颜色也可能被选中。","Default red is 0°. Match the original fabric. Similar colors can also be affected."),14,Muted);
            Footer(state.Linked(Equipped())==null?L("开关随当前预设和方案保存。关闭同步仍保留细调。","Options are saved with the palette. Disabling sync keeps your edits."):
                L("正在预览编辑方案。若要更新当前纹章，请到「纹章绑定」重新绑定。","Previewing editor settings. Pin the palette again to update your crest."));
        }
        void DrawCrests(){
            string equipped=Equipped();
            if(!Palette.ValidKey(equipped))equipped=null;
            if(crestKey==null)crestKey=equipped??"Hunter";
            SkinLinks.Refresh(HeroController.UnsafeInstance);
            int skins=SkinLinks.Count;
            if(skins==0 && isSkin){isSkin=false;crestKey=equipped??"Hunter";}
            if(Button(20,67,114,30,L("纹章","Crest"),!isSkin)){
                isSkin=false;crestKey=equipped??"Hunter";confirm=-1;
            }
            if(Button(142,67,315,30,skins==0?L("尚未识别皮肤","No skin detected"):L("皮肤  ·  ","Skin  ·  ")+SkinLinks.At(skinChoice).Substring(SkinLinks.Prefix.Length)+(skins>1?"  ▸":""),isSkin,skins>0)){
                if(isSkin)skinChoice=(skinChoice+1)%skins;
                isSkin=true;confirm=-1;
            }
            if(isSkin)crestKey=SkinLinks.At(skinChoice);
            if(Button(470,67,256,30,L("当前  ·  ","Equipped  ·  ")+CrestName(equipped),crestKey==equipped,equipped!=null)){
                isSkin=false;crestKey=equipped;confirm=-1;
            }
            int n=KnownCrests.Length-(CrestHooks.Ready?0:1);
            for(int i=0;i<n;i++){
                string key=KnownCrests[i];int x=20+i%5*143,y=111+43*(i/5);
                if(Button(x,y,135,38,CrestName(key),key==crestKey)){isSkin=false;crestKey=key;confirm=-1;}
                var swatch=state.Linked(key);
                if(swatch!=null && swatch[0]!=Palette.Original)Strip(x+7,y+31,121,3,swatch,0);
                else if(swatch!=null)Fill(x+7,y+31,121,2,Muted);
            }
            int[] linked=state.Linked(crestKey);
            bool original=linked!=null && linked[0]==Palette.Original;
            string assignment=linked==null?L("跟随总体","Global"):original?L("保留原色","Original"):NameAt(Palette.CardFor(linked[0]));
            Text(20,253,512,39,(isSkin?crestKey.Substring(SkinLinks.Prefix.Length):CrestName(crestKey))+"  /  "+assignment+(linked!=null && !original?"  ·  "+LookName(state.LinkedEffects(crestKey)):""),17,Ink,false,true);
            if(linked!=null && !original)Strip(536,268,189,8,linked,0);
            if(Button(20,302,167,36,L("跟随总体","Follow global"),linked==null))SetLink(null);
            if(Button(197,302,167,36,L("保留原色","Use original"),original))SetLink(Palette.Off);
            if(Button(374,302,167,36,confirm==7?L("确认替换","Confirm replace"):L("绑定当前编辑","Pin current"))){
                if(linked!=null && !original && confirm!=7)confirm=7;
                else SetLink(state.Current,state.Fx);
            }
            if(Button(551,302,175,36,L("载入到编辑","Load in editor"),false,linked!=null && !original)){
                state.LoadLook(linked,state.LinkedEffects(crestKey));part=0;SwitchTab(0);Changed();return;
            }
            Text(20,351,424,28,L("从我的方案绑定整套快照","Pin a saved look"),14,Muted);
            int pages=(state.Slots.Count+3)/4;
            linkPage=Mathf.Clamp(linkPage,0,pages-1);
            if(Button(536,349,54,30,"‹",false,linkPage>0)){linkPage--;confirm=-1;}
            Text(591,349,80,30,(linkPage+1)+" / "+pages,13,Ink,true);
            if(Button(672,349,54,30,"›",false,linkPage+1<pages)){linkPage++;confirm=-1;}
            for(int row=0;row<4;row++){
                int i=linkPage*4+row;if(i>=state.Slots.Count)break;
                int x=20+177*row;var v=state.Slots[i];
                if(Button(x,389,167,49,confirm==100+i?L("确认替换","Confirm replace"):SlotTitle(i),false,v!=null)){
                    if(linked!=null && !original && confirm!=100+i)confirm=100+i;
                    else SetLink(v.Colors,v.Effects);
                }
                if(v!=null)Strip(x+10,427,147,4,v.Colors,0);
            }
            Text(20,452,702,36,L("绑定保存独立快照，修改方案后需重新绑定。优先级为纹章、皮肤、总体。","Bindings keep a snapshot. Priority is crest, skin, then global."),14,Muted);
            Footer(L("点击皮肤名轮换当前启用的资源包。卸下后自动恢复。","Click the skin name to cycle active packs. Removing a pack restores the fallback."));
        }
        void SetLink(int[] colors,FxConfig fx=null){
            try{
                state.Link(crestKey,colors,fx);
                if(colors!=null && colors[0]!=Palette.Original)state.Enabled=true;
                Changed();Flush();confirm=-1;Notify(L("自动切换设置已更新","Binding updated"));
            }catch(Exception ex){Logger.LogWarning(ex.Message);Notify(L("无法保存绑定","Cannot save binding"));}
        }
        string ShareFolder=>Path.Combine(Paths.ConfigPath,"StarColor");
        void Export(bool file){
            try{
                string payload=Palette.ShareLook(state.Current,state.Fx);
                if(file){
                    Directory.CreateDirectory(ShareFolder);
                    var name="StarColor-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".starcolor";
                    using(var fs=new FileStream(Path.Combine(ShareFolder,name),FileMode.CreateNew,FileAccess.Write))
                    using(var writer=new StreamWriter(fs,new UTF8Encoding(false)))writer.WriteLine(payload);
                    Notify(L("已导出到 ","Exported to ")+"BepInEx/config/StarColor/"+name);
                }else{
                    GUIUtility.systemCopyBuffer=payload;Notify(L("当前方案的分享码已复制","Share code copied"));
                }
            }catch(Exception e){Logger.LogWarning(e.Message);Notify(L("导出失败，请检查权限","Export failed. Check permissions."));}
        }
        void Import(bool file){
            pending=null;confirm=-1;
            try{
                string code;
                if(file){
                    string target=Path.Combine(ShareFolder,"Import.starcolor");
                    if(!File.Exists(target)){Directory.CreateDirectory(ShareFolder);Notify(L("请先放入 ","Place the file at ")+"BepInEx/config/StarColor/Import.starcolor");return;}
                    if(new FileInfo(target).Length>Palette.CodeLimit+8)throw new InvalidDataException();
                    code=File.ReadAllText(target);
                }else code=GUIUtility.systemCopyBuffer;
                if(!Palette.ImportLook(code,out pending,out pendingFx))throw new InvalidDataException();
                notice=null;
            }catch(Exception){Notify(L("不是有效的星之彩分享码，原方案未改动。","Invalid StarColor data. Your palette is unchanged."));}
        }
        void DrawSlots(){
            if(editName==null || selectedSlot>=state.Slots.Count)ShowFavorites(starsOnly);
            int count=starsOnly?stars.Count:state.Slots.Count;
            int pages=(count+3)/4;
            int Visible(int n)=>starsOnly?stars[n]:n;
            Text(20,63,108,31,L("我的方案","Saved looks"),16,Ink,false,true);
            if(Button(129,64,91,30,starsOnly?L("★ 收藏","★ Favorites"):L("全部","All"),starsOnly,true,13)){
                ShowFavorites(!starsOnly);return;
            }
            if(Button(230,64,45,30,"‹",false,slotPage>0))SelectSlot(Visible((slotPage-1)*4));
            Text(276,64,69,30,(slotPage+1)+" / "+pages,13,Ink,true);
            if(Button(346,64,45,30,"›",false,slotPage+1<pages))SelectSlot(Visible((slotPage+1)*4));
            if(Button(404,64,322,30,L("＋  将当前编辑另存为新方案","＋  Save editor as new profile"))){
                starsOnly=false;SelectSlot(state.AddSlot(new Look(state.Current,state.Fx)));SaveLibrary();return;
            }
            for(int row=0;row<4;row++){
                int index=slotPage*4+row;if(index>=count)break;
                int i=Visible(index);
                var v=state.Slots[i];int y=105+row*72;
                var rect=new Rect(20,y,371,65);
                Box(20,y,371,65,8,selectedSlot==i?Focused:Hover(rect)?Panel:Slate);
                if(Click(rect)){SelectSlot(i);return;}
                int x=33;
                if(v?.Effects!=null && v.Effects.HasArt){
                    if(!DrawThumbnail(v,new Rect(24,y+4,77,57)))ArtButton(new Rect(26,y+4,66,57),"",(int)v.Effects.Form,false,false);
                    x=107;
                }
                Text(x,y+4,375-x,25,(i+1).ToString("00")+"    "+SlotTitle(i),14,v!=null?Ink:Muted,false,true);
                if(v==null)continue;
                Text(x,y+27,375-x,22,NameAt(Palette.CardFor(v.Colors[0]))+"   ·   "+LookName(v.Effects),13,Muted);
                Strip(x,y+51,375-x,6,v.Colors,0);
            }
            var item=state.Slots[selectedSlot];bool has=item!=null;
            Box(404,105,322,281,9,Slate);
            Box(416,117,211,34,6,Night);
            editName=GUI.TextField(new Rect(418,117,207,34),editName,28,field).Replace("\t","").Replace("\r","").Replace("\n","").Replace("\0","");
            if(Button(635,117,79,34,L("改名","Rename"),false,has,13)){
                item.Name=editName.Trim();SaveLibrary();
            }
            if(Button(416,162,145,36,L("载入编辑","Load"),false,has)){
                state.LoadSlot(selectedSlot);part=0;SwitchTab(0);Changed();return;
            }
            if(Button(569,162,145,36,!has?L("保存","Save"):confirm==1?L("确认覆盖","Confirm replace"):L("覆盖","Replace"),confirm==1)){
                if(has && confirm!=1)confirm=1;
                else{state.SaveSlot(selectedSlot);state.Slots[selectedSlot].Name=editName.Trim();SaveLibrary();return;}
            }
            if(Button(416,208,145,36,L("复制方案","Duplicate"),false,has)){
                var copy=item.Copy();copy.Name=(string.IsNullOrEmpty(item.Name)?SlotTitle(selectedSlot):item.Name)+L(" 副本"," copy");
                if(copy.Name.Length>28)copy.Name=copy.Name.Substring(0,28);
                starsOnly=false;SelectSlot(state.AddSlot(copy));SaveLibrary();return;
            }
            if(Button(569,208,145,36,has && item.Favorite?L("取消收藏","Unfavorite"):L("收藏","Favorite"),has && item.Favorite,has)){
                item.Favorite=!item.Favorite;SaveLibrary();if(starsOnly)ShowFavorites(true);return;
            }
            for(int j=0;j<2;j++){
                int next=selectedSlot+(j==0?-1:1);
                if(Button(416+j*153,254,145,36,j==0?L("上移","Move up"):L("下移","Move down"),false,has && !starsOnly && next>=0 && next<state.Slots.Count && state.Slots[next]!=null)){
                    state.MoveSlot(selectedSlot,next);SelectSlot(next);SaveLibrary();return;
                }
            }
            if(Button(416,300,298,34,confirm==2?L("再次点击删除","Click again to delete"):L("删除方案","Delete"),confirm==2,has)){
                if(confirm!=2)confirm=2;
                else{state.DeleteSlot(selectedSlot);if(starsOnly)ShowFavorites(true);else SelectSlot(Math.Min(selectedSlot,state.Slots.Count-1));SaveLibrary();return;}
            }
            if(Button(416,342,298,33,L("试装此方案","Try saved look"),false,has,13)){
                OpenStudio(item,false);return;
            }
            if(pending!=null){
                Text(20,405,287,30,NameAt(Palette.CardFor(pending[0]))+"   ·   "+LookName(pendingFx),15,Warm);
                Strip(20,441,286,10,pending,0);
                if(Button(313,409,96,44,L("试装","Try"))){OpenStudio(new Look(pending,pendingFx??state.Fx),true);return;}
                if(Button(418,409,148,44,L("确认导入","Import"),true)){
                    state.LoadLook(pending,pendingFx);part=0;SwitchTab(0);Changed();Flush();return;
                }
                if(Button(577,409,149,44,L("取消","Cancel")))pending=null;
            }else{
                if(Button(20,403,168,39,L("复制分享码","Copy code")))Export(false);
                if(Button(199,403,168,39,L("导入分享码","Paste code")))Import(false);
                if(Button(378,403,168,39,L("导出文件","Export file")))Export(true);
                if(Button(557,403,169,39,L("导入文件","Import file")))Import(true);
                Text(20,454,705,31,L("文件导入位置  ","Import from  ")+"BepInEx/config/StarColor/Import.starcolor",13,Muted);
            }
            Footer(L("导出当前编辑的配色、装扮、觉醒和神迹。旧分享码只更新配色。","Exports editor colors, outfit, phases and omens. Older codes replace colors only."));
        }
    }
}
