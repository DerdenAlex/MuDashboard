using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Media;
using System.Diagnostics;
using System.Net;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Windows.Media;
using Forms=System.Windows.Forms;
partial class PanelWindow {
 Window Dialog(string title,StackPanel p){
   var d=new Window{Title=title,Owner=this,Width=356,SizeToContent=SizeToContent.Height,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=B("Base"),Foreground=B("Text"),FontSize=14,Content=p,ShowInTaskbar=false,MaxHeight=SystemParameters.WorkArea.Height};
   p.Margin=new Thickness(18);
   d.Content=null;
   d.Content=new ScrollViewer{Content=p,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
   return d;
 }
 void Field(StackPanel p,string label,Control input){
   var l=Label(label,13,"Soft");l.Margin=new Thickness(0,10,0,4);p.Children.Add(l);
   input.Padding=new Thickness(6,5,6,5);
   if(input is TextBox){input.Background=B("Card");input.Foreground=B("Text");input.BorderBrush=B("Edge");}
   p.Children.Add(input);
 }
 Button Primary(string text,Action action){
   var b=Btn(Label(text,14,"Ice",true),action);b.Background=B("Edge");b.Margin=new Thickness(0,12,0,0);b.Height=36;return b;
 }
 string EventHint(Entry item){
   string fallback=item.Name+" · "+T("Настроить","Edit");
   if(!item.IsServer())return fallback;
   if(item.Mode=="egg")return item.Name+"\n"+HuntInfo(item);
   switch(item.Name){
     case "Golden Treasure Goblin":
       return T("Вс 19:00–20:00","Sun 19:00–20:00")+" · Dungeon\n500 GP · Goblin Treasure Box ×4";
     case "Treasure Goblin":
       return T("Ежедневно","Daily")+" · 08:00 / 20:00 · 30 "+T("мин","min")+
         "\nGreen · Lorencia, Noria, Elbeland · 10 GP\nBlue · Devias, Lost Tower, Dungeon · 15 GP"+
         "\nRed · Kanturu Remain, Swamp of Calmness, Karutan · 20 GP"+
         "\nYellow · Dormant Vulcan, Karutan 2, Raklion · 25 GP"+
         "\n17:00–17:30 · Land of Trials\n/tg · "+T("Показать гоблинов на картах","Show goblins on maps");
     case "Jelly Invasion":
       return T("Вт, чт, вс","Tue, Thu, Sun")+" · 20:30–20:35\nKalima 1–7 · Lost Map / Kalima Ticket"+
         "\nCaptain Jelly · 100% · 2 Ancient + 20 GP\nMint / Plum / Coral · 25% "+T("каждая","each");
     case "EXP Bonus":
       return T("Пн 19:00 · Ср 18:00 · Вс 17:00 · 90 мин","Mon 19:00 · Wed 18:00 · Sun 17:00 · 90 min")+
         "\n"+T("Ресеты     Пн и Ср / Вс","Resets     Mon & Wed / Sun")+
         "\n0–10       +50% / +100%\n11–24     +40% / +75%\n25–49     +30% / +50%"+
         "\n50–99     +25% / +40%\n100–149  +20% / +30%\n150–249  +15% / +25%"+
         "\n250+       +10% / +20%\nMaster EXP (3, 5) · +25% / +50%";
     default:return Entry.LevelHint(item.Name)??fallback;
   }
 }
 string HuntInfo(Entry item){
   if(item.Name==Entry.Rabbit)return "WereRabbit Egg\n"+T("Вт, чт, вс","Tue, Thu, Sun")+"   21:30–22:00\nDeep Dungeon, Kubera Mine · ×7";
   string maps=item.Name==Entry.Bag?"Lorencia, Devias, Lost Tower, Aida":"Raklion, Ferea, Nixies Lake, Old Kethotum";
   return (item.Name==Entry.Bag?"Lucky Bag Egg":"Fire Flame Ghost Egg")+"\n"+T("Ежедневно","Daily")+"   08:00–08:30, 20:00–20:30\n"+maps+" · ×10\n18:00–18:30   Land of Trials · ×3";
 }
 void Edit(Entry original){
   var item=original??new Entry{Mode="daily",Period=1080,Name=""};
   bool web=item.IsServer();
   var p=new StackPanel();var d=Dialog(web?item.Name:T("Личный эвент","Custom event"),p);
   var name=new TextBox{Text=item.Name,MaxLength=60,IsReadOnly=web};
   Field(p,T("Название","Name"),name);
   if(item.Mode=="egg"){
     var info=Label(HuntInfo(item),13,"Ice");info.TextWrapping=TextWrapping.Wrap;
     info.Margin=new Thickness(0,10,0,0);p.Children.Add(info);
   }
   var mode=new ComboBox{ItemsSource=new[]{T("Ежедневно по расписанию","Daily in schedule time"),T("Через N минут","Once in N minutes"),T("Каждые N минут","Repeat every N minutes")},SelectedIndex=item.Mode=="daily"?0:item.Mode=="loop"?2:1};
   var value=new TextBox{MaxLength=5,Text=item.Mode=="daily"?Duration(item.Period*60).Substring(0,5):item.Period.ToString()};
   if(!web){
     Field(p,T("Расписание","Schedule"),mode);
     var tip=Label("",13,"Soft");tip.Margin=new Thickness(0,8,0,0);p.Children.Add(tip);
     Action help=()=>tip.Text=mode.SelectedIndex==0?T("Время расписания","Schedule time"):T("Интервал от запуска таймера","Interval from timer start");
     help();mode.SelectionChanged+=delegate{help();value.Text=mode.SelectedIndex==0?"18:00":"60";};
     Field(p,T("ЧЧ:ММ или минуты","HH:mm or minutes"),value);
   }
   int gate=item.EntryMinutes();
   var length=new TextBox{Text=(item.Length()-gate).ToString(),MaxLength=4};
   if(gate>0){
     p.Children.Add(Label(T("Вход открыт 5 минут","Entry open for 5 minutes"),13,"Running",true));
     Field(p,T("После закрытия входа, мин","Minutes after entry closes"),length);
   }else Field(p,item.Estimate()&&item.StandardLength()==0?T("Подсветка после старта, мин (0 — выкл.)","Highlight after start, min (0 = off)"):T("Длительность, мин (0 — без отсчёта)","Duration, min (0 = off)"),length);
   if(item.Estimate()){
     var note=Label(item.StandardLength()==0?T("≈ Время подсветки. Точный конец неизвестен.","≈ Highlight only. End time unknown."):T("≈ Ориентировочное время до конца.","≈ Estimated time left."),12,"Soft");
     note.TextWrapping=TextWrapping.Wrap;p.Children.Add(note);
   }
   var sound=new CheckBox{Content=T("Звуковой сигнал при старте","Play sound at start"),IsChecked=item.Sound,Foreground=B("Text"),Margin=new Thickness(0,15,0,3)};
   p.Children.Add(sound);
   var warn=new TextBox{Text=item.Minutes.ToString(),MaxLength=4};
   Field(p,T("За сколько минут предупредить (0 — выкл.)","Remind minutes before (0 = off)"),warn);
   string tone=item.Tone;
   var audio=Label("",13,"Gold");audio.Margin=new Thickness(0,10,0,5);p.Children.Add(audio);
   Action show=()=>audio.Text=string.IsNullOrEmpty(tone)?T("Сигнал • Кристалл","Chime • Crystal"):Path.GetFileName(tone);show();
   var buttons=Line(34);
   Put(buttons,Btn(T("Свой WAV","Pick WAV"),()=>{
    var open=new Microsoft.Win32.OpenFileDialog{Filter="PCM Wave|*.wav"};
    if(open.ShowDialog(d)==true){tone=open.FileName;show();}
   }),Dock.Left);
   Put(buttons,Btn(T("Сброс","Reset"),()=>{tone="";show();}),Dock.Left);
   Put(buttons,Btn("▶ "+T("Тест","Test"),()=>Play(tone)));p.Children.Add(buttons);
   var error=Label("",12,"Hot");error.TextWrapping=TextWrapping.Wrap;p.Children.Add(error);
   Action<bool> save=restart=>{
     int minutes,period=0,duration;
     if(!int.TryParse(length.Text,out duration)||duration<0||duration>1440){
       error.Text=T("Длительность от 0 до 1440 мин.","Duration from 0 to 1440 min.");return;
     }
     if(!int.TryParse(warn.Text,out minutes)||minutes<0||minutes>1440||name.Text.Trim()==""){
       error.Text=T("Введите название и предупреждение от 0 до 1440 мин.","Enter a name and a reminder from 0 to 1440 min.");return;
     }
     if(!web){
       string m=new[]{"daily","once","loop"}[mode.SelectedIndex];
       if(m=="daily"){
        int sec=Parse(value.Text.Trim()+":00");
        if(sec<0||sec>=86400){error.Text=T("Укажите время от 00:00 до 23:59","Enter 00:00 to 23:59");return;}
        period=sec/60;
       }else if(!int.TryParse(value.Text,out period)||period<1||period>43200||minutes>=period){
         error.Text=T("Интервал 1–43200 мин. Предупреждение должно быть раньше старта и короче интервала.","Interval 1–43200 min. Reminder must be shorter.");return;
       }
       if(m=="loop"&&duration>period){error.Text=T("Длительность больше интервала.","Duration exceeds the interval.");return;}
       if(restart||original==null||m!=item.Mode||period!=item.Period)item.Start=Now+period*60;
       item.Mode=m;item.Name=name.Text.Trim();item.Period=period;
     }
     item.LengthMinutes=duration+gate;
     item.Sound=sound.IsChecked==true;item.Tone=tone;item.Minutes=minutes;
     if(original==null){cfg.Items.Add(item);filter=2;}
     Save();BuildRows();d.Close();
   };
   p.Children.Add(Primary(T("Сохранить","Save"),()=>save(false)));
   if(original!=null&&!web){
    if(item.Mode!="daily")p.Children.Add(Btn(T("Перезапустить отсчёт","Restart countdown"),()=>save(true)));
    p.Children.Add(Btn(Label(T("Удалить","Delete"),14,"Hot"),()=>{
     if(MessageBox.Show(d,item.Name+"?",T("Удалить эвент","Delete event"),MessageBoxButton.YesNo)==MessageBoxResult.Yes){
       cfg.Items.Remove(item);Save();BuildRows();d.Close();
     }
    }));
   }
   d.ShowDialog();
 }
 const string Project="DerdenAlex/MuDashboard";
 const string Thanks="https://t.tb.ru/pm_short/8bLze9cKTwE";
 const string Feedback="https://t.me/DerdenAlex";
 void OpenPage(string url){
   if(test){testUrl=url;return;}
   try{Process.Start(new ProcessStartInfo(url){UseShellExecute=true});}
   catch{MessageBox.Show(url,T("Откройте ссылку в браузере","Open this link in your browser"));}
 }
 Grid AuthorLinks(){
   var bitmap=new System.Windows.Media.Imaging.BitmapImage();
   using(var stream=typeof(PanelWindow).Assembly.GetManifestResourceStream("mu-buttons.png")){
     bitmap.BeginInit();bitmap.CacheOption=System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
     bitmap.DecodePixelWidth=600;bitmap.StreamSource=stream;bitmap.EndInit();bitmap.Freeze();
   }
   var art=new Grid{Width=280,Height=140,Background=new ImageBrush(bitmap)};
   RenderOptions.SetBitmapScalingMode(art,BitmapScalingMode.HighQuality);
   for(int i=0;i<2;i++){
     var url=i==0?Thanks:Feedback;
     var caption=i==0?T("Поблагодарить","Say thanks"):T("Обратная связь","Feedback");
     var label=Label(caption,16,"Gold",true);
     label.FontFamily=new FontFamily("Georgia");label.Margin=new Thickness(16,0,0,0);
     var button=Btn(label,()=>OpenPage(url),url);
     button.Height=50;button.VerticalAlignment=VerticalAlignment.Top;
     button.Margin=new Thickness(0,i==0?17:69,0,0);
     System.Windows.Automation.AutomationProperties.SetName(button,caption);
     art.Children.Add(button);
   }
   return art;
 }
 void Preferences(){
   var p=new StackPanel();var d=Dialog(T("Настройки","Settings"),p);
   p.Children.Add(Label("Derden's dashboard    /    "+typeof(PanelWindow).Assembly.GetName().Version.ToString(3),16,"Gold",true));
   var language=new ComboBox{ItemsSource=new[]{"Русский","English"},SelectedIndex=cfg.English?1:0};
   Field(p,"Язык / Language",language);
   var theme=new ComboBox{ItemsSource=new[]{"Season 21 Dark",T("Новогодняя ночь","New Year")},SelectedIndex=cfg.Winter?1:0};
   Field(p,T("Оформление","Theme"),theme);
   var update=Label("",12,"Soft");update.TextWrapping=TextWrapping.Wrap;
   p.Children.Add(Primary(T("Проверить обновления","Check for updates"),async ()=>await Check(update)));
   p.Children.Add(update);
   var zone=new ComboBox{ItemsSource=Enumerable.Range(-48,105).Select(i=>Zone(i*900)).ToArray(),SelectedIndex=(int)(cfg.Offset/900)+48};
   Field(p,T("Часовой пояс расписания","Schedule time zone"),zone);
   var author=new StackPanel();
   var credit=Label(T("Автор  ·  Derden","Created by  ·  Derden"),14,"Gold",true);
   credit.HorizontalAlignment=HorizontalAlignment.Center;
   author.Children.Add(credit);author.Children.Add(AuthorLinks());p.Children.Add(Box(author,"Card",5));
   p.Children.Add(Primary("OK",()=>{cfg.Winter=theme.SelectedIndex==1;cfg.English=language.SelectedIndex==1;cfg.Offset=(zone.SelectedIndex-48)*900;previous=0;Layout();Save();d.Close();}));
   d.ShowDialog();
 }
 async Task Check(TextBlock output){
   if(output!=null)output.Text=T("Проверяем…","Checking…");
   try{
    ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
    string slug=Project;
    using(var c=new WebClient()){
     c.Headers["User-Agent"]="Derdens-dashboard";
     c.Headers["Accept"]="application/vnd.github+json";
     var result=json.Deserialize<Dictionary<string,object>>(await c.DownloadStringTaskAsync("https://api.github.com/repos/"+slug+"/releases/latest"));
     var version=Version.Parse(result["tag_name"].ToString().TrimStart('v'));
     var current=typeof(PanelWindow).Assembly.GetName().Version;
     bool available=version.CompareTo(new Version(current.ToString(3)))>0;
     if(available){
       var message=T("Доступна версия ","Available version ")+version;
       if(output!=null){
         output.Text=message;
         OpenPage("https://github.com/"+slug+"/releases/latest");
       }else if(tray!=null){
         updateNotice=true;
         tray.ShowBalloonTip(8000,Title,message+T(". Нажмите, чтобы открыть релиз.",". Click to open the release."),Forms.ToolTipIcon.Info);
       }
     }
     else if(output!=null)output.Text=T("Установлена последняя версия","Up to date");
    }
   }catch(Exception e){
     if(output!=null){
       output.Text=T("Ошибка проверки обновлений","Update check failed");
       output.ToolTip=e.Message;
     }
   }
 }
 SoundPlayer player;
 static byte[] Chime(){
   const int samples=22050;
   using(var s=new MemoryStream())using(var w=new BinaryWriter(s)){
    w.Write("RIFF".ToCharArray());w.Write(36+samples*2);w.Write("WAVEfmt ".ToCharArray());w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(samples);w.Write(samples*2);w.Write((short)2);w.Write((short)16);w.Write("data".ToCharArray());w.Write(samples*2);
    for(int i=0;i<samples;i++){
      double t=(double)i/samples;
      w.Write((short)(10500*Math.Min(1,t*120)*Math.Exp(-5*t)*(Math.Sin(2*Math.PI*880*t)+.38*Math.Sin(2*Math.PI*1778*t))));
    }
    return s.ToArray();
   }
 }
 void Play(string path){
   try{
    if(player!=null)player.Dispose();
    player=File.Exists(path)?new SoundPlayer(path):new SoundPlayer(new MemoryStream(Chime()));
    player.Load();player.Play();
   }catch{SystemSounds.Asterisk.Play();}
 }
 void Alert(Entry item,int minutes,long at){
   string id=at+"/"+minutes;if(item.Last==id)return;
   item.Last=id;Save();
   if(test)return;
   Play(item.Tone);
   string message=minutes==0?T("Эвент начался","Event started"):T("До начала ","Starts in ")+minutes+T(" мин."," min");
   if(item.EntryMinutes()>0)message=minutes==0?T("Вход открыт на 5 минут","Entry open for 5 minutes"):T("До открытия входа ","Entry opens in ")+minutes+T(" мин."," min");
   tray.ShowBalloonTip(5000,item.Name+(item.Trials(at,cfg.Offset)?" · Land of Trials":""),message,Forms.ToolTipIcon.None);
 }
}
