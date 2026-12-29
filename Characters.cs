using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Net;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Forms=System.Windows.Forms;

partial class PanelWindow {
 class CharacterState {
   public int? Level;
   public long Due,Checked;
   public int Alerted;
   public string Error="";
 }
 readonly Dictionary<string,CharacterState> characterData=new Dictionary<string,CharacterState>(StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<string,TextBlock> characterLabels=new Dictionary<string,TextBlock>(StringComparer.OrdinalIgnoreCase);
 bool checkingCharacters;
 static int CheckInterval(int level){
   return level<350?3600:level<390?1800:level<395?300:60;
 }
 static int Milestone(int level){return level>=400?400:level>=395?395:level>=390?390:0;}
 void NormalizeCharacters(){
   if(cfg.Characters==null)cfg.Characters=new List<string>();
   while(cfg.Characters.Count<7)cfg.Characters.Add("");
   if(cfg.Characters.Count>7)cfg.Characters=cfg.Characters.Take(7).ToList();
 }
 void CharacterRows(){
   NormalizeCharacters();rows.Children.Clear();characterLabels.Clear();
   for(int i=0;i<7;i++){
     int index=i;
     var p=new StackPanel();
     var field=new TextBox{Text=cfg.Characters[i]??"",MaxLength=32,Background=B("Card"),Foreground=B("Text"),BorderBrush=B("Edge"),Padding=new Thickness(7)};
     var hint=Label("",12,"Soft");
     Action bind=()=>{
       string name=field.Text.Trim();cfg.Characters[index]=name;
       if(name.Length>0)characterLabels[name]=hint;
       UpdateCharacter(name,hint);
     };
     string old=field.Text.Trim();if(old.Length>0)characterLabels[old]=hint;
     if(old.Length>0&&cfg.ManualLevels!=null&&cfg.ManualLevels.ContainsKey(old)&&!characterData.ContainsKey(old)){
       characterData[old]=new CharacterState{Level=cfg.ManualLevels[old],Alerted=Milestone(cfg.ManualLevels[old])};
     }
     field.TextChanged+=delegate{
       if(old.Length>0)characterLabels.Remove(old);
       old=field.Text.Trim();bind();Save();
     };
     field.KeyDown+=(s,e)=>{if(e.Key==System.Windows.Input.Key.Enter){e.Handled=true;var task=CheckCharacters(true);}};
     p.Children.Add(Label(T("Персонаж ","Character ")+(i+1),12,"Soft"));
     p.Children.Add(field);p.Children.Add(hint);
     p.Children.Add(Btn(T("Указать уровень вручную","Enter level manually"),()=>ManualLevel(field.Text.Trim())));
     var box=Box(p,"Card",8);box.Margin=new Thickness(0,0,0,5);rows.Children.Add(box);
     UpdateCharacter(old,hint);
   }
   rows.Children.Add(Primary(T("Проверить сейчас","Check now"),()=>{var task=CheckCharacters(true);}));
   rows.Children.Add(Btn(T("Источник уровней","Level source"),FeedSettings));
 }
 void ManualLevel(string name){
   if(string.IsNullOrWhiteSpace(name))return;
   var p=new StackPanel();var d=Dialog(name,p);
   var value=new TextBox{Text=cfg.ManualLevels!=null&&cfg.ManualLevels.ContainsKey(name)?cfg.ManualLevels[name].ToString():""};
   Field(p,T("Обычный уровень","Normal level"),value);
   var error=Label("",12,"Hot");p.Children.Add(error);
   p.Children.Add(Primary("OK",()=>{
     int level;
     if(!int.TryParse(value.Text,out level)||level<1||level>400){error.Text="1–400";return;}
     if(cfg.ManualLevels==null)cfg.ManualLevels=new Dictionary<string,int>();
     cfg.ManualLevels[name]=level;
     RecordLevel(name,level);
     Save();d.Close();CharacterRows();
   }));d.ShowDialog();
 }
 void RecordLevel(string name,int level){
   if(!characterData.ContainsKey(name))characterData[name]=new CharacterState();
   var st=characterData[name];
   if(st.Level.HasValue&&level<st.Level.Value)st.Alerted=0;
   int milestone=Milestone(level);
   if(milestone>st.Alerted){
     st.Alerted=milestone;
     if(!test&&!cfg.Silent){
       Play("");
       if(tray!=null)tray.ShowBalloonTip(5000,name,T("Уровень ","Level ")+milestone,Forms.ToolTipIcon.None);
     }
   }
   st.Level=level;st.Checked=Now;st.Error="";st.Due=Now+CheckInterval(level);
 }
 void FeedSettings(){
   var p=new StackPanel();var d=Dialog(T("Источник уровней","Level source"),p);
   var url=new TextBox{Text=cfg.CharacterFeed??""};Field(p,"HTTPS JSON",url);
   var note=Label("{ \"CharacterName\": 395 }",12,"Soft");p.Children.Add(note);
   var error=Label("",12,"Hot");p.Children.Add(error);
   p.Children.Add(Primary("OK",()=>{
     Uri uri;
     if(url.Text.Trim()!=""&&(!Uri.TryCreate(url.Text.Trim(),UriKind.Absolute,out uri)||uri.Scheme!="https")){
       error.Text=T("Нужен HTTPS-адрес","HTTPS URL required");return;
     }
     cfg.CharacterFeed=url.Text.Trim();characterData.Clear();Save();d.Close();CharacterRows();
   }));d.ShowDialog();
 }
 void UpdateCharacter(string name,TextBlock label){
   CharacterState state;
   if(string.IsNullOrEmpty(name)){label.Text="";return;}
   if(!characterData.TryGetValue(name,out state)){label.Text=string.IsNullOrWhiteSpace(cfg.CharacterFeed)?T("Нет источника уровней","No level source"):T("Ожидание проверки","Waiting for check");return;}
   label.Text=(state.Level.HasValue?T("Уровень ","Level ")+state.Level+" · ":"")+
      (state.Error.Length>0?state.Error:state.Checked>0?DateTimeOffset.FromUnixTimeSeconds(state.Checked).LocalDateTime.ToString("HH:mm"):"—");
   label.Foreground=B(state.Level>=400?"Running":"Soft");
 }
 void CharacterTick(long now){
   if(!checkingCharacters&&!string.IsNullOrWhiteSpace(cfg.CharacterFeed)){
     var names=(cfg.Characters??new List<string>()).Where(x=>!string.IsNullOrWhiteSpace(x)).Select(x=>x.Trim()).Distinct(StringComparer.OrdinalIgnoreCase);
     if(names.Any(n=>!characterData.ContainsKey(n)||characterData[n].Due<=now)){var task=CheckCharacters(false);}
   }
 }
 async Task CheckCharacters(bool manual){
   if(checkingCharacters)return;
   if(string.IsNullOrWhiteSpace(cfg.CharacterFeed)){
     if(manual)FeedSettings();
     return;
   }
   var names=(cfg.Characters??new List<string>()).Where(x=>!string.IsNullOrWhiteSpace(x)).Select(x=>x.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
   if(names.Length==0)return;
   string feed=cfg.CharacterFeed;
   checkingCharacters=true;
   try{
     using(var client=new WebClient()){
       var raw=await client.DownloadStringTaskAsync(feed);
       var levels=json.Deserialize<Dictionary<string,int>>(raw);
       if(levels==null)throw new InvalidDataException();
       foreach(var name in names){
         if(feed!=cfg.CharacterFeed)return;
         if(!characterData.ContainsKey(name))characterData[name]=new CharacterState();
         var st=characterData[name];
         var pair=levels.FirstOrDefault(x=>string.Equals(x.Key,name,StringComparison.OrdinalIgnoreCase));
         int level=pair.Value;long now=Now;
         if(pair.Key==null||level<1||level>400){st.Error=T("Нет данных","No data");st.Due=now+3600;continue;}
         RecordLevel(name,level);
       }
     }
   }catch{
     foreach(var name in names){
       if(!characterData.ContainsKey(name))characterData[name]=new CharacterState();
       characterData[name].Error=T("Ошибка проверки","Check failed");characterData[name].Due=Now+60;
     }
   }finally{
     checkingCharacters=false;
     foreach(var pair in characterLabels)UpdateCharacter(pair.Key,pair.Value);
   }
 }
}
