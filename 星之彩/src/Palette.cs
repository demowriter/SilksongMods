using System;
using System.IO;
using System.Globalization;
using System.Text;
using System.Collections.Generic;

namespace StarColor
{
    // First twelve fields form a swatch, followed by HUD and move flags.
    // Optional parts use fixed offsets. The eye slot doubles as an opt-in
    // outline only on the move swatch, so black is a valid outline colour.
    internal sealed partial class Palette
    {
        internal const int Parts=21, PartMask=(1<<Parts)-1, Fields=12, Header=13, Original=3, Outline=1<<24;
        internal const int Basic=8, Dash=9, Charge=10, Up=11, Down=12, Claw=13, Bind=14, Arts=15,
            Spear=16, Storm=17, Parry=18, Dart=19, Nails=20, Rune=21;
        internal const int Cloak=8, Critical=16, FullSilk=32, Pulse=64;
        internal const int ClothHueMask=511<<8;
        internal static int Hue(int flags)=>(flags&ClothHueMask)>>8;
        internal static bool Move(int part)=>part==Moves || part>=Basic;
        internal static int Parent(int part)=>part==Icons?Silk:part>=Spear?Arts:part>=Basic?Moves:0;
        internal static int Primary(int style)=>style&7;
        internal static int Secondary(int style)=>((style>>3)&15)-1;
        internal static int Blend(int style)=>style>>7;
        internal static int Mix(int first,int second,int weight)=>second<0 || second==first?first:first|((second+1)<<3)|(weight<<7);
        static bool ValidStyle(int style)=>style>=0 && Secondary(style)<8 && Secondary(style)!=Primary(style) &&
            (Secondary(style)<0?Blend(style)==0:Blend(style)>0 && Blend(style)<100);
        internal const int Full=Header+1+Parts*Fields, Version=0x51000000;
        internal const int Hero=1, Silk=5, Moves=6, Icons=7;
        internal static readonly string[] Components={"总体","角色","血条","纹章","缚丝球","丝轴","招式","图标","普攻","冲刺","蓄力","上劈","下劈","飞针","缚丝","全部丝技","丝矛","丝暴风","十字绣","锋针突袭","苍白之钉","符文之怒"};
        internal static readonly string[] Textures={"星尘","流焰","冰晶","星潮","雷脉","水纹","流砂","辉环"};
        internal static readonly string[] Gradients={"四色","静态渐变","流动渐变","六色"};
        internal static readonly int[] Order={1,8,2,3,9,4};
        internal static readonly int[] Four={1,2,3,4};
        internal static readonly string[] Names={"星海","血焰","烬火","极光","霜月","紫霆","碧潮","鎏金","绯樱","日蚀","虹彩","幻夜"};
        internal static readonly int[][] Presets={
            Make(0,0,0x030d31,0x115bff,0x39deff,0xedffff,0,0,0,0xfff9df),
            Make(1,1,0x260318,0xdc1234,0xff6522,0xffed9b,0,0,0,0xfff8b6),
            Make(4,1,0x100914,0xc92220,0xff6319,0xfff6d9,0x570c27,0xffc548,3,0xe7ffff),
            Make(5,3,0x090825,0x6247db,0x02baee,0xfffddf,0x291e77,0x6effce,3,0xffefc1),
            Make(6,2,0x071829,0x568bbd,0xa5dcff,0xffffff,0x203b68,0xe1faff,3,0x081933),
            Make(7,4,0x130626,0x7436ed,0xd772ff,0xfffaff,0x351063,0x97e7ff,3,0xc0ffff),
            Make(8,5,0x021a20,0x009a83,0x37f5b2,0xf2fff3,0x064f56,0xabffdc,3,0x061e2e),
            Make(9,6,0x221123,0xbb6421,0xffbf37,0xfffdeb,0x622833,0xffef89,3,0x280823),
            Make(10,6,0x280c37,0xdf3f80,0xff8baf,0xfff9f2,0x761953,0xffdddc,3,0x280e37),
            Make(11,7,0x090821,0x6c337f,0xf76242,0xfff3c4,0x271547,0xffb332,3,0xffed94),
            Make(12,0,0xff355e,0xffdf57,0x35ec93,0xac5bff,0xff833b,0x27bbff,2,0xffffff),
            Make(13,3,0x5330e4,0xff589c,0xffbd88,0x2979ff,0xc049fc,0x3dfada,1,0xfff6e5)
        };
        static int Mid(int a,int b)=>(a&b)+(((a^b)&0xfefefe)>>1);
        static int[] Make(int id,int material,int shade,int main,int light,int star,int under,int flare,int mode,int eye)
            =>new[]{id,shade,main,light,star,material,100,100,mode==0?Mid(shade,main):under,mode==0?Mid(light,star):flare,mode,eye,3};

