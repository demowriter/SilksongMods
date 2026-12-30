using static System.Math;

namespace StarColor
{
    // Store world-space samples, not a stretched quad parented to the facing
    // direction. A short stationary interval consumes the tail even at rest.
    internal sealed class AstralWake
    {
        const int Capacity = 64;
        struct Point { internal float X, Y, Time; }
        readonly Point[] points = new Point[Capacity];
        internal readonly AstralStrip Strip = new AstralStrip(1, Capacity - 1) { Row=FxConfig.TrailRow };
        int first, count;
        float time;
        public void Clear() { first = count = Strip.Count = 0; time = 0; }

        internal void Step(float x, float y, float dt, float size, float intensity, float pulse, bool split,float resonance=0)
        {
            time += dt;
            Strip.Count = 0;
            float life = .39f+.18f*resonance;
            float limit = (5.9f+2*resonance) * size;
            while (count > 0 && time - points[(first + count - 1) % Capacity].Time > life) count--;
            if (count > 0)
            {
                float dx = x - points[first].X, dy = y - points[first].Y;
                float d2 = dx * dx + dy * dy;
                if (d2 > 16f) Clear();
                // Keep the head live for smooth sub-frame motion, but only
                // insert another sample when it travels a useful distance.
                else if (count == 1 || d2 > .00001f)
                {
                    var old = points[(first + 1) % Capacity];
                    float ax = x - old.X, ay = y - old.Y;
                    if (count == 1 || ax * ax + ay * ay > .009f || time - old.Time > .033f)
                    {
                        first = (first + Capacity - 1) % Capacity;
                        count = Min(Capacity, count + 1);
                    }
                }
            }
            if (count == 0) count = 1;
            points[first] = new Point { X = x, Y = y, Time = time };
            if (count < 2) return;
            // The complete tapered art must fit the *current* path, even
            // in the first frames of a jump when the history is very short.
            float length = 0;
            for (int i = 1; i < count && length < limit; i++)
            {
                Point a = points[(first + i - 1) % Capacity], b = points[(first + i) % Capacity];
                float dx = a.X - b.X, dy = a.Y - b.Y;
                length += (float)Sqrt(dx * dx + dy * dy);
            }
            if (length < .16f || count < 3) return;
            limit = Min(limit, length);
            float volume = Min(1, length / (2.5f * size));
            float distance = 0, nx = 0, ny = 0;
            for (int i = 0; i < count; i++)
            {
                Point a = points[(first + i) % Capacity];
                Point b = points[(first + Min(i + 1, count - 1)) % Capacity];
                float dx = a.X - b.X, dy = a.Y - b.Y;
                float len = (float)Sqrt(dx * dx + dy * dy);
                float span = Min(1, distance / limit);
                float fade = 1 - span;
                float width = (.72f + .17f * pulse) * size * (.32f + .68f * volume) * (.46f + .54f * fade);
                // Pinch at a reversal so the two triangle strips cannot form
                // a screen-wide bow tie. Retain the previous fading arc.
                if (len > .0001f)
                {
                    float tx = -dy / len, ty = dx / len;
                    if (i > 0 && nx * tx + ny * ty < -.38f) width = 0;
                    nx = tx; ny = ty;
                }
                float wave = (float)Sin(17f * time - span * 9f) * span * .11f * size;
                float ageFade = Min(1, Max(0, (life - (time - a.Time)) * 7f));
                float alpha = Min(1, distance / (.31f * size)) * Min(1, fade * 3f) * ageFade *
                    (.45f + .55f * volume) *
                    (.58f + .31f * intensity) * (.87f + .13f * pulse);
                if (i == count - 1) alpha = 0;
                Strip.Pair(a.X - x + wave * nx, a.Y - y + .08f + wave * ny,
                    nx * width, ny * width, .972f - span * .96f, .096f, .427f, split ? span : 0,
                    pulse, span, alpha);
                if (span >= 1) break;
                distance += len;
            }
            if (Strip.Count < 6) Strip.Count = 0;
        }
    }
}
