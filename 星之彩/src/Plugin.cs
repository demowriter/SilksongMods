using System;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using GlobalEnums;
using UnityEngine;
using UnityEngine.Rendering;

[assembly:System.Reflection.AssemblyVersion("1.5.0.0")]

namespace StarColor
{
    [BepInPlugin(Id,"星之彩","1.5.0")]
    public sealed partial class Plugin : BaseUnityPlugin
    {
        public const string Id="local.silksong.starcolor";
        ConfigEntry<KeyboardShortcut> shortcut;
        HarmonyLib.Harmony inputHooks;
        static Plugin openEditor;
        static bool multiplayer;
        internal static bool BlockCompanion=>openEditor || multiplayer;
        // InputHandler re-locks gameplay input every frame, including with a controller connected.
        private static void HoldCursor(ref bool __0){
            if(openEditor && openEditor.visible && Application.isFocused)__0=true;
        }
        // CanNailArt consumes the native charge timer. Observe its return value
        // only; calling it from the renderer would interfere with the attack.
        private static void OnNailArt(HeroController __instance, bool __result){
            if(__result)AuraEffects.NailArt(__instance);
        }
        Palette state;
        string path;
        bool visible, dirty, oldCursor;
        CursorLockMode oldLock;
        HeroController blocked;
        InControl.HollowKnightInputModule mouse;
        bool oldMouse;
        string warning;
        internal static bool Supported=>SystemInfo.graphicsDeviceType==GraphicsDeviceType.Direct3D11;
        void Awake(){
            try{
                inputHooks=new HarmonyLib.Harmony(Id);
                // On some Mono installs GetName cannot decode the Unity assembly path.
                // Check first so Harmony cannot leave a half-registered cursor patch.
                typeof(Cursor).Assembly.GetName();
                inputHooks.Patch(HarmonyLib.AccessTools.Method(typeof(InputHandler),"SetCursorEnabled",new[]{typeof(bool)}),
                    prefix:new HarmonyLib.HarmonyMethod(typeof(Plugin),nameof(HoldCursor)));
            }catch(Exception ex){Logger.LogWarning("Using LateUpdate cursor fallback. "+ex.Message);}
            try{
                inputHooks.Patch(HarmonyLib.AccessTools.Method(typeof(HeroController),"CanNailArt",Type.EmptyTypes),
                    postfix:new HarmonyLib.HarmonyMethod(typeof(Plugin),nameof(OnNailArt)));
            }catch(Exception ex){Logger.LogWarning("Nail art cue unavailable. "+ex.Message);}
            shortcut=Config.Bind("Input","Toggle",new KeyboardShortcut(KeyCode.F9),"打开或关闭星之彩");
            path=Path.Combine(Paths.ConfigPath,"StarColor.pal");
            try{state=Palette.Read(path);}
            catch(Exception e){
                Logger.LogWarning("Cannot read palette. "+e.Message);
                try{state=Palette.Read(path+".bak");}
                catch{state=new Palette();}
                warning="backup";
            }
            Logger.LogInfo($"星之彩 1.5.0 / {Application.version} / {SystemInfo.graphicsDeviceType} / {shortcut.Value}");
        }
        void Start(){
            if(!Supported){warning="gpu";return;}
            CrestHooks.Install(Logger);
            CombatSignals.Install(inputHooks,Logger);
            SkinLinks.Install(Logger);
            foreach(var info in BepInEx.Bootstrap.Chainloader.PluginInfos.Values){
                if(info.Instance && info.Instance.isActiveAndEnabled && (info.Metadata.GUID.IndexOf("ssmp",StringComparison.OrdinalIgnoreCase)>=0 ||
                    string.Equals(info.Metadata.Name,"SSMP",StringComparison.OrdinalIgnoreCase)))multiplayer=true;
            }
            Apply();
        }
        void Apply(){
            if(Supported)FlowRenderer.ConfigureSkin(state,visible && (tab==0 || tab==1 || tab==4));
        }
        readonly LookHistory history=new LookHistory();
        bool pendingDrag;
        void Changed(){
            if(visible && (tab==0 || tab==1 || tab==4)){
                if(drag!=0)pendingDrag=true;
                else{history.Record(state);pendingDrag=false;}
            }
            dirty=true;
            Apply();
        }
        void Flush(){
            if(!dirty)return;
            try{
                state.Save(path);
                dirty=false;
                warning=null;
            }catch(Exception e){
                warning="save";
                Logger.LogError("Cannot save palette. "+e.Message);
            }
        }
        void Show(bool on){
            if(visible==on)return;
            CloseStudio(true);
            visible=on;
            fxCue=0;phasePreview=false;isSkin=false;pendingDrag=false;
            openEditor=on?this:null;
            pending=null;
            pickingMove=false;
            notice=null;
            if(on){
                originalLook=new Look(state.Current,state.Enabled?state.Fx:new FxConfig());
                originalNatural=!state.Enabled;
                outfitFamily=(int)state.Fx.Form/5;
                history.Start(state);
                RefreshLanguage();
                crestKey=null;
                blocked=HeroController.UnsafeInstance;
                if(blocked)blocked.AddInputBlocker(this);
                var cams=GameCameras.SilentInstance;
                dockLeft=blocked && cams && cams.mainCamera &&
                    cams.mainCamera.WorldToViewportPoint(blocked.transform.position).x>.51f;
                var ui=UIManager.instance;
                if(ui && ui.inputModule){
                    mouse=ui.inputModule;
                    oldMouse=mouse.allowMouseInput;
                    mouse.allowMouseInput=false;
                }
                oldCursor=Cursor.visible;oldLock=Cursor.lockState;
                Cursor.lockState=CursorLockMode.None;
                Cursor.visible=true;
                ResetEditor();
            }else{
                if(blocked)blocked.RemoveInputBlocker(this);
                blocked=null;
                if(mouse)mouse.allowMouseInput=oldMouse;
                mouse=null;
                Cursor.lockState=oldLock;
                Cursor.visible=oldCursor;
                drag=0;confirm=-1;
                AstralArt.ClosePreview();
                Flush();
            }
            Apply();
        }
        void Update(){
            if(!Application.isFocused)return;
            if(!visible && !shortcut.Value.IsDown())return;
            var gm=GameManager.UnsafeInstance;
            var hero=HeroController.UnsafeInstance;
            bool allowed=gm && hero && !gm.IsInSceneTransition &&
                (gm.GameState==GameState.PLAYING || gm.GameState==GameState.PAUSED);
            if(visible){
                if(!allowed || hero!=blocked || shortcut.Value.IsDown() || Input.GetKeyDown(KeyCode.Escape))Show(false);
            }else if(allowed)Show(true);
        }
        void LateUpdate(){
            if(visible && Application.isFocused){
                if(mouse && mouse.allowMouseInput)mouse.allowMouseInput=false;
                if(!Cursor.visible)Cursor.visible=true;
                if(Cursor.lockState!=CursorLockMode.None)Cursor.lockState=CursorLockMode.None;
            }
            if(Supported)UpdateRenderers();
        }
        void OnApplicationFocus(bool focus){if(!focus)Show(false);}
        void OnDisable(){
            Show(false);
            Flush();
            ReleaseRenderers();
        }
        void OnDestroy(){
            Show(false);
            AstralArt.ClosePreview();
            try{inputHooks?.UnpatchSelf();}
            catch(Exception ex){Logger.LogWarning("Unable to remove input hooks. "+ex.Message);}
            CrestHooks.Remove();
            SkinLinks.Clear();
            FlowRenderer.Shutdown();
            DisposeEditor();
        }
        void OnApplicationQuit(){Show(false);Flush();FlowRenderer.Shutdown();}

