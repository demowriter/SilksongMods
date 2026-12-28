using System;
using System.Globalization;

namespace SilkHealthBars
{
    internal enum Tier { Normal, Elite, Boss }
    internal enum Mode { Hidden, Always, AfterHit }
    internal enum Setting { Enabled, NormalMode, NormalTime, EliteMode, EliteTime, BossMode, BossTime, Anchor, Scale }

    internal sealed class Options
    {
        internal const int Count = 9;
        static readonly int[] Defaults = { 1, 2, 500, 2, 500, 1, 500, 4, 100 };
        static readonly int[] Min = { 0, 0, 100, 0, 100, 0, 100, 0, 75 };
        static readonly int[] Max = { 1, 2, 5000, 2, 5000, 2, 5000, 5, 150 };
        static readonly int[] Step = { 1, 1, 100, 1, 100, 1, 100, 1, 5 };
        static readonly string[] LabelsZh = { "怪物血条", "小怪", "小怪显示时长", "精英", "精英显示时长",
            "首领", "首领显示时长", "首领血条位置", "血条大小" };
        static readonly string[] LabelsEn = { "Enemy health bars", "Enemies", "Enemy duration", "Elites", "Elite duration",
            "Bosses", "Boss duration", "Boss position", "Bar size" };
        static readonly string[] ModesZh = { "隐藏", "常驻", "击中后" };
        static readonly string[] ModesEn = { "Hidden", "Always", "On hit" };
        static readonly string[] AnchorsZh = { "左上", "上中", "右上", "左下", "下中", "右下" };
        static readonly string[] AnchorsEn = { "Top left", "Top center", "Top right", "Bottom left", "Bottom center", "Bottom right" };
        readonly int[] values = (int[])Defaults.Clone();

        internal static string Label(Setting key, bool zh) => (zh ? LabelsZh : LabelsEn)[(int)key];
        internal int this[Setting key] => values[(int)key];
        internal Mode Display(Tier tier) => (Mode)values[1 + 2 * (int)tier];
        internal int Duration(Tier tier) => values[2 + 2 * (int)tier];
        internal int Anchor => this[Setting.Anchor];
        internal float Scale => this[Setting.Scale] / 100f;
        internal bool Active => values[0] != 0 && AnyVisible;
        bool AnyVisible => (values[1] | values[3] | values[5]) != 0;

        internal void Load(Setting key, int raw)
        {
            int i = (int)key;
            int n = Math.Min(Max[i], Math.Max(Min[i], raw));
            values[i] = Min[i] + ((n - Min[i] + Step[i] / 2) / Step[i]) * Step[i];
        }

        internal void Change(Setting key, int direction)
        {
            int i = (int)key;
            int next = values[i] + Math.Sign(direction) * Step[i];
            values[i] = next < Min[i] ? Max[i] : next > Max[i] ? Min[i] : next;
            if (key == Setting.Enabled && values[0] == 1 && !AnyVisible)
                foreach (int k in new[] { 1, 3, 5 }) values[k] = Defaults[k];
        }

        internal string Format(Setting key, bool zh)
        {
            int value = this[key];
            switch (key)
            {
                case Setting.Enabled: return value == 1 ? (zh ? "开启" : "On") : (zh ? "关闭" : "Off");
                case Setting.Anchor: return (zh ? AnchorsZh : AnchorsEn)[value];
                case Setting.Scale: return value + "%";
                case Setting.NormalTime:
                case Setting.EliteTime:
                case Setting.BossTime:
                    return (value / 1000f).ToString("0.0", CultureInfo.InvariantCulture) + (zh ? " 秒" : " s");
                default: return (zh ? ModesZh : ModesEn)[value];
            }
        }

        internal static string Hint(Setting key, bool zh)
        {
            switch (key)
            {
                case Setting.NormalTime:
                case Setting.EliteTime:
                case Setting.BossTime:
                    return zh ? "击中后开始计时，连续命中会重新计时。" : "Every hit restarts the display timer.";
                case Setting.EliteMode:
                    return zh ? "精英的血量数字仅在受击后短暂显示。" : "Elite health numbers appear briefly after a hit.";
                case Setting.BossMode:
                    return zh ? "同时面对多个首领时，主血条跟随最近击中的目标。" : "The last boss you hit takes the main bar.";
                case Setting.Anchor:
                    return zh ? "左上方会为角色的血量和丝轴留出空间。" : "The top left position leaves space for your health and silk.";
                case Setting.Scale:
                    return zh ? "同时调整头顶血条和首领血条的比例。" : "Scales overhead and boss health bars together.";
                case Setting.NormalMode:
                    return zh ? "小怪在头顶显示细血条，离开视野后隐藏。" : "Small health bars follow visible enemies.";
                default:
                    return zh ? "关闭时保留各类血条的设置。" : "Turning this off keeps each bar's settings.";
            }
        }
    }
}
