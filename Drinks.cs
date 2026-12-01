using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace AzukiDesk {
internal sealed partial class Scene {
    internal static readonly string[] DrinkNames={"咖啡","冰咖啡","草莓奶昔","牛奶","可乐","柠檬汽水","葡萄汽水","橙汁","晚间果酒","喜茶·多肉葡萄","一点点·珍珠奶茶"};
    internal const double VesselScale=1.35;
    private static readonly Dictionary<string,Brush> drinkShades=new Dictionary<string,Brush>();
    private static readonly Lazy<BitmapSource> heyteaMark=new Lazy<BitmapSource>(()=>DrinkLogo("heytea.png"));
    private static readonly Lazy<BitmapSource> littleMark=new Lazy<BitmapSource>(()=>DrinkLogo("alittle.png"));
    private static BitmapSource DrinkLogo(string name){
        using(var stream=typeof(Scene).Assembly.GetManifestResourceStream(name)){
            var image=new BitmapImage();image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;image.StreamSource=stream;image.EndInit();image.Freeze();return image;
        }
    }
    internal void SelectDrink(string name,double time){
        if(Array.IndexOf(DrinkNames,name)<0)return;
        Now=time;
        if(!cupReady)ResetDay(time);
        if(Drink!=name){Drink=name;fillTime=double.NegativeInfinity;DrinkLevel=0;}
        Refill(time);
    }
    private static void PaintVolume(DrawingContext d,double level,double opacity){
        d.PushOpacity(opacity);
        d.DrawRoundedRectangle(B("#DDF3F4EB"),P("#798F87",.6),new Rect(15,-10,4.5,15),1.8,1.8);
        double height=13*Clamp(level,0,1);
        if(height>0)d.DrawRoundedRectangle(B("#4B9E81"),null,new Rect(16,4-height,2.5,height),1,1);
        d.Pop();
    }
    private static Brush DrinkShade(string left,string center,string right){
        string key=left+center+right;Brush cached;if(drinkShades.TryGetValue(key,out cached))return cached;
        var b=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(1,0)};
        b.GradientStops.Add(new GradientStop(((SolidColorBrush)B(left)).Color,0));
        b.GradientStops.Add(new GradientStop(((SolidColorBrush)B(center)).Color,.38));
        b.GradientStops.Add(new GradientStop(((SolidColorBrush)B(right)).Color,1));b.Freeze();drinkShades[key]=b;return b;
    }
    private static void VesselShape(DrawingContext d,string path,string a,string b,string c,string edge){
        d.DrawGeometry(DrinkShade(a,b,c),edge==null?null:P(edge,.65),GetShape(path));
    }
    internal static void PaintDetailedDrink(DrawingContext d,string drink,double level){
        level=Clamp(level,0,1);
        d.PushTransform(new TranslateTransform(0,-3.5));d.PushTransform(new ScaleTransform(VesselScale,VesselScale));
        Oval(d,1,11.5,11.5,2,"#200F1820",null,0);
        if(drink=="咖啡")CeramicCoffee(d,level);
        else if(drink=="牛奶")MilkCarton(d);
        else if(drink=="可乐")ColaCan(d,level);
        else if(drink=="晚间果酒")WineGlass(d,level);
        else if(drink.EndsWith("汽水"))SodaBottle(d,drink=="柠檬汽水",level);
        else if(drink=="草莓奶昔")StrawberryShake(d,level);
        else if(drink=="喜茶·多肉葡萄")TeaCup(d,true,level);
        else if(drink=="一点点·珍珠奶茶")TeaCup(d,false,level);
        else if(drink=="冰咖啡")IcedCoffee(d,level);
        else OrangeJuice(d,level);
        d.Pop();d.Pop();
    }
    // Transparent vessel, curved meniscus, liquid gradient and a solid glass foot.
    private static double LiquidVessel(DrawingContext d,string path,double top,double bottom,double level,string dark,string light){
        var outline=GetShape(path);d.DrawGeometry(DrinkShade("#8CB9CFD0","#42FFFFFF","#AAABBDBB"),null,outline);
        double surface=bottom-(bottom-top)*level;
        d.PushClip(outline);
        if(level>.01){
            d.DrawRectangle(DrinkShade(dark,light,dark),null,new Rect(-14,surface,28,bottom-surface+2));
            Oval(d,0,surface,10.5,1.55,light,dark,.3);
        }
        d.Pop();return surface;
    }
    private static void GlassFinish(DrawingContext d,string path,double top,double bottom,double rim=10,double foot=7.6){
        var g=GetShape(path);d.PushClip(g);
        Shape(d,"M -7.5,-9 Q -8,0 -6.2,8",null,"#B8FFFFFF",1.15);
        Shape(d,"M -5.6,-7 L -5,2",null,"#60FFFFFF",.45);
        Shape(d,"M 8,-8 L 6.4,8",null,"#557B9397",.65);
        d.Pop();d.DrawGeometry(null,P("#73898B",.6),g);
        Oval(d,0,bottom-.2,foot,1.1,"#43ECF7F5","#919EA0",.4);
        Oval(d,0,top,rim,Math.Min(1.6,rim*.2),"#45FFFFFF","#A7B6B5",.45);
    }
    private static void Ice(DrawingContext d,double x,double y,double size,double angle){
        d.PushTransform(new TranslateTransform(x,y));d.PushTransform(new RotateTransform(angle));
        d.DrawRoundedRectangle(DrinkShade("#807AC4D8","#B8F2FFFF","#60D6E5E5"),P("#C9FAFFFF",.35),new Rect(-size/2,-size/2,size,size),.8,.8);
        Shape(d,"M -1.3,1 L -1.3,-1.2 1.2,-1.2",null,"#DDFFFFFF",.45);d.Pop();d.Pop();
    }
    private static void Straw(DrawingContext d,double x,double top,double bottom,string color,bool striped){
        d.PushTransform(new RotateTransform(9,x,top));
        d.DrawRectangle(DrinkShade(color,"#FFFDF5",color),P(color,.25),new Rect(x-1,top,2,bottom-top));
        if(striped)for(double y=top+2;y<bottom-1;y+=3.3)Shape(d,string.Format(System.Globalization.CultureInfo.InvariantCulture,"M {0},{1} l 2,1.2",x-1,y),null,color,.75);
        Oval(d,x,top,1,.45,color,"#EBE5D9",.2);Oval(d,x,top,.55,.22,"#655D52",null,0);d.Pop();
    }
    private static void Condensation(DrawingContext d){
        for(int i=0;i<7;i++){double x=i%2==0?8-i*.13:-8+i*.12,y=-7+i*2.1;Oval(d,x,y,.45+(i%3)*.13,.7,"#55D3EEED","#80FFFFFF",.25);}
    }
    private static void Citrus(DrawingContext d,double x,double y,double r,bool lemon){
        Oval(d,x,y,r,r,lemon?"#DEBF30":"#D97C24","#B07F36",.3);
        Oval(d,x,y,r-.55,r-.55,"#FFF3C9",null,0);Oval(d,x,y,r-1,r-1,lemon?"#F5D95E":"#F6A340",null,0);
        for(int i=0;i<8;i++){double a=i*Math.PI/4;d.DrawLine(P("#FFF3D2",.35),new Point(x,y),new Point(x+Math.Cos(a)*(r-.8),y+Math.Sin(a)*(r-.8)));}
        Oval(d,x,y,.5,.5,"#FFF9DC",null,0);
    }
    private static void CeramicCoffee(DrawingContext d,double level){
        Oval(d,0,10.5,13,2.7,"#A9BDB7","#798F88",.55);Oval(d,0,10,9,1.7,"#DFE8D9",null,0);
        Shape(d,"M 8,-5 C 19,-9 19,6 9,6",null,"#5C8277",3.4);Shape(d,"M 10,-4 C 16,-6 16,3 11,4",null,"#E4EEE1",1.5);
        VesselShape(d,"M -10,-7 Q -11,4 -6,8 Q 0,11 7,7 Q 10,3 10,-7 Z","#88ACA0","#E1E9D7","#648D82","#527B70");
        Oval(d,0,-7,10,3.2,"#EEF1DF","#72978B",.6);Oval(d,0,-7,8.3,2.25,level>.02?"#66351D":"#B2C7B9",null,0);
        if(level>.02){Oval(d,0,-7,7.4,1.7,"#BE8750",null,0);Shape(d,"M -4,-7 C -7,-10 -1,-10 0,-7 C 1,-10 7,-10 4,-7 L 0,-5.6 Z","#F9E7C8",null,0);Shape(d,"M 0,-8 L 0,-5.5",null,"#EDC798",.35);}
        Shape(d,"M -7,-3 Q -8,2 -5,5",null,"#AAFFFFFF",1);Text(d,"COFFEE",0,1.5,2.5,"#527C6B");
    }
    private static void MilkCarton(DrawingContext d){
        VesselShape(d,"M -9,-9 L -4,-15 6,-15 10,-9 10,9 4,11 -9,9 Z","#D7E5E0","#FFF9EB","#C7D9D7","#7E9E9D");
        Shape(d,"M -9,-9 L -4,-15 6,-15 2,-9 Z","#78B9BD","#6C9A9A",.4);
        Shape(d,"M 2,-9 L 6,-15 10,-9 10,9 3,11 Z","#77ADB4",null,0);
        Shape(d,"M -4,-15 L -4,-17 6,-17 6,-15 Z","#DAEBE6","#769E9F",.4);
        Shape(d,"M -9,4 Q -5,1 2,4 L 3,11 -9,9 Z","#5E9EAF",null,0);
        Shape(d,"M -8,-8 L -8,1 M 4,-7 L 4,8",null,"#BFFFFFFF",.45);
        Text(d,"MILK",-3,-6,3.8,"#427A88");Text(d,"100%",-3,-1.4,2.2,"#66929A");
        Oval(d,7,-9.7,2,1.3,"#EDF5E6","#65938D",.4);Oval(d,7,-10,1.3,.7,"#FFFFFF",null,0);
        for(int i=0;i<5;i++)d.DrawLine(P("#356D7D",.3),new Point(5+i*.65,5),new Point(5+i*.65,8));
    }
    private const string TallCup="M -10,-11 L 10,-11 7.8,9 Q 0,11.5 -7.8,9 Z";
    private static void IcedCoffee(DrawingContext d,double level){
        double y=LiquidVessel(d,TallCup,-10,9,level,"#593420","#B78D61");d.PushClip(GetShape(TallCup));
        if(level>.04){Shape(d,"M -4,9 C -1,5 -6,2 1,-2 C 6,-5 2,-8 7,-11",null,"#63E7CD9B",2.7);Ice(d,-4,y+3,4.4,-18);Ice(d,2,y+4,4.8,14);Ice(d,5,y+1.5,3.5,35);}
        d.Pop();Straw(d,3,-23,7,"#6C5340",false);GlassFinish(d,TallCup,-11,9);
        d.DrawRoundedRectangle(DrinkShade("#AB774C","#D7AC79","#99633D"),null,new Rect(-8,-2,16,7),.7,.7);Text(d,"COLD BREW",0,.1,2.3,"#FFF0D7");
        Oval(d,0,-11,10.7,1.9,"#89F4F7EB","#8F9C94",.5);Shape(d,"M -10,-11 L -9,-13 9,-13 10,-11",null,"#D4DDD4",.8);Condensation(d);
    }
    private static void StrawberryShake(DrawingContext d,double level){
        string bowl="M -10,-10 L -6,5 Q 0,9 6,5 L 10,-10 Z";
        Shape(d,"M 0,6 L 0,10 M -6,11 Q 0,9 6,11",null,"#BBCACC",1.4);
        LiquidVessel(d,bowl,-10,7,level,"#C96D89","#F4BECA");
        if(level>.1){d.PushClip(GetShape(bowl));for(int i=0;i<15;i++)Oval(d,-7+(i*7%15),-8+(i*11%15),.3,.5,"#C24D68",null,0);d.Pop();}
        Straw(d,5,-25,3,"#D44D71",true);GlassFinish(d,bowl,-10,7);
        if(level>.65){VesselShape(d,"M -10,-10 Q -11,-14 -7,-14 Q -7,-18 -3,-18 Q -3,-22 1,-20 Q 1,-17 5,-17 Q 9,-17 8,-14 Q 12,-13 10,-10 Z","#DFCAB2","#FFFCED","#E9D6BF","#D3AD9A");Shape(d,"M -7,-14 Q 0,-12 7,-14 M -3,-18 Q 1,-16 5,-17",null,"#DDBFA8",.5);Oval(d,-5,-18,2.3,3,"#DB5062","#AC3B4F",.4);Shape(d,"M -7,-21 l 2,2 2,-2 -2,.6 Z","#4E9160",null,0);}
    }
    private static void ColaCan(DrawingContext d,double level){
        VesselShape(d,"M -7,-11 Q 0,-13 7,-11 L 7,-9 Q 9,-7 9,-5 L 9,7 7,10 Q 0,12 -7,10 L -9,7 -9,-6 Z","#9B1729","#E7444A","#961F31","#7C2530");
        Shape(d,"M -7,3 C -1,5 1,-3 8,-2 M -7,5 C 0,6 2,0 8,0",null,"#FFF4DC",.9);
        Text(d,"Cola",0,-6,5.2,"#FFF8E8");Text(d,"ORIGINAL",0,6,1.8,"#FAD9CA");
        Shape(d,"M -6,-7 L -6,0 M 6,-8 L 7,6",null,"#6BFFFFFF",.7);
        Oval(d,0,10,7,1.3,"#A6AEB2","#676E75",.45);Oval(d,0,-11,7.4,2.1,"#C1CBD0","#69757A",.6);Oval(d,0,-11,6.1,1.4,"#9BA8AE",null,0);
        Oval(d,2,-11,2.2,.9,"#313A40",null,0);Oval(d,-1,-11.5,2.4,.8,"#E1E8E9","#708087",.4);Oval(d,-1,-11.5,1.1,.35,"#829296",null,0);Condensation(d);
    }
    private static void WineGlass(DrawingContext d,double level){
        Oval(d,0,11,7,1.5,"#70DDE9E6","#98A9AA",.5);Shape(d,"M 0,2 L 0,10",null,"#CEDDDB",1.5);Shape(d,"M -.4,2 L -.4,10",null,"#F7FFFF",.45);
        string bowl="M -8,-14 C -11,-6 -9,0 -3,3 Q 0,4 3,3 C 9,0 11,-6 8,-14 Z";
        LiquidVessel(d,bowl,-9,3,level*.75,"#70243E","#BC667B");GlassFinish(d,bowl,-14,3,8,3.5);Citrus(d,8,-12,3.2,false);
    }
    private static void SodaBottle(DrawingContext d,bool lemon,double level){
        string bottle="M -3.2,-17 L 3.2,-17 3.2,-10 C 3.2,-7 8,-6 8,-3 L 8,8 Q 8,11 0,11 Q -8,11 -8,8 L -8,-3 C -8,-6 -3.2,-7 -3.2,-10 Z";
        double y=LiquidVessel(d,bottle,-11,10,level,lemon?"#659F56":"#744A91",lemon?"#D2E69A":"#C4A5DF");
        if(level>.02){d.PushClip(GetShape(bottle));for(int i=0;i<14;i++){double by=y+1+(i*7%16);if(by<9)Oval(d,-5+(i*3%11),by,.25+(i%3)*.12,.4,"#44FFFFFF","#A8F8FFEF",.2);}d.Pop();}
        GlassFinish(d,bottle,-17,10,3.2);d.DrawRoundedRectangle(DrinkShade("#D8D3B2","#FFF8D9","#E2D9B7"),P("#9E9E78",.3),new Rect(-7,-2.5,14,9),.8,.8);
        if(lemon)Citrus(d,0,0,2.1,true);else{for(int i=0;i<5;i++)Oval(d,-1.5+(i%2)*2, -1+(i/2)*1.4,1.2,1.3,"#8663A4","#674A83",.2);}
        Text(d,lemon?"LEMON":"GRAPE",0,3.2,2.1,"#54734C");
        d.DrawRoundedRectangle(DrinkShade("#73875B","#C5D6A7","#718856"),P("#557351",.4),new Rect(-4,-18,8,2.6),.4,.4);
        for(int i=0;i<7;i++)d.DrawLine(P("#E4EBC9",.25),new Point(-3+i,-17.7),new Point(-3+i,-15.7));Condensation(d);
    }
    private static void OrangeJuice(DrawingContext d,double level){
        string g="M -10,-9 L 10,-9 8,9 Q 0,11 -8,9 Z";double y=LiquidVessel(d,g,-8,9,level,"#DB8429","#FFC35A");
        if(level>.03){d.PushClip(GetShape(g));for(int i=0;i<18;i++)Oval(d,-7+(i*5%15),y+1+(i*7%15),.25,.5,"#A6FFE19B",null,0);Ice(d,-3,y+2,4,-15);Ice(d,3,y+3,3.8,25);d.Pop();}
        Straw(d,-4,-22,7,"#9AAD67",true);GlassFinish(d,g,-9,9);Citrus(d,8,-8,4.5,false);Condensation(d);
    }
    private static void TeaCup(DrawingContext d,bool heytea,double level){
        double y=LiquidVessel(d,TallCup,-10,9,level,heytea?"#5E377D":"#9B6E42",heytea?"#B38BCD":"#E7C89B");
        d.PushClip(GetShape(TallCup));
        if(level>.01){
            if(heytea){for(int i=0;i<18;i++){double x=-7+(i*7%15),py=8-(i*5%17)*level;Oval(d,x,py,1.1+(i%3)*.25,.85+(i%2)*.55,i%3==0?"#CEB7DE":"#8F64B0",null,0);}Ice(d,-4,y+3,3.7,19);Ice(d,3,y+2,4.3,-22);if(level>.55)d.DrawRectangle(DrinkShade("#E6DBCC","#FFFCF1","#DDD3C5"),null,new Rect(-11,y,22,3.5));}
            else {for(int i=0;i<14;i++){double x=-6.3+(i%5)*3.1,py=8-(i/5)*2.05;Oval(d,x,py,1.45,1.32,"#39291E","#6D4C30",.22);Oval(d,x-.35,py-.45,.36,.22,"#C29C67",null,0);}Ice(d,-4,y+3,3.9,-18);Ice(d,3,y+2,4.3,15);}
        }
        d.Pop();Straw(d,4,-24,7,heytea?"#DDDAD3":"#CEBFA0",false);GlassFinish(d,TallCup,-11,9);
        if(heytea){d.DrawImage(heyteaMark.Value,new Rect(-5.5,-5.7,11,9.4));Text(d,"HEYTEA",0,4.1,2.6,"#332D35");}
        else {d.DrawImage(littleMark.Value,new Rect(-7,-4.4,14,7.4));Text(d,"ALITTLE TEA",0,3.5,1.7,"#205B49");}
        Oval(d,0,-11,10.8,1.65,heytea?"#DDECEBE6":"#D1F3EDCC","#8FA9A0",.45);
        if(heytea){Shape(d,"M -10,-11 L -9.5,-13 9.5,-13 10,-11 Z","#F4F5ED","#B5C1B9",.4);Oval(d,5,-12.9,1.7,.45,"#8B9D96",null,0);}
        else {Oval(d,0,-11.3,9.6,1.2,"#8BBDD19D","#568A75",.25);Shape(d,"M -6,-11.5 L 6,-11",null,"#DBECD0",.4);}
        Condensation(d);
    }
}
}
