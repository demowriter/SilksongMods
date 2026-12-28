using System;
using System.Collections.Generic;
using System.Reflection;
using TeamCherry.Localization;
using UnityEngine;

namespace SilkHealthBars
{
    internal static class BossNames
    {
        const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        static readonly FieldInfo Death = typeof(HealthManager).GetField("enemyDeathEffects", Instance);
        static readonly FieldInfo Journal = typeof(EnemyDeathEffects).GetField("journalRecord", Instance);
        static readonly Dictionary<string, List<(string path, string name)>> encounters = new();

        internal static bool Chinese(LanguageCode code) => code == LanguageCode.ZH || code == LanguageCode.ZH_CN ||
            code == LanguageCode.ZH_TW || code == LanguageCode.ZH_HK || code == LanguageCode.ZH_SG;

        internal static string DisplayName(HealthManager actor, string encounter, LanguageCode code)
        {
            // The journal already has a translated name. Never mark an entry seen or award a kill.
            var effects = Death?.GetValue(actor) as EnemyDeathEffects;
            if (!effects) effects = actor.GetComponent<EnemyDeathEffects>();
            if (effects && Journal?.GetValue(effects) is EnemyJournalRecord record && record)
            {
                var name = record.DisplayName;
                if (!name.IsEmpty && name.Exists)
                {
                    string title = name.ToString();
                    if (!string.IsNullOrWhiteSpace(title)) return title.Replace("\n", " ").Trim();
                }
            }
            return Chinese(code) ? encounter ?? "首领" : "Boss";
        }

        internal static string Match(HealthManager actor)
        {
            if (!encounters.TryGetValue(actor.gameObject.scene.name, out var candidates)) return null;
            foreach (var item in candidates)
            {
                Transform part = actor.transform;
                int end = item.path.Length;
                while (part && end > 0)
                {
                    int start = item.path.LastIndexOf('/', end - 1) + 1;
                    string actual = part.name;
                    int len = actual.EndsWith("(Clone)", StringComparison.Ordinal) ? actual.Length - 7 : actual.Length;
                    if (len != end - start || string.CompareOrdinal(actual, 0, item.path, start, len) != 0) break;
                    if (start == 0) return item.name;
                    end = start - 1;
                    part = part.parent;
                }
            }
            return null;
        }

        static void Add(string scene, string path, string title)
        {
            if (!encounters.TryGetValue(scene, out var list)) encounters[scene] = list = new();
            list.Add((path, title));
        }