        internal static readonly int[] Off=new int[Header]{Original,0,0,0,0,0,100,100,0,0,0,0,0};
        internal readonly int[][] Cards=new int[Presets.Length][];
        internal int Index, CrestSlot, Language;
        internal FxConfig Fx=new FxConfig();
        internal const string Abyss="VoidCrest";
        internal readonly SortedDictionary<string,int[]> Links=new SortedDictionary<string,int[]>(StringComparer.Ordinal);
        internal static bool IsAbyss(string key)=>key==Abyss || key=="VoidCrestV1" || key=="VoidCrestV2";
        internal static string CrestKey(string key)=>IsAbyss(key)?Abyss:key;
        static readonly char[] InvalidKeyChars={'\r','\n','\t','\0'};
        internal static bool ValidKey(string key)=>!string.IsNullOrWhiteSpace(key) && key.Length<=120 &&
            key.IndexOfAny(InvalidKeyChars)<0;
        internal int[] Linked(string key){
            if(string.IsNullOrEmpty(key))return null;
            key=CrestKey(key);
            if(Links.TryGetValue(key,out var pinned))return pinned;
            return key==Abyss?Crest:null;
        }
        internal int[] Resolve(string key,bool hasAbyss,bool editing){
            if(!Enabled || editing || (IsAbyss(key) && !hasAbyss))return Common;
            return Linked(key)??Current;
        }
        internal void Link(string key,int[] values,FxConfig effects=null){
            key=CrestKey(key);
            if(!ValidKey(key))throw new ArgumentException("Invalid crest");
            if(key==Abyss)CrestSlot=0;
            if(values==null){Links.Remove(key);Outfits.Remove(key);}
            else{
                if(!Links.ContainsKey(key) && Links.Count>=128)throw new InvalidOperationException("Crest limit");
                Links[key]=(int[])values.Clone();
                if(effects==null || values[0]==Original)Outfits.Remove(key);else Outfits[key]=effects.Clone();
            }
        }
        internal bool Enabled;
        internal int[] Current=>Cards[Index];
        internal int[] Common=>Enabled?Current:Off;
        internal int[] Crest=>!Enabled || CrestSlot==0?null:CrestSlot==5?Off:Slots[CrestSlot-1]?.Colors;

