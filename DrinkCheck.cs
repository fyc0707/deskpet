using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace AzukiDesk {
internal static class DrinkCheck {
 static void Save(BitmapSource b,string path){var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(b));using(var f=File.Create(path))encoder.Save(f);}
 internal static int Run(string folder){
  Directory.CreateDirectory(folder);
  try{
   var visual=new DrawingVisual();int width=1430,height=540;
   using(var d=visual.RenderOpen()){
    d.DrawRectangle(Brushes.Linen,null,new Rect(0,0,width,height));
    for(int row=0;row<3;row++)for(int i=0;i<Scene.DrinkNames.Length;i++){
     double level=row==0?1:row==1?.45:0;
     d.PushTransform(new TranslateTransform(i*130+65,row*180+110));d.PushTransform(new ScaleTransform(2.4,2.4));Scene.PaintVessel(d,Scene.DrinkNames[i],level);d.Pop();d.Pop();
     var label=new FormattedText(Scene.DrinkNames[i],System.Globalization.CultureInfo.InvariantCulture,FlowDirection.LeftToRight,new Typeface("Microsoft YaHei"),11,Brushes.DimGray,1);d.DrawText(label,new Point(i*130+65-label.Width/2,row*180+151));
    }
   }
   var atlas=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);atlas.Render(visual);Save(atlas,Path.Combine(folder,"drinks-full-half-empty.png"));
   int count=0;
   for(int breed=0;breed<4;breed++)foreach(string drink in Scene.DrinkNames)foreach(var action in new[]{Pastime.None,Pastime.Sip,Pastime.KickCup}){
    var scene=new Scene(new Preferences{Breed=breed,DailyLife=false});scene.Restart(0);scene.SelectDrink(drink,0);
    if(scene.Drink!=drink||scene.DrinkLevel!=1)throw new Exception("drink selection");
    if(action!=Pastime.None)scene.BeginManualPastime(action,0);
    double end=action==Pastime.Sip?1.8:action==Pastime.KickCup?3:0.1;
    for(int i=1;i<=end*60;i++)scene.Advance(i/60.0);
    scene.Measure(new Size(Scene.W,Scene.H));scene.Arrange(new Rect(0,0,Scene.W,Scene.H));scene.InvalidateVisual();scene.UpdateLayout();
    var frame=new RenderTargetBitmap(Scene.W*2,Scene.H*2,192,192,PixelFormats.Pbgra32);frame.Render(scene);
    if(drink.StartsWith("喜茶")||drink.StartsWith("一点点"))Save(frame,Path.Combine(folder,breed+"-"+drink+"-"+action+".png"));
    if(action==Pastime.None&&!scene.OverCup(new Point(237,144),end))throw new Exception("click target");
    count++;
   }
   File.WriteAllText(Path.Combine(folder,"result.txt"),"PASS: 11 drinks x full/half/empty; "+count+" breed/drink/idle/sip/kick renders; selection and refill hit targets.");return 0;
  }catch(Exception e){File.WriteAllText(Path.Combine(folder,"result.txt"),e.ToString());return 1;}
 }
}
}
