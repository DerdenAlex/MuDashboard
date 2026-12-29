using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using Forms=System.Windows.Forms;

partial class PanelWindow {
 delegate bool WindowVisitor(IntPtr window,IntPtr data);
 [DllImport("user32.dll")] static extern bool EnumWindows(WindowVisitor visitor,IntPtr data);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr window,StringBuilder text,int size);
 class GameWindow {
   public string Name;
   public int Level,Master,Resets;
   public string Signature {get{return Name+"|"+Level+"|"+Master+"|"+Resets;}}
 }
 static readonly Regex gameTitle=new Regex(@"^MU\s*-.*?Name:\s*\[([^\]]+)\]\s*Level:\s*\[(\d+)\]\s*Master Level:\s*\[(\d+)\]\s*Resets:\s*\[(\d+)\]",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
 static GameWindow ParseTitle(string title){
   var m=gameTitle.Match(title??"");int level,master,resets;
   if(!m.Success||!int.TryParse(m.Groups[2].Value,out level)||!int.TryParse(m.Groups[3].Value,out master)||!int.TryParse(m.Groups[4].Value,out resets))return null;
   return new GameWindow{Name=m.Groups[1].Value,Level=level,Master=master,Resets=resets};
 }
 static int Milestone(int level){return level>=400?400:level>=395?395:level>=390?390:0;}
 static List<GameWindow> FindWindows(){
   var found=new List<GameWindow>();
   EnumWindows((h,p)=>{
     var title=new StringBuilder(1024);GetWindowText(h,title,title.Capacity);
     var item=ParseTitle(title.ToString());if(item!=null)found.Add(item);
     return true;
   },IntPtr.Zero);
   return found.OrderBy(x=>x.Name,StringComparer.OrdinalIgnoreCase).ToList();
 }
 List<GameWindow> gameWindows=new List<GameWindow>();
 readonly Dictionary<string,GameWindow> lastWindows=new Dictionary<string,GameWindow>(StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<string,int> notified=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);
 long nextWindowScan;
 void ScanWindows(bool manual){
   var found=FindWindows();
   bool changed=!found.Select(x=>x.Signature).SequenceEqual(gameWindows.Select(x=>x.Signature));
   foreach(var item in found){
     string name=item.Name;
     GameWindow old;
     if(lastWindows.TryGetValue(name,out old)&&(item.Level<old.Level||item.Resets!=old.Resets))notified.Remove(name);
     int milestone=Milestone(item.Level),last=notified.ContainsKey(name)?notified[name]:0;
     if(milestone>last){
       notified[name]=milestone;
       if(!test&&!cfg.Silent)ShowLevelNotice(name,milestone);
     }
     lastWindows[name]=item;
   }
   gameWindows=found;nextWindowScan=Now+30;
   if(filter==1&&(changed||manual))CharacterRows();
 }
 void CharacterTick(long now){
   if(cfg.TrackWindows&&now>=nextWindowScan)ScanWindows(false);
 }
 void ShowLevelNotice(string name,int level){
   Play("");
   updateNotice=false;
   if(tray!=null)tray.ShowBalloonTip(5000,name,T("Уровень ","Level ")+level,Forms.ToolTipIcon.Info);
 }
 void CharacterRows(){
   rows.Children.Clear();
   rows.Children.Add(Primary(T("Найти окно","Find window"),()=>{
     cfg.TrackWindows=true;Save();ScanWindows(true);
   }));
   var note=Label(T("Проверка заголовков каждые 30 секунд","Window titles checked every 30 seconds"),12,"Soft");
   note.TextWrapping=TextWrapping.Wrap;rows.Children.Add(note);
   rows.Children.Add(Primary(T("Тест оповещения уровня","Test level alert"),
     ()=>ShowLevelNotice(T("Тестовый персонаж","Test character"),400)));
   if(!cfg.TrackWindows)return;
   foreach(var item in gameWindows){
     var p=new StackPanel();
     p.Children.Add(Label(item.Name,16,item.Level>=400?"Running":"Gold",true));
     p.Children.Add(Label(T("Уровень ","Level ")+item.Level+" · "+T("МЛ ","ML ")+item.Master+" · "+T("Ресеты ","Resets ")+item.Resets,13,"Text"));
     p.Children.Add(Label(T("Окно найдено","Window found"),11,"Live"));
     var box=Box(p,"Card",9);box.Margin=new Thickness(0,7,0,0);rows.Children.Add(box);
   }
   if(gameWindows.Count==0)rows.Children.Add(Label(T("Окна MU не найдены","No MU windows found"),14,"Soft"));
   foreach(var item in lastWindows.Values.Where(x=>!gameWindows.Any(g=>string.Equals(g.Name,x.Name,StringComparison.OrdinalIgnoreCase)))){
     var label=Label(item.Name+" · "+T("Окно закрыто · последний уровень ","Window closed · last level ")+item.Level,12,"Soft");
     label.TextWrapping=TextWrapping.Wrap;label.Margin=new Thickness(0,8,0,0);rows.Children.Add(label);
   }
   rows.Children.Add(Btn(T("Остановить поиск","Stop monitoring"),()=>{
     cfg.TrackWindows=false;gameWindows.Clear();lastWindows.Clear();notified.Clear();Save();CharacterRows();
   }));
 }
}
