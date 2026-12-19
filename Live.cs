using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using Map=System.Collections.Generic.Dictionary<string,object>;
partial class Bal {
    sealed class Live : IDisposable {
        [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(int access,bool inherit,int id);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll")] static extern bool ReadProcessMemory(IntPtr h,long address,byte[] data,long size,out long read);
        [StructLayout(LayoutKind.Sequential)] struct Region {public long start,allocation; public int protection,pad;public long size;public int state,access,kind,tail;}
        [DllImport("kernel32.dll")] static extern long VirtualQueryEx(IntPtr h,long address,out Region info,long size);
        IntPtr h;
        public Live(){
            var games=Process.GetProcessesByName("love").Where(Match).ToArray();
            CheckVisibility(games.Length>0);Check(games.Length==1,"Expected one Store Balatro game");
            h=OpenProcess(0x410,false,games[0].Id);
            uint n=256;var name=new StringBuilder(256);
            if(h==IntPtr.Zero||GetPackageFamilyName(h,ref n,name)!=0||name.ToString()!=Family){
                Dispose();throw new Exception("Store game read unavailable");
            }
        }
        public void Dispose(){if(h!=IntPtr.Zero)CloseHandle(h);h=IntPtr.Zero;}
        byte[] Read(long p,int size){
            if(p<65536||p>=0x800000000000L||size<=0||size>1048576)return null;
            long got;var b=new byte[size];return ReadProcessMemory(h,p,b,size,out got)&&got==size?b:null;
        }
        static long L(byte[] b,int i){return BitConverter.ToInt64(b,i);}
        static int N(byte[] b,int i){return BitConverter.ToInt32(b,i);}
        static long Ptr(long v){return v&0x7fffffffffffL;}
        static int Tag(long v){return (int)~(v>>47);}
        string Str(long v){
            if(Tag(v)!=4)return null;
            var b=Read(Ptr(v),24);if(b==null||b[9]!=4)return null;
            int len=N(b,20);if(len<1||len>128)return null;
            var data=Read(Ptr(v)+24,len);return data==null?null:Encoding.UTF8.GetString(data);
        }
        readonly Dictionary<long,Dictionary<string,long>> tables=new Dictionary<long,Dictionary<string,long>>();
        long Field(long table,string name){
            Dictionary<string,long> fields;long value;
            if(tables.TryGetValue(table,out fields))return fields.TryGetValue(name,out value)?value:-1;
            var b=Read(Ptr(table),56);if(b==null||b[9]!=11)return -1;
            int count=N(b,52)+1;
            if(count<1||count>16384||(count&(count-1))!=0)return -1;
            var nodes=Read(L(b,40),count*24);if(nodes==null)return -1;
            fields=new Dictionary<string,long>();
            for(int i=0;i<nodes.Length;i+=24){
                string key=Str(L(nodes,i+8));if(key!=null)fields[key]=L(nodes,i);
            }
            tables[table]=fields;
            return fields.TryGetValue(name,out value)?value:-1;
        }
        long Find(){
            Region r;
            for(long p=0;VirtualQueryEx(h,p,out r,48)==48 && r.size>0;p=r.start+r.size){
                if(r.state!=4096||r.kind!=0x20000||r.access!=4)continue;
                for(long q=p;q<p+r.size;q+=1048576){
                    var b=Read(q,(int)Math.Min(1048576,p+r.size-q));if(b==null)continue;
                    for(int i=0;i+56<=b.Length;i+=8){
                        if(b[i+9]!=11)continue;
                        int mask=N(b,i+52);
                        if(mask<127||mask>4095||(mask&(mask+1))!=0||N(b,i+48)>32)continue;
                        long t=q+i;
                        if(Tag(Field(t,"GAME"))==11 && Tag(Field(t,"STATES"))==11 && Tag(Field(t,"SETTINGS"))==11)return t;
                    }
                }
            }
            throw new Exception("Game table not found");
        }
        object Scalar(long v){
            switch(Tag(v)){
                case 0:return null;case 1:return false;case 2:return true;case 4:return Str(v);case 11:return null;case 13:return (int)v;
                default:double d=BitConverter.Int64BitsToDouble(v);return double.IsNaN(d)||double.IsInfinity(d)?null:(object)d;
            }
        }
        long root;
        long PathTo(long t,string path){
            foreach(var key in path.Split('.')){
                t=Field(t,key);if(t==-1)break;
            }
            return t;
        }
        object Val(long t,string path){return Scalar(PathTo(t,path));}
        List<long> ArrayPart(long table){
            var items=new List<long>();
            if(Tag(table)!=11)return items;
            byte[] header=Read(Ptr(table),56);
            Check(header!=null && header[9]==11,"Invalid card list");
            int count=N(header,48);
            Check(count>=0 && count<=2048,"Invalid card capacity");
            if(count<=1)return items;
            var data=Read(L(header,16),count*8);
            Check(data!=null,"Card list changed");
            for(int i=1;i<count;i++){
                long v=L(data,i*8);
                if(Tag(v)==11)items.Add(v);
            }
            return items;
        }
        Map Fields(long table,string keys){
            var m=new Map();foreach(var k in keys.Split())m[k]=Val(table,k);return m;
        }
        object[] CardsIn(long g,string area,List<int> selected){
            var cards=ArrayPart(PathTo(g,area+".cards"));
            var highlights=ArrayPart(PathTo(g,area+".highlighted"));
            return cards.Select((c,i)=>{
                bool up=highlights.Contains(c);
                if(area=="hand" && up)selected.Add(i+1);
                return (object)new{index=i+1,id=Val(c,"config.center.key"),card=Val(c,"config.card_key"),
                    set=Val(c,"ability.set"),enhancement=Object.Equals(Val(c,"ability.set"),"Enhanced")?Val(c,"config.center.key"):null,ability=Values(Field(c,"ability"),1),rank=Val(c,"base.value"),suit=Val(c,"base.suit"),name=Val(c,"ability.name"),
                    cost=Val(c,"cost"),sell_cost=Val(c,"sell_cost"),debuff=Val(c,"debuff"),
                    highlighted=up,sort_id=Val(c,"sort_id"),seal=Val(c,"seal"),edition=Val(c,"edition.type"),
                    facing=Val(c,"facing"),eternal=Val(c,"ability.eternal"),rental=Val(c,"ability.rental"),
                    perishable=Val(c,"ability.perishable"),mult=Val(c,"ability.mult")};
            }).ToArray();
        }
        static readonly string[] Phases={"SELECTING_HAND","HAND_PLAYED","DRAW_TO_HAND","GAME_OVER","SHOP","BLIND_SELECT","ROUND_EVAL","MENU","TAROT_PACK","PLANET_PACK","SPECTRAL_PACK","STANDARD_PACK","BUFFOON_PACK","NEW_ROUND","PLAY_TAROT","RUN_INFO","TUTORIAL"};
        Map Values(long t,int depth=0){
            var result=new Map();
            if(Tag(t)!=11)return result;
            Field(t,"key");
            Dictionary<string,long> entries;
            if(tables.TryGetValue(t,out entries))foreach(var pair in entries){
                var value=Scalar(pair.Value);
                if(value!=null)result[pair.Key]=value;
                else if(depth>0 && Tag(pair.Value)==11)result[pair.Key]=Values(pair.Value,depth-1);
            }
            return result;
        }
        public Map Catalog(){
            root=Find();
            var result=new Map();
            foreach(var name in "P_CENTERS P_BLINDS P_TAGS P_SEALS P_CARDS".Split()){
                var items=Values(Field(root,name),1);
                foreach(var pair in items){
                    var m=pair.Value as Map;
                    if(m!=null)m["config"]=Values(PathTo(root,name+"."+pair.Key+".config"),2);
                }
                result[name]=items.Where(p=>name!="P_CENTERS"||Get(p.Value,"set")!=null).ToDictionary(p=>p.Key,p=>p.Value);
            }
            result["challenges"]=ArrayPart(Field(root,"CHALLENGES")).Select(x=>Fields(x,"id name deck.type")).ToArray();
            return result;
        }
        void Walk(long node,List<Map> rows,int depth){
            if(depth>32 || rows.Count>300 || Tag(node)!=11)return;
            var c=Field(node,"config");
            if(Val(c,"button")!=null||Val(c,"id")!=null||Val(c,"focus_args.type")!=null||Val(c,"func")!=null){
                var row=Fields(c,"id button func ref_value chosen choice ref_table.chosen focus_args.type ref_table.opt_callback ref_table.current_option");
                if(Object.Equals(Val(c,"func"),"text_input")&&Object.Equals(Val(c,"ref_table.ref_value"),"setup_seed"))row["seed"]=Val(c,"ref_table.ref_table.setup_seed");
                row["focused"]=node==PathTo(root,"CONTROLLER.focused.target");
                rows.Add(row);
            }
            Walk(PathTo(c,"object.UIRoot"),rows,depth+1);
            foreach(var child in ArrayPart(Field(node,"children")))Walk(child,rows,depth+1);
        }
        public Map Snapshot(){
            for(int attempt=0;;attempt++){
                try{return ReadSnapshot();}
                catch(InvalidOperationException){
                    if(attempt>=2)throw;
                    tables.Clear();
                    System.Threading.Thread.Sleep(100);
                }
            }
        }
        Map ReadSnapshot(){
            var sw=Stopwatch.StartNew();
            if(root==0)root=Find();
            tables.Clear();
            long g=root,game=Field(g,"GAME"),round=Field(game,"current_round"),reset=Field(game,"round_resets");
            object state=Val(g,"STATE");
            Check(state!=null && Tag(game)==11 && Tag(Field(g,"STATES"))==11,"Live table unavailable");
            string phase=Phases.FirstOrDefault(k=>Object.Equals(Val(g,"STATES."+k),state));
            phase=phase=="SELECTING_HAND"?"hand":(phase??"other").ToLowerInvariant();
            Map s=Fields(game,"round chips stake won win_ante blind_on_deck sort");
            s["source"]="memory";s["live"]=true;s["phase"]=phase;s["state_id"]=state;
            s["money"]=Val(game,"dollars");s["ante"]=Val(reset,"ante");s["score"]=s["chips"];
            s["deck"]=Val(game,"selected_back.effect.center.key")??Val(game,"selected_back_key");
            s["target"]=Val(game,"blind.chips");s["blind"]=Fields(Field(game,"blind"),"name chips disabled");
            s["blinds"]=Fields(Field(reset,"blind_choices"),"Small Big Boss");
            s["tags"]=Fields(Field(reset,"blind_tags"),"Small Big Boss");
            s["blind_states"]=Fields(Field(reset,"blind_states"),"Small Big Boss");
            foreach(var k in "hands_left discards_left reroll_cost".Split())s[k]=Val(round,k);
            s["deck_remaining"]=Val(g,"deck.config.card_count");
            s["hand_limit"]=Val(g,"hand.config.card_limit");
            s["joker_limit"]=Val(g,"jokers.config.card_limit");
            s["consumable_limit"]=Val(g,"consumeables.config.card_limit");
            var selected=new List<int>();
            foreach(var area in "hand jokers consumeables shop_jokers shop_booster shop_vouchers pack_cards play".Split())
                s[area=="consumeables"?"consumables":area=="shop_jokers"?"shop":area]=CardsIn(g,area,selected);
            s["selected"]=selected;
            long focus=PathTo(g,"CONTROLLER.focused.target");
            s["focus_index"]=null;s["focus_area"]=null;
            if(Tag(focus)==11)foreach(string area in "hand jokers consumeables shop_jokers shop_booster shop_vouchers pack_cards".Split()){
                int at=ArrayPart(PathTo(g,area+".cards")).IndexOf(focus);
                if(at>=0){s["focus_index"]=at+1;s["focus_area"]=area;break;}
            }
            var shortcuts=new Map();
            foreach(string key in "a b x y leftshoulder rightshoulder".Split()){
                var list=ArrayPart(PathTo(g,"CONTROLLER.button_registry."+key));
                shortcuts[key]=list.Select(v=>Val(v,"node.config.id")??Val(v,"config.button")??Val(v,"node.config.button")).ToArray();
            }
            s["shortcuts"]=shortcuts;
            s["controller"]=Val(g,"CONTROLLER.HID.controller");
            s["focus_button"]=Val(g,"CONTROLLER.focused.target.config.button")??Val(g,"CONTROLLER.hovering.target.config.button");
            s["paused"]=Val(g,"SETTINGS.paused");
            s["profile"]=Val(g,"SETTINGS.profile");
            s["focus"]=Fields(focus,"config.id config.button config.func config.ref_value config.choice config.ref_table.id config.ref_table.current_option config.ref_table.opt_callback config.ref_table.cycle_config.current_option config.ref_table.cycle_config.opt_callback");
            s["seeded"]=Val(game,"seeded");
            s["used_vouchers"]=Values(Field(game,"used_vouchers"));
            s["active_tags"]=ArrayPart(Field(game,"tags")).Select(x=>Fields(x,"key name triggered")).ToArray();
            s["challenge"]=Val(game,"challenge");
            s["seed"]=Val(game,"pseudorandom.seed");
            var rows=new List<Map>();Walk(PathTo(g,"OVERLAY_MENU.UIRoot"),rows,0);s["rows"]=rows.Where(x=>!Convert.ToString(x["button"]).Contains("delete")).ToList();
            s["button"]=Val(focus,"config.button");s["focus_id"]=Val(focus,"config.id");
            s["setup_mode"]=Val(g,"SETTINGS.current_setup");s["setup_deck"]=Val(game,"viewed_back.effect.center.key");
            s["setup_stake"]=rows.Where(x=>Object.Equals(x["ref_table.opt_callback"],"change_stake")).Select(x=>x["ref_table.current_option"]).FirstOrDefault();
            s["editing"]=Val(g,"CONTROLLER.text_input_hook.config.ref_table.ref_value");
            s["setup_seed"]=Val(g,"setup_seed");
            var hands=new Map();
            foreach(var name in "High Card|Pair|Two Pair|Three of a Kind|Straight|Flush|Full House|Four of a Kind|Straight Flush|Five of a Kind|Flush House|Flush Five".Split('|'))
                hands[name]=Fields(PathTo(game,"hands."+name),"level chips mult played");
            s["hands"]=hands;
            tables.Clear();
            if(!Object.Equals(Val(g,"STATE"),state)||Field(g,"GAME")!=game||!Object.Equals(Val(game,"chips"),s["score"]))throw new InvalidOperationException("Game transitioning; read again");
            using(var sha=System.Security.Cryptography.SHA256.Create())
                s["revision"]=BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(json.Serialize(s)))).Replace("-","").ToLowerInvariant();
            s["read_ms"]=sw.ElapsedMilliseconds;
            return s;
        }
    }
}
