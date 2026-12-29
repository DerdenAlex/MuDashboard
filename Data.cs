using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
public class Entry {
 public static string LevelHint(string name){
   string prefix;
   switch(name){
     case "Blood Castle":prefix="BC";break;
     case "Devil Square":prefix="DS";break;
     case "Chaos Castle":prefix="CC";break;
     case "Illusion Temple":prefix="IT";break;
     default:return null;
   }
   string[] ranges={"10–200","201–400","401–600","601–800","801–1000","1001–1200","1201+"};
   int first=prefix=="IT"?2:0;
   return string.Join("\n",Enumerable.Range(first,7-first).Select(i=>
     prefix+(i-first+1)+"   "+ranges[i]));
 }
 public const string Bag="Pouch of Blessing", Ghost="Fire Flame Ghost", Rabbit="Moon Rabbit";
 public bool IsServer(){return Mode=="web"||Mode=="egg";}
 public static Dictionary<string,int[][]> Calendar=new Dictionary<string,int[][]>();
 public bool Trials(long start,long offset){
   if(Mode=="web"&&Name=="Treasure Goblin")return start>0&&(start+offset)%86400==17*3600;
   return Mode=="egg"&&Name!=Rabbit&&start>0&&(start+offset)%86400==64800;
 }
 public string Name, Mode="web", Tone="", Last="";
 public int Minutes=5, Period;
 public bool Sound=true;
 public long Start;

