using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

partial class PanelWindow {
 readonly Random winterRandom=new Random();
 readonly List<BitmapSource> portraits=new List<BitmapSource>();
 readonly List<int> remainingPortraits=new List<int>();
 int currentPortrait=-1;
 long nextPortrait;
 Image winterFigure;
 ImageBrush winterBackdrop;

 void LoadPortraits(string resource,int columns){
   var sheet=new BitmapImage();
   using(var stream=typeof(PanelWindow).Assembly.GetManifestResourceStream(resource)){
     sheet.BeginInit();
     sheet.CacheOption=BitmapCacheOption.OnLoad;
     sheet.StreamSource=stream;
     sheet.EndInit();
     sheet.Freeze();
   }
   for(int i=0;i<columns;i++){
     int left=i*sheet.PixelWidth/columns;
     int right=(i+1)*sheet.PixelWidth/columns;
     var portrait=new CroppedBitmap(sheet,new Int32Rect(left+2,0,right-left-4,sheet.PixelHeight));
     portrait.Freeze();
     portraits.Add(portrait);
   }
 }

 void RotatePortrait(long now){
   if(now<nextPortrait)return;
   if(remainingPortraits.Count==0){
     for(int i=0;i<portraits.Count;i++)remainingPortraits.Add(i);
   }
   int pick;
   do{
     pick=winterRandom.Next(remainingPortraits.Count);
   }while(remainingPortraits[pick]==currentPortrait);
   currentPortrait=remainingPortraits[pick];
   remainingPortraits.RemoveAt(pick);
   nextPortrait=now+winterRandom.Next(300,421);
   winterFigure.Source=winterBackdrop.ImageSource=portraits[currentPortrait];
 }

 Grid WinterFrame(Border frame){
   if(portraits.Count==0){
     LoadPortraits("WinterA.png",2);
     LoadPortraits("WinterB.png",2);
     LoadPortraits("WinterC.png",3);
   }
   var backdrop=new Grid{Background=B("Base"),ClipToBounds=true};
   winterBackdrop=new ImageBrush{Stretch=Stretch.UniformToFill,Opacity=.32};
   backdrop.Children.Add(new Border{Background=winterBackdrop,IsHitTestVisible=false,
     Effect=new System.Windows.Media.Effects.BlurEffect{Radius=18}});
   var mask=new LinearGradientBrush(Colors.Transparent,Colors.Transparent,0);
   mask.GradientStops.Add(new GradientStop(Colors.White,.12));
   mask.GradientStops.Add(new GradientStop(Colors.White,.88));
   winterFigure=new Image{Stretch=Stretch.Uniform,OpacityMask=mask,Opacity=.95,
      Margin=new Thickness(0,cfg.Compact?32:10,0,cfg.Compact?0:22),IsHitTestVisible=false};
   RenderOptions.SetBitmapScalingMode(winterFigure,BitmapScalingMode.HighQuality);
   if(currentPortrait>=0)winterFigure.Source=winterBackdrop.ImageSource=portraits[currentPortrait];
   RotatePortrait(Now);
   backdrop.Children.Add(winterFigure);
   frame.Background=Brushes.Transparent;
   frame.BorderBrush=B("Gold");
   backdrop.Children.Add(frame);
   return backdrop;
 }
}
