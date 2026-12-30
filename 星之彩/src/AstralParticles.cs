using System;
using static System.Math;

namespace StarColor
{
    // One world-space pool and one draw list for all five sprite families.
    internal sealed class AstralParticles
    {
        internal delegate float? Floor(float x0, float y0, float x1, float y1);
        const int Limit = 64;
        struct Seed
        {
            internal int Kind;
            internal float X, Y, Dx, Dy, Age, Life, Phase, Size, Zone;
            internal bool Splash;
        }

        readonly Seed[] pool = new Seed[Limit];
        readonly Random rng = new Random(43789);
        readonly float[] emit = new float[5];
        static readonly float[] Rate = { 4.2f, 9, 3.2f, 5, 6 };
        internal readonly AstralStrip Strip = new AstralStrip(Limit, 1);
        int count;
        float lastX, lastY;

        float R() => (float)rng.NextDouble();
        internal void Clear()
        {
            count = Strip.Count = 0;
            Array.Clear(emit, 0, emit.Length);
        }

        Seed Spawn(int kind, AstralPose p, float scale, FxConfig fx, AstralMotion motion)
        {
            float side = R() < .5f ? -1 : 1;
            bool split = fx.SplitMode != 0, flip = !fx.SplitWorldLock && p.Mirrored;
            var s = new Seed {
                Kind = kind, Phase = R() * 6.28f, Zone = split && (side > 0) != flip ? 1 : 0,
                X = p.X + side * (.25f + .32f * R()), Y = p.Y + .6f * R(),
                Dx = side * .28f + p.Vx * .11f, Size = (.72f + .52f * R()) * scale
            };
            switch (kind) {
                case FxConfig.AuraDrip:
                    s.Y -= .35f; s.Dy = -.32f; s.Life = .88f;
                    break;
                case FxConfig.AuraFlame:
                    s.Y -= .55f; s.Dy = 1.52f + R(); s.Life = .48f + .34f * R();
                    break;
                case FxConfig.AuraLightning:
                    s.Y += .35f; s.X += side * .48f; s.Life = .14f + .09f * R();
                    break;
                case FxConfig.AuraFrost:
                    s.Y += 1.02f; s.Dx += side * .53f; s.Dy = -.7f - R(); s.Life = 1.22f + R() * .6f;
                    break;
                default:
                    s.Y += .12f; s.Dx += side * (1.06f + R() * .62f); s.Dy = 1.26f + .73f * R();
                    s.Life = 1.35f + .44f * R();
                    break;
            }
            // Retain the original body emitters when a wing is toggled off.
            if (motion != null && motion.Wings.Count != 0 && fx.Design.Visible(side>0?1:0) && fx.Form != AstralForm.Astral &&
                (fx.Form == AstralForm.Eclipse && kind == FxConfig.AuraFlame ||
                 fx.Form == AstralForm.Tempest && (kind == FxConfig.AuraLightning || kind == FxConfig.AuraFrost) ||
                 fx.Form == AstralForm.Tide && kind == FxConfig.AuraDrip ||
                 fx.Form == AstralForm.Blossom && kind == FxConfig.AuraPetals)) {
                int blade = kind == FxConfig.AuraDrip ? 0 : rng.Next(3);
                motion.WingPoint(side>0, blade, .43f + .55f*R(), out float x, out float y);
                s.X = p.X + x;
                s.Y = p.Y + y;
                if (kind == FxConfig.AuraPetals) {
                    s.Size *= 1.43f;
                    s.Dx *= .52f;
                }
                if (kind == FxConfig.AuraFlame) s.Size *= .77f;
            }
            return s;
        }

