using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace StarColor
{
    // The editor, saved profiles and automatic bindings own separate copies.
    internal sealed class Look
    {
        internal string Name;
        internal bool Favorite;
        internal int[] Colors;
        internal FxConfig Effects;
        internal Look(int[] colors,FxConfig effects,string name=""){
            Colors=(int[])colors.Clone(); Effects=effects?.Clone(); Name=name;
        }
        internal Look Copy()=>new Look(Colors,Effects,Name);
    }

    internal sealed partial class Palette
    {
        internal const int CodeLimit=12288;
        internal readonly List<Look> Slots=new List<Look>{null,null,null,null};
        internal readonly Dictionary<string,FxConfig> Outfits=new Dictionary<string,FxConfig>(StringComparer.Ordinal);
        internal int Quality, Familiar, Budget=80;
        internal readonly PactOptions Pact=new PactOptions();
        internal bool HideArt=false;
        internal static string ShareLook(int[] colors,FxConfig effects){
            var code=Share(colors);
            if(effects==null)return code;
            string fx=effects.Serialize().Substring(4);
            return (effects.Extended?"StarColor-4:":"StarColor-3:")+code.Substring(12)+"."+Convert.ToBase64String(Encoding.ASCII.GetBytes(fx));
        }
        internal static bool ImportLook(string code,out int[] colors,out FxConfig effects){
            colors=null;effects=null;
            if(code==null || code.Length>CodeLimit)return false;
            code=code.Trim();
            bool v4=code.StartsWith("StarColor-4:",StringComparison.Ordinal);
            if(!v4 && !code.StartsWith("StarColor-3:",StringComparison.Ordinal))return (colors=Import(code))!=null;
            int split=code.IndexOf('.');
            if(split<=12)return false;
            var v=Import("StarColor-2:"+code.Substring(12,split-12));
            if(v==null)return false;
            try{
                string raw=Encoding.ASCII.GetString(Convert.FromBase64String(code.Substring(split+1)));
                int fields=1;
                foreach(char c in raw)if(c==',')fields++;
                if(v4?fields!=AstralDesign.Fields:fields!=53 && fields!=101 && fields!=AstralDesign.Classic)return false;
                var fx=FxConfig.Parse("#FX:"+raw);
                // Parsing old files is tolerant. A share must survive strict round-trip validation.
                string normalized=fx.Serialize().Substring(4);
                if(fields>=AstralDesign.Classic ? raw!=normalized : !normalized.StartsWith(raw+",",StringComparison.Ordinal))return false;
                colors=v;effects=fx;return true;
            }catch(FormatException){return false;}
        }
        internal void LoadLook(int[] colors,FxConfig fx){
            Load(colors);
            if(fx!=null)Fx=fx.Clone();
            Fx.Design.Quality=Quality;
        }
        internal void SaveSlot(int slot){
            var old=Slots[slot];
            Slots[slot]=new Look(Current,Fx,old?.Name??""){Favorite=old?.Favorite??false};
        }
        internal void LoadSlot(int slot){
            var look=Slots[slot];if(look!=null)LoadLook(look.Colors,look.Effects);
        }
        internal int AddSlot(Look look){
            int i=Slots.IndexOf(null);
            if(i<0){i=Slots.Count;Slots.Add(look);}else Slots[i]=look;
            return i;
        }
        internal void DetachLegacy(){
            if(CrestSlot==0)return;
            if(CrestSlot==5)Link(Abyss,Off);
            else {var slot=Slots[CrestSlot-1];Link(Abyss,slot?.Colors,slot?.Effects);}
        }
        internal void DeleteSlot(int index){
            DetachLegacy();Slots.RemoveAt(index);
            while(Slots.Count<4)Slots.Add(null);
        }
        internal void MoveSlot(int first,int last){
            DetachLegacy();var slot=Slots[first];Slots.RemoveAt(first);Slots.Insert(last,slot);
        }
        internal FxConfig LinkedEffects(string key){
            if(string.IsNullOrEmpty(key))return null;
            key=CrestKey(key);
            if(Outfits.TryGetValue(key,out var fx))return fx;
            return key==Abyss && CrestSlot>=1 && CrestSlot<=4?Slots[CrestSlot-1]?.Effects:null;
        }
        internal string ActiveBinding(string crest,bool hasAbyss,string skin,bool editing){
            if(!Enabled || editing)return null;
            if((hasAbyss || !IsAbyss(crest)) && Linked(crest)!=null)return CrestKey(crest);
            return Linked(skin)!=null?skin:null;
        }
        // Preserve the legacy header, palette rows and four original slots. New metadata
        // stores extra profiles and independent bindings without any game/save data.
        void WriteLooks(StringBuilder text){
            if(Budget!=80)text.AppendLine("@budget\t"+Budget);
            bool customized=Familiar!=0;
            for(int i=0;i<PactOptions.Count;i++)customized|=Pact.V[i]!=PactOptions.Default[i];
            if(customized)text.AppendLine("@pact\t"+Familiar+"\t"+string.Join(",",Pact.V));
            if(Quality!=0)text.AppendLine("@quality\t"+Quality);
            for(int i=0;i<Slots.Count;i++){
                var s=Slots[i];if(s==null)continue;
                string fx=s.Effects?.Serialize()??"-";
                text.AppendLine($"@slot\t{i}\t{(s.Favorite?1:0)}\t{s.Name}\t{(i<4?"-":Encode(s.Colors))}\t{fx}");
            }
            foreach(var link in Links)if(Outfits.TryGetValue(link.Key,out var fx))
                text.AppendLine("@outfit\t"+link.Key+"\t"+fx.Serialize());
        }
        void ReadExtra(string[] p){
            if(p.Length==2 && p[0]=="@quality" && int.TryParse(p[1],out int q) && (uint)q<=4){Quality=q;return;}
            if(p.Length==2 && p[0]=="@budget" && int.TryParse(p[1],out int b) && b>=15 && b<=100){Budget=b;return;}
            if(p.Length==3 && p[0]=="@pact" && int.TryParse(p[1],out int partner) && (uint)partner<=6){
                var fields=p[2].Split(',');var values=new int[PactOptions.Count];
                if(fields.Length!=values.Length)throw new InvalidDataException("Familiar");
                for(int j=0;j<values.Length;j++)if(!int.TryParse(fields[j],out values[j]))throw new InvalidDataException("Familiar");
                if(!Pact.Read(values,0))throw new InvalidDataException("Familiar");
                Familiar=partner;return;
            }
            if(p.Length==3 && p[0]=="@outfit" && Links.ContainsKey(p[1]) && !Outfits.ContainsKey(p[1])){
                Outfits.Add(p[1],ParseLookFx(p[2]));return;
            }
            if(p.Length!=6 || p[0]!="@slot" || !int.TryParse(p[1],out int i) || i<0 || i>Slots.Count ||
                p[2]!="0" && p[2]!="1" || p[3].Length>28 || i>=4 && i!=Slots.Count)
                throw new InvalidDataException("Invalid look");
            int[] colors=i<4?Slots[i]?.Colors:Parse(p[4]);
            if(colors==null)throw new InvalidDataException("Missing colors");
            var item=new Look(colors,p[5]=="-"?null:ParseLookFx(p[5]),p[3]){Favorite=p[2]=="1"};
            if(i<4)Slots[i]=item;else Slots.Add(item);
        }
        static FxConfig ParseLookFx(string raw){
            var fx=FxConfig.Parse(raw);
            if(fx.Serialize()!=raw)throw new InvalidDataException("Invalid look effects");
            return fx;
        }
    }

    internal sealed class LookHistory
    {
        sealed class Snapshot
        {
            readonly int[][] cards=new int[Palette.Presets.Length][];
            readonly int index;
            readonly bool enabled;
            readonly FxConfig fx;
            internal Snapshot(Palette p){
                enabled=p.Enabled;index=p.Index;fx=p.Fx.Clone();
                for(int i=0;i<cards.Length;i++)cards[i]=(int[])p.Cards[i].Clone();
            }
            internal void Restore(Palette p){
                p.Enabled=enabled;p.Index=index;p.Fx=fx.Clone();p.Fx.Design.Quality=p.Quality;
                for(int i=0;i<cards.Length;i++)p.Cards[i]=(int[])cards[i].Clone();
            }
        }
        readonly List<Snapshot> edits=new List<Snapshot>();
        int position=-1;
        internal bool CanUndo=>position>0;
        internal bool CanRedo=>position>=0 && position<edits.Count-1;
        internal void Start(Palette p){edits.Clear();position=-1;Record(p);}
        internal void Record(Palette p){
            if(CanRedo)edits.RemoveRange(position+1,edits.Count-1-position);
            edits.Add(new Snapshot(p));if(edits.Count>25)edits.RemoveAt(0);position=edits.Count-1;
        }
        internal void Step(Palette p,bool back){
            if(back?!CanUndo:!CanRedo)return;
            position+=back?-1:1;edits[position].Restore(p);
        }
    }
}
