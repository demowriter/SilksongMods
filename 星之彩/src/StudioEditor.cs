using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace StarColor
{
    public sealed partial class Plugin
    {
        static readonly string[] Rehearse={"循环","待机","疾跑","跳跃","冲刺","普攻","蓄力","重击","受伤","弹反","缚丝","觉醒"};
        static readonly string[] RehearseEn={"Cycle","Idle","Run","Jump","Dash","Strike","Charge","Heavy","Hurt","Parry","Bind","Phases"};
        static readonly string[] Isolate={"整套","左翼","右翼","冠环","神眼","阵纹","行动","神迹","使魔"};
        static readonly string[] IsolateEn={"All","Left","Right","Crown","Eye","Sigils","Actions","Omens","Pet"};
        readonly Dictionary<Look,RenderTexture> thumbnails=new Dictionary<Look,RenderTexture>();
        readonly Queue<Look> recency=new Queue<Look>();
        Look originalLook,studioLook,compareLook,thumbnail,thumbnailDraft;
        bool originalNatural,studioOpen,slow,day,exporting,comparing,compareNatural,importTrial;
        int actionId,focusGroup;
        RenderTexture studioImage;
        readonly HashSet<Look> unavailable=new HashSet<Look>();
        static int request;
        internal static void StudioFailed(int token){
            if(token!=request || !Trying)return;
            var p=openEditor;
            if(p.thumbnail!=null){p.unavailable.Add(p.thumbnail);p.thumbnail=p.thumbnailDraft=null;}
            else {p.exporting=false;p.Notify(p.L("试装失败，请重新进入试装。","Preview unavailable. Reopen the fitting room."));}
        }
        internal static bool Trying=>openEditor && (openEditor.studioOpen || openEditor.thumbnail!=null);
        internal static int TrialToken=>request;
        internal static Look Trial=>openEditor.thumbnailDraft??(openEditor.comparing?openEditor.compareLook:openEditor.studioLook);
        internal static int StudioCommand(int token){
            var p=openEditor;
            if(!Trying || token!=request)return -1;
            if(p.thumbnail!=null)return 512|1;
            return p.actionId|(p.focusGroup<<4)|(p.slow?256:0)|(p.exporting?1024:0)|(p.comparing && p.compareNatural?2048:0);
        }
        internal static void ReleaseFrame(RenderTexture frame){if(openEditor && openEditor.studioImage==frame)openEditor.studioImage=null;}
        internal static void StudioFrame(RenderTexture target,int token,Texture2D save,bool thumb){
            if(token!=request || !Trying)return;
            var p=openEditor;
            if(thumb){
                var key=p.thumbnail;
                if(key==null)return;
                // Hold at most three pages. Copies stay entirely on the GPU.
                if(p.recency.Count>=12){
                    var old=p.recency.Dequeue();var stale=p.thumbnails[old];p.thumbnails.Remove(old);
                    stale.Release();Destroy(stale);
                }
                var copy=new RenderTexture(target.descriptor){hideFlags=HideFlags.HideAndDontSave};
                Graphics.Blit(target,copy);p.thumbnails.Add(key,copy);p.recency.Enqueue(key);p.thumbnail=p.thumbnailDraft=null;
                return;
            }
            p.studioImage=target;
            if(!save)return;
            p.exporting=false;
            try{
                Directory.CreateDirectory(p.ShareFolder);
                string file="StarColor-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".png";
                File.WriteAllBytes(Path.Combine(p.ShareFolder,file),save.EncodeToPNG());
                p.Notify(p.L("已保存至 ","Saved in ")+"BepInEx/config/StarColor/"+file);
            }catch(Exception ex){p.Logger.LogWarning(ex.Message);p.Notify(p.L("保存透明图失败，请检查目录。","Could not save PNG. Check your config folder."));}
        }
        bool DrawThumbnail(Look item,Rect area){
            if(thumbnails.TryGetValue(item,out var texture)){
                GUI.DrawTexture(area,texture,ScaleMode.ScaleToFit,true);return true;
            }
            if(thumbnail==null && openEditor && Event.current.type==EventType.Repaint && item.Effects!=null && !unavailable.Contains(item)){
                thumbnail=item;thumbnailDraft=item.Copy();request++;
            }
            return false;
        }
        void CloseStudio(bool release){
            request++;studioOpen=exporting=comparing=importTrial=false;
            studioImage=null;thumbnail=thumbnailDraft=studioLook=compareLook=null;
            if(!release)return;
            foreach(var t in thumbnails.Values){t.Release();Destroy(t);}
            thumbnails.Clear();recency.Clear();unavailable.Clear();originalLook=null;
        }
        void OpenStudio(Look look,bool incoming){
            CloseStudio(false);
            studioLook=new Look(look.Colors,look.Effects??state.Fx);
            compareLook=tab==2 || originalLook==null?new Look(state.Current,state.Enabled?state.Fx:new FxConfig()):originalLook;
            compareNatural=tab==2?!state.Enabled:originalNatural;
            studioOpen=true;importTrial=incoming;focusGroup=0;
            Apply();
        }
        void DrawStudio(){
            for(int i=0;i<12;i++)if(Choice(18,66,710,12,i,(en?RehearseEn:Rehearse)[i],actionId==i,true,true)){
                if(actionId!=i){actionId=i;request++;}
            }
            Box(18,104,710,305,9,day?new Color32(202,218,233,255):new Color32(6,10,23,255));
            if(studioImage)GUI.DrawTexture(new Rect(18,104,710,305),studioImage,ScaleMode.ScaleToFit,true);
            else Text(18,224,710,45,L("正在读取当前角色…","Loading current character…"),14,day?Night:Muted,true);
            for(int i=0;i<9;i++)if(Choice(18,418,710,9,i,(en?IsolateEn:Isolate)[i],focusGroup==i)){
                focusGroup=i;request++;
            }
            if(Button(18,458,95,37,L("慢放","Slow"),slow))slow=!slow;
            if(Button(121,458,109,37,day?L("深色背景","Dark"):L("浅色背景","Light"),day))day=!day;
            var r=new Rect(238,458,140,37);
            Button(r.x,r.y,r.width,r.height,L("按住对比","Hold to A/B"),comparing);
            var ev=Event.current;
            bool held=comparing;
            if(ev.rawType==EventType.MouseDown && ev.button==0 && Hover(r))held=true;
            if(ev.rawType==EventType.MouseUp || ev.rawType==EventType.MouseLeaveWindow)held=false;
            if(held!=comparing){comparing=held;request++;}
            if(Button(386,458,172,37,L("导出透明图","Export PNG"),false,!exporting && studioImage))exporting=true;
            if(Button(566,458,162,37,importTrial?L("返回导入确认","Review import"):L("返回","Back"))){CloseStudio(false);Apply();return;}
            Footer(L("试装不会影响角色动作或造成伤害。透明图为 1440 × 960。","Preview has no gameplay effects. PNG size is 1440 × 960."));
        }
    }
}