        internal Palette(){
            for(int i=0;i<Cards.Length;i++) Cards[i]=(int[])Presets[i].Clone();
        }
        internal static int CardFor(int id)=>Array.FindIndex(Presets,v=>v[0]==id);
        internal static int Offset(int part)=>part==0?0:Header+1+(part-1)*Fields;
        internal static bool Independent(int[] v,int part)=>part>0 && v.Length==Full && (v[Header]&(1<<(part-1)))!=0;
        internal static int ReadAt(int[] v,int part){
            while(part>0 && !Independent(v,part))part=Parent(part);
            return Offset(part);
        }
        internal void Select(int card,int part){
            if(part==0)Index=card;
            else {
                int dst=Ensure(part);
                Array.Copy(Presets[card],0,Current,dst,Fields);
                if(Move(part))Current[dst+11]=0;
            }
            Enabled=true;
        }
        int Ensure(int part){
            if(part==0)return 0;
            if(!Independent(Current,part)){
                int src=ReadAt(Current,part);
                if(Current.Length==Header){
                    Array.Resize(ref Cards[Index],Full);
                    Current[Header]=Version;
                }
                Array.Copy(Current,src,Current,Offset(part),Fields);
                if(Move(part) && src==0)Current[Offset(part)+11]=0;
                Current[Header]|=1<<(part-1);
            }
            return Offset(part);
        }
        internal void Write(int part,int field,int value){
            int offset=Ensure(part);
            Current[offset+field]=value;
            Enabled=true;
        }
        internal void Reset(int part){
            if(part==0){
                int flags=Current[12];
                Array.Copy(Presets[Index],Current,Fields);
                Current[12]=flags;
            } else if(Independent(Current,part)){
                Current[Header]&=~(1<<(part-1));
                Array.Clear(Current,Offset(part),Fields);
                if((Current[Header]&PartMask)==0)Array.Resize(ref Cards[Index],Header);
            }
        }
        internal void Load(int[] source){
            if(source==null || source[0]==Original)return;
            Index=CardFor(source[0]);
            Cards[Index]=(int[])source.Clone();
            Enabled=true;
        }
        internal static bool Valid(int[] v){
            if(v==null || (v.Length!=Header && v.Length!=Full) || (v[12]&~(3|Cloak|Critical|FullSilk|Pulse|ClothHueMask))!=0 || Hue(v[12])>359)return false;
            if(v[0]==Original)return v.Length==Header && v[12]==0;
            if(v.Length==Full && (v[Header]&~PartMask)!=Version)return false;
            for(int part=0;part<=Parts;part++){
                if(part>0 && !Independent(v,part)) continue;
                int p=Offset(part);
                if(CardFor(v[p])<0 || !ValidStyle(v[p+5]) || (uint)(v[p+6]-20)>180 ||
                    (uint)v[p+7]>100 || (uint)v[p+10]>3)return false;
                foreach(int k in Order)if((uint)v[p+k]>0xffffff)return false;
                if((uint)v[p+11]>(Move(part)?0x1ffffff:0xffffff))return false;
            }
            return true;
        }
        internal static string Encode(int[] v)=>v==null?"-":string.Join(",",v);
        internal static int[] Parse(string text){
            if(text==null || text.Length>4096)return null;
            var fields=text.Split(',');
            bool legacy=fields.Length==98;
            if(fields.Length!=Header && fields.Length!=Full && !legacy)return null;
            var values=new int[fields.Length];
            for(int i=0;i<values.Length;i++)
                if(!int.TryParse(fields[i],NumberStyles.None,CultureInfo.InvariantCulture,out values[i]))return null;
            if(legacy){
                if((values[Header]&~127)!=0x50410000)return null;
                Array.Resize(ref values,Full);
                values[Header]=Version|(values[Header]&127);
            }
            return Valid(values) && values[0]!=Original?values:null;
        }
        internal string Serialize(){
            var b=new StringBuilder("StarColor 2\n");
            b.AppendLine($"{Index},{(Enabled?1:0)},{CrestSlot},{Language}");
            foreach(var v in Cards)b.AppendLine(Encode(v));
            for(int i=0;i<4;i++)b.AppendLine(Encode(Slots[i]?.Colors));
            foreach(var pair in Links)b.AppendLine(pair.Key+"\t"+(pair.Value[0]==Original?"off":Encode(pair.Value)));
            WriteLooks(b);
            b.AppendLine(Fx.Serialize());
            return b.ToString();
        }
        internal static Palette Read(string path){
            var result=new Palette();
            if(!File.Exists(path))return result;
            if(new FileInfo(path).Length>32*1024*1024)throw new InvalidDataException("Palette file too large");
            var rawLines=File.ReadAllLines(path);
            int lineCount=rawLines.Length;
            if(lineCount>0 && rawLines[lineCount-1].StartsWith("#FX:",StringComparison.Ordinal)){
                result.Fx=FxConfig.Parse(rawLines[lineCount-1]);
                lineCount--;
            }
            var lines=lineCount==rawLines.Length?rawLines:new ArraySegment<string>(rawLines,0,lineCount).ToArray();
            int n=2+Presets.Length+4;
            bool legacy=lines.Length==n && lines[0]=="StarColor 1";
            if(!legacy && (lines.Length<n || lines[0]!="StarColor 2"))throw new InvalidDataException("Unknown palette format");
            var flags=lines[1].Split(',');
            if(flags.Length!=(legacy?3:4) || (!legacy && (!int.TryParse(flags[3],out result.Language) || (uint)result.Language>2)) || !int.TryParse(flags[0],out result.Index) || (uint)result.Index>=Presets.Length ||
               !int.TryParse(flags[2],out result.CrestSlot) || (uint)result.CrestSlot>5 ||
               (flags[1]!="0" && flags[1]!="1"))throw new InvalidDataException("Invalid palette settings");
            result.Enabled=flags[1]=="1";
            for(int i=0;i<Presets.Length;i++){
                int[] v=Parse(lines[2+i]);
                if(v==null || v[0]!=Presets[i][0])throw new InvalidDataException("Invalid card "+i);
                result.Cards[i]=v;
            }
            for(int i=0;i<4;i++){
                string line=lines[2+Presets.Length+i];
                if(line!="-")result.Slots[i]=new Look(Parse(line)??throw new InvalidDataException("Invalid slot "+i),null);
            }
            for(int i=n;i<lines.Length;i++){
                var pair=lines[i].Split('\t');
                if(pair[0]=="@pact" || pair[0]=="@budget" || (pair.Length>2 && (pair[0]=="@slot" || pair[0]=="@outfit")) || (pair[0]=="@quality" && pair.Length==2 && pair[1].Length==1)){
                    result.ReadExtra(pair);continue;
                }
                if(pair.Length!=2 || !ValidKey(pair[0]) || result.Links.ContainsKey(CrestKey(pair[0])))throw new InvalidDataException("Invalid crest binding");
                result.Link(pair[0],pair[1]=="off"?Off:Parse(pair[1])??throw new InvalidDataException("Invalid crest palette"));
            }
            result.Fx.Design.Quality=result.Quality;
            return result;
        }
        // A share contains one palette only. Never accept paths, script data, or the user's other settings.
        internal static string Share(int[] values){
            if(!Valid(values) || values[0]==Original)throw new InvalidDataException("Invalid palette");
            return "StarColor-2:"+Convert.ToBase64String(Encoding.ASCII.GetBytes(Encode(values)));
        }
        internal static int[] Import(string code){
            const string key="StarColor-2:";
            if(code==null || code.Length>6144)return null;
            code=code.Trim();
            if(!code.StartsWith(key,StringComparison.Ordinal))return null;
            try{return Parse(Encoding.ASCII.GetString(Convert.FromBase64String(code.Substring(key.Length))));}
            catch(FormatException){return null;}
        }
        internal void Save(string path){
            string temp=path+".tmp";
            string data=Serialize();
            if(Encoding.UTF8.GetByteCount(data)>32*1024*1024)throw new InvalidDataException("Palette file too large");
            File.WriteAllText(temp,data,new UTF8Encoding(false));
            if(File.Exists(path))File.Replace(temp,path,path+".bak");
            else File.Move(temp,path);
        }
    }
}
