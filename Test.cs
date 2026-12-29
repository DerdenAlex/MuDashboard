using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using System.Windows.Media;
using System.Windows;
using System.Windows.Controls;
using System.Linq;
partial class PanelWindow {
 string testUrl;
 [System.Runtime.InteropServices.DllImport("user32.dll")]
 static extern IntPtr SendMessage(IntPtr hwnd,int message,IntPtr wparam,IntPtr lparam);
 void CheckHit(Point point,int expected){
   var screen=PointToScreen(point);
   int packed=((int)screen.Y<<16)|((int)screen.X&65535);
   int actual=SendMessage(new System.Windows.Interop.WindowInteropHelper(this).Handle,0x84,IntPtr.Zero,new IntPtr(packed)).ToInt32();
   if(actual!=expected)throw new Exception("Hit "+point+" got "+actual+" expected "+expected);
 }
 async Task TestRun(){
  try{
   cfg=new Settings();ApplySize();Layout();
   var sample=ParseTitle("MU - Работает на IGCN - Name: [Test] Level: [395] Master Level: [12] Resets: [3]");
   if(sample==null||sample.Name!="Test"||sample.Level!=395||sample.Master!=12||sample.Resets!=3||ParseTitle("Other window")!=null)throw new Exception("window title");
   if(Milestone(389)!=0||Milestone(390)!=390||Milestone(395)!=395||Milestone(400)!=400)throw new Exception("milestone");
   filter=1;Layout();
   if(rows.Children.Count!=3)throw new Exception("character controls");
   var windows=FindWindows();
   if(windows.Any(w=>w.Level<1||w.Name.Length==0))throw new Exception("windows");
   filter=0;Layout();
   var links=AuthorLinks();
   links.Measure(new Size(280,140));links.Arrange(new Rect(0,0,280,140));links.UpdateLayout();
   var preview=new RenderTargetBitmap(280,140,96,96,PixelFormats.Pbgra32);
   preview.Render(links);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(preview));
   using(var output=File.Create("qa/author.png"))encoder.Save(output);
   for(int i=0;i<2;i++){
     ((Button)links.Children[i]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
     if(testUrl!=(i==0?Thanks:Feedback))throw new Exception("URL");
   }
   CalendarSetup();CalendarSetup();
   foreach(var pair in new[]{new[]{"Blood Castle","BC"},new[]{"Devil Square","DS"},new[]{"Chaos Castle","CC"},new[]{"Illusion Temple","IT"}}){
     var lines=Entry.LevelHint(pair[0]).Split('\n');
     int count=pair[1]=="IT"?5:7;
     if(lines.Length!=count||!lines[0].StartsWith(pair[1]+"1   ")||!lines[count-1].EndsWith("1201+"))
       throw new Exception("level hint "+pair[0]);
   }
   if(!Entry.LevelHint("Illusion Temple").StartsWith("IT1   401–600")||Entry.LevelHint("Power Chicken")!=null)
     throw new Exception("level hint ranges");
   if(cfg.Items.Count!=22)throw new Exception("calendar");
   var chicken=cfg.Items.Single(x=>x.Name=="Power Chicken");
   long day=3*86400-10800;
   foreach(int hour in new[]{11,14,18,19,21}){
     long start=day+hour*3600;
     if(chicken.Next(start,10800)!=start||chicken.ActiveEnd(start+899,10800)!=start+900||chicken.ActiveEnd(start+900,10800)!=0)
       throw new Exception("Power Chicken");
   }
   long at=3*86400;
   var colors=new[]{600,599,300,299,60,59};
   if(string.Join(",",colors.Select(x=>CountdownColor(x)))!="Text,Soon,Soon,Near,Near,Urgent")throw new Exception("thresholds");
   foreach(var ev in cfg.Items){
     long t=ev.Next(at,10800);
     for(int i=0;i<60;i++){
       var next=ev.Next(t+1,10800);
       if(t<at||next<=t||next-t>604800||ev.Next(t,10800)!=t)throw new Exception(ev.Name);
       t=next;
     }
   }
   if(new Entry{Name="Devil Square"}.Next(at+4*3600,0)!=at+5*3600+2700)throw new Exception("skip");
   foreach(var name in new[]{"Blood Castle","Devil Square","Chaos Castle"}){
     var ev=cfg.Items.Single(x=>x.Name==name);
     long t=ev.Next(at,10800),end=t+ev.Length()*60;
     if(ev.GateClose(t+299,ev.ActiveEnd(t+299,10800))!=t+300||ev.GateClose(t+300,end)!=0||ev.ActiveEnd(end-1,10800)!=end||ev.ActiveEnd(end,10800)!=0)throw new Exception("gate");
   }
   if(new Entry{Name="Blood Castle",Mode="daily"}.EntryMinutes()!=0)throw new Exception("custom");
   cfg=new Settings();Layout();
   foreach(bool pinned in new[]{true,false}){
     TogglePin();UpdateLayout();await Task.Delay(150);
     if(Topmost!=pinned)throw new Exception("pin");
     foreach(var p in new[]{new Point(80,26),new Point(105,12),new Point(180,74),new Point(100,155)})CheckHit(p,2);
     CheckHit(pin.TranslatePoint(new Point(10,12),this),1);
     CheckHit(new Point(ActualWidth-29,77),2);
     CheckHit(new Point(90,230),1);
     CheckHit(new Point(2,80),10);
   }
   if(Parse("3 д. 12:01:05")!=302465||Parse("8:28:01")!=30481)throw new Exception("parse");
   var loop=new Entry{Mode="loop",Start=100,Period=10};
   if(loop.Next(101,0)!=700||loop.Next(700,0)!=700)throw new Exception("loop");
   if(new Entry{Mode="daily",Period=1}.Next(86400,120)!=172740)throw new Exception("day");
   if(Chime().Length!=44144)throw new Exception("sound");
   Alert(loop,5,700);if(loop.Last!="700/5")throw new Exception("alert");
   var interaction=Dispatcher.BeginInvoke(new Action(()=>{
     var dialog=OwnedWindows.Cast<Window>().Single();
     var controls=((StackPanel)((ScrollViewer)dialog.Content).Content).Children;
     controls.OfType<TextBox>().First().Text="QA";
     controls.OfType<ComboBox>().First().SelectedIndex=2;
     controls.OfType<Button>().First().RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   }));
   Edit(null); await interaction.Task;
   if(cfg.Items.Single().Period!=60||cfg.Items.Single().Mode!="loop")throw new Exception("editor");
   cfg.Items.Clear();filter=0;
   CalendarSetup();
   long sunday=3*86400-10800;
   Action<string,int,int[]> checkWeek=(name,minutes,starts)=>{
     var entry=cfg.Items.Single(x=>x.Name==name);
     long cursor=sunday;
     foreach(int minute in starts){
       long start=sunday+60L*minute,end=start+60L*minutes;
       if(entry.Next(cursor,10800)!=start||entry.ActiveEnd(end-1,10800)!=end||entry.ActiveEnd(end,10800)!=0)
         throw new Exception("schedule "+name);
       cursor=start+1;
     }
     if(entry.Next(cursor,10800)!=sunday+604800+60L*starts[0])throw new Exception("rollover "+name);
   };
   checkWeek("Golden Goblin",60,new[]{1140});
   checkWeek("Golden Treasure Goblin",60,new[]{1140});
   checkWeek("Jelly Invasion",5,new[]{1230,4110,6990});
   checkWeek("EXP Bonus",90,new[]{1020,2580,5400});
   checkWeek("Treasure Goblin",30,Enumerable.Range(0,7).SelectMany(d=>new[]{480,1020,1200}.Select(m=>1440*d+m)).ToArray());
   var hunt=cfg.Items.First(x=>x.Name==Entry.Bag);
   if(hunt.ActiveEnd(sunday+8*3600+1799,10800)!=sunday+8*3600+1800||hunt.ActiveEnd(sunday+8*3600+1800,10800)!=0)throw new Exception("hunt end");
   foreach(var ev in cfg.Items.Where(x=>x.Mode=="egg")){
     if(ev.Next(sunday,long.MinValue)!=0)throw new Exception("no time");
     if(ev.Name==Entry.Rabbit){
       long t=sunday+77400;
       foreach(int delta in new[]{2,2,3}){
         if(ev.Next(t,10800)!=t||ev.Next(t+1,10800)!=t+delta*86400)throw new Exception("rabbit");
         t+=delta*86400;
       }
     }else{
       long t=sunday;
       foreach(int hour in new[]{8,18,20,32}){
         t=ev.Next(t+1,10800);
         if(t!=sunday+hour*3600||ev.Trials(t,10800)!=(hour==18))throw new Exception("hunt");
       }
     }
   }
   Save();LoadData();BuildRows();UpdateLayout();await Task.Delay(350);
   double full=ActualHeight;
   var muted=order.First();muted.Sound=false;
   var expected=order.Skip(1).Take(3).ToArray();
   fold.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));await Task.Delay(250);
   if(!cfg.Compact||!order.SequenceEqual(expected)||scroll.ScrollableHeight>0||ActualHeight!=274)throw new Exception("compact "+ActualHeight+" "+scroll.ScrollableHeight);
   CheckHit(new Point(120,25),2);
   CheckHit(new Point(120,103),1);
   CheckHit(fold.TranslatePoint(new Point(25,12),this),1);
   Capture("compact");
   var removed=order.First();removed.Sound=false;BuildRows();
   if(order.Count!=3||order.Any(x=>!x.Sound))throw new Exception("replacement");
   foreach(var item in cfg.Items)item.Sound=false;
   BuildRows();if(order.Count!=0)throw new Exception("empty");
   foreach(var item in cfg.Items)item.Sound=true;
   fold.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));await Task.Delay(250);
   if(cfg.Compact||ActualHeight!=full)throw new Exception("expand "+ActualHeight);
   Capture("window");
   cfg.Winter=true;Layout();await Task.Delay(300);Capture("winter");
   int initialPortrait=currentPortrait;
   long initialDeadline=nextPortrait;
   ToggleCompact();await Task.Delay(300);Capture("winter-small");
   if(currentPortrait!=initialPortrait||nextPortrait!=initialDeadline||portraits.Count!=7)
     throw new Exception("winter layout");
   ToggleCompact();
   var seen=new System.Collections.Generic.HashSet<int>();
   for(int step=0;step<70;step++){
     if(step%7==0)seen.Clear();
     if(!seen.Add(currentPortrait))throw new Exception("duplicate portrait");
     if(step<7){
       await Task.Delay(100);
       Capture("winter-"+currentPortrait);
     }
     long due=nextPortrait;
     int oldPortrait=currentPortrait;
     RotatePortrait(due-1);
     if(currentPortrait!=oldPortrait)throw new Exception("early rotation");
     RotatePortrait(due);
     if(currentPortrait==oldPortrait||nextPortrait-due<300||nextPortrait-due>420)
       throw new Exception("winter rotation");
   }
   cfg.Winter=false;Layout();
   File.WriteAllText("qa/result.txt","PASS 3 gates, battles, rollover, offline, hunts, weekdays, compact sound filter, single window, "+cfg.Items.Count+" events, "+clock.Text+" / "+headline.Text+" "+remaining.Text);
  }catch(Exception e){File.WriteAllText("qa/result.txt",e.ToString());}
  Close();
 }
 void Capture(string name){
   var bmp=new RenderTargetBitmap((int)ActualWidth,(int)ActualHeight,96,96,PixelFormats.Pbgra32);
   bmp.Render(this);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
   using(var f=File.Create("qa/"+name+".png"))png.Save(f);
 }
}
