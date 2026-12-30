using System;
using UnityEngine;

namespace StarColor
{
    internal sealed class AuraEffects : MonoBehaviour
    {
        static AuraEffects live;
        internal static bool AstralFailed { get; private set; }
        HeroController owner;
        MeshRenderer body;
        MeshFilter filter;
        Rigidbody2D rb;
        AstralRig rig;

        internal static bool IgnoreCompanionHit(GameObject source)=>live && live.rig!=null && live.rig.IgnoreCompanionHit(source);
        internal static bool Observing=>live && live.rig!=null && live.rig.Observing;
        internal static void Contact(Vector3 pos,bool killed,bool boss){
            if(Observing)live.rig.Hit(pos.x,pos.y,killed,boss);
        }
        internal static void Guard(HeroController hero,bool evade){
            if(!Observing || hero!=live.owner)return;
            if(evade)live.rig.Evade=true;else live.rig.Parry=true;
        }
        internal static void Damaged(HeroController hero)
        {
            if (live && live.owner==hero && live.rig!=null) live.rig.Hurt=true;
        }

        internal static void NailArt(HeroController hero)
        {
            if (live && live.owner == hero && live.rig != null) live.rig.Heavy = true;
        }

        internal static void Sync(HeroController hero, FxConfig fx, Texture ramp, Texture flow, int effects)
        {
            if (!hero || fx == null || !fx.HasArt) {
                Clear();
                AstralFailed = false;
                return;
            }
            if (AstralFailed) return;
            try {
                if (!live || live.owner != hero) {
                    Clear();
                    var host = new GameObject("StarColor_AuraEffects");
                    host.transform.SetParent(hero.transform, false);
                    live = host.AddComponent<AuraEffects>();
                    live.owner = hero;
                    live.body = hero.GetComponent<MeshRenderer>();
                    live.filter = hero.GetComponent<MeshFilter>();
                    live.rb = hero.GetComponent<Rigidbody2D>();
                    live.rig = new AstralRig(host.transform);
                }
                CombatSignals.Tick(hero);
                live.rig.Draw(hero, live.body, live.filter, live.rb, fx, ramp, flow, effects);
            } catch (Exception ex) {
                Clear();
                AstralFailed = true;
                Debug.LogWarning("StarColor: attachments disabled. " + ex);
            }
        }

        void Release()
        {
            rig?.Dispose();
            rig = null;
            if (live == this) { CombatSignals.Clear(); live = null; }
        }

        void OnDestroy() => Release();

        internal static void Clear()
        {
            if (!live) return;
            var host = live.gameObject;
            live.Release();
            Destroy(host);
        }
    }
}
