using System.Collections.Generic;
using TeamCherry.Localization;
using UnityEngine;
using Meter = SilkHealthBars.EnemyMonitor.Meter;
using Enemy = SilkHealthBars.EnemyMonitor.Enemy;

namespace SilkHealthBars
{
    internal sealed class HealthHud
    {
        static readonly Rect Crest = new(0, 0, 480, 290), Rail = new(480, 0, 303, 290), Tip = new(783, 0, 303, 290);
        static readonly Rect Silk = new(39, 310, 1009, 34), Elite = new(0, 362, 290, 60), Small = new(300, 362, 160, 32);
        static readonly Rect Marker = new(470, 362, 40, 32), Point = new(516, 362, 16, 32), Gems = new(540, 362, 80, 32);
        static readonly Rect Red = new(631, 362.5f, 198, 23), Solid = new(855, 370, 8, 8);
        const float Art = .112f;
        readonly Placement placement = new();
        BarCanvas layer;

        internal void Prepare()
        {
            if (layer) return;
            layer = BarCanvas.Create();
            layer.Hide();
        }

        internal void Hide() { if (layer) layer.Hide(); }
        internal void Destroy()
        {
            if (!layer) return;
            layer.Hide();
            UnityEngine.Object.Destroy(layer.transform.parent.gameObject);
            layer = null;
        }

        internal void Draw(EnemyMonitor enemies, Options settings, Rect viewport, float scale, Font font, double now)
        {
            int count = enemies.Bosses.Count;
            if (count + enemies.Normal.Count + enemies.Elites.Count == 0) { Hide(); return; }
            if (!layer) layer = BarCanvas.Create();
            layer.Begin(viewport, scale, font);
            placement.Begin();
            float w = viewport.width / scale, h = viewport.height / scale;
            var (x, y) = Placement.Anchor(settings.Anchor, w, h, count);
            if (count > 0) placement.Reserve(x, y, 93, 20);
            int duration = settings.Duration(Tier.Elite);
            foreach (Enemy target in enemies.Elites) Floating(target, w, h, now, true, target.Health.Recent(now, duration));
            foreach (Enemy target in enemies.Normal) Floating(target, w, h, now, false, false);
            if (count > 0) Boss(enemies.Bosses, enemies.Focus, x, y, now);
            layer.End();
        }

        void Floating(Enemy target, float w, float h, double now, bool elite, bool numeric)
        {
            var (x, y) = placement.Place(target.X, target.Y, w, h, elite, numeric);
            float a = target.Alpha;
            if (elite)
            {
                layer.Stamp(Elite, x - 29, y - 6, 58, 12, a);
                if (numeric) layer.Caption(target.Health.Value, x - 23, y - 10, 50, 7.8f, TextAnchor.MiddleCenter, a, 0xF1F7F2);
            }
            else layer.Stamp(Small, x - 16, y - 3.2f, 32, 6.4f, a);
            Fill(target, x - (elite ? 15 : 14), y, elite ? 37 : 28, elite ? 4.3f : 2.7f, now, Red);
        }

        void Fill(Meter enemy, float left, float y, float width, float height, double now, Rect texture)
        {
            float ratio = enemy.Health.Fraction, tail = enemy.Health.Trail(now);
            if (tail > ratio)
                layer.Stamp(Solid, left + width * ratio, y - height / 2, width * (tail - ratio), height, enemy.Alpha, 0xF2C084);
            layer.Stamp(texture, left, y - height / 2, width, height, enemy.Alpha, fraction: ratio);
        }

        void Boss(List<Meter> bosses, int index, float x, float y, double now)
        {
            Meter main = bosses[index];
            float a = main.Alpha;
            float join = x - 92 + 480 * Art, tip = x + 92 - 303 * Art, top = y - 145 * Art;
            layer.Stamp(Crest, x - 92, top, 480 * Art, 290 * Art, a);
            layer.Stamp(Rail, join - .09f, top, tip - join + .18f, 290 * Art, a);
            layer.Stamp(Tip, tip, top, 303 * Art, 290 * Art, a);
            float l = x - 92 + 258 * Art, width = 184 - (258 + 94) * Art;
            Fill(main, l, y + .035f, width, 5.09f, now, Silk);
            if (main.Health.Fraction < .997f)
                layer.Stamp(Point, l + width * main.Health.Fraction - 1, y - 2.65f, 2, 5.3f, a);
            string name = main.Title(bosses.Count > 1 ? index + 1 : 0, Language.CurrentLanguage());
            layer.Caption(name, x - 46, y - 11.8f, 70, 9.2f, TextAnchor.MiddleLeft, a, 0xFFEDC6);
            layer.Caption(main.Health.Value, x + 26, y - 11.8f, 45, 8.75f, TextAnchor.MiddleRight, a, 0xFFDAA5);
            if (bosses.Count == 1)
            {
                layer.Stamp(Gems, x, y + 1.9f, 16, 6.4f, a);
                return;
            }
            if (main.X >= 0 && main.Health.Recent(now, 650))
                layer.Stamp(Marker, main.X - 4, Mathf.Max(1, main.Y - 6), 8, 6.4f, a);
            int rows = Placement.Rows(bosses.Count);
            int columns = (bosses.Count + rows - 1) / rows;
            float pitch = Mathf.Min(34, 126f / columns);
            for (int i = 0; i < bosses.Count; i++)
            {
                int row = i / columns, n = Mathf.Min(columns, bosses.Count - row * columns);
                float cx = x + 11 + (i % columns - (n - 1) * .5f) * pitch;
                float cy = y + 10.2f + row * 6.2f;
                float w = pitch * .84f, left = cx - w / 2;
                Meter other = bosses[i];
                float opacity = other.Alpha;
                layer.Stamp(Solid, left - .65f, cy - 2.25f, w + 1.3f, 4.5f, opacity, i == index ? 0xFFEDC6u : 0x946B56u);
                layer.Stamp(Solid, left, cy - 1.6f, w, 3.2f, opacity, 0x402331);
                Fill(other, left, cy, w, 2.6f, now, Red);
                if (i == index) layer.Stamp(Point, cx - 1.5f, cy - 3.9f, 3, 3.4f, opacity);
            }
        }
    }
}
