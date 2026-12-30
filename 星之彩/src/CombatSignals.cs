using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx.Bootstrap;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace StarColor
{
    // Observe the two native HP events. Lethal hits skip TookDamage on this game build.
    // Keep one pair of delegates per active enemy and detach when the rig is disabled.
    internal static class CombatSignals
    {
        static readonly FieldInfo lastHit=AccessTools.Field(typeof(HealthManager),"lastHitInstance");
        static readonly FieldInfo clash=AccessTools.Field(typeof(HeroController),"evadingDidClash");
        static AccessTools.FieldRef<HealthManager,HitInstance> readHit;
        static AccessTools.FieldRef<HeroController,bool> readEvade;
        static AccessTools.FieldRef<List<HealthManager>,int> version;
        static List<HealthManager> seen;
        static int revision;
        static bool evaded;
        static readonly Dictionary<HealthManager,Listener> byActor=new Dictionary<HealthManager,Listener>();
        static readonly List<Listener> entries=new List<Listener>();
        internal static void Install(Harmony hooks,ManualLogSource log){
            try{readHit=AccessTools.FieldRefAccess<HealthManager,HitInstance>(lastHit);}catch(Exception){readHit=null;}
            try{readEvade=AccessTools.FieldRefAccess<HeroController,bool>(clash);}catch(Exception){readEvade=null;}
            try{version=AccessTools.FieldRefAccess<List<HealthManager>,int>("_version");}catch(Exception){version=null;}
            try{
                hooks.Patch(AccessTools.Method(typeof(HeroController),"NailParry"),
                    postfix:new HarmonyMethod(typeof(CombatSignals),nameof(Clash)));
            }catch(Exception){log.LogInfo("Using native parry animation cues.");}
        }
        static void Clash(HeroController __instance)=>AuraEffects.Guard(__instance,false);
        static readonly FieldInfo initial=AccessTools.Field(typeof(HealthManager),"initHp"),size=AccessTools.Field(typeof(HealthManager),"enemySize");
        static bool Leader(HealthManager h)=>SilkHealthBars.BossNames.Match(h)!=null ||
            size?.GetValue(h) is HealthManager.EnemySize s && s==HealthManager.EnemySize.Large && initial?.GetValue(h) is int hp && hp>=180;
        sealed class Listener
        {
            internal readonly HealthManager Actor;
            internal bool Seen;
            int hp;
            internal Listener(HealthManager actor){
                Actor=actor;hp=actor.hp;
                actor.TookDamage+=Hit;actor.OnDeath+=Death;
            }
            internal void Remove(){
                if(!Actor)return;
                Actor.TookDamage-=Hit;Actor.OnDeath-=Death;
            }
            void Hit()=>Signal(false);
            void Death()=>Signal(true);
            void Signal(bool killed){
                if(!Actor || !AuraEffects.Observing)return;
                int before=hp;hp=Actor.hp;
                if(hp>=before || killed && hp>0)return;
                // TookDamage may arrive before OnDeath. Credit the zero-HP transition once.
                killed=hp<=0;
                try{
                    var hit=readHit!=null?readHit(Actor):lastHit?.GetValue(Actor) is HitInstance value?value:default;
                    if(AuraEffects.IgnoreCompanionHit(hit.Source))return;
                    if(!hit.IsHeroDamage && hit.AttackType!=AttackTypes.Nail && hit.AttackType!=AttackTypes.NailBeam &&
                        hit.AttackType!=AttackTypes.Spell && hit.AttackType!=AttackTypes.Lightning)return;
                    Vector2 point=Actor.transform.position;
                    var hurt=Actor.GetComponent<Collider2D>();
                    if(hurt && hurt.enabled){
                        var from=hit.Source?hit.Source.GetComponent<Collider2D>():null;
                        var hero=HeroController.UnsafeInstance;
                        point=hurt.ClosestPoint(from && from.enabled?from.ClosestPoint(hurt.bounds.center):
                            hero?(Vector2)hero.transform.position:point);
                    }
                    AuraEffects.Contact(point,killed,killed && Leader(Actor));
                }catch(Exception){ /* Teardown may invalidate the actor during its death event. */ }
            }
        }
        static void Visit(HealthManager actor){
            if(!actor)return;
            if(!byActor.TryGetValue(actor,out var listener)){
                listener=new Listener(actor);byActor.Add(actor,listener);entries.Add(listener);
            }
            listener.Seen=true;
        }
        internal static void Tick(HeroController hero){
            if(!AuraEffects.Observing){Clear();return;}
            bool now=hero.cState!=null && hero.cState.evading && (readEvade!=null?readEvade(hero):clash?.GetValue(hero) is true);
            if(now && !evaded)AuraEffects.Guard(hero,true);
            evaded=now;
            var active=HealthManager.EnumerateActiveEnemies();
            if(active is List<HealthManager> list){
                // This game returns its live list. Only reconcile subscriptions on a membership change.
                if(version!=null){
                    int current=version(list);
                    if(ReferenceEquals(seen,list) && current==revision)return;
                    seen=list;revision=current;
                }
                for(int i=0;i<list.Count;i++)Visit(list[i]);
            }else if(active!=null)foreach(var actor in active)Visit(actor);
            for(int i=entries.Count-1;i>=0;i--){
                var item=entries[i];
                if(item.Seen){item.Seen=false;continue;}
                byActor.Remove(item.Actor);item.Remove();entries.RemoveAt(i);
            }
        }
        internal static void Clear(){
            evaded=false;seen=null;
            if(entries.Count==0)return;
            foreach(var item in entries)item.Remove();
            entries.Clear();byActor.Clear();
        }
    }

    // Stitchwork invalidates its cached list on pack and scene changes. Resolve its
    // optional getter once. Keep file names only, never absolute paths, in profiles.
    internal static class SkinLinks
    {
        static Func<IReadOnlyList<string>> active;
        static IReadOnlyList<string> previous;
        static readonly List<string> keys=new List<string>();
        static Renderer body;
        static HeroController owner;
        static Texture atlas;
        static string fallback;
        internal const string Prefix="skin/";
        internal static void Install(ManualLogSource log){
            foreach(var info in Chainloader.PluginInfos.Values){
                if(!info.Instance || !info.Instance.isActiveAndEnabled)continue;
                var api=info.Instance.GetType().Assembly.GetType("Stitchwork.Packs.PackManager",false);
                if(api==null)continue;
                try{
                    var getter=api.GetMethod("get_ActivePackPaths",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic);
                    if(getter!=null)active=(Func<IReadOnlyList<string>>)getter.CreateDelegate(typeof(Func<IReadOnlyList<string>>));
                }catch(Exception ex){log.LogWarning("Using skin atlas names. "+ex.Message);}
                break;
            }
        }
        internal static void Refresh(HeroController hero){
            if(active!=null){
                try{
                    var list=active();
                    if(!ReferenceEquals(previous,list)){
                        previous=list;keys.Clear();
                        if(list!=null)for(int i=0;i<list.Count;i++){
                            if(string.IsNullOrEmpty(list[i]))continue;
                            string name=Path.GetFileName(list[i].TrimEnd('/','\\'));
                            if(!string.IsNullOrEmpty(name) && Palette.ValidKey(Prefix+name) && !keys.Contains(Prefix+name))keys.Add(Prefix+name);
                        }
                    }
                }catch(Exception){active=null;previous=null;keys.Clear();}
            }
            if(keys.Count!=0)return;
            if(owner!=hero){owner=hero;body=hero?hero.GetComponent<Renderer>():null;atlas=null;fallback=null;}
            var material=body?body.sharedMaterial:null;
            var page=material && material.HasProperty("_MainTex")?material.GetTexture("_MainTex"):null;
            if(ReferenceEquals(page,atlas))return;
            atlas=page;string label=page?page.name:null;
            fallback=Palette.ValidKey(label) && label.Length<=115?Prefix+label:null;
        }
        internal static int Count=>keys.Count>0?keys.Count:fallback==null?0:1;
        internal static string At(int i)=>keys.Count>0?keys[i%keys.Count]:fallback;
        internal static string Bound(Palette state){
            for(int i=0;i<Count;i++){string key=At(i);if(state.Links.ContainsKey(key))return key;}
            return null;
        }
        internal static void Clear(){keys.Clear();previous=null;owner=null;body=null;atlas=null;fallback=null;active=null;}
    }
}
