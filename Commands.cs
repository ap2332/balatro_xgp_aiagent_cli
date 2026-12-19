using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Diagnostics;
using System.Threading;
using System.Collections.Generic;
using Map=System.Collections.Generic.Dictionary<string,object>;

partial class Bal {
    static int Number(Map req,string key,int min,int max,int fallback=-1){
        object v=Get(req,key);
        if(v==null && fallback>=0)return fallback;
        Check(v is int && (int)v>=min && (int)v<=max,"Invalid "+key);
        return (int)v;
    }
    static Array ListOf(Map state,string key){return (Array)state[key];}
    static int Position(int i,int count){
        Check(count>=1 && count<=20 && i>=1 && i<=count,"Invalid hand position");
        return (int)Math.Round(1043+(i-(count+1)/2.0)*Math.Min(170,890.0/Math.Max(1,count-1)));
    }
    static List<int[]> Plan(Map q,Map s){
        string op=Get(q,"op") as string;
        int phase=Convert.ToInt32(s["state_id"]);
        var steps=new List<int[]>();
        Action<int,int> click=(x,y)=>steps.Add(new[]{x,y,0});
        if(op=="click"||op=="hover"||op=="right"||op=="drag"){
            int x=Number(q,"x",0,1919),y=Number(q,"y",0,1079);
            if(op=="drag")steps.Add(new[]{x,y,3,Number(q,"to_x",0,1919),Number(q,"to_y",0,1079)});
            else steps.Add(new[]{x,y,op=="right"?1:op=="hover"?2:0});
        }else if(op=="play"||op=="select"||op=="discard"||op=="clear"||op=="sort"){
            int count=ListOf(s,"hand").Length;
            Check(phase==1 && count>0,"No selectable hand in checkpoint");
            if(op=="sort"){
                string by=Get(q,"by") as string;
                Check(by=="rank"||by=="suit","Use rank or suit");
                click(by=="rank"?1000:1085,970);return steps;
            }
            steps.Add(new[]{1040,360,1});
            if(op=="clear")return steps;
            var values=Get(q,"cards") as System.Collections.IList;
            var input=values==null?null:values.Cast<object>().ToArray();
            Check(input!=null && input.Length>=1 && input.Length<=5 && input.All(v=>v is int) && input.Distinct().Count()==input.Length,"Expected 1-5 distinct card indices");
            foreach(int i in input)click(Position(i,count),730);
            if(op!="select"){
                Check(Convert.ToInt32(s[op=="play"?"hands_left":"discards_left"])>0,"Action unavailable");
                click(op=="play"?830:1250,950);
            }
        }else if(op=="blind"||op=="skip"){
            Check((string)s["phase"]=="blind_select","Not at blind selection");
            string blind=s["blind_on_deck"] as string;
            Check(blind=="Small"||blind=="Big"||blind=="Boss","Missing blind");
            Check(op!="skip"||blind!="Boss","Cannot skip boss");
            int x=blind=="Small"?690:blind=="Big"?1044:1396;
            click(x+(op=="skip"?32:0),op=="skip"?816:365);
        }else if(op=="cashout"){
            Check((string)s["phase"]=="round_eval","Not at round end");click(1040,445);
        }else{
            Check(phase==5,"Not in shop or unknown operation");
            int money=Convert.ToInt32(s["money"]);
            if(op=="next")click(695,448);
            else if(op=="reroll"){
                Check(money>=Convert.ToInt32(s["reroll_cost"]),"Insufficient funds");click(690,580);
            }else{
                Check(op=="buy"||op=="voucher"||op=="pack","Unknown operation");
                string area=op=="buy"?"shop":op=="pack"?"shop_booster":"shop_vouchers";
                var items=ListOf(s,area);
                int i=Number(q,"index",1,items.Length);
                var item=items.GetValue(i-1);
                Check(money>=Convert.ToInt32(item.GetType().GetProperty("cost").GetValue(item,null)),"Insufficient cash");
                Check(items.Length<=2,"Use click for expanded shops");
                Check(op!="voucher"||items.Length==1,"Use click for multiple vouchers");
                int x=op=="buy"?(items.Length==1?1176:1085+(i-1)*180):op=="voucher"?842:(items.Length==1?1280:1185+(i-1)*198);
                click(x,op=="buy"?515:845);click(x,op=="buy"?600:996);
            }
        }
        return steps;
    }
    static bool touched;
    static void Dispatch(List<int[]> steps){
        var games=Process.GetProcessesByName("love").Where(Match).ToArray();
        Check(games.Length==1,"Expected a running Store Balatro window");
        win=games[0].MainWindowHandle;
        if(background){
            throw new Exception("No mouse fallback in background mode");
        }
        if(GetForegroundWindow()!=win){SetForegroundWindow(win);Thread.Sleep(420);}
        view=Bounds();Guard();
        foreach(var p in steps){
            touched=true;
            if(p[2]==2)Move(p[0],p[1]);
            else if(p[2]==3){
                Move(p[0],p[1]);mouse_event(2,0,0,0,UIntPtr.Zero);
                try{for(int i=1;i<=10;i++)Move(p[0]+(p[3]-p[0])*i/10,p[1]+(p[4]-p[1])*i/10);}
                finally{mouse_event(4,0,0,0,UIntPtr.Zero);}
            }else Click(p[0],p[1],p[2]==1);
        }
    }
    static bool Ready(Map s){
        string phase=(string)s["phase"];
        if(phase=="hand")return ListOf(s,"hand").Length>0 && ListOf(s,"play").Length==0;
        return phase=="shop"||phase=="blind_select"||phase=="round_eval"||phase=="game_over"||phase=="menu"||phase.EndsWith("_pack");
    }
    static bool Completed(string op,Map before,Map after){
        if(!Ready(after))return false;
        if(op=="play"||op=="discard"){
            if((string)after["phase"]!="hand")return true;
            string key=op=="play"?"hands_left":"discards_left";
            return Convert.ToInt32(after[key])<Convert.ToInt32(before[key]) &&
                !Object.Equals(json.Serialize(before["hand"]),json.Serialize(after["hand"]));
        }
        if(op=="next"||op=="blind"||op=="cashout")return !Object.Equals(before["phase"],after["phase"]);
        if(op=="buy"||op=="pack"||op=="voucher"||op=="reroll")
            return !Object.Equals(before["money"],after["money"]) || !Object.Equals(before["phase"],after["phase"]) ||
                json.Serialize(before["shop"])!=json.Serialize(after["shop"]);
        return true;
    }
    static Live session;
    static object LiveRequest(Map q,string op){
        var live=session??(session=new Live());
        {
            Map s=live.Snapshot();
            if(op=="live"||op=="state"||op=="inspect")return new{ok=true,state=s};
            Check(!q.ContainsKey("auto_cashout")||q["auto_cashout"] is bool,"Expected boolean auto_cashout");
            bool wait=op=="wait";
            string rev=Get(q,"revision") as string;
            if(rev==null && direct && !wait)rev=(string)s["revision"];
            Check(rev!=null && rev.Length==64 && rev.All(Uri.IsHexDigit),"Provide a live revision");
            int timeout=Number(q,"timeout_ms",0,60000,9500);
            if(!wait){
                Check(rev==(string)s["revision"],"Stale live revision");
                if(background&&Goals.Contains(op))return new Navigator(live,s).Execute(q,op);
                Check(Ready(s),"Game transitioning");
                if(background)Check(op=="select"||op=="clear"||op=="play"||op=="discard","Use pad for menu operations");
                var plan=Plan(q,s);
                if(!Object.Equals(Get(q,"execute"),true)){
                    if(background)return new{ok=true,status="preview",input="gamepad",action=op,cards=Get(q,"cards"),state=s};
                    return new{ok=true,status="preview",steps=plan,state=s};
                }
                Check((string)live.Snapshot()["revision"]==rev,"Game changed before input");
                if(background){

                    var selected=SelectWithPad(live,s,q,op);
                    if(op=="select"||op=="clear")return new{ok=true,status="selection_verified",state=selected,window=InputInfo()};
                }else Dispatch(plan);
                if(op=="hover")return new{ok=true,status="input_sent",input_sent=true,confirmed=false,state=live.Snapshot()};
            }
            var timer=Stopwatch.StartNew();
            string candidate=null;
            Map last=s;
            do{
                try{last=live.Snapshot();}
                catch(InvalidOperationException){candidate=null;Thread.Sleep(60);continue;}
                var next=(string)last["revision"];
                if(next!=rev && Completed(op,s,last)){
                    if(candidate==next && background && op=="play" && !Object.Equals(Get(q,"auto_cashout"),false)
                        && Object.Equals(last["phase"],"round_eval") && !Object.Equals(last["won"],true)){
                        for(int i=0;i<45;i++){
                            Thread.Sleep(180);last=live.Snapshot();
                            if(!Object.Equals(last["phase"],"round_eval")||Object.Equals(last["paused"],true)
                                ||!Object.Equals(last["profile"],s["profile"])||!Object.Equals(last["seed"],s["seed"]))break;
                            if(!Object.Equals(last["button"],"cash_out"))continue;
                            var score=last["score"];var target=s["target"];
                            if(!Object.Equals(live.Snapshot()["revision"],last["revision"]))continue;
                            Tap(live,"A");Thread.Sleep(2200);last=live.Snapshot();
                            bool paid=Object.Equals(last["phase"],"shop");
                            return new{ok=paid,status=paid?"cashed_out":"unconfirmed",score=score,target=target,input_sent=true,state=last};
                        }
                        return new{ok=false,status="cashout_unconfirmed",input_sent=true,state=last};
                    }
                    if(candidate==next)return new{ok=true,status="live_changed",input_sent=!wait,elapsed_ms=timer.ElapsedMilliseconds,state=last};
                    candidate=next;
                }else candidate=null;
                if(timer.ElapsedMilliseconds>=timeout)break;
                Thread.Sleep(125);
            }while(timer.ElapsedMilliseconds<=timeout);
            return new{ok=false,status="unconfirmed",input_sent=!wait,state=last};
        }
    }
    static bool direct;
    static object Request(Map q){
        string op=Get(q,"op") as string;
        Check(!String.IsNullOrEmpty(op),"Missing op");
        if(op=="catalog"){using(var reader=new Live())return new{ok=true,state=reader.Catalog()};}
        if(op=="pad")return PadCommand(q);
        Check(!q.ContainsKey("source")||Object.Equals(q["source"],"live")||Object.Equals(q["source"],"wgs"),"Unknown source");
        if(background && !q.ContainsKey("source") && op!="full" && op!="runs")q["source"]="live";
        if(op=="live" || Object.Equals(Get(q,"source"),"live"))return LiveRequest(q,op);
        if(background)Check(op=="state"||op=="inspect"||op=="full"||op=="runs"||op=="wait","Background actions need live state");
        if(op=="runs")return new{ok=true,runs=Runs().OrderByDescending(f=>f.LastWriteTimeUtc).Select(f=>ReadRun(f,false)).ToArray()};
        var s=Latest(op=="full");
        bool execute=Object.Equals(Get(q,"execute"),true);
        if(!execute && op!="wait" && q.ContainsKey("revision") && !Object.Equals(q["revision"],s["revision"])){
            var match=Runs().Select(f=>ReadRun(f,op=="full")).FirstOrDefault(r=>Object.Equals(r["revision"],q["revision"]));
            Check(match!=null,"Unknown revision");s=match;
        }
        if(op=="state"||op=="full"||op=="inspect")return new{ok=true,state=s};
        bool wait=op=="wait";
        string revision=Get(q,"revision") as string;
        Check(revision!=null && revision.Length==64 && revision.All(Uri.IsHexDigit),"Pass the checkpoint revision");
        int ms=Number(q,"timeout_ms",0,60000,4500);
        if(!wait){
            Check(revision==(string)s["revision"],"Stale revision; refresh state");
            var steps=Plan(q,s);
            if(!execute)return new{ok=true,status="preview",steps=steps,state=s};
            Check(Object.Equals(Latest(false)["revision"],revision),"Checkpoint changed before dispatch");
            Dispatch(steps);
            if(op=="hover"||op=="select"||op=="clear"||op=="sort"||op=="right")
                return new{ok=true,status="input_sent",input_sent=true,confirmed=false,state=s};
        }
        var timer=Stopwatch.StartNew();
        while(true){
            try{
                var after=Latest(false);
                if(revision!=(string)after["revision"]){
                    Check(Object.Equals(Get(s,"deck"),Get(after,"deck")),"Active checkpoint switched");
                    return new{ok=true,status="checkpoint_changed",input_sent=!wait,state=after};
                }
            }catch(IOException){ }
            if(timer.ElapsedMilliseconds>=ms)break;
            Thread.Sleep(180);
        }
        return new{ok=false,status="unconfirmed",input_sent=!wait,state=s};
    }
    static void ResetReader(){ if(session!=null){session.Dispose();session=null;} }
    static int Main(string[] args){
        try{return Run(args);}finally{ResetReader();ReleasePad();}
    }
    static int Run(string[] args){
        Console.OutputEncoding=new UTF8Encoding(false);
        try{
            if(args.Length==1 && args[0]=="--pad-host")return ServePad();
            if(args.Length>0 && args[0]=="--background"){background=true;args=args.Skip(1).ToArray();}
            if(args.Length==0||args[0]=="help"||args[0]=="--help"||args[0]=="-h"){
                Console.WriteLine("bal 0.6.1 | catalog | --background focus-blind/profile/new-menu/new-run/challenge/continue/main-menu/use/blind/next/cashout/reroll | schema | pad-status | pad-connect | pad-disconnect | --background pad BUTTON | --background select/play/discard/clear/json | live | state | full | runs | json (stdin JSON Lines) | wait REV | test | status | shot FILE.png | click/hover X Y | select/play/discard 1,3,4");
                return 0;
            }
            string op=args[0];
            if(op=="catalog"){using(var reader=new Live())Console.WriteLine(json.Serialize(reader.Catalog()));return 0;}
            if(op=="schema"){Console.WriteLine(json.Serialize(Schema()));return 0;}
            if(op=="pad-connect"||op=="pad-status"||op=="pad-disconnect"){
                Console.WriteLine(json.Serialize(PadCall(op=="pad-connect"?KeepOp:op=="pad-status"?StatusOp:StopOp)));return 0;
            }
            if(op=="input-info"){Console.WriteLine(json.Serialize(InputInfo()));return 0;}if(op=="live"){using(var live=new Live()){var s=live.Snapshot();Console.WriteLine(json.Serialize(s));return 0;}}
            if(op=="pad"){Check(args.Length==2,"Expected button");direct=true;return AgentReply(json.Serialize(new{op="pad",button=args[1],execute=true}));}
            if(op=="json"){
                string line;int code=0;
                while((line=Console.ReadLine())!=null)code=Math.Max(code,AgentReply(line));
                return code;
            }
            if(op=="state"||op=="full"||op=="inspect"){Console.WriteLine(json.Serialize(Latest(op=="full")));return 0;}
            if(op=="runs")return AgentReply("{\"op\":\"runs\"}");
            if(op=="test"){RunTests();return 0;}
            if(op=="status"){
                bool visible=Process.GetProcessesByName("love").Any(Match);
                CheckVisibility(visible);
                Console.WriteLine(json.Serialize(new{running=visible,runs=Runs().Count()}));return 0;
            }
            if(op=="shot"){
                Check(!background,"No desktop capture in background mode");
                Check(args.Length==2 && args[1].EndsWith(".png",StringComparison.OrdinalIgnoreCase),"Expected a PNG path");
                Dispatch(new List<int[]>());
                using(var b=Frame())using(var f=File.Open(args[1],FileMode.CreateNew))b.Save(f,System.Drawing.Imaging.ImageFormat.Png);
                Console.WriteLine("{\"ok\":true}");return 0;
            }
            var q=new Map{{"op",op},{"execute",true}};
            if(op=="live-wait"){q["source"]="live";q["op"]="wait";op="wait";}
            if(op=="wait"){Check(args.Length==2,"Pass revision");q["revision"]=args[1];}
            else{
                direct=true;q["source"]="live";
                if(op=="profile"){Check(args.Length==2,"Pass profile");q["profile"]=int.Parse(args[1]);}
                else if(op=="use"){Check(args.Length==2||args.Length==3,"Pass index [targets]");q["index"]=int.Parse(args[1]);if(args.Length==3)q["cards"]=args[2].Split(',').Select(int.Parse).ToArray();}
                else if(op=="new-run"){Check(args.Length==4||args.Length==5,"Pass profile deck stake [seed]");q["profile"]=int.Parse(args[1]);q["deck"]=args[2];q["stake"]=int.Parse(args[3]);if(args.Length==5)q["seed"]=args[4];}
                else if(op=="challenge"){Check(args.Length==3,"Pass profile index");q["profile"]=int.Parse(args[1]);q["index"]=int.Parse(args[2]);}
                else if(op=="click"||op=="hover"||op=="right"){
                    Check(args.Length==3,"Expected X Y");q["x"]=int.Parse(args[1]);q["y"]=int.Parse(args[2]);q["timeout_ms"]=400;
                }else if(op=="select"||op=="play"||op=="discard"){
                    Check(args.Length==2,"Expected positions");q["cards"]=args[1].Split(',').Select(int.Parse).ToArray();
                }else if(op=="buy"||op=="pack"||op=="voucher"){
                    Check(args.Length==2,"Pass index");q["index"]=int.Parse(args[1]);
                }else if(op=="sort"){Check(args.Length==2,"Pass rank or suit");q["by"]=args[1];}
                else Check(args.Length==1,"Unexpected arguments");
            }
            return AgentReply(json.Serialize(q));
        }catch(Exception e){
            if(e is UnauthorizedAccessException){
                Console.WriteLine(json.Serialize(new{ok=false,running=(bool?)null,error=e.Message,
                    error_code=RestrictedSession()?"SANDBOX_RESTRICTED":"ACCESS_DENIED",retryable=false,
                    suggested_action="check_desktop_permissions"}));return 1;
            }
            Console.WriteLine(json.Serialize(new{ok=false,error=e.Message}));return 1;
        }
    }
}
