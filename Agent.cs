using System;
using System.Linq;
using System.Collections.Generic;
using Map=System.Collections.Generic.Dictionary<string,object>;

partial class Bal {
    static readonly string[] Queries="schema catalog live state inspect full runs wait".Split();
    static readonly string[] Actions="focus-blind main-menu new-menu profile new-run challenge continue use pad select clear play discard sort blind skip cashout next buy pack voucher reroll click right hover drag".Split();
    static object Schema(){
        return new{
            version="0.6.1",protocol="JSON Lines",queries=Queries,actions=Actions,
            background_actions="blind next cashout reroll focus-blind main-menu new-menu profile new-run challenge continue use pad select clear play discard".Split(),buttons=Buttons,
            required=new{all="op",actions="revision (64 hex characters)",wait="revision",
                new_run="profile (1..3), deck (b_*), stake (1..8), optional seed (1..8 A-Z/0-9)",challenge="profile and index (1..20)",profile="profile (1..3)",use="index in consumables, optional cards array for hand targets",
                select_play_discard="cards: 1-5 distinct one-based indices",sort="by: rank or suit",
                pad="button: case sensitive, --background only",buy_pack_voucher="index: one-based",
                click_right_hover="x y: 0..1919, 0..1079",drag="x y to_x to_y"},
            optional=new{auto_cashout="background play, default true",source="live or wgs",fields="array of top-level state field names",timeout_ms="0..60000",
                execute="boolean, defaults to false",request_id="string for correlation only"},
            safety="JSON actions preview unless execute=true. Direct action commands execute immediately. Never retry input blindly.",
            exits=new{success=0,error=1,unconfirmed=2},
            examples=new object[]{new{op="live",fields=new[]{"phase","money","hand"}},new{op="play",source="live",cards=new[]{1,3},revision="<live revision>",execute=false}}
        };
    }
    static int AgentReply(string line){
        touched=false;
        string id=null,code="INVALID_JSON",op=null;
        try{
            Map q=json.Deserialize<Map>(line);
            Check(q!=null,"Expected a request object");
            code="INVALID_ARGUMENT";
            if(q.ContainsKey("request_id")){
                id=q["request_id"] as string;Check(id!=null&&id.Length<=128,"Invalid request_id");
            }
            op=Get(q,"op") as string;
            Check(Queries.Contains(op)||Actions.Contains(op),"Unknown operation");
            Check(!q.ContainsKey("execute")||q["execute"] is bool,"execute must be boolean");
            HashSet<string> fields=null;
            if(q.ContainsKey("fields")){
                var keys=q["fields"] as System.Collections.IList;
                Check(keys!=null&&keys.Count>0&&keys.Cast<object>().All(x=>x is string),"Expected a nonempty fields array");
                fields=new HashSet<string>(keys.Cast<string>()){"revision","source","live"};
                Check(op!="runs"&&op!="schema","fields needs a state response");
            }
            code="REQUEST_FAILED";
            var response=op=="schema"?(object)new{ok=true,schema=Schema()}:Request(q);
            var data=new Map();
            foreach(var p in response.GetType().GetProperties())data[p.Name]=p.GetValue(response,null);
            if(id!=null)data["request_id"]=id;
            if(fields!=null&&data.ContainsKey("state")){
                var state=(Map)data["state"];
                data["state"]=state.Where(k=>fields.Contains(k.Key)).ToDictionary(k=>k.Key,k=>k.Value);
            }
            bool ok=Object.Equals(data["ok"],true);
            if(!ok){data["error_code"]="UNCONFIRMED";data["retryable"]=false;data["suggested_action"]="read_state";}
            Console.WriteLine(json.Serialize(data));Console.Out.Flush();return ok?0:2;
        }catch(Exception e){
            ResetReader();
            string msg=e.Message;
            if(msg=="FOCUS_EXHAUSTED"||msg=="FOCUS_COOLDOWN")code=msg;
            else if(e is UnauthorizedAccessException && RestrictedSession())code="SANDBOX_RESTRICTED";
            else if(touched)code="INPUT_UNCERTAIN";
            else if(msg=="Live table unavailable"||msg=="Game table not found")code="LIVE_STATE_UNAVAILABLE";
            else if(e is UnauthorizedAccessException)code="ACCESS_DENIED";
            else if(code=="REQUEST_FAILED"){
                if(msg.StartsWith("Stale")||msg.StartsWith("Unknown revision")||msg.Contains("changed before"))code="STALE_REVISION";
                else if(msg.Contains("transitioning"))code="TRANSITION";
                else if(msg.StartsWith("Expected one Store")||msg.StartsWith("Expected a running"))code="GAME_UNAVAILABLE";
                else if(msg.StartsWith("Invalid ")||msg.StartsWith("Expected 1-5")||msg.StartsWith("Pass ")||msg.StartsWith("Provide "))code="INVALID_ARGUMENT";
            }
            bool retry=(code=="TRANSITION"||code=="LIVE_STATE_UNAVAILABLE")&&!touched&&Queries.Contains(op);
            Console.WriteLine(json.Serialize(new{ok=false,request_id=id,error_code=code,error=msg,retryable=retry,
                suggested_action=code=="SANDBOX_RESTRICTED"?"check_desktop_permissions":
                    code.StartsWith("FOCUS_")?"stop_and_inspect_focus":code.StartsWith("INVALID")?"check_schema":"read_state",input_may_have_started=touched}));
            Console.Out.Flush();return 1;
        }
    }
}
