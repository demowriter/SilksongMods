using System;
using static StarColor.Palette;

namespace StarColor
{
    // Resolve once when binding a local attack. Keep projectiles and trails
    // tied to their own art even after the hero starts a different attack.
    internal static class AttackFamily
    {
        internal static int Classify(string name,int fallback){
            bool Has(string token)=>name.IndexOf(token,StringComparison.OrdinalIgnoreCase)>=0;
            if(Has("Charge Slash"))return Charge;
            if(Has("Silk Charge"))return Dart;
            if(Has("Parry"))return Parry;
            if(Has("Sphere "))return Storm;
            if(Has("Super Jump"))return Claw;
            if(Has("Needle Throw"))return Spear;
            if(Has("bomb_cast") || Has("Silk Bomb"))return Rune;
            if(Has("BossNeedle") || Has("finger_blade"))return Nails;
            if(Has("DownSlash") || Has("DownStab") || Has("DownKick"))return Down;
            if(Has("UpSlash") || Has("UpKick"))return Up;
            if(Has("Dash") || Has("Sprint"))return Dash;
            return fallback;
        }
        internal static int Abyss(string owner){
            int slash=owner.IndexOf('/');
            if(slash>=0)owner=owner.Substring(0,slash);
            return owner switch {
                "VoidSpear" or "VoidSpearArt"=>Spear,
                "VoidStorm" or "VoidStormArt" or "VoidLens"=>Storm,
                "VoidClashArt"=>Parry,
                "VoidDartArt"=>Dart,
                "VoidFieldArt"=>Rune,
                "VoidBlade" or "VoidBladeArt" or "VoidCastMantle"=>Nails,
                "VoidTendril" or "VoidTendrilArt"=>Claw,
                "DownSpikeVoid" or "VoidTide" or "VoidSurge" or "WaveMask"=>Down,
                "ShriekAttack" or "VoidScream"=>Up,
                "ChargeEffectVoid" or "Controller"=>Bind,
                "VoidSilk" or "VoidSilkTickDamageVisual" or "VoidAerial"=>Arts,
                _=>Basic
            };
        }
    }
}