        // Scene and hierarchy keys shared with the mobile HUD, including additive boss rooms.
        static BossNames()
        {
            Add("Tut_03", "Black Thread States/Normal World/Battle Scene/Wave 1/Mossbone Mother", "苔藓之母");
            Add("Weave_03", "Boss Scene/Bosses/Mossbone Mother A", "苔藓之母（双子）");
            Add("Weave_03", "Boss Scene/Bosses/Mossbone Mother B", "苔藓之母（双子）");
            Add("Bone_05", "Boss Scene/Bone Beast", "钟道兽");
            Add("Bone_05_boss", "Boss Scene/Bone Beast", "钟道兽");
            Add("Bone_15", "Boss Scene/Skull King", "骷髅暴君");
            Add("Ant_19", "Boss Control/Boss Scene/Bone Flyer Giant", "野兽蝇");
            Add("Bone_East_12", "Boss Scene/Lace Boss1", "蕾丝（初遇）");
            Add("Bone_East_08", "Boss Scene/song_golem/Song_Butt/SG_waist/Torso/SG_head", "第四圣咏团");
            Add("Bone_East_08_boss_golem", "Boss Scene/song_golem/Song_Butt/SG_waist/Torso/SG_head", "第四圣咏团");
            Add("Greymoor_08", "Vampire Gnat Scene/Vampire Gnat", "荒沼翼主");
            Add("Greymoor_08_boss", "Vampire Gnat Scene/Vampire Gnat", "荒沼翼主");
            Add("Shellwood_18", "Boss Scene Parent/Boss Scene/Splinter Queen", "裂片姐妹");
            Add("Belltown_Shrine", "Black Thread States Thread Only Variant/Normal World/Boss Scene/Spinner Boss", "寡妇");
            Add("Dock_09", "Boss Scene/Dock Guard Slasher", "监工兄弟");
            Add("Dock_09", "Boss Scene/Dock Guard Thrower", "监工兄弟");
            Add("Room_CrowCourt_02", "Battle Scene/Wave 6/Crawfather", "乌鸦法庭");
            Add("Dust_Chef", "Battle Parent/Battle Scene/Wave 2/Roachkeeper Chef (1)", "棘刺大厨");
            Add("Shadow_18", "Battle Scene/Wave 6 - Boss/Swamp Shaman", "沼泽萨满");
            Add("Coral_Judge_Arena", "Boss Scene/Last Judge", "末代裁决者");
            Add("Cog_Dancers", "Dancer Control/Dancer A", "齿轮舞者");
            Add("Cog_Dancers", "Dancer Control/Dancer B", "齿轮舞者");
            Add("Cog_Dancers_boss", "Dancer Control/Dancer A", "齿轮舞者");
            Add("Cog_Dancers_boss", "Dancer Control/Dancer B", "齿轮舞者");
            Add("Library_13", "Grand Stage Scene/Boss Scene Trobbio/Trobbio", "特罗比奥");
            Add("Organ_01", "Boss Scene/Phantom", "幽影");
            Add("Slab_16b", "Broodmother Scene Control/Broodmother Scene/Battle Scene Broodmother/Wave 4/Slab Fly Broodmother", "狱卒母蝇");
            Add("Hang_17b", "Boss Scene - To Additive Load/Song Knight", "圣咏骑士");
            Add("Ward_02", "Boss Scene/Conductor Boss", "指挥家");
            Add("Ward_02_boss", "Boss Scene/Conductor Boss", "指挥家");
            Add("Coral_11", "Black Thread States Thread Only Variant/Normal World/Boss Scene/Driller A", "巨型钻螺（双子）");
            Add("Coral_11", "Black Thread States Thread Only Variant/Normal World/Boss Scene/Driller B", "巨型钻螺（双子）");
            Add("Coral_27", "Battle Scene/Wave 1/Coral Conch Driller Giant Solo", "狂怒钻螺");
            Add("Shellwood_22", "Boss Scene/Seth", "苍灰守卫（塞斯）");
            Add("Coral_29", "Boss Scene/Zap Core Enemy", "伏特雷核");
            Add("Bone_East_18b", "Boss Scene/Bone Hunter Trapper", "噬骨猎手");
            Add("Bellway_Centipede_Arena", "Boss Scene/Giant Centipede Head", "巨型钟道蜈蚣");
            Add("Bellway_Centipede_Arena", "Boss Scene/Giant Centipede Butt", "巨型钟道蜈蚣");
            Add("Peak_07", "Pinstress Control/Pinstress Scene/Pinstress Boss", "织针大师");
            Add("Clover_19", "Boss Scene/Cloverstag White Boss", "苍白三叶鹿");
            Add("Clover_10", "Boss Scene/Dancer Control/Dancer A", "三叶草舞者");
            Add("Clover_10", "Boss Scene/Dancer Control/Dancer B", "三叶草舞者");
            Add("Slab_10b", "Boss Scene/First Weaver", "初罪者");
            Add("Library_13", "Grand Stage Scene/Boss Scene TormentedTrobbio/Tormented Trobbio", "受折磨的特罗比奥");
            Add("Shellwood_11b_Memory", "Boss Scene/Flower Queen Boss", "百花女王");
            Add("Memory_Coral_Tower", "Boss Scene/Coral King", "珊瑚之王");
            Add("Memory_Ant_Queen", "Boss Scene/Hunter Queen Boss", "斯卡歌姬卡梅丽塔");
            Add("Crawl_10", "Area_States/Infected/Blue Assistant", "生质助手");
            Add("Song_Tower_01", "Boss Scene/Lace Boss2 New", "蕾丝（摇篮）");
            Add("Cradle_03", "Boss Scene/Silk Boss", "苍白之母");
            Add("Abyss_Cocoon", "Boss Control/Lost Lace Boss", "失落蕾丝");
            Add("Crawl_04", "Roof Crab", "悬峭兽");
            Add("Library_09", "Black Thread States/Normal World/Scene Control/Garmond Scene/Garmond Fighter", "加蒙德 & 扎扎");
            Add("Cog_07", "Battle Scene Test/Battle Scene/Wave 1/Song Automaton Ball R", "机枢击钹者");
            Add("Cog_07", "Battle Scene Test/Battle Scene/Wave 1/Song Automaton Ball L", "机枢击钹者");
            Add("Greymoor_08", "Mapper Spar NPC", "沙克拉");
            Add("Greymoor_08_mapper", "Mapper Spar NPC", "沙克拉");
            Add("Coral_33", "Black Thread States/Black Thread World/Garmond Scenes/Garmond Black Threaded Scene/Garmond Black Threaded Fighter", "失心加蒙德");
            Add("Coral_39", "Coral Warrior Grey", "边陲守望者");
            Add("Bone_Steel_Servant", "Steel Servant Scene/Battle Scene/Wave 1/Abyss Mass", "蒙召救主");
            Add("Bonetown", "Boss Scene/Skull King", "颅骨暴君（入侵）");
            Add("Bonetown_boss", "Boss Scene/Skull King", "颅骨暴君（入侵）");
            Add("Bone_East_08", "Boss Scene Beastfly/Beastfly States/Active/Bone Flyer Giant", "残暴的兽蝇（远野再临）");
            Add("Bone_East_08_boss_beastfly", "Boss Scene Beastfly/Beastfly States/Active/Bone Flyer Giant", "残暴的兽蝇（远野再临）");
            Add("Arborium_08", "Giant Flea Scene/Giant Flea", "巨蚤");
            Add("Bay_01", "Battle Scene/Wave 4/Bay Pirate Boss", "蓝血船长（初战）");
            Add("Bay_01_boss", "Battle Scene/Wave 4/Bay Pirate Boss", "蓝血船长（初战）");
            Add("Bay_Treasure_Island", "Boss Scene Control/Boss Scene/Bay Pirate Boss", "蓝血船长（终战）");
            Add("Bay_Cave_11", "Battle Scene/Wave Final/Bay Pirate Hulk Kelp Variant", "恐怖之爪");
            Add("Bay_Island_Pillars", "Boss Scene/Bay Gull Huge", "贪食者阿伯沙姆");
            Add("Bay_Island_Basement", "Boss Scene/Blue Whale Boss/Sorting Group/Head", "生质拉克斯");
            Add("Bay_Island_Basement_boss", "Boss Scene/Blue Whale Boss/Sorting Group/Head", "生质拉克斯");
            Add("Bay_Cave_10", "Boss Scene/Blue Angel", "生质迪娅");
        }
    }
}
