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
            Text(20,64,454,35,L("装备时自动切换","Switch on equip"),18,Ink,false,true);
            if(Button(470,67,256,30,L("当前  ·  ","Equipped  ·  ")+CrestName(equipped),crestKey==equipped,equipped!=null)){
                crestKey=equipped;confirm=-1;
            }
            int n=KnownCrests.Length-(CrestHooks.Ready?0:1);
            for(int i=0;i<n;i++){
                string key=KnownCrests[i];int x=20+i%5*143,y=111+43*(i/5);
                if(Button(x,y,135,38,CrestName(key),key==crestKey)){crestKey=key;confirm=-1;}
                var swatch=state.Linked(key);
                if(swatch!=null && swatch[0]!=Palette.Original)Strip(x+7,y+31,121,3,swatch,0);
                else if(swatch!=null)Fill(x+7,y+31,121,2,Muted);
            }
            int[] linked=state.Linked(crestKey);
            bool original=linked!=null && linked[0]==Palette.Original;
            string assignment=linked==null?L("跟随总体","Global"):original?L("保留原色","Original"):NameAt(Palette.CardFor(linked[0]));
            Text(20,253,522,39,CrestName(crestKey)+"  /  "+assignment,17,Ink,false,true);
            if(linked!=null && !original)Strip(536,268,189,8,linked,0);
            if(Button(20,302,167,36,L("跟随总体","Follow global"),linked==null))SetLink(null);
            if(Button(197,302,167,36,L("保留原色","Use original"),original))SetLink(Palette.Off);
            if(Button(374,302,167,36,confirm==7?L("确认替换","Confirm replace"):L("绑定当前编辑","Pin current"))){
                if(linked!=null && !original && confirm!=7)confirm=7;
                else SetLink(state.Current);
            }
            if(Button(551,302,175,36,L("载入到编辑","Load in editor"),false,linked!=null && !original)){
                state.Load(linked);part=0;SwitchTab(0);Changed();return;
            }
            Text(20,351,700,28,L("或从我的方案绑定快照","Or copy a saved profile"),14,Muted);
            for(int i=0;i<4;i++){
                int x=20+177*i;var v=state.Slots[i];
                if(Button(x,389,167,49,confirm==i?L("确认替换","Confirm replace"):L("方案 ","Slot ")+(i+1),false,v!=null)){
                    if(linked!=null && !original && confirm!=i)confirm=i;
                    else SetLink(v);
                }
                if(v!=null)Strip(x+10,427,147,4,v,0);
            }
            Text(20,452,702,36,L("绑定保留独立快照。修改后重新绑定才会更新，卸下纹章自动恢复。","Bindings keep a snapshot. Pin again after editing. Unequipping restores your colors."),14,Muted);
            Footer(CrestHooks.Ready?L("深渊三形态共用一份绑定，眼色在总体或角色中设置。","Abyss forms share a binding. Set eye color under Global or Hero."):
                L("第三方纹章可在装备后点击右上角绑定。","Equip a custom crest and click its name above to bind it."));
        }
        void SetLink(int[] colors){
            try{
                state.Link(crestKey,colors);
                if(colors!=null && colors[0]!=Palette.Original)state.Enabled=true;
                Changed();Flush();confirm=-1;Notify(L("纹章设置已更新","Crest updated"));
            }catch(Exception ex){Logger.LogWarning(ex.Message);Notify(L("无法保存绑定","Cannot save binding"));}
        }
        string ShareFolder=>Path.Combine(Paths.ConfigPath,"StarColor");
        void Export(bool file){
            try{
                string payload=Palette.Share(state.Current);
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
                    if(new FileInfo(target).Length>6200)throw new InvalidDataException();
                    code=File.ReadAllText(target);
                }else code=GUIUtility.systemCopyBuffer;
                pending=Palette.Import(code);
                if(pending==null)throw new InvalidDataException();
                notice=null;
            }catch(Exception){Notify(L("不是有效的星之彩分享码，原方案未改动。","Invalid StarColor data. Your palette is unchanged."));}
        }
        void DrawSlots(){
            Text(20,65,705,32,L("整套方案","Saved profiles"),18,Ink,false,true);
            Text(20,99,705,25,L("保存和导出使用编辑页的当前配色，载入不会改动纹章绑定。","Save and export the editor palette. Loading preserves crest bindings."),14,Muted);
            for(int i=0;i<4;i++){
                var v=state.Slots[i];
                int y=132+i*65;
                Box(20,y,706,57,9,Slate);
                Text(34,y,82,57,L("方案  ","Slot  ")+(i+1),16,Ink,false,true);
                if(v==null)Text(129,y,159,57,L("空位","Empty"),14,Muted);
                else{
                    Text(129,y+4,307,26,NameAt(Palette.CardFor(v[0]))+"   /   "+TextureName(Palette.Primary(v[5]))+"   /   "+ModeName(v[10]),14,Ink);
                    Strip(129,y+35,288,9,v,0);
                }
                if(Button(452,y+12,102,33,L("载入","Load"),false,v!=null)){
                    state.LoadSlot(i);part=0;SwitchTab(0);Changed();return;
                }
                if(Button(565,y+12,148,33,v==null?L("保存","Save"):confirm==i?L("确认覆盖","Confirm replace"):L("覆盖","Replace"),confirm==i)){
                    if(v==null || confirm==i){state.SaveSlot(i);confirm=-1;Changed();Flush();}
                    else confirm=i;
                }
            }
            if(pending!=null){
                Text(20,406,416,27,L("替换编辑内容  /  ","Replace editor palette  /  ")+NameAt(Palette.CardFor(pending[0])),15,Warm);
                Strip(20,445,382,10,pending,0);
                if(Button(427,411,150,44,L("确认导入","Import"),true)){
                    state.Load(pending);part=0;SwitchTab(0);Changed();Flush();return;
                }
                if(Button(588,411,138,44,L("取消","Cancel")))pending=null;
            }else{
                if(Button(20,408,168,39,L("复制分享码","Copy code")))Export(false);
                if(Button(199,408,168,39,L("导入分享码","Paste code")))Import(false);
                if(Button(378,408,168,39,L("导出文件","Export file")))Export(true);
                if(Button(557,408,169,39,L("导入文件","Import file")))Import(true);
                Text(20,456,705,31,L("文件导入位置  ","File import  ")+"BepInEx/config/StarColor/Import.starcolor",13,Muted);
            }
            Footer(L("分享只包含当前配色与开关，不含存档、热键和纹章绑定。","Shares contain colors and options only. Saves, keys and crest bindings stay local."));
        }
    }
}
