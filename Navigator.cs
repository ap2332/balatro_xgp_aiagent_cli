using System;
using System.Linq;
using System.Threading;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using Map=System.Collections.Generic.Dictionary<string,object>;

partial class Bal {
    static readonly string[] Goals="focus-blind blind next cashout reroll main-menu new-menu profile new-run challenge continue use".Split();
    sealed class Navigator {
        readonly Live live;
        Map s;
        readonly object profile;
        public Navigator(Live reader,Map state){live=reader;s=state;profile=s["profile"];}
        IEnumerable<Map> Rows {get{return (List<Map>)s["rows"];}}
        string Button {get{return Get(s,"button") as string;}}
        string Id {get{return Convert.ToString(s["focus_id"]);}}
        bool Has(string b){return Rows.Any(x=>Object.Equals(x["button"],b));}
        bool Menu {get{return Object.Equals(s["phase"],"menu");}}
        bool Paused {get{return Object.Equals(s["paused"],true);}}
        void Refresh(int ms){Thread.Sleep(ms);s=live.Snapshot();}
        void MoveKey(string k,int ms=110){
            Check(Object.Equals(profile,s["profile"]),"Profile changed");
            s=Tap(live,k);Refresh(ms);
        }
        void Press(string expected,int ms=550){
            var rev=s["revision"];Refresh(0);
            Check(Button==expected && Object.Equals(rev,s["revision"]),"Unexpected focus or state");
            MoveKey("A",ms);
        }
        void Seek(Func<bool> done,string direction,int limit){
            for(int i=0;i<limit&&!done();i++)MoveKey(direction);
            Check(done(),"Requested control unavailable");
        }
        // Keep only the most recent failed revisions per operation, independent of CLI lifetime.
        bool Cooling(string op){
            using(var store=System.IO.IsolatedStorage.IsolatedStorageFile.GetUserStoreForAssembly()){
                if(!store.FileExists(op)||store.GetLastWriteTime(op)<DateTimeOffset.UtcNow.AddSeconds(-30))return false;
                using(var input=new System.IO.StreamReader(store.OpenFile(op,System.IO.FileMode.Open,System.IO.FileAccess.Read)))
                    return input.ReadToEnd().Split(' ').Contains((string)s["revision"]);
            }
        }
        void RememberFailure(string op,Map initial){
            using(var store=System.IO.IsolatedStorage.IsolatedStorageFile.GetUserStoreForAssembly())
            using(var output=new System.IO.StreamWriter(store.CreateFile(op)))
                output.Write(initial["revision"]+" "+s["revision"]);
        }
        bool ReadyHand(Map before){
            return !Paused && Object.Equals(s["phase"],"hand") && ListOf(s,"hand").Length>0 &&
                Object.Equals(s["profile"],profile) && Object.Equals(s["seed"],before["seed"]);
        }
        bool BlindReady {get{return Button=="select_blind" && Object.Equals(s["controller"],true);}}
        int FocusBlind(){
            var initial=s;
            Check(!Paused && Object.Equals(s["phase"],"blind_select"),"Not selecting blind");
            if(BlindReady)return 0;
            // Share a short backoff across separate invocations on the same desktop.
            Check(!Cooling("focus"),"FOCUS_COOLDOWN");
            int moves=0,unchanged=0;
            foreach(var key in new[]{"Left","Down","Right","Up","Left","Down","Right","Up"}){
                var prior=s["revision"];
                MoveKey(key,170);moves++;
                foreach(string field in new[]{"profile","seed","round","ante","phase","blind_on_deck","paused"})
                    Check(Object.Equals(initial[field],s[field]),"Blind selection changed");
                if(BlindReady)return moves;
                unchanged=Object.Equals(prior,s["revision"])?unchanged+1:0;
                if(unchanged>=4)break;
            }
            RememberFailure("focus",initial);
            throw new Exception("FOCUS_EXHAUSTED");
        }
        void Open(bool main){
            if(Menu && !Paused){
                if(main)return;
                if(Button!="setup_run")Seek(()=>Button=="setup_run","Left",5);
            }else{
                if(!Paused)MoveKey("Start",550);
                string b=main?"go_to_menu":"setup_run";
                Check(Has(b),"Close other overlays first");
                if(Button!="settings")Seek(()=>Button=="settings"||Button==b,"Up",9);
                Seek(()=>Button==b,"Down",4);
            }
            Press(main?"go_to_menu":"setup_run",main?2600:750);
        }
        string Tab {get{return Rows.Where(x=>Object.Equals(x["chosen"],true)&&Object.Equals(x["button"],"change_tab")).Select(x=>x["id"] as string).FirstOrDefault();}}
        void Profile(int n){
            Check(Menu&&!Paused,"Return to main menu first");
            if(Convert.ToInt32(profile)==n)return;
            Seek(()=>Button=="profile_select","Left",6);
            Press("profile_select");
            string target="tab_but_"+n;
            Check(Tab=="tab_but_"+profile,"Unexpected profile tab");
            Seek(()=>Tab==target,n>Convert.ToInt32(profile)?"RightShoulder":"LeftShoulder",2);
            Seek(()=>Button=="load_profile","Down",2);
            Check(Tab==target,"Wrong profile");
            Press("load_profile",3200);
        }
        [DllImport("user32.dll")] static extern bool PostMessageW(IntPtr w,int msg,int key,int data);
        [DllImport("user32.dll")] static extern int MapVirtualKeyW(int key,int mode);
        void Seed(string seed){
            Seek(()=>Button=="start_setup_run","Down",4);
            MoveKey("Left");
            Check(Rows.Any(x=>Object.Equals(x["func"],"toggle_seeded_run")),"No seed toggle");
            Press("toggle_button");
            MoveKey("Up");
            Seek(()=>Button=="select_text_input","Down",4);
            Press("select_text_input");
            string prefix="";
            foreach(char c in seed){
                Refresh(0);
                Check(Object.Equals(s["editing"],"setup_seed") && Convert.ToString(s["setup_seed"])==prefix && Object.Equals(profile,s["profile"]),"Seed field changed");
                InputInfo();
                int bits=(MapVirtualKeyW(c,0)<<16)|1;
                Check(PostMessageW(win,256,c,bits),"Seed input failed");
                Thread.Sleep(65);
                Check(PostMessageW(win,257,c,bits|unchecked((int)0xc0000000)),"Seed release failed");
                Thread.Sleep(100);prefix+=c;
            }
            MoveKey("B",400);
            Check(Object.Equals(s["setup_seed"],seed),"Seed mismatch");
            for(int i=0;i<12 && Button!="start_setup_run";i++){
                if(Button=="exit_overlay_menu")MoveKey("Up");
                else if(Button=="select_text_input"||Button=="paste_seed"||Button=="toggle_button")MoveKey("Right");
                else MoveKey("Down");
            }
            Check(Button=="start_setup_run","Seed entered but start button unavailable");
        }
        void RunSetup(string deck,int stake,string seed){
            if(!Rows.Any(x=>Object.Equals(x["ref_table.opt_callback"],"change_viewed_back")))MoveKey("LeftShoulder",550);
            Check(Object.Equals(s["setup_mode"],"New Run") && Id=="tab_shoulders","Not on new run tab");
            MoveKey("Down");
            Seek(()=>Object.Equals(s["setup_deck"],deck),"Right",15);
            Check(Has("start_setup_run"),"Deck locked");
            MoveKey("Down");
            Seek(()=>Convert.ToInt32(s["setup_stake"])==stake,"Right",8);
            if(seed!=null)Seed(seed);
            else Seek(()=>Button=="start_setup_run","Down",3);
            Check(Object.Equals(s["setup_mode"],"New Run") && Object.Equals(s["setup_deck"],deck) &&
                Convert.ToInt32(s["setup_stake"])==stake && (seed==null?!Has("paste_seed"):Has("paste_seed")&&Object.Equals(s["setup_seed"],seed)),"Setup mismatch");
            Press("start_setup_run",3200);
        }
        void Challenge(int index){
            if(!Has("challenge_list"))MoveKey("LeftShoulder",550);
            if(!Has("challenge_list"))MoveKey("LeftShoulder",550);
            Check(Has("challenge_list"),"Challenges locked");
            Seek(()=>Button=="challenge_list","Down",3);
            Press("challenge_list");
            if(index>10)MoveKey("Right",500);
            Seek(()=>Button=="change_challenge_description"&&Id==index.ToString(),"Up",11);
            Press("change_challenge_description");
            MoveKey("Right");
            if(Button!="start_challenge_run")Seek(()=>Button=="start_challenge_run","Down",4);
            Check(Id==index.ToString(),"Challenge mismatch");
            Press("start_challenge_run",3200);
        }
        void Use(int index){
            Check(!Paused,"Close overlay first");
            var cards=ListOf(s,"consumables");
            Check(index<=cards.Length,"Missing consumable");
            var selected=Selected(s);
            if(Object.Equals(s["focus_area"],"hand"))
                Seek(()=>Convert.ToInt32(s["focus_index"])==ListOf(s,"hand").Length,"Right",20);
            Seek(()=>Object.Equals(s["focus_area"],"consumeables"),"Up",5);
            Seek(()=>Object.Equals(s["focus_area"],"consumeables")&&Convert.ToInt32(s["focus_index"])==index,
                Convert.ToInt32(s["focus_index"])>index?"Left":"Right",cards.Length);
            Refresh(0);
            Check(Object.Equals(s["focus_area"],"consumeables")&&Convert.ToInt32(s["focus_index"])==index &&
                selected.SequenceEqual(Selected(s)) && json.Serialize(cards)==json.Serialize(s["consumables"]) &&
                ((object[])Get(s,"shortcuts.rightshoulder")).Contains("use_card"),"Consumable cannot be used here");
            MoveKey("RightShoulder",1800);
        }
        public object Execute(Map q,string op){
            int n=op=="profile"||op=="challenge"||op=="new-run"?Number(q,"profile",1,3):Convert.ToInt32(profile);
            string deck=Get(q,"deck") as string,seed=Get(q,"seed") as string;
            int stake=op=="new-run"?Number(q,"stake",1,8):0;
            int index=op=="challenge"||op=="use"?Number(q,"index",1,20):0;
            if(op=="new-run"||op=="challenge")Check(n==Convert.ToInt32(profile),"Switch to requested profile first");
            if(op=="new-run")Check(deck!=null&&deck.StartsWith("b_")&&(!q.ContainsKey("seed")||seed!=null&&System.Text.RegularExpressions.Regex.IsMatch(seed,@"\A[A-Z0-9]{1,8}\z")),"Expected deck key and optional uppercase seed");
            if(op=="use"){
                Check(index<=ListOf(s,"consumables").Length&&!Paused,"Missing consumable or overlay open");
                if(q.ContainsKey("cards"))Plan(new Map{{"op","select"},{"cards",q["cards"]}},s);
            }
            if(!Object.Equals(Get(q,"execute"),true))return new{ok=true,status="preview",state=s};
            ConnectPad();
            Check(Object.Equals(live.Snapshot()["revision"],s["revision"]),"State changed during connection");
            bool ok=false;
            switch(op){
                case "focus-blind":case "blind":
                    int moves=FocusBlind();
                    if(op=="focus-blind")return new{ok=true,status="focused",moves=moves,state=s};
                    Check(!Paused&&Object.Equals(s["phase"],"blind_select"),"Not selecting blind");
                    Check(!Cooling("confirm"),"FOCUS_COOLDOWN");
                    var focused=s;
                    Press("select_blind",750);
                    for(int poll=0;poll<20 && !Paused && !ReadyHand(focused);poll++)Refresh(250);
                    ok=ReadyHand(focused);
                    if(!ok)RememberFailure("confirm",focused);
                    break;
                case "next":case "reroll":
                    Check(!Paused&&Object.Equals(s["phase"],"shop"),"Not shopping");
                    string key=op=="next"?"y":"x";
                    Check(((object[])Get(s,"shortcuts."+key)).Contains(op=="next"?"next_round_button":"reroll_shop"),"Shortcut unavailable");
                    var old=s["money"];MoveKey(key.ToUpperInvariant(),1800);
                    ok=op=="next"?Object.Equals(s["phase"],"blind_select"):!Object.Equals(old,s["money"]);break;
                case "cashout":
                    Check(!Paused&&Object.Equals(s["phase"],"round_eval"),"Not at payout");
                    Press("cash_out",2200);ok=Object.Equals(s["phase"],"shop");break;
                case "profile":Profile(n);ok=Convert.ToInt32(s["profile"])==n;break;
                case "main-menu":Open(true);ok=Menu&&!Paused;break;
                case "use":
                    var inventory=ListOf(s,"consumables");
                    if(q.ContainsKey("cards")){
                        s=SelectWithPad(live,s,q,"select");
                        Check(json.Serialize(inventory)==json.Serialize(s["consumables"]),"Consumables changed");
                    }
                    Use(index);ok=ListOf(s,"consumables").Length<inventory.Length;break;
                default:
                    if(Id!="tab_shoulders")Open(false);
                    Check(Rows.Any(x=>Object.Equals(x["func"],"toggle_seeded_run"))||Has("challenge_list"),"Not a run setup screen");
                    if(op=="new-menu"){
                        if(Object.Equals(s["setup_mode"],"Continue"))MoveKey("LeftShoulder",550);
                        ok=Id=="tab_shoulders" && Object.Equals(s["setup_mode"],"New Run") && s["setup_stake"]!=null;break;
                    }
                    if(op=="continue"){
                        if(!Object.Equals(s["setup_mode"],"Continue"))MoveKey("RightShoulder",550);
                        Seek(()=>Button=="start_setup_run","Down",5);
                        Check(Object.Equals(s["setup_mode"],"Continue")&&!Has("option_cycle"),"No continue");
                        Press("start_setup_run",3200);ok=!Menu&&!Paused;
                    }else if(op=="challenge"){
                        Challenge(index);ok=!Paused&&s["challenge"]!=null;
                    }else{
                        RunSetup(deck,stake,seed);
                        ok=!Paused&&Object.Equals(s["phase"],"blind_select")&&Object.Equals(s["deck"],deck)&&Convert.ToInt32(s["stake"])==stake&&(seed==null||Object.Equals(s["seed"],seed));
                    }
                    break;
            }
            return new{ok=ok,status=ok?"verified":"unconfirmed",state=s};
        }
    }
}
