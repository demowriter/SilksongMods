using System;
using System.Collections.Generic;

namespace SilkHealthBars
{
    // Game-independent timing. Hit time and recency are separate so simultaneous hits stay ordered.
    internal sealed class Health
    {
        internal int Current { get; private set; }
        internal int Max { get; private set; }
        internal float Fraction { get; private set; }
        internal long LastHit { get; private set; }
        double hitAt = double.NegativeInfinity;
        float previous;
        string value;

        internal Health(int max) { Max = Current = max; Fraction = previous = 1; }
        internal string Value => value ??= Current + " / " + Max;

        internal void Observe(int hp, double now, ref long sequence, bool countDrop = true)
        {
            if (Current == hp) return;
            bool damage = countDrop && hp < Current;
            float old = damage ? Trail(now) : 0;
            Max = Math.Max(Max, hp);
            Current = hp;
            Fraction = hp / (float)Max;
            previous = damage ? old : Fraction;
            if (damage) { LastHit = ++sequence; hitAt = now; }
            value = null;
        }

        internal float Trail(double now)
        {
            if (previous <= Fraction) return Fraction;
            float remaining = (float)Math.Min(1, Math.Max(0, (hitAt + 320 - now) / 245));
            return Fraction + (previous - Fraction) * remaining * remaining;
        }

        internal bool Recent(double now, int ms) => now < hitAt + ms;

        internal float Opacity(Mode mode, int ms, double now)
        {
            if (mode == Mode.Hidden) return 0;
            if (mode == Mode.Always) return 1;
            return (float)Math.Min(1, Math.Max(0, (hitAt + ms - now) / Math.Min(140, ms / 4)));
        }

        internal static Tier Classify(int max, bool named, bool large, bool armoured) =>
            named || max >= 180 ? Tier.Boss : large || armoured || max >= 60 ? Tier.Elite : Tier.Normal;

        internal static bool Trackable(int hp, bool dead, bool shared) =>
            hp > 0 && hp < 50000 && !dead && !shared;
    }

    internal sealed class Placement
    {
        readonly List<(float l, float t, float r, float b)> occupied = new(16);

        internal static int Rows(int count) => count < 2 ? 0 : count <= 10 ? 1 : 2;

        internal static (float x, float y) Anchor(int anchor, float w, float h, int count)
        {
            float x = anchor % 3 == 0 ? 102 : anchor % 3 == 2 ? w - 102 : w * .5f;
            float y = anchor >= 3 ? h - (Rows(count) == 2 ? 26 : 23) :
                anchor == 0 ? Math.Max(68, h * .20f + 16) : 24;
            return (x, y);
        }

        internal void Begin() => occupied.Clear();
        internal void Reserve(float x, float y, float hw, float hh) =>
            occupied.Add((x - hw, y - hh, x + hw, y + hh));

        bool Clear(float x, float y, float hw, float hh, float extra)
        {
            foreach (var r in occupied)
                if (x + hw > r.l && x - hw < r.r && y + hh > r.t && y - hh - extra < r.b)
                    return false;
            return true;
        }

        internal (float x, float y) Place(float x, float y, float w, float h, bool elite, bool numbers)
        {
            float hw = elite ? 29 : 16, hh = elite ? 6 : 3.2f, extra = numbers ? 10 : 0;
            x = Math.Max(hw + 2, Math.Min(w - hw - 2, x));
            y = Math.Max(hh + extra + 2, Math.Min(h - hh - 2, y - hh));
            float pitch = 2 * hh + extra + 1.5f;
            for (int i = 0; i < 3 && !Clear(x, y, hw, hh, extra); i++)
            {
                if (y - pitch < hh + extra + 2) break;
                y -= pitch;
            }
            Reserve(x, y - extra / 2, hw, hh + extra / 2);
            return (x, y);
        }
    }
}
