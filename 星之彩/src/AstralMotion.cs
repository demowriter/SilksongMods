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
        internal int Count, Row;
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
            // Z is a palette row tag inside the mesh bounds, removed before projection.
            var v = new AstralVertex { X = x - dx, Y = y - dy, Z = Row * .0005f, U = u, V = bottom, Zone = Unit(zone),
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
        internal int Preview;
        internal float X, Y, Vx, Vy, Top, Hit;
        internal bool Air, Jump2, Dash, Strike, Cast, Charge, Charged, Heavy, Full, Critical, Mirrored;
    }

    internal sealed class AstralMotion
    {
        const int Steps = 18, Jewels = 8;
        internal readonly AstralStrip Wings = new AstralStrip(6, Steps) { Row=FxConfig.WingRow };
        internal readonly AstralStrip Crown = new AstralStrip(2, 1) { Row=FxConfig.HaloRow };
        internal readonly AstralStrip Eye = new AstralStrip(1, 12) { Row=FxConfig.EyeRow };
        internal readonly AstralStrip Seal = new AstralStrip(1, 1) { Row=FxConfig.EyeRow };
        internal readonly AstralStrip Sigil = new AstralStrip(2, 1) { Row=FxConfig.SigilRow };
        internal readonly AstralStrip Sparks = new AstralStrip(1 + Jewels + 6 * 3 + 5 + 10, 1);
        internal readonly AstralWake Wake = new AstralWake();
        internal float Open { get; private set; }
        internal float Energy { get; private set; }
        float time, lean, lift, fold, burst, sweep, ringAngle, scale, strength, height;
        bool lastJump, lastDash, lastCast, lastStrike;
        float chargeTime, release, focus, orbit;
        int preview;
        AstralForm form;
        internal float Impact { get; private set; }
        internal void ResetAction()
        {
            chargeTime = release = focus = Impact = Open = Energy = burst = height = 0;
            lastJump = lastDash = lastCast = lastStrike = false;
        }
        float left, right;
        static float Ease(float from, float to, float rate, float dt) =>
            from + (to - from) * (1f - (float)Exp(-rate * dt));

        internal void Step(AstralPose pose, FxConfig fx, float dt)
        {
            if (dt < 0 || dt > .1f) { Wake.Clear(); dt = 0; }
            time += dt;
            form = fx.Form;
            scale = fx.AuraScale * .01f;
            strength = fx.AuraIntensity * .01f;
            if (preview!=pose.Preview) {
                ResetAction();
                preview=pose.Preview;
            }
            if (preview!=0) {
                pose.Charged=preview==1;
                pose.Heavy=preview==2;
                pose.Dash=pose.Strike=pose.Cast=pose.Charge=false;
                pose.Air=pose.Jump2=pose.Critical=pose.Full=false;
                pose.Vx=pose.Vy=pose.Hit=0;
            }
            bool linked = fx.AuraActionBoost || preview!=0;
            bool full = linked && pose.Full, critical = linked && pose.Critical;
            bool dash = linked && pose.Dash;
            if (!linked) burst = 0;
            else if (pose.Jump2 && !lastJump || pose.Cast && !lastCast || pose.Heavy)
                burst = 1f;
            else if (pose.Strike && !lastStrike || dash && !lastDash) burst = Max(burst, .54f);
            lastJump = pose.Jump2; lastDash = pose.Dash; lastCast = pose.Cast;
            lastStrike = pose.Strike;
            float power = linked ? Max(burst, Max(pose.Hit, pose.Charge || pose.Charged || pose.Cast ? .88f :
                critical ? .75f : full ? .53f : dash ? .5f : 0)) : 0;
            Energy = Ease(Energy, power, power > Energy ? 48 : 7, dt);
            burst = Max(0, burst - 2.25f * dt);
            float move = linked ? Min(1, Abs(pose.Vx) * .089f) : 0;
            float target = dash ? 1 : move * (pose.Air ? .24f : .63f);
            fold = Ease(fold, target, dash ? 25 : 9, dt);
            lean = Ease(lean, linked ? Max(-1, Min(1, pose.Vx * .078f)) : 0, 10, dt);
            lift = Ease(lift, linked && pose.Air ? (pose.Vy > 0 ? 1f : .55f) : 0, 12, dt);
            sweep += dt * (1.65f + 2.15f * lift + move + Energy);
            float spin = form == AstralForm.Tempest ? 2.35f : form == AstralForm.Tide ? -.7f :
                         form == AstralForm.Blossom ? .52f : 1f;
            ringAngle += dt * spin * (.082f + Energy * .88f + (critical ? .45f : 0));
            // The idle crown is a sealed jewel. Only an accepted nail art can
            // trigger the impact. Cancelling a charge simply reseals it.
            bool charging = linked && (pose.Charge || pose.Charged);
            chargeTime = charging ? Min(1,chargeTime+dt) : 0;
            release = preview==2 ? .45f : !linked ? 0 : pose.Heavy ? .56f : Max(0,release-dt);
            Impact = Min(1, release*2.8f);
            focus = Ease(focus, charging && release==0 ? 1 : 0, release>0 ? 36 : 8, dt);
            float eye = release > .22f ? 1 : charging ?
                (pose.Charged ? .92f : Min(.72f,Max(0,chargeTime-.08f)*1.95f)) :
                linked && pose.Cast ? .8f : 0;
            Open = Ease(Open, eye, eye > Open ? (release>0 ? 75 : 21) : 13, dt);
            if (height == 0) height = pose.Top;
            height = Ease(height, pose.Top, 10, dt);
            bool split = fx.SplitMode != FxConfig.SplitOff;
            left = split && !fx.SplitWorldLock && pose.Mirrored ? 1 : 0;
            right = split ? 1 - left : 0;
            Sparks.Count = Wings.Count = Eye.Count = Seal.Count = Crown.Count = Sigil.Count = 0;
            if ((fx.AuraMask & FxConfig.AuraSigil) != 0) {
                orbit += dt * (.078f + .54f * focus + 1.45f * Impact);
                Background(fx);
            }
            if ((fx.AuraMask & FxConfig.AuraHalo) != 0) { Sparks.Row=FxConfig.HaloRow; Astrolabe(critical); }
            if ((fx.AuraMask & FxConfig.AuraEye) != 0) { Sparks.Row=FxConfig.EyeRow; Oracle(); }
            if ((fx.AuraMask & FxConfig.AuraWings) != 0) { Sparks.Row=FxConfig.WingRow; FeatherFan(); }
            if ((fx.AuraMask & FxConfig.AuraTrail) != 0) {
                Sparks.Row=FxConfig.TrailRow;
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
                float fan = blade == 0 ? .49f : blade == 1 ? .10f : -.285f;
                float reach = 3.04f - .39f * blade, breadth = 1, bow = 0, flutter = .048f;
                switch (form) {
                    case AstralForm.Eclipse:
                        // Upright solar rays fold towards the iris, then fan out.
                        fan = 1.02f - .49f*blade + .18f*focus - .14f*Impact;
                        reach = 3.24f - .24f*blade;
                        breadth = .87f;
                        bow = -.14f + .24f*Impact;
                        break;
                    case AstralForm.Tempest:
                        // A long centre lance, with two smaller blades snapping apart.
                        fan = (.38f - .4f*blade) * (1 - .64f*focus + .46f*Impact);
                        reach = blade == 1 ? 3.78f : blade == 0 ? 2.78f : 2.44f;
                        breadth = blade == 1 ? .55f : .73f;
                        flutter = .021f;
                        break;
                    case AstralForm.Tide:
                        // Pendulous fins. Bend the outer tips down after the root rises.
                        fan = .86f - .41f*blade + .11f*focus + .18f*Impact;
                        reach = 3.14f - .42f*blade;
                        breadth = .84f;
                        bow = -.76f + .12f*(float)Sin(phase) - .13f*focus + .46f*Impact;
                        flutter = .14f;
                        break;
                    case AstralForm.Blossom:
                        // Wide, beating upper petals and a smaller lower pair.
                        fan = (.63f - .64f*blade) * (1 - .37f*focus + .05f*Impact);
                        reach = blade == 0 ? 3.12f : blade == 1 ? 2.71f : 2.43f;
                        breadth = 1.48f;
                        flutter = .115f;
                        phase *= 1.58f;
                        bow = blade == 0 ? .08f : -.09f;
                        break;
                }
                fan += lift * (.14f - .052f * blade) + Energy * (.115f - .086f * blade);
                float span = reach * scale * (1 + .13f * lift + .24f * Energy - .25f * focus + .26f * Impact);
                float forward = Max(0, wind);
                float width = span * (1 - fold * (.25f + .5f * forward));
                float thick = span * breadth * (1 - .51f * fold);
                float alpha = (.68f + .09f * (2 - blade) + .14f * Energy) *
                    (1 - .69f * fold * forward) * (.57f + .43f * strength);
                float dy = ((RowBottom[blade] - RowTop[blade]) * .5f) / 1120f * thick;
                float pivot = (Root[blade] - (RowBottom[blade] + RowTop[blade]) * .5f) / 1120f * thick;
                for (int i = 0; i <= Steps; i++)
                {
                    float u = (float)i / Steps;
                    float along = (u * 1254f - 115f) / 1120f;
                    float bend = (float)Sin(phase - 1.85f * along);
                    float angle = fan + (flutter + .085f * lift) * bend + bow * along * (1 - fold)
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
                        if (form == AstralForm.Eclipse) outY = ty + age * (1.24f - .5f*age) * scale;
                        if (form == AstralForm.Tempest) {
                            outX += side * age * age * scale;
                            outY = ty + (1-blade)*age*.5f*scale;
                        }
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

        // Use the same deformed vertices as the renderer. The strip order is
        // lower to upper, left then right. Particles leave the wing in world space.
        internal void WingPoint(bool positive, int blade, float along, out float x, out float y)
        {
            int strip = (2 - blade) * 2 + (positive ? 1 : 0);
            int index = 2 * (strip * (Steps+1) + (int)(along * Steps));
            var a = Wings.Vertices[index];
            var b = Wings.Vertices[index + 1];
            x = (a.X + b.X)*.5f;
            y = (a.Y + b.Y)*.5f;
        }

        // Project a painted ring and its sparks onto the same tilted plane.
        static void Incline(AstralStrip strip, int start, float cy, float squash, float tilt)
        {
            for (int i=start; i<strip.Count; i++) {
                ref var v = ref strip.Vertices[i];
                v.Y = cy + (v.Y - cy)*squash + v.X*tilt;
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
            float tilt = 0, squash = 1;
            switch (form) {
                case AstralForm.Eclipse:
                    r *= .84f - .13f*focus + .24f*Impact;
                    cy = eyeY - r*.67f;
                    break;
                case AstralForm.Tempest:
                    r *= 1.31f;
                    squash = .38f + .14f*focus;
                    tilt = .41f + .09f*(float)Sin(time*1.83f) + .19f*Impact;
                    break;
                case AstralForm.Tide:
                    r *= 1.15f + .08f*(float)Sin(time*1.7f);
                    squash = .54f + .22f*Impact;
                    cy = eyeY - .19f*scale;
                    tilt = .095f*(float)Sin(time*1.36f);
                    break;
                case AstralForm.Blossom:
                    r *= .86f + .10f*Impact;
                    cy = eyeY - r*.83f;
                    break;
            }
            Crown.Count = 0;
            int firstSpark = Sparks.Count;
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
            if (squash != 1) {
                Incline(Crown, 0, cy, squash, tilt);
                Incline(Sparks, firstSpark, cy, squash, tilt);
            }
            if (form == AstralForm.Tempest) {
                Crown.Quad(0,cy,r,-ringAngle,split,Energy,(.56f+.22f*Energy)*halo);
                Incline(Crown, 4, cy, squash, -tilt);
            }
        }

        void Background(FxConfig fx)
        {
            float size = fx.SigilSize * .01f * scale;
            float y = .31f + .06f * (float)Sin(time*1.15f);
            float angle = fx.Sigil==1 ? orbit : fx.Sigil==2 ? .11f*(float)Sin(orbit*1.41f) : -orbit;
            float a = fx.SigilOpacity*.01f * (.69f+.26f*focus+.56f*Impact) * (1-.43f*fold);
            if (form != AstralForm.Astral) a *= 1 - .19f*focus - .27f*Impact;
            float r = size*(2.97f + .08f*(float)Sin(time*1.82f) - .41f*focus + .62f*Impact);
            float u = (fx.Sigil & 1) == 0 ? .25f : .75f;
            float v = fx.Sigil < 2 ? .75f : .25f;
            float split = (left+right)*.5f;
            Sigil.Quad(0,y,r,angle,split,Energy,a,u,v,.248f);
            if (release>0) {
                float life = release/.56f;
                Sigil.Quad(0,y,size*(2.24f+2.53f*(1-life*life)),-angle,split,1,
                           a*.8f*life*life,u,v,.248f);
            }
        }

        void Oracle()
        {
            float split = (left+right)*.5f;
            float alpha = Min(1,.56f+.44f*strength);
            float y = height + (.48f + .21f*focus + .47f*Impact)*scale + .055f*(float)Sin(time*2.15f);
            float reveal = Max(0,Min(1,(Open-.1f)*2.8f));
            if (reveal < 1) {
                float w = scale*(.94f+.04f*(float)Sin(time*1.85f)+.21f*focus);
                Seal.Pair(-w,y,0,.39f*w,0,0,1,split,focus,0,(1-reveal)*alpha);
                Seal.Pair(w,y,0,.39f*w,1,0,1,split,focus,1,(1-reveal)*alpha);
                Sparks.Quad(0,y,scale*(.22f+.12f*focus),0,split,focus,(1-reveal)*.86f,.25f,.75f,.243f);
            }
            if (reveal > 0) {
                float wide = (1.05f + .32f*Open + .51f*Impact)*scale;
                for (int i=0; i<=12; i++) {
                    float u = i/12f, x = u*2-1;
                    float lid = .54f+.46f*Open + (1-Open)*x*x*.2f;
                    Eye.Pair(x*wide,y-.041f*scale*x*x,0,.515f*wide*lid,
                             u,.482f,1,split,Impact,u,reveal*alpha);
                }
            }
            if (focus < .01f && release==0) return;
            for(int i=0;i<8;i++) {
                float f = release>0 ? 1-release/.56f : (time*1.56f+i*.216f)%1;
                float theta = i*.78539816f + (release>0 ? .32f*f : time*.71f);
                float radius = release>0 ? 1.04f+2.5f*f : 1.72f-1.33f*f;
                float intensity = release>0 ? 1-f : focus*(float)Sin(f*PI);
                float x = scale*radius*(float)Cos(theta);
                float dy = scale*radius*.61f*(float)Sin(theta);
                Sparks.Quad(x,y+dy,scale*(.12f+.18f*Impact),theta,split,Impact,intensity,.25f,.75f,.244f);
            }
        }
    }
}