 public int? LengthMinutes;
 public int EntryMinutes(){
   return Mode=="web"&&(Name=="Blood Castle"||Name=="Devil Square"||Name=="Chaos Castle")?5:0;
 }
 public long GateClose(long now,long end){
   if(end==0||EntryMinutes()==0)return 0;
   long closes=end-60L*(Length()-EntryMinutes());
   return closes>now?closes:0;
 }
 public int StandardLength(){
   if(Mode=="egg")return 30;
   if(Mode!="web")return 0;
   switch(Name){
     case "Blood Castle":return 20;
     case "Devil Square":return 25;
     case "Chaos Castle":return 15;
     case "Illusion Temple":return 16;
     case "White Wizard":return 30;
     case "Power Chicken":return 15;
     case "Golden Treasure Goblin":return 60;
     case "Treasure Goblin":return 30;
     case "Jelly Invasion":return 5;
     case "EXP Bonus":return 90;
     case "Greedy Miner":case "Medusa":case "Golden Goblin":return 60;
     case "Crywolf":return 32;
     default:return 0;
   }
 }
 public bool Estimate(){
   return Mode=="web"&&(StandardLength()==0||Name=="Crywolf"||Name=="Medusa"||Name=="Golden Goblin");
 }
 public int Length(){
   int normal=StandardLength();
   return Math.Max(EntryMinutes(),LengthMinutes??(normal==0&&Mode=="web"?5:normal));
 }
 public long ActiveEnd(long now,long offset){
   long span=60L*Length();
   if(span<=0)return 0;
   long start;
   if(Mode=="once")start=Start;
   else if(Mode=="loop"&&Period>0)
     start=now<Start?0:Start+(now-Start)/(Period*60)*(Period*60);
   else start=Next(now-span+1,offset);
   return start>0&&start<=now&&start+span>now?start+span:0;
 }
 public long SortKey(long now,long offset){
   long end=ActiveEnd(now,offset);
   long gate=GateClose(now,end);
   if(gate!=0)return gate-long.MaxValue;
   if(end!=0)return end-long.MaxValue/2;
   long next=Next(now,offset);
   return next<now?long.MaxValue:next;
 }
 public long Next(long now,long offset){
   if(IsServer()){
     int[][] slots;
     if(offset==long.MinValue||!Calendar.TryGetValue(Name,out slots))return 0;
     long day=(now+offset)/86400;
     long best=long.MaxValue;
     foreach(var slot in slots){
       long delta=slot[0]<0?0:(slot[0]+7-(day+4)%7)%7;
       long t=(day+delta)*86400+slot[1]*3600+slot[2]*60-offset;
       if(t<now)t+=slot[0]<0?86400:604800;
       best=Math.Min(best,t);
     }
     return best;
   }
   if(Mode=="daily"){
     if(offset==long.MinValue)return 0;
     long t=(now+offset)/86400*86400+Period*60-offset;
     return t<now?t+86400:t;
   }
   if(Mode=="loop" && Period>0 && now>Start)
     return Start+((now-Start+Period*60-1)/(Period*60))*Period*60;
   return Start;
 }
}
public class Settings {
 public bool Winter,TrackWindows;
 public string RankingFile="";
 public Dictionary<string,int> ManualLevels=new Dictionary<string,int>();
 public List<string> Characters=new List<string>(new string[7]);
 public string CharacterFeed="";
 public bool Pin,English,Silent,Compact;
 public double X=-9999,Y=-9999,W=384,H=650;
 public long Offset=10800;
 public List<Entry> Items=new List<Entry>();
}
partial class PanelWindow {
 static readonly JavaScriptSerializer json=new JavaScriptSerializer();
 static long Now {get{return DateTimeOffset.UtcNow.ToUnixTimeSeconds();}}
 readonly string folder;
 Settings cfg=new Settings();
 string file {get{return Path.Combine(folder,"settings.json");}}
 long previous;
 bool fallback;
 static Dictionary<string,int[][]> ReadSchedule(string raw){
   var data=json.Deserialize<Dictionary<string,int[][]>>(raw);
   if(data==null||data.Count<17||data.Any(x=>string.IsNullOrWhiteSpace(x.Key)||x.Value==null||x.Value.Length==0||
     x.Value.Any(a=>a==null||a.Length!=3||a[0]<-1||a[0]>6||a[1]<0||a[1]>23||a[2]<0||a[2]>59)))throw new InvalidDataException();
   return data;
 }
 void CalendarSetup(){
   using(var reader=new StreamReader(typeof(Entry).Assembly.GetManifestResourceStream("schedule.json")))
     Entry.Calendar=ReadSchedule(reader.ReadToEnd());
   string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"schedule.json");
   fallback=false;
   if(File.Exists(path))try{
     var data=ReadSchedule(File.ReadAllText(path));
     if(Entry.Calendar.Keys.Except(data.Keys).Any())throw new InvalidDataException();
     Entry.Calendar=data;
   }catch{fallback=true;}
   if(cfg.Offset< -43200||cfg.Offset>50400)cfg.Offset=10800;
   cfg.Offset=(long)Math.Round(cfg.Offset/900.0)*900;
   foreach(string name in Entry.Calendar.Keys){
     bool egg=name==Entry.Bag||name==Entry.Ghost||name==Entry.Rabbit;
     if(!cfg.Items.Any(x=>x.IsServer()&&x.Name==name))
       cfg.Items.Add(new Entry{Mode=egg?"egg":"web",Name=name});
   }
 }
 void LoadData(){
   Directory.CreateDirectory(folder);
   if(File.Exists(file)){
     cfg=json.Deserialize<Settings>(File.ReadAllText(file));
     if(cfg==null || cfg.Items==null)throw new InvalidDataException(file);
   }
   CalendarSetup();
 }
 void Save(){
   try{
    File.WriteAllText(file+".tmp",json.Serialize(cfg));
    if(File.Exists(file)) File.Replace(file+".tmp",file,file+".bak");
    else File.Move(file+".tmp",file);
   }catch(Exception e){status.Text=e.Message;}
 }
 static int Parse(string value){
   var m=Regex.Match(value??"",@"^\s*(?:(\d+)\s*[^\d:]+\s*)?(\d{1,2}):([0-5]\d):([0-5]\d)\s*$");
   if(!m.Success)return -1;
   return int.Parse("0"+m.Groups[1].Value)*86400+int.Parse(m.Groups[2].Value)*3600+int.Parse(m.Groups[3].Value)*60+int.Parse(m.Groups[4].Value);
 }
}


