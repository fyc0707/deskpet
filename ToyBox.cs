using System;
using System.Windows;
using System.Windows.Media;

namespace AzukiDesk {
internal enum ToyMotion { Roll, Float, Bounce, Spin, Hold, Unfold }
internal sealed class Toy {
    internal readonly string Name,Color,Outline,Detail;
    internal readonly ToyMotion Motion;
    internal Toy(string name,ToyMotion motion,string color,string outline,string detail){
        Name=name;Motion=motion;Color=color;Outline=outline;Detail=detail;
    }
}
internal sealed partial class Scene {
    internal static readonly Toy[] Toys={
        new Toy("拨毛线团",ToyMotion.Roll,"#CF8F9D","M -9,0 A 9,9 0 1 0 9,0 A 9,9 0 1 0 -9,0 Z","M -8,-4 Q 2,-6 7,3 M -8,0 Q 0,-2 5,7 M -3,-8 Q 6,-5 8,0"),
        new Toy("拍铃铛",ToyMotion.Roll,"#E5BD66","M -7,0 Q -8,-8 0,-8 Q 8,-8 8,1 Q 7,8 1,9 Q -7,8 -7,0 Z","M -6,1 Q 0,6 6,2 M 0,4 L 1,8"),
        new Toy("推翻铅笔",ToyMotion.Roll,"#E8AF70","M -14,-3 L 9,-3 15,0 9,3 -14,3 Z","M 8,-3 L 8,3 M -10,-3 L -10,3"),
        new Toy("追玩具车",ToyMotion.Roll,"#A7C6C0","M -12,0 L -9,-2 -5,-8 4,-8 8,-2 12,-1 12,5 -12,5 Z","M -8,5 A 2,2 0 1 0 -4,5 M 4,5 A 2,2 0 1 0 8,5"),
        new Toy("吹泡泡",ToyMotion.Float,"#C2E1E4","M -8,0 A 8,8 0 1 0 8,0 A 8,8 0 1 0 -8,0 Z","M -5,-1 Q -5,-5 -1,-5"),
        new Toy("接枫叶",ToyMotion.Float,"#DFA074","M 0,8 L -9,0 -5,0 -7,-6 -2,-3 0,-10 3,-3 7,-6 6,0 10,0 Z","M -1,11 L 1,-5 M 0,4 L -4,0"),
        new Toy("等雪落在鼻尖",ToyMotion.Float,"#E4F4FE","M -2,-8 L 2,-8 2,-3 7,-5 9,-2 4,1 8,5 5,7 1,3 -2,8 -5,6 -3,2 -8,1 -8,-2 -3,-2 Z","M 0,-5 L 0,3"),
        new Toy("放纸飞机",ToyMotion.Float,"#D6DDDE","M -14,-7 L 14,0 -11,7 -6,0 Z","M -6,0 L 12,0 M -6,0 L -9,5"),
        new Toy("嗅蒲公英",ToyMotion.Float,"#F1E8CE","M -8,-2 Q -9,-9 -3,-8 Q 0,-13 3,-8 Q 9,-9 8,-3 Q 4,-1 0,0 Z","M -5,-6 L 0,0 5,-6 M 0,0 Q 3,5 6,8"),
        new Toy("抛软鱼",ToyMotion.Bounce,"#A0CAD6","M -9,0 Q -3,-9 7,-3 L 12,-6 11,5 7,2 Q -2,9 -9,0 Z","M -5,0 L -4,0 M 2,-3 Q 0,0 2,3"),
        new Toy("拍毽子",ToyMotion.Bounce,"#C3AECF","M -5,5 Q 0,1 -6,-8 Q -1,-11 1,-4 Q 2,-11 7,-10 Q 9,-6 3,4 L 5,7 -4,8 Z","M -3,4 L 3,4 M 1,1 L 5,-7"),
        new Toy("接弹簧玩偶",ToyMotion.Bounce,"#D5B99F","M -8,2 L -8,-5 -6,-10 -2,-6 Q 0,-7 3,-6 L 7,-10 8,-4 8,2 Q 0,9 -8,2 Z","M -4,-1 L -3,-1 M 3,-1 L 4,-1 M -2,2 Q 0,4 2,2"),
        new Toy("拍气球",ToyMotion.Bounce,"#DCA1A3","M 0,6 C -13,-1 -8,-14 0,-13 C 11,-13 10,1 0,6 Z","M 0,6 Q 5,10 1,14"),
        new Toy("转风车",ToyMotion.Spin,"#AAC7CC","M 0,0 L -9,-9 0,-8 0,0 9,-9 8,0 0,0 9,9 0,8 0,0 -9,9 -8,0 Z","M -1,0 A 1,1 0 1 0 1,0"),
        new Toy("拨陀螺",ToyMotion.Spin,"#D3A59D","M -10,-2 Q 0,-8 10,-2 Q 6,5 0,9 Q -5,4 -10,-2 Z","M -9,-2 Q 0,2 9,-2 M 0,-4 L 0,-8"),
        new Toy("摆弄纽扣",ToyMotion.Spin,"#BAABC6","M -8,0 A 8,8 0 1 0 8,0 A 8,8 0 1 0 -8,0 Z","M -3,-3 L -2,-3 M 2,-3 L 3,-3 M -3,3 L -2,3 M 2,3 L 3,3"),
        new Toy("照小镜子",ToyMotion.Hold,"#BFD2D6","M -5,2 Q -12,-8 -4,-12 Q 5,-15 8,-6 Q 10,-1 3,3 L 6,11 3,12 -1,4 Z","M -5,-6 L 0,-10 M -4,-2 L 3,-8"),
        new Toy("闻小花",ToyMotion.Hold,"#E5B2C0","M 0,-2 C -11,-1 -10,-9 -4,-9 Q -2,-16 3,-11 Q 11,-12 8,-5 Q 6,-1 0,-2 Z","M 0,-5 L 2,10 Q 6,5 8,5"),
        new Toy("啃饼干",ToyMotion.Hold,"#DEBB8C","M -8,-5 Q -4,-11 4,-8 Q 3,-3 9,-2 Q 10,6 2,8 Q -9,9 -8,-5 Z","M -4,-4 L -3,-4 M 1,2 L 2,2 M -4,4 L -3,4"),
        new Toy("翻小书",ToyMotion.Unfold,"#B8CAB4","M 0,-6 Q -6,-9 -12,-7 L -12,7 Q -5,5 0,8 Q 6,5 12,7 L 12,-7 Q 5,-9 0,-6 Z","M 0,-6 L 0,8 M -9,-3 L -3,-2 M 3,1 L 9,0"),
        new Toy("拆信封",ToyMotion.Unfold,"#E6D5B9","M -11,-6 L 11,-6 11,7 -11,7 Z","M -11,-6 L 0,2 11,-6 M -11,7 L -4,0"),
        new Toy("拆礼物",ToyMotion.Unfold,"#CEC0DB","M -9,-5 L 9,-5 9,8 -9,8 Z","M 0,-5 L 0,8 M -10,-2 L 10,-2 M 0,-6 Q -10,-13 -7,-6 Q -4,-4 0,-6 Q 8,-14 7,-7 Q 4,-4 0,-6")
    };
    private Toy CurrentToy {get{int i=(int)ActionNow-(int)Pastime.Yarn;return i>=0 && i<Toys.Length?Toys[i]:null;}}
    private double Swat {get{return Ease((Phase-1.15)/.38)*(1-Ease((Phase-2.0)/.5));}}
    private Point ToyPosition(Toy toy){
        double t=Phase,s=interestSide,hit=Ease((t-1.45)/1.65);
        double hand=171+s*45;
        switch(toy.Motion){
            case ToyMotion.Roll:return new Point(hand+s*hit*40,148-2*Math.Sin(hit*Math.PI));
            case ToyMotion.Float:
                if(ActionNow==Pastime.Snow){
                    Point nose=BodyMatrix.Transform(new Point(171,Pref.Breed==3?64:108));
                    double fall=Ease(t/2.8);
                    return new Point(nose.X+s*(1-fall)*(32+8*Math.Sin(t*4)),42+(nose.Y-42)*fall);
                }
                if(ActionNow==Pastime.Dandelion)return new Point(hand-12*s*t,121-14*t+3*Math.Sin(t*4));
                if(ActionNow==Pastime.Plane)return new Point(hand-s*90*hit,125-55*Math.Sin(hit*Math.PI));
                if(ActionNow==Pastime.Bubble)return new Point(hand-12*s*t,125-16*t);
                return new Point(172+s*(18*Math.Cos(t*1.8)+22-4*t),43+19*t);
            case ToyMotion.Bounce:return new Point(hand+s*12*Math.Sin(hit*Math.PI),145-52*Math.Abs(Math.Sin(hit*Math.PI*2))*(1-.65*hit));
            case ToyMotion.Hold:
                Point face=BodyMatrix.Transform(new Point(171+s*10,Pref.Breed==3?65:111));
                double lift=Envelope(.9,3.0,.8);
                return new Point(hand+(face.X-hand)*lift,146+(face.Y+7-146)*lift);
            case ToyMotion.Spin:return new Point(hand+s*hit*9,142-2*Math.Sin(hit*Math.PI));
            default:return new Point(171,141-4*Math.Sin(Math.PI*hit));
        }
    }
    private void ToyPaw(int i,ref double x,ref double y){
        Toy toy=CurrentToy;if(toy==null)return;
        double side=i==0?-1:1;if(side!=interestSide && toy.Motion!=ToyMotion.Unfold)return;
        Point p=ToyPosition(toy);double a=Swat;
        if(toy.Motion==ToyMotion.Hold || toy.Motion==ToyMotion.Unfold)a=Envelope(.55,3.5,.7);
        if(toy.Motion==ToyMotion.Float && ActionNow!=Pastime.Plane)a=Ease((Phase-2.25)/.42)*(1-Ease((Phase-3.1)/.45));
        x+=(p.X+(toy.Motion==ToyMotion.Unfold?side*12:0)-x)*a;y+=Clamp(p.Y-y,-48,12)*a;
    }
    private void PaintToyBox(DrawingContext d){
        Toy toy=CurrentToy;if(toy==null)return;
        double t=Phase,hit=Ease((t-1.45)/1.65);Point p=ToyPosition(toy);
        d.PushOpacity(Envelope(.32,4.12,.56));
        if(ActionNow==Pastime.Yarn){
            double start=171+interestSide*45;
            d.PushTransform(new TranslateTransform(start,149));d.PushTransform(new ScaleTransform(interestSide*hit,1));
            Shape(d,"M 0,0 Q 9,6 18,1 T 40,0",null,toy.Color,1.8);
            d.Pop();d.Pop();
        }
        if(ActionNow==Pastime.Pinwheel)d.DrawLine(P("#898278",1.7),p,p+new Vector(0,18));
        d.PushTransform(new TranslateTransform(p.X,p.Y));
        double angle=0;
        if(toy.Motion==ToyMotion.Roll)angle=ActionNow==Pastime.Car?0:interestSide*hit*165;
        if(toy.Motion==ToyMotion.Float)angle=14*Math.Sin(t*2);
        if(toy.Motion==ToyMotion.Spin)angle=hit*620*interestSide;
        if(toy.Motion==ToyMotion.Bounce)angle=interestSide*Math.Sin(hit*Math.PI*2)*26;
        if(toy.Motion==ToyMotion.Hold)angle=interestSide*Math.Sin(t*4)*9;
        d.PushTransform(new RotateTransform(angle));
        double unfold=toy.Motion==ToyMotion.Unfold?.4+.6*Ease(t/.95):1;
        d.PushTransform(new ScaleTransform(unfold,1));
        if(ActionNow==Pastime.Bubble && t>3){
            double a=Ease((t-3)/.65);d.PushOpacity(1-a);
            for(int i=0;i<7;i++){double r=i*2*Math.PI/7;Oval(d,Math.Cos(r)*(8+9*a),Math.Sin(r)*(8+9*a),1.4,1.4,"#D2ECEE",null,0);}d.Pop();
        }else{
            if(ActionNow==Pastime.Snow)d.PushOpacity(1-Ease((t-2.9)/1.0));
            Shape(d,toy.Outline,toy.Color,"#675D59",1.15);Shape(d,toy.Detail,null,"#756D67",1);
            if(ActionNow==Pastime.Snow)d.Pop();
            double flick=Ease((t-1.55)/.65)*(1-Ease((t-2.55)/.6));
            if(ActionNow==Pastime.Bell && flick>0){
                d.PushOpacity(flick);Shape(d,"M -10,-6 Q -14,-3 -13,2 M 10,-6 Q 14,-4 14,1",null,"#BE9D60",1.1);d.Pop();
            }
            if(ActionNow==Pastime.Mirror && flick>0){
                d.PushOpacity(flick);Shape(d,"M 3,-14 l 1,3 3,1 -3,1 -1,3 -1,-3 -3,-1 3,-1 Z","#FFFCDF",null,0);d.Pop();
            }
            if(ActionNow==Pastime.Biscuit && t>1.2){
                double crumbs=(t-1.2)%1;
                d.PushOpacity(1-crumbs);for(int i=0;i<3;i++)Oval(d,5+(3+i*2)*crumbs,2+crumbs*crumbs*18+i,1.2,1,"#CE9E6F",null,0);d.Pop();
            }
            if(ActionNow==Pastime.Book || ActionNow==Pastime.Letter){
                d.PushTransform(new ScaleTransform(Math.Cos(t*3),1));
                Shape(d,"M 0,-6 Q 5,-11 10,-9 L 10,4 Q 5,3 0,7 Z","#F6E8CA","#9A8A74",.8);d.Pop();
            }else if(ActionNow==Pastime.Gift && t>1.3){
                double a=Ease((t-1.3)/.55);d.PushTransform(new TranslateTransform(0,-a*17));
                if(toyVariant==0)Shape(d,"M 0,-5 L 2,-1 6,0 3,3 3,6 0,4 -4,6 -3,2 -6,0 -2,-1 Z","#F1CE79","#AA8C55",.8);
                else if(toyVariant==1)Shape(d,"M 0,5 Q -9,-1 -5,-5 Q -2,-7 0,-3 Q 4,-8 7,-4 Q 9,0 0,5 Z","#DE939E","#A97B83",.8);
                else Shape(d,"M -7,0 Q -2,-6 3,-2 L 7,-4 7,4 3,2 Q -2,6 -7,0 Z","#9DCDD2","#688E98",.8);
                d.Pop();
            }
        }
        d.Pop();d.Pop();d.Pop();d.Pop();
    }
    private Point ClackEyeCenter {
        get {
            Point pivot=ClackPoint(231,126);
            double unit=ClackArtScale;
            return new Point(pivot.X+(12*Math.Sin(clackYaw)+clackTurn*.35)*unit,
                pivot.Y+(VerticalLook.Value*.55+6*clackReady+10*Math.Sin(clackPitch))*unit);
        }
    }
    private void DrawClackEyes(DrawingContext d){
        double open=1-Clamp(Lid.Value,0,1);
        double unit=ClackArtScale;
        // Keep both irises on the same face plane while the pupils track.
        Point eyes=ClackEyeCenter;
        foreach(int side in new[]{-1,1}){
            d.PushTransform(new TranslateTransform(eyes.X+side*23*unit,eyes.Y));
            if(open<.08)Shape(d,"M -7,1 Q 0,4 7,.54",null,"#E5F672",.73);
            else{
                d.PushTransform(new ScaleTransform(1,open));
                Oval(d,0,0,16.4*unit,14.7*unit,"#E5F672",null,0);
                d.PushClip(new EllipseGeometry(new Point(),16.4*unit,14.7*unit));
                Oval(d,PupilGazeX*1.05*unit,PupilGazeY*1.05*unit,5.3*unit,10.1*unit,"#151518",null,0);
                d.Pop();d.Pop();
            }
            d.Pop();
        }
    }
    private void BlackEyes(DrawingContext d){
        if(OriginalClack){
            DrawClackEyes(d);
            return;
        }
        double openness=1-Clamp(Lid.Value,0,1);
        if(Mood=="生气")openness*=.77;
        foreach(int side in new[]{-1,1}){
            double x=171+side*12.4,y=49.6;
            d.PushTransform(new TranslateTransform(x,y));d.PushTransform(new RotateTransform(side*5));
            if(Expression==Pastime.Celebrate)Shape(d,side<0?"M -6,-3 L 4,0 -6,4":"M 6,-3 L -4,0 6,4",null,"#E5F672",1.4);
            else if(openness<.1)Shape(d,"M -7,0 Q 0,3.5 7,0",null,"#D5E983",1.2);
            else{
                d.PushTransform(new ScaleTransform(1,openness));
                Oval(d,0,0,9.1,8.1,"#E5F672",null,0);
                d.PushClip(new EllipseGeometry(new Point(),9.1,8.1));
                double px=PupilGazeX*.62,py=PupilGazeY*.59;
                Oval(d,px,py,3.45*Pupil.Value,5.65*Pupil.Value,"#151518",null,0);
                if(Expression==Pastime.None)Oval(d,px-1.0,py-2.3,.83,1.05,"#F4F4D7",null,0);
                d.Pop();StickerEyes(d,PupilGazeX*.36,PupilGazeY*.32,.49);d.Pop();
            }
            d.Pop();d.Pop();
        }
    }
}
}
