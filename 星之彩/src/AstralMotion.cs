using System;
using System.Runtime.InteropServices;
using static System.Math;

namespace StarColor
{
    // A compact, engine-independent vertex stream. Astral.hlsl consumes the
    // four UNorm8 channels as palette mix, action strength, span and opacity.
    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    internal struct AstralVertex
    {
        internal float X, Y, Z;
        internal byte Zone, Energy, Span, Opacity;
        internal float U, V;
    }

    internal sealed class AstralStrip
    {
        internal readonly AstralVertex[] Vertices;
        internal readonly int[] Indices;
        readonly int stepsPerStrip;
        internal int Count;
        internal int IndexCount => Count == 0 ? 0 : stepsPerStrip == 1 ? Count / 4 * 6 : Count == Vertices.Length ?
            Indices.Length : (Count / 2 - 1) * 6;
        internal AstralStrip(int strips, int steps)
        {
            stepsPerStrip = steps;
            Vertices = new AstralVertex[strips * (steps + 1) * 2];
            Indices = new int[strips * steps * 6];
            int at = 0;
            for (int s = 0; s < strips; s++)
            for (int i = 0; i < steps; i++)
            {
                int n = 2 * (s * (steps + 1) + i);
                Indices[at++] = n; Indices[at++] = n + 1; Indices[at++] = n + 2;
                Indices[at++] = n + 2; Indices[at++] = n + 1; Indices[at++] = n + 3;
            }
        }

        static byte Unit(float x) => (byte)(x <= 0 ? 0 : x >= 1 ? 255 : x * 255f + .5f);
        internal void Pair(float x, float y, float dx, float dy, float u, float bottom, float top,
                           float zone, float pulse, float span, float alpha)
        {
            var v = new AstralVertex { X = x - dx, Y = y - dy, Z = 0, U = u, V = bottom, Zone = Unit(zone),
                Energy = Unit(pulse), Span = Unit(span), Opacity = Unit(alpha) };
            Vertices[Count++] = v;
            v.X = x + dx; v.Y = y + dy; v.V = top;
            Vertices[Count++] = v;
        }

        // A circular page, or a small glint cut from the same crown.
        internal void Quad(float x, float y, float radius, float angle, float zone, float pulse,
                           float alpha, float u = .5f, float v = .5f, float half = .5f)
        {
            float dx = radius * (float)Cos(angle), dy = radius * (float)Sin(angle);
            Pair(x - dx, y - dy, -dy, dx, u - half, v - half, v + half, zone, pulse, 0, alpha);
            Pair(x + dx, y + dy, -dy, dx, u + half, v - half, v + half, zone, pulse, 1, alpha);
        }
    }

    internal struct AstralPose
    {
        internal float X, Y, Vx, Vy, Top, Hit;
        internal bool Air, Jump2, Dash, Strike, Cast, Charge, Full, Critical, Mirrored;
    }

    internal sealed class AstralMotion
    {
        const int Steps = 18, Jewels = 8;
        internal readonly AstralStrip Wings = new AstralStrip(6, Steps);
        internal readonly AstralStrip Crown = new AstralStrip(1, 1);
        internal readonly AstralStrip Eye = new AstralStrip(1, 12);
        internal readonly AstralStrip Sparks = new AstralStrip(1 + Jewels + 6 * 3 + 5, 1);
        internal readonly AstralWake Wake = new AstralWake();
        internal float Open { get; private set; }
        internal float Energy { get; private set; }
        float time, lean, lift, fold, burst, sweep, ringAngle, scale, strength, height;
        bool lastJump, lastDash, lastCast, lastStrike, lastCharge;
        float left, right;
        static float Ease(float from, float to, float rate, float dt) =>
            from + (to - from) * (1f - (float)Exp(-rate * dt));

