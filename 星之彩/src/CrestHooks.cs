using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using BepInEx.Logging;
using Mono.Cecil;
using Mono.Cecil.Cil;
using MonoMod.RuntimeDetour;
using static Mono.Cecil.Cil.OpCodes;

namespace StarColor
{
    // No reference to VoidCrest.dll. Only an actually running, known build
    // qualifies. Rewrite in memory via MonoMod, never save another mod's DLL.
    internal static class CrestHooks
    {
        const string Known="2E5503A90C8791553A3D78948D93F4E65A1D88C0E7E3C96E7ED2E4A6A62CDA12";
        static readonly List<ILHook> installed=new List<ILHook>();
        static ConfigEntry<string> appearance;
        static ConfigEntry<bool> low;
        internal static string Appearance=>appearance?.Value;
        internal static bool LowSpec=>low!=null && low.Value;
        internal static bool Ready {get;private set;}

        internal static void Install(ManualLogSource log){
            foreach(var plugin in Chainloader.PluginInfos.Values){
                if(!plugin.Instance || !plugin.Instance.isActiveAndEnabled)continue;
                Assembly assembly=plugin.Instance.GetType().Assembly;
                if(!assembly.FullName.StartsWith("VoidCrest,",StringComparison.Ordinal))continue;
                try{
                    string file=plugin.Location;
                    if(!Directory.Exists(Path.Combine(Path.GetDirectoryName(file),"Assets")))return;
                    Attach(assembly,file,log);
                }catch(Exception ex){
                    Remove();
                    log.LogWarning("深渊适配已停用，保留通用调色。"+ex);
                }
                return;
            }
        }
        internal static void Attach(Assembly assembly,string path,ManualLogSource log){
            if(Ready || new AssemblyName(assembly.FullName).Version!=new Version(2,1,1,0))return;
            var bytes=File.ReadAllBytes(path);
            using(var hash=SHA256.Create())
                if(BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-","")!=Known)return;
            var plugin=assembly.GetType("丝之歌虚空纹章.VoidCrestPlugin",true);
            const BindingFlags flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static;
            appearance=plugin.GetField("NormalAppearance",flags)?.GetValue(null) as ConfigEntry<string>;
            low=plugin.GetField("LowSpecMode",flags)?.GetValue(null) as ConfigEntry<bool>;
            // Verify the entire map before installing any hook. Runtime copies
            // may have extra IL from another mod. Check each method's coverage.
            var targets=new List<(MethodBase method,string owner,string name,int count)>();
            using(var stream=new MemoryStream(bytes,false))
            using(var module=ModuleDefinition.ReadModule(stream)){
                if(assembly.ManifestModule.ModuleVersionId!=module.Mvid)throw new InvalidDataException("Different loaded build");
                var check=new CrestBindings(module);
                foreach(var t in module.GetTypes()){
                    var owner=CrestBindings.TypePath(t);
                    foreach(var m in t.Methods){
                        if(!m.HasBody)continue;
                        int count=check.Rewrite(owner,m.Name,m);
                        if(count==0)continue;
                        var method=assembly.ManifestModule.ResolveMethod(m.MetadataToken.ToInt32());
                        targets.Add((method,owner,m.Name,count));
                    }
                }
                log.LogInfo(check.Verify());
            }
            try{
                foreach(var target in targets){
                    var handle=new ILHook(target.method,context=>{
                        var editor=new CrestBindings(context.Module);
                        if(editor.Rewrite(target.owner,target.name,context.Method)!=target.count)
                            throw new InvalidDataException("Changed drawing instructions in "+target.owner+"."+target.name);
                    },new ILHookConfig{ManualApply=true,ID=Plugin.Id});
                    installed.Add(handle);
                    handle.Apply();
                }
                Ready=true;
                log.LogInfo($"深渊纹章 2.1.1 已识别，已接入 {installed.Count} 个绘制方法。");
            }catch{Remove();throw;}
        }
        internal static void Remove(){
            Ready=false;
            for(int i=installed.Count-1;i>=0;i--){
                try{installed[i].Dispose();}
                catch(Exception ex){UnityEngine.Debug.LogWarning("StarColor: "+ex.Message);}
            }
            installed.Clear();appearance=null;low=null;
        }
    }
}
