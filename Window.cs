using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using System.Windows.Input;
using System.Windows.Shell;
using System.Windows.Markup;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Threading.Tasks;
using Forms=System.Windows.Forms;
using System.Reflection;
[assembly:AssemblyVersion("0.1.16.0")]
partial class PanelWindow:Window {
 readonly bool test;
 Forms.NotifyIcon tray;
 bool updateNotice;
 TextBlock clock,status,headline,remaining,count,phase;
 Border card;
 StackPanel rows;
 ScrollViewer scroll;
 Button pin,mute,fold;
 int filter;
 List<Button> tabs;
 class RowView { public TextBlock Time,Name,Hint;public Border Box; }
 Dictionary<Entry,RowView> timers=new Dictionary<Entry,RowView>();
 List<Entry> order=new List<Entry>();
 string T(string ru,string en){return cfg.English?en:ru;}
 Brush B(string key){
   if(cfg.Winter&&(key=="Base"||key=="Card"||key=="Edge"||key=="Hero"||key=="ActiveCard"))key="Winter"+key;
   return (Brush)FindResource(key);
 }
 TextBlock Label(string s,double size=14,string color="Text",bool bold=false){
   return new TextBlock{Text=s,FontSize=size,Foreground=B(color),VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal};
 }
 TextBlock Digits(double size,string color){
   var b=Label("",size,color,true);b.FontFamily=new FontFamily("Consolas");return b;
 }
 Button Btn(object content,Action click,string hint=null){
   var b=new Button{Content=content,ToolTip=hint,HorizontalContentAlignment=HorizontalAlignment.Center};
   WindowChrome.SetIsHitTestVisibleInChrome(b,true);
   b.Click+=delegate{click();};return b;
 }
 Button IconButton(string glyph,string hint,Action click){
   var b=Btn(glyph,click,hint);b.FontFamily=new FontFamily("Segoe MDL2 Assets");b.FontSize=15;b.Width=32;b.Height=31;return b;
 }
 static void Put(DockPanel p,UIElement child,Dock side=Dock.Top){
   DockPanel.SetDock(child,side);p.Children.Add(child);
 }
 Border Box(UIElement child,string bg="Card",double pad=10){
   return new Border{Background=B(bg),Child=child,Padding=new Thickness(pad),CornerRadius=new CornerRadius(6),BorderThickness=new Thickness(1),BorderBrush=B("Edge")};
 }
 static DockPanel Line(double height){return new DockPanel{Height=height};}
 void Layout(){
   Background=B("Base");Foreground=B("Text");
   var body=new DockPanel{Margin=new Thickness(12,5,12,12)};
   var frame=Box(body,"Base",0);frame.BorderBrush=B("Edge");Content=cfg.Winter?(object)WinterFrame(frame):frame;
   var top=Line(44); Put(body,top);
   var crest=new System.Windows.Shapes.Path{
    Data=Geometry.Parse("M0,4 L10,7 15,0 20,7 30,4 25,12 21,12 27,8 20,10 15,24 10,10 3,8 9,12 5,12 Z M12,9 15,17 18,9 15,4 Z"),Fill=B("Gold"),Width=32,Height=25,Margin=new Thickness(3,0,6,0)};
   Put(top,crest,Dock.Left);
   Put(top,IconButton("\uE8BB",T("Выйти","Exit"),Close),Dock.Right);
   Put(top,IconButton("\uE921",T("В трей","Hide to tray"),Hide),Dock.Right);
   Put(top,IconButton("\uE713",T("Настройки","Settings"),Preferences),Dock.Right);
   mute=IconButton("",T("Общий звук","Master sound"),()=>{cfg.Silent=!cfg.Silent;Buttons();Save();});
   Put(top,mute,Dock.Right);
   pin=IconButton("\uE718",T("Поверх всех окон","Always on top"),TogglePin);
   Put(top,pin,Dock.Right);Buttons();
   var brand=Label("Derden's dashboard",14,"Gold",true);brand.FontFamily=new FontFamily("Georgia");Put(top,new Viewbox{Child=brand,StretchDirection=StretchDirection.DownOnly,HorizontalAlignment=HorizontalAlignment.Left});
   var time=Line(cfg.Compact?32:53);Put(body,time);
   if(cfg.Winter)time.Background=B("WinterTime");
   clock=Digits(cfg.Compact?19:24,"Text");Put(time,clock,Dock.Right);
   var server=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(4,0,4,0)};
   if(!cfg.Compact)server.Children.Add(Label(T("ВРЕМЯ РАСПИСАНИЯ","SCHEDULE TIME"),11,"Soft",true));
   status=Label("",12);server.Children.Add(status);Put(time,server);
   var hero=Line(65);
   var layers=new Grid();
   layers.Children.Add(new System.Windows.Shapes.Path{
    Data=Geometry.Parse("M0,6 L65,26 82,0 99,26 164,6 134,35 104,40 148,19 98,32 82,88 66,32 16,19 60,40 30,35 Z M73,29 82,61 91,29 82,11 Z M32,42 63,46 72,71 60,57 Z M132,42 101,46 92,71 104,57 Z"),
    HorizontalAlignment=HorizontalAlignment.Right,Fill=B("Ice"),Opacity=.09,Margin=new Thickness(0,-12,8,-12)});
   layers.Children.Add(hero);
   card=Box(layers,"Hero",13);card.Margin=new Thickness(0,4,0,11);Put(body,card);
   remaining=Digits(24,"Ice");Put(hero,remaining,Dock.Right);
   var info=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,5,0)};
   phase=Label("",11,"Ice",true);info.Children.Add(phase);
   headline=Label("—",18,"Text",true);headline.Margin=new Thickness(0,5,0,0);info.Children.Add(headline);Put(hero,info);
   var bar=Line(33);Put(body,bar);tabs=new List<Button>();
   foreach(string title in new[]{T("Эвенты","Events"),T("Персонажи","Characters")}){
    int index=tabs.Count;
    var b=Btn(title,()=>{filter=index;Layout();});b.Padding=new Thickness(12,4,12,4);
    tabs.Add(b);Put(bar,b,Dock.Left);
   }
   if(cfg.Winter)bar.Background=B("Card");
   count=Label("",12,"Soft");count.HorizontalAlignment=HorizontalAlignment.Right;Put(bar,count);
   fold=Btn(cfg.Compact?"\uE70D":"\uE70E",ToggleCompact,cfg.Compact?T("Развернуть","Expand"):T("Три ближайших эвента","Next three events"));
   fold.FontFamily=new FontFamily("Segoe MDL2 Assets");fold.Height=27;fold.Foreground=B("Gold");
   Put(body,fold,Dock.Bottom);
   var add=Btn(Label("＋   "+T("Добавить эвент","Add event"),14,"Gold",true),()=>Edit(null));
   add.Height=38;var footer=Box(add,"Card",0);footer.Margin=new Thickness(0,10,0,0);Put(body,footer,Dock.Bottom);
   if(cfg.Compact)card.Visibility=bar.Visibility=footer.Visibility=Visibility.Collapsed;
   if(filter==1){card.Visibility=footer.Visibility=Visibility.Collapsed;fold.Visibility=Visibility.Collapsed;bar.Visibility=Visibility.Visible;}
   rows=new StackPanel();
   scroll=new ScrollViewer{Content=rows,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Margin=new Thickness(0,8,0,0)};
   Put(body,scroll);if(filter==1)CharacterRows();else BuildRows();UpdateStatus();
 }
 void ApplySize(){
   WindowChrome.GetWindowChrome(this).CaptionHeight=cfg.Compact?77:196;
   MinHeight=cfg.Compact?274:385;
   MaxHeight=cfg.Compact?274:double.PositiveInfinity;
   Height=cfg.Compact?274:cfg.H;
 }
 void ToggleCompact(){
   if(WindowState!=WindowState.Normal)WindowState=WindowState.Normal;
   if(!cfg.Compact)cfg.H=Height;
   cfg.Compact=!cfg.Compact;
   ApplySize();
   if(!cfg.Compact){
     var scale=PresentationSource.FromVisual(this).CompositionTarget.TransformFromDevice;
     var area=System.Windows.Forms.Screen.FromHandle(new System.Windows.Interop.WindowInteropHelper(this).Handle).WorkingArea;
     Top=Math.Max(area.Top*scale.M22,Math.Min(Top,area.Bottom*scale.M22-Height));
   }
   Layout();Save();
 }
 void TogglePin(){cfg.Pin=!cfg.Pin;Buttons();Save();}
 void Buttons(){
   Topmost=cfg.Pin;pin.Content=cfg.Pin?"\uE718\uE73E":"\uE718";pin.Width=cfg.Pin?46:32;
   pin.Foreground=B(cfg.Pin?"Gold":"Soft");pin.Background=B(cfg.Pin?"Edge":"Base");
   mute.Content=cfg.Silent?"\uE74F":"\uE995";mute.Foreground=B(cfg.Silent?"Hot":"Soft");
 }
 IEnumerable<Entry> Sorted(long now){
   var sorted=cfg.Items.Where(x=>cfg.Compact?x.Sound:filter==0||(filter==1)==x.IsServer()).OrderBy(x=>x.SortKey(now,cfg.Offset)).ThenBy(x=>x.Name);
   if(cfg.Compact)return sorted.Where(x=>x.SortKey(now,cfg.Offset)!=long.MaxValue).Take(3);
   return sorted;
 }
 void BuildRows(){
   if(filter==1&&rows!=null){CharacterRows();return;}
   rows.Children.Clear();timers.Clear();order=Sorted(Now).ToList();
   for(int i=0;i<tabs.Count;i++){
     tabs[i].Background=B(i==filter?"Edge":"Base");tabs[i].Foreground=B(i==filter?"Ice":"Soft");
   }
   count.Text=order.Count+"  ";
   if(order.Count==0){
    var empty=Label(filter==2?T("Добавьте свой первый эвент","Add your first event"):T("Ожидание расписания…","Waiting for schedule…"),14,"Soft");
    if(cfg.Compact){
      empty.Text=T("Нет ближайших эвентов со звуком.\nРазверните список и включите динамик рядом с нужным эвентом.","No upcoming events with sound.\nExpand the list to enable an event.");
      empty.TextWrapping=TextWrapping.Wrap;
    }
    empty.Margin=new Thickness(10,18,0,0);rows.Children.Add(empty);
   }
   foreach(var item in order){
    var row=Line(41);
    var sound=IconButton(item.Sound?"\uE995":"\uE74F",T("Звук эвента","Event audio"),()=>{item.Sound=!item.Sound;Save();BuildRows();});
    sound.Foreground=B(item.Sound?"Ice":"Soft");Put(row,sound,Dock.Left);
    var line=new DockPanel();
    var t=Digits(15,"Text");Put(line,t,Dock.Right);
    var labels=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
    var name=Label(item.Name,14,item.IsServer()?"Text":"Gold",true);name.Margin=new Thickness(0,0,5,0);
    var hint=Label("",10,"Running",true);
    labels.Children.Add(name);labels.Children.Add(hint);Put(line,labels);
    string levels=item.IsServer()?Entry.LevelHint(item.Name):null;
    var edit=Btn(line,()=>Edit(item),levels??(item.Name+" · "+(item.Mode=="egg"?"\n"+HuntInfo(item):T("Настроить","Edit"))));edit.HorizontalContentAlignment=HorizontalAlignment.Stretch;Put(row,edit);
    var box=Box(row,"Card",0);box.Margin=new Thickness(0,0,0,4);rows.Children.Add(box);
    timers[item]=new RowView{Time=t,Name=name,Hint=hint,Box=box};
   }
   Display(Now);
 }
 string Duration(long seconds){
  if(seconds<0)return "—";
  var t=TimeSpan.FromSeconds(seconds);
  return t.Days>0?t.Days+T("д ","d ")+t.ToString(@"hh\:mm"):t.ToString(@"hh\:mm\:ss");
 }
 static string CountdownColor(long d){
   return d<0?"Soft":d<60?"Urgent":d<300?"Near":d<600?"Soon":"Text";
 }
 void Display(long now){
  clock.Text=Duration((now+cfg.Offset)%86400);
  if(filter==1)return;
  headline.Text="—";remaining.Text="";bool first=true;
  phase.Text="◆  "+T("БЛИЖАЙШИЙ ЭВЕНТ","UP NEXT");phase.Foreground=B("Ice");card.Background=B("Hero");
  foreach(var item in order){
    long end=item.ActiveEnd(now,cfg.Offset);bool active=end>0,estimate=active&&item.Estimate();
    long gate=item.GateClose(now,end);
    long d=(gate!=0?gate:active?end:item.Next(now,cfg.Offset))-now;var r=timers[item];
    r.Time.Text=(estimate?"≈":"")+Duration(d);r.Time.Foreground=B(active?"Running":CountdownColor(d));
    r.Box.Background=B(active?"ActiveCard":"Card");r.Box.BorderBrush=B(active?"Running":"Edge");
    r.Name.Foreground=B(active?"Running":item.IsServer()?"Text":"Gold");
    r.Hint.Visibility=active?Visibility.Visible:Visibility.Collapsed;
    r.Hint.Text=gate!=0?T("ВХОД ОТКРЫТ","ENTRY OPEN"):estimate&&item.StandardLength()==0?T("ДО КОНЦА ПОДСВЕТКИ","HIGHLIGHT LEFT"):T("ДО КОНЦА","TIME LEFT");
    if(first&&d>=0){
      headline.Text=item.Name;headline.ToolTip=item.Name;remaining.Text=r.Time.Text;remaining.Foreground=r.Time.Foreground;
      if(active){phase.Text="●  "+r.Hint.Text;phase.Foreground=B("Running");card.Background=B("ActiveCard");}
      first=false;
    }
  }
 }
 void UpdateStatus(){
  status.Foreground=B(fallback?"Gold":"Live");
  status.Text=(fallback?T("Резерв · ","Fallback · "):"● ") +Zone((int)cfg.Offset);
  status.ToolTip=T("Расписание по часам ПК","Schedule based on PC time");
 }
 string Zone(int seconds){return "UTC"+(seconds>=0?"+":"-")+TimeSpan.FromSeconds(Math.Abs(seconds)).ToString(@"hh\:mm");}
 void Tick(object sender,EventArgs args){
   long n=Now;if(n==previous)return;
   if(cfg.Winter)RotatePortrait(n);
   CharacterTick(n);
   if(filter==0&&!order.SequenceEqual(Sorted(n)))BuildRows();
   Display(n);
   if(previous>0&&n-previous<=8){
     foreach(var x in cfg.Items.ToArray()){
       long start=x.Next(previous,cfg.Offset);
       if(start==0)continue;
       if(!cfg.Silent&&x.Sound){
        if(previous<start&&start<=n)Alert(x,0,start);
        else if(x.Minutes>0){
          long lead=x.Minutes*60;
          long target=x.Next(previous+lead+1,cfg.Offset);
          if(previous<target-lead&&target-lead<=n)Alert(x,x.Minutes,target);
        }
       }
     }
   }
   previous=n;
 }
 void Restore(){Show();WindowState=WindowState.Normal;Activate();}
 public PanelWindow(bool testing){
   test=testing;
   folder=test?Path.GetFullPath("qa"):Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Derden","MuDashboard");
   LoadData();
   Title="Derden's dashboard";FontFamily=new FontFamily("Segoe UI");FontSize=14;
   WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.CanResize;
   // Native caption covers the header, clock and event card. Buttons remain client controls.
   WindowChrome.SetWindowChrome(this,new WindowChrome{CaptionHeight=196,GlassFrameThickness=new Thickness(0),ResizeBorderThickness=new Thickness(5),CornerRadius=new CornerRadius(6),UseAeroCaptionButtons=false});
   MinWidth=350;Width=cfg.W;ApplySize();
   var area=SystemParameters.WorkArea;
   if(cfg.X>=SystemParameters.VirtualScreenLeft&&cfg.X+Width<=SystemParameters.VirtualScreenLeft+SystemParameters.VirtualScreenWidth&&cfg.Y>=SystemParameters.VirtualScreenTop&&cfg.Y+Height<=SystemParameters.VirtualScreenTop+SystemParameters.VirtualScreenHeight){Left=cfg.X;Top=cfg.Y;}
   else{Left=area.Right-Width-24;Top=Math.Max(area.Top,area.Top+(area.Height-Height)/2);}
   Layout();
   var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(250)};timer.Tick+=Tick;
   Loaded+=async delegate{
    if(test){await TestRun();return;}
    tray=new Forms.NotifyIcon{Icon=System.Drawing.Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location),Text=Title,Visible=true};
    tray.MouseClick+=(s,e)=>{if(e.Button==Forms.MouseButtons.Left)Restore();};
    tray.BalloonTipClicked+=(s,e)=>{
      if(updateNotice)OpenPage("https://github.com/"+Project+"/releases/latest");
    };
    tray.BalloonTipClosed+=(s,e)=>updateNotice=false;
    var menu=new Forms.ContextMenuStrip();
    menu.Items.Add("Derden's dashboard",null,(s,e)=>Restore());menu.Items.Add("Выход / Exit",null,(s,e)=>Close());tray.ContextMenuStrip=menu;
    timer.Start();Tick(null,null);
    await Check(null);
   };
   StateChanged+=delegate{if(WindowState==WindowState.Minimized)Hide();};
   Closing+=delegate{
    timer.Stop();if(tray!=null){tray.Dispose();tray=null;}
    if(WindowState==WindowState.Normal){cfg.X=Left;cfg.Y=Top;cfg.W=Width;if(!cfg.Compact)cfg.H=Height;}
    Save();
   };
 }
 [STAThread] static void Main(string[] args){
  try{
   System.Net.ServicePointManager.SecurityProtocol=System.Net.SecurityProtocolType.Tls12;
   bool first;
   using(var gate=new System.Threading.Mutex(true,args.Contains("--test")?"Derden.MuDashboard.QA":"Derden.MuDashboard",out first)){
   if(!first){MessageBox.Show("Уже запущено. Проверьте трей. / Already running. Check the tray.","Derden's dashboard");return;}
   var app=new Application{ShutdownMode=ShutdownMode.OnMainWindowClose};
   using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Season21.xaml"))
     app.Resources=(ResourceDictionary)XamlReader.Load(stream);
   app.Run(new PanelWindow(args.Contains("--test")));
   }
  }catch(Exception e){
    if(args.Contains("--test"))File.WriteAllText("qa-error.txt",e.ToString());
    else MessageBox.Show(e.Message,"Derden's dashboard");
  }
 }
}