        // Limit registration to the local hero. Most attack GameObjects are
        // inactive. Register their art only between OnEnable and OnDisable.
        static void BindAttacks(HeroController hero){
            BindGroup(hero.transform.Find("Attacks"),Palette.Basic);
            BindGroup(hero.transform.Find("Special Attacks"),Palette.Arts);
            BindGroup(hero.transform.Find("Bind Effects"),Palette.Bind);
            foreach(string path in new[]{"Dash Burst","Hunter SprintAttackBurst","Wanderer DashCombo Burst","Seafarer Dashoff Effect"})
                BindGroup(hero.transform.Find("Effects/"+path),Palette.Dash);
            foreach(string path in new[]{"Harpoon Thread Ring","Hornet_harpoon_dash","Hornet_harpoon_grab_effect","Hornet_harpoon_throw_effect"})
                BindGroup(hero.transform.Find("Effects/"+path),Palette.Claw);
            BindGroup(hero.transform.Find("Effects/Harpoon Needle"),Palette.Claw);
            BindGroup(hero.transform.Find("Effects/Hornet_finger_blade_cast_silk"),Palette.Nails);
        }
        static void BindGroup(Transform root,int group){
            if(!root)return;
            foreach(var renderer in root.GetComponentsInChildren<Renderer>(true)){
                if(!(renderer is MeshRenderer || renderer is SpriteRenderer) || renderer.GetComponent<MoveArt>())continue;
                bool skip=false;
                int category=group;
                for(var t=renderer.transform;t && t!=root;t=t.parent){
                    string n=t.name;
                    category=AttackFamily.Classify(n,category);
                    if(n.StartsWith("Flintstone",StringComparison.Ordinal) || n=="Imbuement" ||
                       n.Contains("Bloom") || n.Contains("Vignette") || n.Contains("Camera") ||
                       n.Contains("Zap Effect") || n.Contains("Poison") || n=="Test"){skip=true;break;}
                }
                if(!skip)renderer.gameObject.AddComponent<MoveArt>().Init(category);
            }
        }
    }

