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
            if (!hero || fx == null || fx.AuraMask == 0) {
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
            if (live == this) live = null;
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
