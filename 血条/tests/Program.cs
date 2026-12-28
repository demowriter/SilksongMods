using System.Text.Json;
using SilkHealthBars;
using TeamCherry.Localization;
using UnityEngine;

int total = 0;
void Check(bool ok, string what)
{
    if (!ok) throw new Exception(what);
    total++;
}
var options = new Options();
Check(options.Active && options.Anchor == 4 && options.Scale == 1, "default configuration");
foreach (Tier tier in Enum.GetValues<Tier>())
{
    Check(options.Display(tier) == (tier == Tier.Boss ? Mode.Always : Mode.AfterHit), "default mode");
    Check(options.Duration(tier) == 500, "default duration");
}
foreach (Setting k in Enum.GetValues<Setting>())
{
    int original = options[k];
    options.Change(k, 1);
    Check(options[k] != original, "advance " + k);
    Check(options.Format(k, true).Length > 0 && options.Format(k, false).Length > 0, "localized " + k);
    options.Change(k, -1);
    Check(options[k] == original, "reverse " + k);
}
options.Load(Setting.NormalTime, -1);
options.Change(Setting.NormalTime, -1);
Check(options.Duration(Tier.Normal) == 5000, "wrap duration");
options.Change(Setting.NormalTime, 1);
Check(options.Duration(Tier.Normal) == 100, "minimum duration");
foreach (var k in new[]{Setting.NormalMode, Setting.EliteMode, Setting.BossMode}) options.Load(k, 0);
Check(!options.Active, "all hidden");
options.Change(Setting.Enabled, -1);
options.Change(Setting.Enabled, 1);
Check(options.Active && options.Display(Tier.Boss) == Mode.Always && options.Duration(Tier.Normal) == 100, "recover display modes");
var health = new Health(100);
long sequence = 0;
Check(health.Opacity(Mode.AfterHit, 500, 100) == 0, "not yet hit");
health.Observe(60, 200, ref sequence);
Check(health.Trail(275) == 1 && Math.Abs(health.Trail(397.5) - .7f) < .001, "trail delay and easing");
Check(health.Trail(520) == .6f, "trail complete");
Check(health.Opacity(Mode.AfterHit, 500, 650) is > .39f and < .41f, "last quarter fade");
health.Observe(50, 650, ref sequence);
Check(health.Opacity(Mode.AfterHit, 500, 700) == 1 && health.Opacity(Mode.AfterHit, 500, 1150) == 0, "reset and expire");
health.Observe(125, 670, ref sequence);
Check(sequence == 2 && health.Trail(670) == 1 && health.Value == "125 / 125", "heal raises max without fake hit");
Check(Placement.Rows(1) == 0 && Placement.Rows(10) == 1 && Placement.Rows(11) == 2, "multi boss row limits");
for (int a = 0; a < 6; a++)
{
    var (x, y) = Placement.Anchor(a, 700, 380, 20);
    Check(x >= 102 && x <= 598 && y >= 20 && y <= 360, "anchor bounds");
    Check(a < 3 ? y < 110 : y > 300, "anchor side");
}
var layout = new Placement();
layout.Begin();
var first = layout.Place(160, 110, 700, 380, true, true);
var next = layout.Place(160, 110, 700, 380, false, false);
Check(next.y < first.y - 16, "avoid elite number");
Check(Health.Classify(59, false, false, false) == Tier.Normal &&
      Health.Classify(60, false, false, false) == Tier.Elite &&
      Health.Classify(180, false, false, false) == Tier.Boss, "tier boundaries");
Check(Health.Classify(5, false, false, true) == Tier.Elite && Health.Classify(5, false, true, false) == Tier.Elite, "armour and size");