        internal void Step(AstralPose pose, FxConfig fx, float dt)
        {
            if (dt < 0 || dt > .1f) { Wake.Clear(); dt = 0; }
            time += dt;
            scale = fx.AuraScale * .01f;
            strength = fx.AuraIntensity * .01f;
            bool linked = fx.AuraActionBoost;
            bool full = linked && pose.Full, critical = linked && pose.Critical;
            bool dash = linked && pose.Dash;
            if (!linked) burst = 0;
            else if (pose.Jump2 && !lastJump || pose.Cast && !lastCast || !pose.Charge && lastCharge)
                burst = 1f;
            else if (pose.Strike && !lastStrike || dash && !lastDash) burst = Max(burst, .54f);
            lastJump = pose.Jump2; lastDash = pose.Dash; lastCast = pose.Cast;
            lastCharge = pose.Charge; lastStrike = pose.Strike;
            float power = linked ? Max(burst, Max(pose.Hit, pose.Charge || pose.Cast ? .88f :
                critical ? .75f : full ? .53f : dash ? .5f : 0)) : 0;
            Energy = Ease(Energy, power, power > Energy ? 48 : 7, dt);
            burst = Max(0, burst - 2.25f * dt);
            float move = linked ? Min(1, Abs(pose.Vx) * .089f) : 0;
            float target = dash ? 1 : move * (pose.Air ? .24f : .63f);
            fold = Ease(fold, target, dash ? 25 : 9, dt);
            lean = Ease(lean, linked ? Max(-1, Min(1, pose.Vx * .078f)) : 0, 10, dt);
            lift = Ease(lift, linked && pose.Air ? (pose.Vy > 0 ? 1f : .55f) : 0, 12, dt);
            sweep += dt * (1.65f + 2.15f * lift + move + Energy);
            ringAngle += dt * (.082f + Energy * .88f + (critical ? .45f : 0));
            float eye = .22f + .09f * (float)Sin(time * 1.9f) + Energy * .98f + lift * .18f;
            if (!linked) eye = .66f + .1f * (float)Sin(time * 2.3f);
            Open = Ease(Open, Min(1, eye), eye > Open ? 24 : 5, dt);
            if (height == 0) { height = pose.Top; Open = Min(1, eye); }
            height = Ease(height, pose.Top, 10, dt);
            bool split = fx.SplitMode != FxConfig.SplitOff;
            left = split && !fx.SplitWorldLock && pose.Mirrored ? 1 : 0;
            right = split ? 1 - left : 0;
            Sparks.Count = 0;
            if ((fx.AuraMask & FxConfig.AuraHalo) != 0) Astrolabe(critical);
            if ((fx.AuraMask & FxConfig.AuraWings) != 0) FeatherFan();
            if ((fx.AuraMask & FxConfig.AuraTrail) != 0) {
                Wake.Step(pose.X, pose.Y, dt, scale, strength, Energy, split);
                WakeStars();
            }
            else Wake.Clear();
        }

        void WakeStars()
        {
            int pairs = Wake.Strip.Count / 2;
            if (pairs < 4) return;
            var vertices = Wake.Strip.Vertices;
            for (int i = 0; i < 5; i++) {
                float f = (time * 2.2f + i * .2f) % 1f;
                float s = f * (pairs - 1);
                int n = Min(pairs - 2, (int)s);
                var a = vertices[2 * n + i % 2];
                var b = vertices[2 * n + 2 + i % 2];
                float x = a.X + (b.X - a.X) * (s - n);
                float y = a.Y + (b.Y - a.Y) * (s - n);
                float opacity = (float)Sin(f * PI) * (a.Opacity / 255f);
                Sparks.Quad(x, y, (.1f + .11f * Energy) * scale, .3f * f, a.Zone / 255f,
                    Energy, opacity * strength, .25f, .75f, .244f);
            }
        }

