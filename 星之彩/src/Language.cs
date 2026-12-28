using TeamCherry.Localization;
namespace StarColor
{
    public sealed partial class Plugin
    {
        bool en;
        string L(string zh,string english)=>en?english:zh;
        void RefreshLanguage(){
            en=state.Language==2;
            if(state.Language!=0)return;
            var language=Language.CurrentLanguage();
            en=language!=LanguageCode.ZH && language!=LanguageCode.ZH_CN && language!=LanguageCode.ZH_TW
                && language!=LanguageCode.ZH_HK && language!=LanguageCode.ZH_SG;
        }
        static readonly string[] EnglishNames={"Star Sea","Crimson","Embers","Aurora","Frost","Violet","Jade","Gilded","Blossom","Eclipse","Prism","Reverie"};
        static readonly string[] EnglishParts={"Global","Hero","Health","Crest","Bind orb","Spool","Attacks","Icons","Basic","Dash","Charged","Up slash","Down slash","Clawline","Bind","All Silk Skills","Silkspear","Thread Storm","Cross Stitch","Sharpdart","Pale Nails","Rune Rage"};
        static readonly string[] EnglishTextures={"Stars","Flame","Frost","Aurora","Volt","Tide","Sand","Halo"};
        static readonly string[] EnglishModes={"4 colors","Static","Flowing","6 colors"};
        static readonly string[] EnglishStops={"","Dark","Base","Flow","Glint","","","","Shade","Glow","","Eyes"};
        static readonly string[] EnglishLayers={"","Core","Body","Edge","Glint","","","","Inner","Glow","","Line"};
        static readonly string[] EnglishGroups={"Celestial","Embers","Radiance"};
        string NameAt(int i)=>en?EnglishNames[i]:Palette.Names[i];
        string PartName(int i)=>en?EnglishParts[i]:Palette.Components[i];
        string TextureName(int i)=>en?EnglishTextures[i]:Palette.Textures[i];
        string ModeName(int i)=>en?EnglishModes[i]:Palette.Gradients[i];
        string StopName(int i)=>Palette.Move(part)?(en?EnglishLayers:LayerNames)[i]:(en?EnglishStops:Labels)[i];
        string Warning()=>warning switch {
            "backup"=>L("配色文件异常，已尝试读取备份","Invalid palette. Tried restoring the backup."),
            "save"=>L("保存失败，请检查配置目录","Could not save. Check the config folder."),
            "gpu"=>L("请使用 Direct3D 11","Please use Direct3D 11."),
            _=>warning
        };
        static readonly string[] KnownCrests={"Hunter","Hunter_v2","Hunter_v3","Wanderer","Reaper","Warrior","Toolmaster","Witch","Witch_v2","Spell","Seafarer","Seafarer_v2","Cursed","Cloakless",Palette.Abyss};
        static readonly string[] ZhCrests={"猎手","猎手 II","猎手 III","漫游者","收割者","野兽","工匠","女巫","女巫 II","萨满","航海者","航海者 II","诅咒","无斗篷","深渊"};
        static readonly string[] EnCrests={"Hunter","Hunter II","Hunter III","Wanderer","Reaper","Beast","Architect","Witch","Witch II","Shaman","Seafarer","Seafarer II","Cursed","Cloakless","Abyss"};
        string CrestName(string key){
            if(string.IsNullOrEmpty(key))return L("未装备","None");
            int i=System.Array.IndexOf(KnownCrests,key);
            return i<0?key:(en?EnCrests:ZhCrests)[i];
        }
    }
}