options = new Options();
var feed = new EnemyMonitor();
var hud = new HealthHud();
var camera = new Camera();
Rect area = new(0, 0, 700, 394);
void Frame(int t, bool draw = false)
{
    Time.unscaledTimeAsDouble = t / 1000d;
    feed.Update(camera, area, 1, options, t);
    if (draw) hud.Draw(feed, options, area, 1, null, t);
}
var mob = new HealthManager(1, 50, 270, 180);
var elite = new HealthManager(2, 120, 389, 180);
var boss = new HealthManager(3, 850, 500, 150);
boss.enemyDeathEffects = new EnemyDeathEffects { journalRecord = new EnemyJournalRecord { DisplayName = new LocalisedString("苔藓之母") }};
var partner = new HealthManager(4, 110, 574, 148) { name = "Bone_05_boss" };
partner.transform.name = "Bone Beast(Clone)";
partner.transform.parent = new Transform { name = "Boss Scene" };
var proxy = new HealthManager(5, 370, 350, 120) { SendDamageTo = boss };
var dummy = new HealthManager(6, 999999, 300, 200);
var half = new HealthManager(7, 80, 170, 180) { hp = 42 };
Frame(100);
Check(feed.Bosses.Count == 2 && feed.Elites.Count == 0 && feed.Normal.Count == 0, "only bosses visible initially");
Check(proxy.Listeners == 0 && dummy.Listeners == 0 && boss.Listeners == 1, "ignore shared HP and sentinels");
Check(feed.Bosses[1].Title(2, LanguageCode.ZH_CN) == "钟道兽  #02", "additive scene and clone");
Check(feed.Bosses[0].Title(0, LanguageCode.ZH_CN) == "苔藓之母", "journal title");
mob.Hit(18);
elite.Hit(47);
boss.Hit(223);
partner.Hit(36);
Frame(200, true);
Check(feed.Focus == 1 && feed.Normal.Count == 1 && feed.Elites.Count == 1, "last hit wins within frame");
Check(feed.Elites[0].Health.Value == "73 / 120", "elite health");
Check(BarCanvas.Output.Count > 10, "multi-boss render");
if (args.Length > 0) File.WriteAllText(Path.Combine(args[0], "pair.json"), JsonSerializer.Serialize(BarCanvas.Output));
HealthManager.Active.Reverse();
boss.Hit(39);
half.hp -= 1;
Frame(250);
Check(feed.Focus == 0 && (feed.Bosses[0] as EnemyMonitor.Enemy)?.Actor == boss, "stable boss order");
Check(feed.Elites[1].Health.Value == "41 / 80", "mid-fight max and damage without event");
partner.isDead = true;
Frame(290, true);
if (args.Length > 0) File.WriteAllText(Path.Combine(args[0], "single.json"), JsonSerializer.Serialize(BarCanvas.Output));
Check(partner.Listeners == 0 && feed.Bosses.Count == 1, "death cleanup");
elite.Hit(3);
Frame(605);
Check(feed.Normal.Count == 0 && feed.Elites.Count == 2, "independent timers");
Frame(800);
Check(feed.Elites.Count == 0, "expired hits");
boss.transform.position.x = -5;
Frame(810, true);
Check(feed.Bosses.Count == 0 && BarCanvas.Output.Count == 0, "offscreen");
boss.transform.position.x = 185;
boss.isActiveAndEnabled = false;
Frame(820);
Check(boss.Listeners == 0 && feed.Bosses.Count == 0, "inactive cleanup");
HealthManager.Active.Remove(boss);
var replacement = new HealthManager(3, 190, 125, 136);
Frame(840);
Check((feed.Bosses[0] as EnemyMonitor.Enemy)?.Actor == replacement && replacement.Listeners == 1, "recycled ID");
for (int i = 0; i < 128; i++) Frame(900 + i);
long start = GC.GetAllocatedBytesForCurrentThread();
for (int i = 0; i < 1000; i++) Frame(1100 + i);
long bytes = GC.GetAllocatedBytesForCurrentThread() - start;
Check(bytes == 0, "unchanged simulated enemy list allocated " + bytes);
feed.Clear();
Check(HealthManager.Active.All(x => x.Listeners == 0) && feed.Bosses.Count == 0, "scene/disable cleanup");
var main = new PlayMakerFSM { FsmName = "Summon Control", ActiveStateName = "Dormant" };
main.FsmVariables["Lanterns Half HP"] = new() { Value = 200 };
main.FsmVariables["HP"] = new() { Value = 220 };
var body = new Transform { name = "Wisp Pyre Effigy", Controllers = new[]{ main } };
body.Children = Enumerable.Range(0, 4).Select(_ =>
{
    var arm = new PlayMakerFSM { FsmName = "wisp_brazier_arm", transform = new Transform { parent = body } };
    arm.FsmVariables["HP"] = new() { Value = 100 };
    return arm;
}).ToArray();
var arena = new UnityEngine.SceneManagement.Scene { name = "Belltown_08", root = new Transform { name = "Boss Scene", Child = body } };
var gauge = EffigyGauge.Find(arena);
Check(gauge != null && !gauge.Read(options, 0), "idle effigy hidden");
main.ActiveStateName = "Intro Quick";
Check(gauge.Read(options, 10) && gauge.Health.Max == 400, "four arm health, not controller placeholder");
main.ActiveStateName = "Final Wait";
body.Children[0].FsmVariables["HP"].Value = -7;
options.Load(Setting.BossMode, (int)Mode.AfterHit);
Check(gauge.Read(options, 100) && gauge.Health.Current == 300, "arm overkill clamped");
Check(!gauge.Read(options, 600), "scripted boss hit timer");
foreach (var arm in body.Children) arm.FsmVariables["HP"].Value = 0;
Check(!gauge.Read(options, 610), "all lanterns broken");
body.Children = body.Children.Take(3).ToArray();
Check(EffigyGauge.Find(arena) == null, "skip incomplete controller");
Console.WriteLine($"PASS {total} checks, {bytes} B allocated over 1000 headless monitor ticks.");