        // Hand painted rows, top-origin pixels. The attachment points sit on
        // the small silver stars at the inner ends of the blades.
        static readonly float[] RowTop = { 0, 446, 894 };
        static readonly float[] RowBottom = { 442, 889, 1254 };
        static readonly float[] Root = { 272, 638, 1061 };
        void FeatherFan()
        {
            Wings.Count = 0;
            for (int blade = 2; blade >= 0; blade--)
            for (int side = -1; side <= 1; side += 2)
            {
                float wind = lean * side;
                float phase = sweep - .62f * blade;
                float fan = (blade == 0 ? .49f : blade == 1 ? .10f : -.285f)
                    + lift * (.14f - .052f * blade) + Energy * (.115f - .086f * blade);
                float span = (3.04f - .39f * blade) * scale * (1 + .13f * lift + .24f * Energy);
                float forward = Max(0, wind);
                float width = span * (1 - fold * (.25f + .5f * forward));
                float thick = span * (1 - .51f * fold);
                float alpha = (.68f + .09f * (2 - blade) + .14f * Energy) *
                    (1 - .69f * fold * forward) * (.57f + .43f * strength);
                float dy = ((RowBottom[blade] - RowTop[blade]) * .5f) / 1120f * thick;
                float pivot = (Root[blade] - (RowBottom[blade] + RowTop[blade]) * .5f) / 1120f * thick;
                for (int i = 0; i <= Steps; i++)
                {
                    float u = (float)i / Steps;
                    float along = (u * 1254f - 115f) / 1120f;
                    float bend = (float)Sin(phase - 1.85f * along);
                    float angle = fan + (.048f + .085f * lift) * bend
                        - fold * (fan * .59f + .08f) - .053f * wind;
                    float cos = (float)Cos(angle), sin = (float)Sin(angle);
                    float curl = (.073f + .046f * blade) * (float)Sin(phase * 1.28f - along * 3.5f);
                    float length = width * along;
                    float x = side * (.12f * scale + length * cos - pivot * sin);
                    float y = .22f + (.12f - .11f * blade) * scale + length * sin + pivot * cos
                            + along * along * curl * scale;
                    Wings.Pair(x, y, -side * sin * dy, cos * dy, u, 1 - RowBottom[blade]/1254f,
                        1 - RowTop[blade]/1254f, side < 0 ? left : right, Energy, u, alpha);
                    if (i == Steps) {
                        float tip = dy * (blade == 0 ? .88f : .93f);
                        float tx = x - side * (tip * sin + .025f * span), ty = y + tip * cos;
                        float zone = side < 0 ? left : right;
                        float pulse = .5f + .5f * (float)Sin(phase * 2.7f + side * .33f);
                        Sparks.Quad(tx, ty, (.13f + .11f * pulse + .22f * Energy) * scale, -.16f * bend,
                            zone, Energy, alpha * (.31f + .69f * pulse), .25f, .75f, .244f);
                        float age = (time * .74f + .31f * blade + (side < 0 ? .17f : 0)) % 1f;
                        float outX = tx + (side * .44f - lean * .9f) * age * scale;
                        float outY = ty - age * (.56f + .63f * age) * scale;
                        Sparks.Quad(outX, outY, (.17f - .084f * age) * scale, phase + age,
                            zone, Energy, (float)Sin(age * PI) * alpha, .75f, .75f, .24f);
                        float tangent = angle + (blade == 0 ? .61f : .34f) + bend * .12f;
                        Sparks.Quad(tx - side * span * .19f * (float)Cos(tangent),
                            ty - span * .19f * (float)Sin(tangent), .232f * span,
                            side * tangent, zone, Energy, alpha * (.25f + .28f * Energy), .75f, .25f, .248f);
                    }
                }
            }
        }

        void Astrolabe(bool critical)
        {
            float r = (2.24f + .045f * (float)Sin(time * 1.8f) + .31f * Energy) * scale;
            float bob = .055f * (float)Sin(time * 2.15f);
            float eyeY = height + (.48f + .16f * Energy) * scale + bob;
            float cy = eyeY - r * .72f;
            float halo = (.63f + .37f * strength) * (1 - .34f * fold);
            float split = (left + right) * .5f;
            Crown.Count = 0;
            Crown.Quad(0, cy, r, ringAngle, split, Energy, (.71f + .23f * Energy) * halo);
            Sparks.Quad(0, cy, r * 1.03f, -ringAngle * 1.53f + .78f, split, Energy,
                (.28f + .28f * Energy) * halo, .25f, .25f, .248f);
            for (int j = 0; j < Jewels; j++)
            {
                float angle = -ringAngle * 1.27f + j * .78539816f;
                float flicker = .5f + .5f * (float)Sin(3 * time + j * 4.4f);
                float dist = r * (.85f + flicker * .061f + (critical ? .11f : 0));
                float x = dist * (float)Cos(angle), y = cy + dist * (float)Sin(angle);
                bool crystal = j % 2 == 0;
                Sparks.Quad(x, y, (.15f + flicker * .076f + Energy * .091f) * scale,
                    crystal ? angle - 1.9f : .19f * flicker, x < 0 ? left : right,
                    Energy, (.52f + flicker * .47f) * halo, crystal ? .75f : .25f, .75f, .244f);
            }

            // Contract the central aperture more than the tips of the lids.
            Eye.Count = 0;
            float wide = (.91f + .27f * Energy) * scale;
            for (int i = 0; i <= 12; i++)
            {
                float u = i / 12f, x = u * 2 - 1;
                float lid = .14f + .86f * Open + (1 - Open) * x * x * .45f;
                Eye.Pair(x * wide, eyeY - .041f * scale * x * x, 0, .515f * wide * lid,
                         u, .482f, 1, split, Energy, u, halo);
            }
        }
    }
}