        internal void Step(AstralPose p, FxConfig fx, float dt, float energy, Floor floor, AstralMotion motion = null)
        {
            if (dt < 0 || dt > .1f || Abs(p.X-lastX) > 6 || Abs(p.Y-lastY) > 6) Clear();
            lastX = p.X; lastY = p.Y;
            if (dt < 0 || dt > .1f) return;
            float scale = fx.AuraScale * .01f;
            float rate = fx.AuraIntensity * .01f * (1 + .78f * energy) * (motion?.Divine.Density??1);
            for (int i = 0; i < Rate.Length; i++) {
                int kind = 1 << i;
                if ((fx.AuraMask & kind) == 0) { emit[i] = 0; continue; }
                emit[i] += Rate[i] * dt * rate;
                while (emit[i] >= 1) {
                    if (count < Limit)
                        pool[count++] = Spawn(kind, p, scale, fx, motion);
                    emit[i]--;
                }
            }
            Strip.Count = 0;
            for (int i = count - 1; i >= 0; i--) {
                ref var s = ref pool[i];
                s.Age += dt;
                if (s.Age >= s.Life || (s.Kind & fx.AuraMask) == 0 || Abs(s.X-p.X)>14 || Abs(s.Y-p.Y)>14) {
                    pool[i] = pool[--count];
                    continue;
                }
                float t = s.Age / s.Life, wave = s.Phase + 6 * t;
                float fade = Min(1, 9*t) * Min(1, (1-t)*2.4f);
                float x = s.X - p.X, y = s.Y - p.Y;
                float w, h, angle;
                int cell;
                switch (s.Kind) {
                    case FxConfig.AuraDrip:
                        if (!s.Splash && dt > 0) {
                            s.Dy -= 17f * dt;
                            float nx = s.X + dt*s.Dx, ny = s.Y + dt*s.Dy;
                            float? hit = floor?.Invoke(s.X, s.Y, nx, ny);
                            s.X = nx; s.Y = hit ?? ny;
                            if (hit.HasValue) {
                                s.Splash = true; s.Age = t = 0; s.Life = .31f;
                            }
                        }
                        x = s.X-p.X; y = s.Y-p.Y;
                        cell = s.Splash ? 1 : 0;
                        w = s.Splash ? .14f+.5f*(1-(1-t)*(1-t)) : .127f;
                        h = s.Splash ? w*(1-.56f*t) : .14f-.012f*s.Dy;
                        angle = s.Splash ? 0 : .13f*s.Dx;
                        if (s.Splash) { y += .36f*h*s.Size; fade = 1-t*t; }
                        break;
                    case FxConfig.AuraFlame:
                        x += s.Dx*s.Age + .105f*(float)Sin(wave*1.6f);
                        y += s.Dy*s.Age;
                        cell = p.Vx > 3 ? 3 : p.Vx < -3 ? 5 : 4;
                        h = (.43f + .15f*(float)Sin(wave))*(1-.5f*t);
                        w = h*(cell == 4 ? .67f : .93f);
                        angle = .22f*(float)Sin(wave*1.5f);
                        fade *= .84f;
                        break;
                    case FxConfig.AuraLightning:
                        cell = 8; w = .64f+.32f*t; h = .48f;
                        angle = s.Phase + (t < .53f ? 0 : .26f);
                        x += s.Dx*s.Age; y += .12f*t;
                        fade *= t > .34f && t < .53f ? .14f : 1;
                        break;
                    case FxConfig.AuraFrost:
                        cell = 2;
                        x += s.Dx*s.Age + .39f*(float)Sin(wave);
                        y += s.Dy*s.Age + .14f*(float)Cos(wave);
                        angle = s.Phase + 2.6f*t;
                        h = .15f+.057f*(float)Cos(wave); w = h*(.72f+.26f*(float)Sin(wave));
                        break;
                    default:
                        cell = s.Phase < 3 ? 6 : 7;
                        x += s.Dx*s.Age + .24f*(float)Sin(wave*1.3f);
                        y += (s.Dy-1.34f*s.Age)*s.Age;
                        angle = wave*.68f + .37f*(float)Sin(wave*2);
                        h = .225f; w = h*(.12f+.88f*Abs((float)Cos(wave)));
                        break;
                }
                float c = s.Size*(float)Cos(angle), sn = s.Size*(float)Sin(angle);
                float u = cell%3/3f, v = (2-cell/3)/3f;
                Strip.Pair(x-w*c,y-w*sn,-h*sn,h*c,u,v,v+1/3f,s.Zone,energy,t,fade);
                Strip.Pair(x+w*c,y+w*sn,-h*sn,h*c,u+1/3f,v,v+1/3f,s.Zone,energy,t,fade);
            }
        }
    }
}