    internal sealed class MoveArt : MonoBehaviour
    {
        Renderer view;
        [SerializeField] int group;
        internal void Init(int value){group=value;if(isActiveAndEnabled)OnEnable();}
        void OnEnable(){
            if(group==0)return;
            if(!view)view=GetComponent<Renderer>();
            FlowRenderer.Local(view,FlowRenderer.Tag(FlowRenderer.NativeMove,group));
        }
        void OnDisable()=>FlowRenderer.Forget(view);
    }

    public static class PaletteApi
    {
        public enum Target { Character, Attack, Additive, Radial, Eye, Health, Crest, Orb, Silk, Icon }
        static readonly int[] Roles={FlowRenderer.Body,FlowRenderer.NativeMove,FlowRenderer.Glow,
            FlowRenderer.Radial,FlowRenderer.HeroEye,FlowRenderer.NativeHud,FlowRenderer.Badge,
            FlowRenderer.Orb,FlowRenderer.NativeSpool,FlowRenderer.ToolIcon};
        public static bool Active=>FlowRenderer.OnSkin;
        public static void Register(Renderer view,Target kind){
            if((uint)kind>=Roles.Length)throw new ArgumentOutOfRangeException(nameof(kind));
            FlowRenderer.Local(view,Roles[(int)kind]);
        }
        public enum AttackKind { Basic=8, Dash, Charge, Up, Down, Clawline, Bind, SilkSkill, Silkspear, ThreadStorm, CrossStitch, Sharpdart, PaleNails, RuneRage }
        public static void RegisterAttack(Renderer view,AttackKind type,Target blend=Target.Attack){
            if((int)type<Palette.Basic || (int)type>Palette.Parts || (blend!=Target.Attack && blend!=Target.Additive && blend!=Target.Radial))
                throw new ArgumentOutOfRangeException();
            FlowRenderer.Local(view,FlowRenderer.Tag(Roles[(int)blend],(int)type));
        }
        public static void Unregister(Renderer view)=>FlowRenderer.Forget(view);
    }
}
