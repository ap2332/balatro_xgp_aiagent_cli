using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Diagnostics;
using System.Linq;
using System.Collections.Generic;
using Nefarius.ViGEm.Client;
using Nefarius.ViGEm.Client.Targets;
using Button=Nefarius.ViGEm.Client.Targets.Xbox360.Xbox360Button;
using Map=System.Collections.Generic.Dictionary<string,object>;

partial class Bal {
    static bool background;
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr w);
    static object InputInfo(){
        var games=Process.GetProcessesByName("love").Where(Match).ToArray();
        CheckVisibility(games.Length>0);Check(games.Length==1,"Expected one running Microsoft Store Balatro game");
        var game=games[0];
        win=game.MainWindowHandle;
        return new{background=background,foreground=GetForegroundWindow()==win,minimized=IsIconic(win)};
    }
    static ViGEmClient client;
    static IXbox360Controller pad;
    static void ReleasePad(){
        try{if(pad!=null)pad.Disconnect();}finally{pad=null;if(client!=null)client.Dispose();client=null;}
    }
    static void ConnectPad(){InputInfo();PadCall(KeepOp);}
    static void OpenDevice(){
        if(pad!=null)return;
        InputInfo();
        client=new ViGEmClient();
        var device=client.CreateXbox360Controller();
        device.Connect();pad=device;
        Thread.Sleep(2200);
    }
    static Button ResolveButton(string name){
        Check(Buttons.Contains(name),"Unknown gamepad button");
        return (Button)typeof(Button).GetField(name).GetValue(null);
    }
    static Map Tap(Live reader,string key){
        ResolveButton(key);InputInfo();
        if(key=="A")Check(!Convert.ToString(reader.Snapshot()["button"]).Contains("delete"),"Deletion is unavailable");
        Check(!IsIconic(win)&&GetAsyncKeyState(27)>=0,"Minimized or cancelled");
        reader.Snapshot();
        touched=true;
        PadCall((byte)(FirstButton+Array.IndexOf(Buttons,key)));
        Thread.Sleep(150);
        return reader.Snapshot();
    }
    static int[] Selected(Map m){return ((List<int>)m["selected"]).OrderBy(i=>i).ToArray();}
    static void ValidateHand(Map before,Map current){
        Check((string)current["phase"]=="hand" && !Object.Equals(current["paused"],true) &&
              Object.Equals(before["round"],current["round"]) && Object.Equals(before["hands_left"],current["hands_left"]) &&
              Object.Equals(before["discards_left"],current["discards_left"]),"Hand is no longer active");
        var initial=ListOf(before,"hand");var actual=ListOf(current,"hand");
        Check(initial.Length==actual.Length,"Hand size changed");
        for(int i=0;i<initial.Length;i++){
            var prop=initial.GetValue(i).GetType().GetProperty("sort_id");
            Check(Object.Equals(prop.GetValue(initial.GetValue(i),null),prop.GetValue(actual.GetValue(i),null)),"Hand order changed");
        }
    }
    static Map SelectWithPad(Live live,Map before,Map q,string op){
        ConnectPad();
        var target=op=="clear"?new int[0]:((System.Collections.IList)q["cards"]).Cast<int>().OrderBy(i=>i).ToArray();
        var current=live.Snapshot();
        ValidateHand(before,current);
        Check(Selected(before).SequenceEqual(Selected(current)),"Selection changed during connection");
        var initial=Selected(before);
        var changes=initial.Except(target).Concat(target.Except(initial)).ToArray();
        foreach(int i in changes){
            for(int step=0;step<=ListOf(before,"hand").Length+1;step++){
                ValidateHand(before,current);
                int at=Object.Equals(current["focus_area"],"hand")?Convert.ToInt32(current["focus_index"]):0;
                if(at==i && Object.Equals(current["controller"],true))break;
                Check(at!=0 || step==0,"Focus left the hand");
                current=Tap(live,at>i?"Left":"Right");
            }
            var check=live.Snapshot();
            ValidateHand(before,check);
            Check(Object.Equals(check["focus_area"],"hand") && Convert.ToInt32(check["focus_index"])==i &&
                Object.Equals(check["controller"],true) && Selected(check).SequenceEqual(Selected(current)),"Focus changed");
            current=Tap(live,"A");
            ValidateHand(before,current);
            Check(Selected(current).Contains(i)==target.Contains(i),"Card selection failed");
        }
        current=live.Snapshot();
        ValidateHand(before,current);
        Check(Selected(current).SequenceEqual(target),"Wrong selection; stopped");
        if(op=="play"||op=="discard"){
            var key=op=="play"?"x":"y";
            Check(((object[])Get(current,"shortcuts."+key)).Contains(op+"_button") &&
                Object.Equals(current["controller"],true),"Gamepad binding unavailable");
            Tap(live,key.ToUpperInvariant());
        }
        return current;
    }
    static object PadCommand(Map q){
        Check(background,"Use --background for controller input");
        string key=Get(q,"button") as string;
        ResolveButton(key);
        var live=session??(session=new Live());
        var before=live.Snapshot();
        Check(direct||Object.Equals(before["revision"],Get(q,"revision")),"Refresh live revision");
        if(!Object.Equals(Get(q,"execute"),true))return new{ok=true,status="preview",button=key,state=before};
        ConnectPad();
        Check(Object.Equals(live.Snapshot()["revision"],before["revision"]),"State changed while connecting");
        var after=Tap(live,key);
        bool changed=!Object.Equals(before["revision"],after["revision"]);
        return new{ok=changed,status=changed?"live_changed":"unconfirmed",input_sent=true,state=after,window=InputInfo()};
    }
}
