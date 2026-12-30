using System;
using System.Runtime.InteropServices;
using static System.Math;

namespace StarColor
{
    // A compact, engine-independent vertex stream. astral.vert consumes the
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
        internal bool Danger,Contact, Kill, Boss, Parry, Evade, Binding;
        internal float TargetX,TargetY,LookX,LookY;
        internal bool Focus, Rehearsal;
        internal int ArtFamily,ArtId;
        internal float X, Y, Vx, Vy, Top, Hit, Foot;
        internal bool Sprint, Hurt, Right, Skill, Custom, Swing, Dodging, DodgeStart;
        internal bool Air, Jump2, Dash, Strike, Cast, Charge, Charged, Heavy, Full, Critical, Mirrored;
    }

    internal sealed class AstralMotion
    {
        const int Steps = 18, Jewels = 8;
        internal readonly AstralStrip Wings = new AstralStrip(6, Steps) { Row=FxConfig.WingRow };
        internal readonly Divinity Divine=new Divinity();
        internal readonly AstralStrip OtherWing=new AstralStrip(3,Steps){Row=FxConfig.WingRow};
        internal readonly AstralStrip Crown = new AstralStrip(2, 1) { Row=FxConfig.HaloRow };
        internal readonly AstralStrip Eye = new AstralStrip(1, 12) { Row=FxConfig.EyeRow };
        internal readonly AstralStrip Seal = new AstralStrip(1, 1) { Row=FxConfig.EyeRow };
        // A page is batched across the two back rings and the projected floor ring.
        internal readonly AstralStrip Sigil = new AstralStrip(5, 1), Orbits = new AstralStrip(5, 1);
        internal readonly AstralReactions Reactions = new AstralReactions();
        float landing;
        bool airborne;
        internal readonly AstralStrip Sparks = new AstralStrip(1 + Jewels + 6 * 3 + 5 + 10, 1);
        internal readonly AstralWake Wake = new AstralWake();
        internal float Open { get; private set; }
        internal float Energy { get; private set; }
        float time, lean, lift, fold, burst, sweep, ringAngle, scale, strength, height;
        bool lastJump, lastDash, lastCast, lastStrike, lastDodge;
        float chargeTime, release, focus, orbit;
        int preview;
        AstralForm form;
        internal float Impact { get; private set; }
        internal void ResetAction()
        {
            chargeTime = release = focus = Impact = Open = Energy = burst = height = 0;
            lastJump = lastDash = lastCast = lastStrike = lastDodge = airborne = false;
            landing = 0;
            Divine.Reset();OtherWing.Count=0;
            Reactions.Clear();
        }
        float left, right;
        static float Ease(float from, float to, float rate, float dt) =>
            from + (to - from) * (1f - (float)Exp(-rate * dt));

        internal void Step(AstralPose pose, FxConfig fx, float dt)
        {
            if (dt < 0 || dt > .1f) { Wake.Clear(); ResetAction(); dt = 0; }
            time += dt;
            form = fx.Form;
            scale = fx.AuraScale * .01f;
            strength = fx.AuraIntensity * .01f;
            if (preview!=pose.Preview) {
                ResetAction();
                preview=pose.Preview;
            }
            if (preview!=0 && !pose.Rehearsal) {
                pose.Charged=preview==1;
                pose.Heavy=preview==2;
                pose.Dash=pose.Strike=pose.Cast=pose.Charge=pose.Hurt=pose.Skill=pose.Sprint=false;
                pose.Air=pose.Jump2=pose.Critical=pose.Full=false;
                pose.Vx=pose.Vy=pose.Hit=0;
            }
            if(preview!=0 && !pose.Rehearsal)pose.Contact=pose.Evade=pose.Parry=pose.Binding=pose.Kill=pose.Boss=false;
            bool linked = fx.AuraActionBoost || preview!=0;
            // A dodge starts an animation. Only a confirmed counter supplies Evade.
            pose.Dodging &= linked && preview==0;
            pose.DodgeStart=pose.Dodging && !lastDodge;
            lastDodge=pose.Dodging;
            pose.Dash |= pose.Dodging;
            pose.Swing=linked && preview==0 && (pose.Swing || pose.Strike && !lastStrike && !pose.Heavy);
            Divine.Step(pose,fx,dt);
            var design=fx.Design;
            form=Divine.Form;
            bool resting = Divine.OldGod && Divine.State==0;
            bool full = linked && pose.Full && !resting, critical = linked && pose.Critical && !resting;
            bool dash = linked && pose.Dash;
            if(design.Has(2) && (pose.Contact || pose.Parry || pose.Evade))burst=pose.Kill || pose.Parry || pose.Evade?1:.75f;
            if (!linked) burst = 0;
            else if (pose.Jump2 && !lastJump || pose.Cast && !lastCast || pose.Heavy)
                burst = 1f;
            else if (pose.Swing) burst=Max(burst,.28f+.66f*Divine.Flurry);
            else if (dash && !lastDash) burst = Max(burst, .54f);
            lastJump = pose.Jump2; lastDash = pose.Dash; lastCast = pose.Cast;
            lastStrike = pose.Strike;
            float power = linked ? Max(burst, Max(pose.Hit, pose.Charge || pose.Charged || pose.Cast ? .88f :
                critical ? .75f : full ? .53f : dash ? .5f : 0)) : 0;
            power=Max(power,Divine.Flurry*.79f);
            Energy = Ease(Energy, power, power > Energy ? 48 : 7, dt);
            burst = Max(0, burst - 2.25f * dt);
            float move = linked ? Min(1, Abs(pose.Vx) * .089f) : 0;
            float target = dash ? 1 : move * (pose.Air ? .24f : .63f);
            fold = Ease(fold, target, dash ? 25 : 9, dt);
            lean = Ease(lean, linked ? Max(-1, Min(1, pose.Vx * .078f)) : 0, 10, dt);
            lift = Ease(lift, linked && pose.Air ? (pose.Vy > 0 ? 1f : .55f) : 0, 12, dt);
            sweep += dt * (1.65f + 2.15f * lift + move + Energy);
            float spin = form == AstralForm.Tempest ? 2.35f : form == AstralForm.Tide ? -.7f :
                         form == AstralForm.Blossom ? .52f : form == AstralForm.Chronos ? -1.9f :
                         form == AstralForm.Luna ? .46f : form == AstralForm.Wraith ? -.53f : 1f;
            ringAngle += dt * Divine.Spin * spin * (.082f + Energy * .88f + (critical ? .45f : 0));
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
            if(Divine.Eye>=0 && release<=.22f && !charging)eye=Divine.Eye;
            bool glance=resting && linked && preview==0 && !charging && release<=0;
            if(glance)eye=Max(eye,pose.Cast?.8f:pose.Custom && Divine.Flurry==0?.62f:dash?.47f:0);
            if(!charging && release<=0 && Divine.Flurry>0)eye+=(1-eye)*Divine.Flurry;
            float eyeRate=Divine.State<0 || (glance || Divine.Flurry>0) && eye>Open?21:3000f/design.V[135+Divine.State*10+8];
            Open = Ease(Open,eye,release>0?75:Divine.State>=0?eyeRate:eye>Open?21:13,dt);
            if (height == 0) height = pose.Top;
            height = Ease(height, pose.Top, 10, dt);
            bool split = fx.SplitMode != FxConfig.SplitOff;
            left = split && !fx.SplitWorldLock && pose.Mirrored ? 1 : 0;
            right = split ? 1 - left : 0;
            Sparks.Count = Wings.Count = Eye.Count = Seal.Count = Crown.Count = Sigil.Count = Orbits.Count = 0;
            Reactions.Step(pose,fx,dt,Divine);
            if ((fx.AuraMask & FxConfig.Rings) != 0) {
                landing = airborne && !pose.Air ? 1 : Max(0,landing-2.6f*dt);
                airborne = pose.Air;
                orbit += dt * Divine.Spin * (.078f + .54f * focus + 1.45f * Impact);
                Background(fx, pose);
            }
            int start=Sparks.Count;
            if ((fx.AuraMask & FxConfig.AuraHalo)!=0 && design.Visible(2)) {
                form=design.Shape(2,Divine.Form);Sparks.Row=FxConfig.HaloRow;Astrolabe(critical);
                Pulse(Crown,design.Gain(2));
                Divine.Adjust(Crown,0,Crown.Count,2,fx,0,.5f);Divine.Adjust(Sparks,start,Sparks.Count,2,fx,0,.5f);
            }
            start=Sparks.Count;
            if ((fx.AuraMask & FxConfig.AuraEye)!=0 && design.Visible(3)) {
                Sparks.Row=FxConfig.EyeRow;Oracle(resting && pose.Full);
                Pulse(Eye,design.Gain(3));
                float cy=height+.48f*scale;
                Divine.Adjust(Eye,0,Eye.Count,3,fx,0,cy);Divine.Adjust(Seal,0,Seal.Count,3,fx,0,cy);
                Divine.Adjust(Sparks,start,Sparks.Count,3,fx,0,cy);
            }
            OtherWing.Count=0;
            if ((fx.AuraMask & FxConfig.AuraWings)!=0) { Sparks.Row=FxConfig.WingRow; FeatherFan(fx); }
            Divine.Attach(this,fx,pose,dt);
            if ((fx.AuraMask & FxConfig.AuraTrail) != 0) {
                Sparks.Row=FxConfig.TrailRow;
                Wake.Step(pose.X, pose.Y, dt, scale, strength, Energy*design.Gain(4), split,Divine.Resonance);
                WakeStars();
            }
            else Wake.Clear();
            bool protect=design.Has(8);
            // The large overlapping layers yield to the weapon and to the silhouette during a reveal.
            bool myth=fx.Form>=AstralForm.Rlyeh;
            float reveal=myth && (Divine.State==3 || Divine.State==5)?1:0;
            float fade=Divine.Weight*(1-.18f*reveal);
            Divine.Dim(Wings,fade,protect);Divine.Dim(OtherWing,fade,protect);
            Divine.Dim(Sparks,fade,protect);Divine.Dim(Crown,fade*(design.Has(32)?1-.34f*Impact:1),protect);
            Divine.Dim(Sigil,fade,protect);Divine.Dim(Orbits,fade,protect);
            Divine.Dim(Divine.Rear,fade,protect);Divine.Dim(Divine.Front,fade*Divine.Safety,protect);
            Divine.Dim(Divine.Mechanism,fade,protect);Divine.Dim(Divine.Dream,fade,protect);
            Divine.Dim(Divine.Impacts,fade,protect);
            Divine.Dim(Divine.Visions,fade,protect);Divine.Dim(Reactions.Veil,fade*Divine.Safety,false);
            Divine.Dim(Reactions.Spray,fade*Divine.Safety,protect,myth?design.V[AstralDesign.Ceiling]*.0085f:0);
            Divine.Dim(Wake.Strip,fade,protect);
            Divine.Dim(Eye,fade,false);Divine.Dim(Seal,fade,false);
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
        // Repose curves use the same three painted feathers and pivot as the attack pose.
        // Blend their roots, tip angles and reach separately so they nest instead of shrinking flat.
        void Stow(int blade,float open,ref float span,ref float fan,ref float bow,ref float breadth,ref float flutter){
            float rest=Divine.Rest*Min(1,Max(0,(1.1f-open)/.44f));
            float tuck=Max(1-open/.66f,Max(rest,.74f*focus))*(1-Impact);
            if(tuck<=0)return;
            float delay=(blade-1)*.31f;
            tuck+=delay*tuck*(1-tuck);
            float breath=(float)Sin(time*1.47f-.43f*blade);
            float length,angle,curve;
            switch(form){
                case AstralForm.Rlyeh: // Fins coil back up toward the crown.
                    length=1.78f-.35f*blade;angle=.39f-.32f*blade;curve=1.05f-.14f*blade+.12f*breath;break;
                case AstralForm.Gate: // A tight constellation of three separate orbits.
                    length=1.24f-.13f*blade+.08f*breath;angle=1.35f-.72f*blade+.12f*breath;curve=-.16f;break;
                case AstralForm.Chaos: // Stack the rigid blades in a narrow upright guard.
                    length=1.84f-.34f*blade;angle=1.43f-.24f*blade;curve=-.12f+.026f*breath;break;
                case AstralForm.Forest: // Upper boughs embrace the crown, lower twigs hang down.
                    length=1.93f-.46f*blade;angle=.65f-.50f*blade;curve=.71f-.39f*blade+.07f*breath;break;
                case AstralForm.Nucleus: // Three rotating arms draw inward to the core.
                    length=1.03f-.13f*blade+.12f*breath;angle=.71f-.51f*blade+.19f*breath;curve=.66f+.17f*breath;break;
                default:return;
            }
            float size=Min(1,.77f+.35f*open);
            span+=(length*size*scale-span)*tuck;
            fan+=(angle-fan)*tuck;bow+=(curve-bow)*tuck;
            breadth*=1+.22f*tuck;flutter*=1-.66f*tuck;
        }
        void FeatherFan(FxConfig fx)
        {
            Wings.Count = 0;
            for (int blade = 2; blade >= 0; blade--)
            for (int side = -1; side <= 1; side += 2)
            {
                int part=side<0?0:1,first=Wings.Count,stars=Sparks.Count;
                form=fx.Design.Shape(part,Divine.Form);
                float wind = lean * side;
                float phase = sweep - .62f * blade;
                float fan = blade == 0 ? .49f : blade == 1 ? .10f : -.285f;
                float reach = 3.04f - .39f * blade, breadth = 1, bow = 0, flutter = .048f;
                switch (form) {
                    case AstralForm.Rlyeh:
                        fan=.63f-.32f*blade;reach=3.43f-.32f*blade;breadth=1.63f;bow=-.54f+.33f*(float)Sin(phase)+.48f*Impact;flutter=.17f;break;
                    case AstralForm.Gate:
                        fan=.91f-.8f*blade+.25f*(float)Sin(phase*.65f);reach=3+.49f*(float)Cos(phase);breadth=1.44f;bow=.31f*(float)Sin(phase);break;
                    case AstralForm.Chaos:
                        fan=1.27f-.36f*blade-.53f*Impact*blade;reach=3.15f-.19f*blade;bow=-.34f;breadth=1.36f;flutter=.023f;break;
                    case AstralForm.Forest:
                        fan=1.25f-.74f*blade;reach=3.62f-.27f*blade;bow=-.34f*(blade-1)+.12f*(float)Cos(phase);breadth=1.43f;flutter=.085f;break;
                    case AstralForm.Nucleus:
                        fan=.85f-.58f*blade+.25f*(float)Sin(2*phase);bow=.48f*(float)Cos(phase)-.23f;reach=3.3f-.23f*blade;breadth=1.39f;flutter=.14f;break;
                    case AstralForm.Luna:
                        // A high butterfly wing, a rounded hindwing and a narrow pendulum tail.
                        phase *= 1.84f;
                        fan = blade == 0 ? .83f : blade == 1 ? .1f : -.49f;
                        flutter = blade == 2 ? .16f : .105f;
                        reach = blade == 0 ? 3.43f : blade == 1 ? 2.68f : 2.33f;
                        breadth = blade == 2 ? 1.21f : 2.12f;
                        bow = blade == 2 ? -.29f : .12f*(float)Cos(phase);
                        break;
                    case AstralForm.Wyrm:
                        fan = 1.06f-.56f*blade+.19f*focus;
                        bow = -.33f+.31f*Impact;
                        reach = 3.66f-.54f*blade;
                        breadth = 1.45f; flutter = .036f;
                        break;
                    case AstralForm.Chronos:
                        // Rigid feather blades open like escapement hands.
                        fan = .47f-.45f*blade + (1-blade)*(.13f*(float)Sin(phase)+.34f*Impact-.19f*focus);
                        reach = blade==1 ? 3.72f : 2.52f;
                        breadth = 1.12f; flutter = .008f;
                        break;
                    case AstralForm.Wraith:
                        phase = phase*1.24f + blade*.23f;
                        fan = .73f-.31f*blade;
                        reach = 3.25f-.21f*blade;
                        breadth = 1.04f; flutter = .11f;
                        bow = -.59f + .24f*(float)Sin(phase) + .44f*Impact;
                        break;
                    case AstralForm.Plume:
                        fan = (1.27f-.66f*blade)*(1-.26f*focus);
                        reach = 3.35f-.26f*blade;
                        breadth = 1.86f; flutter = .073f;
                        bow = -.07f-.13f*blade+.16f*Impact;
                        break;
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
                float response=fx.Design.Gain(part);
                fan += response*(lift * (.14f - .052f * blade) + Energy * (.115f - .086f * blade));
                float span = reach * scale * (1 + response*(.13f * lift + .24f * Energy - .25f * focus + .26f * Impact + Divine.ContactWave*.14f));
                float open=Divine.Spread*fx.Design.V[129+part]*.01f;
                open*=1+response*Divine.Flurry*(Divine.OldGod && Divine.State==0?.52f:.15f)*(1-focus);
                span*=Min(1.34f,.6f+.4f*open)*(1-.34f*Divine.Bind);
                fan=fan*Min(1.45f,open)*(1-Divine.Bind)+Divine.Bind*(1.21f-.31f*blade);
                bow-=Divine.Bind*2.44f;
                if(Divine.OldGod && form>=AstralForm.Rlyeh)
                    Stow(blade,open,ref span,ref fan,ref bow,ref breadth,ref flutter);
                float forward = Max(0, wind);
                float width = span * (1 - fold * (.25f + .5f * forward));
                float thick = span * breadth * (1 - .51f * fold);
                float alpha = (.68f + .09f * (2 - blade) + .14f * Energy) *
                    (1 - .69f * fold * forward) * (.57f + .43f * strength);
                alpha*=1-.21f*Divine.Sleep;
                float dy = ((RowBottom[blade] - RowTop[blade]) * .5f) / 1120f * thick;
                float pivot = (Root[blade] - (RowBottom[blade] + RowTop[blade]) * .5f) / 1120f * thick;
                bool modern = form >= AstralForm.Luna;
                float bottom = 1 - RowBottom[blade]/1254f, top = 1 - RowTop[blade]/1254f;
                if (modern) {
                    bottom=1-(blade*200+198)/1024f; top=1-(blade*200+2)/1024f;
                    dy=.104f*thick; pivot=0;
                }
                for (int i = 0; i <= Steps; i++)
                {
                    float u = (float)i / Steps;
                    float along = modern ? (u-.069f)/.91f : (u * 1254f - 115f) / 1120f;
                    float bend = (float)Sin(phase - 1.85f * along);
                    float angle = fan + (flutter + .085f * lift) * bend + bow * along * (1 - fold)
                        - fold * (fan * .59f + .08f) - .053f * wind;
                    float cos = (float)Cos(angle), sin = (float)Sin(angle);
                    float curl = (.073f + .046f * blade) * (float)Sin(phase * 1.28f - along * 3.5f);
                    float length = width * along;
                    float x = side * (.12f * scale + length * cos - pivot * sin);
                    float y = .22f + (.12f - .11f * blade) * scale + length * sin + pivot * cos
                            + along * along * curl * scale;
                    Wings.Pair(x, y, -side * sin * dy, cos * dy, u, bottom, top, side < 0 ? left : right, Energy, u, alpha);
                    if (i == Steps) {
                        float tip = modern ? 0 : dy * (blade == 0 ? .88f : .93f);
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
                if(fx.Design.WingPainted(part)){
                    float row=(11+part)*.0005f;
                    for(int j=first;j<Wings.Count;j++)Wings.Vertices[j].Z=row;
                    for(int j=stars;j<Sparks.Count;j++)Sparks.Vertices[j].Z=row;
                }
                Divine.Adjust(Wings,first,Wings.Count,part,fx,0,.2f);
                Divine.Adjust(Sparks,stars,Sparks.Count,part,fx,0,.2f);
                if(side==1 && fx.Design.Separate){
                    Array.Copy(Wings.Vertices,first,OtherWing.Vertices,OtherWing.Count,Wings.Count-first);
                    OtherWing.Count+=Wings.Count-first;
                    for(int j=first;j<Wings.Count;j++)Wings.Vertices[j].Opacity=0;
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
            float halo = (.63f + .37f * strength) * (1 - .34f * fold) * (1-.32f*Divine.Sleep);
            if(Divine.OldGod && form>=AstralForm.Rlyeh)r*=1-.23f*Divine.Rest;
            float split = (left + right) * .5f;
            float tilt = 0, squash = 1;
            switch (form) {
                case AstralForm.Luna:
                    r *= .81f+.08f*focus; cy = eyeY-.22f*scale;
                    squash = .29f+.17f*Impact; tilt=.12f*(float)Sin(time*1.65f);
                    break;
                case AstralForm.Wyrm:
                    r *= .94f+.13f*Impact; cy=eyeY-r*.66f;
                    break;
                case AstralForm.Chronos:
                    r *= 1.04f; squash=.49f+.12f*Impact; tilt=.49f-.21f*focus;
                    break;
                case AstralForm.Wraith:
                    cy = eyeY + .13f*scale; r *= .83f; squash=.38f;
                    tilt=.21f*(float)Cos(time*1.5f);
                    break;
                case AstralForm.Plume:
                    r *= 1.18f; cy = .21f; squash=.91f;
                    break;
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
            if (form == AstralForm.Tempest || form == AstralForm.Chronos) {
                Crown.Quad(0,cy,r,-ringAngle,split,Energy,(.56f+.22f*Energy)*halo);
                Incline(Crown, 4, cy, squash, -tilt);
            }
        }

        void Ring(int id, int row, float y, float r, float angle, float opacity, float squash = 1)
        {
            bool extended = id >= 4;
            var strip = extended ? Orbits : Sigil;
            int side = extended ? 3 : 2;
            int tile = extended ? id-4 : id;
            int first = strip.Count;
            strip.Row = row;
            strip.Quad(0,y,r,angle,(left+right)*.5f,Energy,opacity,
                (tile%side+.5f)/side,1-(tile/side+.5f)/side,.494f/side);
            if (squash != 1) Incline(strip,first,y,squash,0);
        }

        void Background(FxConfig fx, AstralPose pose)
        {
            int pattern=Divine.Ring>=0?Divine.Ring:fx.Sigil;
            float size = fx.SigilSize * .01f * scale;
            float y = .31f + .06f * (float)Sin(time*1.15f);
            float angle = pattern==1 ? orbit : pattern==2 ? .11f*(float)Sin(orbit*1.41f) : -orbit;
            float a = (.69f+(.26f*focus+.56f*Impact+.28f*Divine.Resonance)*fx.Design.Gain(5)) * (1-.43f*fold);
            if (form != AstralForm.Astral) a *= 1 - .19f*focus - .27f*Impact;
            a*=1-.18f*Divine.Rest-.54f*Divine.Sleep;
            float r = size*(2.97f + .08f*(float)Sin(time*1.82f) - .41f*focus + .62f*Impact);
            if ((fx.AuraMask & FxConfig.AuraSigil)!=0) {
                float outer = fx.SigilOpacity*.01f*a;
                Ring(pattern,FxConfig.SigilRow,y,r,angle,outer);
                if (release>0) {
                    float life = release/.56f;
                    Ring(pattern,FxConfig.SigilRow,y,size*(2.24f+2.53f*(1-life*life)),-angle,outer*.8f*life*life);
                }
            }
            if ((fx.AuraMask & FxConfig.AuraInner)!=0)
                Ring(fx.Inner,FxConfig.InnerRow,y,r*fx.InnerSize*.01f,
                     (pattern==1?-1:1)*orbit*1.73f+.38f,fx.InnerOpacity*.01f*a*(1+(fx.Design.Gain(6)-1)*.45f*Energy));
            if ((fx.AuraMask & FxConfig.AuraGround)!=0 && !pose.Air) {
                float radius = fx.GroundSize*.0155f*scale*(1+.07f*(float)Sin(time*2.4f)+.18f*Energy*fx.Design.Gain(7));
                float alpha = fx.GroundOpacity*.01f*(.83f+.17f*Energy);
                Ring(fx.Ground,FxConfig.GroundRow,pose.Foot,radius,-orbit*2.3f,alpha,.24f);
                if (landing>0) Ring(fx.Ground,FxConfig.GroundRow,pose.Foot,radius*(1.8f-.8f*landing),
                                    orbit,landing*alpha,.24f);
            }
        }

        void Pulse(AstralStrip strip,float response){
            if(response==1 || strip.Count==0)return;
            float y=0;
            for(int i=0;i<strip.Count;i++)y+=strip.Vertices[i].Y;
            y/=strip.Count;
            float scale=1+.23f*(response-1)*Energy;
            for(int i=0;i<strip.Count;i++){
                ref var v=ref strip.Vertices[i];v.X*=scale;v.Y=y+(v.Y-y)*scale;
                v.Energy=(byte)Min(255,v.Energy*response);
            }
        }
        void Oracle(bool storedSilk)
        {
            float split = (left+right)*.5f;
            // Premultiplied artwork: fade the seal, iris and silk glint together.
            float clarity=Open*Open*(3-2*Open);
            float visibility=.18f+.82f*clarity;
            float alpha = Min(1,.56f+.44f*strength)*visibility;
            float y = height + (.48f + .21f*focus + .47f*Impact)*scale + .055f*(float)Sin(time*2.15f);
            float reveal = Max(0,Min(1,(Open-.1f)*2.8f));
            if (reveal < 1) {
                float w = scale*(.94f+.04f*(float)Sin(time*1.85f)+.21f*focus);
                Seal.Pair(-w,y,0,.39f*w,0,0,1,split,focus*clarity,0,(1-reveal)*alpha);
                Seal.Pair(w,y,0,.39f*w,1,0,1,split,focus*clarity,1,(1-reveal)*alpha);
                float pulse=storedSilk?.5f+.5f*(float)Sin(time*2.2f):0;
                float glint=storedSilk?.32f*w*(float)Sin(time*1.51f):0;
                float size=storedSilk?.14f+.11f*pulse:Divine.OldGod?.11f:.22f;
                Sparks.Quad(glint,y,scale*(size+.12f*focus),0,split,Max(focus,pulse)*visibility,
                            visibility*(1-reveal)*(Divine.OldGod?.39f+.56f*pulse:.86f),.25f,.75f,.243f);
            }
            if (reveal > 0) {
                float wide = (1.05f + .32f*Open + .51f*Impact)*scale;
                for (int i=0; i<=12; i++) {
                    float u = i/12f, x = u*2-1;
                    float lid = .54f+.46f*Open + (1-Open)*x*x*.2f;
                    Eye.Pair(x*wide,y-.041f*scale*x*x,0,.515f*wide*lid,
                             u,.482f,1,split,Max(Impact,Divine.Contract)*clarity,u,reveal*alpha);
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
                Sparks.Quad(x,y+dy,scale*(.12f+.18f*Impact),theta,split,Impact,intensity*visibility,.25f,.75f,.244f);
            }
        }
    }
}
