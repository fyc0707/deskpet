using System;
using System.Windows;
using System.Windows.Media;

namespace AzukiDesk {
internal sealed partial class Scene {
    internal static readonly string[] StickerNames={"思考","期待饭饭","委屈","吓一跳","好耶","累了","拍拍","挠猫抓板","被窝团团","键盘跳舞","探头听八卦","和 Nobeko 贴贴","和 Nobeko 碰爪","热锅翻炒","偷偷踢杯子"};
    private readonly Spring seated=new Spring();
    private readonly Spring floorPose=new Spring();
    private Pastime Expression {
        get {
            if(ActionNow==Pastime.None && Now-woke>=0 && Now-woke<.52)return Pastime.Startled;
            switch(ActionNow){
                case Pastime.Biscuit:return Pastime.Eager;
                case Pastime.Gift:return Phase>1.4 && Phase<3.6?Pastime.Eager:Pastime.None;
                case Pastime.Book:return Pastime.Ponder;
                case Pastime.Bubble:return Phase>3 && Phase<3.65?Pastime.Startled:Pastime.None;
                default:return (int)ActionNow>=(int)Pastime.Ponder?ActionNow:Pastime.None;
            }
        }
    }
    private void StickerLook(ref double tilt,ref double nod,ref double lid,ref double pupil){
        switch(Expression){
            case Pastime.Ponder:
                tilt-=interestSide*6;lid=Math.Max(lid,ActionNow==Pastime.Book?.22:.98);break;
            case Pastime.Eager:nod-=2;pupil=1.1;break;
            case Pastime.Teary:tilt=interestSide*3;pupil=1.13;break;
            case Pastime.Startled:tilt*=.25;nod-=5;pupil=.49;lid=0;break;
            case Pastime.Celebrate:lid=Math.Max(lid,.97);break;
            case Pastime.Flopped:nod+=8;tilt+=interestSide*12;lid=Math.Max(lid,.98);break;
            case Pastime.HighFive:tilt-=interestSide*5;pupil=1.07;break;
        }
    }
    private void StickerPaws(int i,ref double x,ref double y){
        if(ActionNow>=Pastime.Scratchboard){StoryPaw(i,ref x,ref y);return;}
        if(ActionNow==Pastime.Headphones){
            double beatSide=i==0?-1:1;
            x+=(171+beatSide*(Pref.Breed==3?13:21)-x)*seated.Value;
            y-=(5+(Pref.Reduced?0:2*Math.Cos(Phase*5.5)))*seated.Value;
            return;
        }
        if((int)ActionNow<(int)Pastime.Ponder)return;
        double sign=i==0?-1:1, a=Envelope(.42,3.65,.55);
        bool black=Pref.Breed==3;
        Point aim;
        switch(ActionNow){
            case Pastime.Ponder:if(sign!=interestSide)return;aim=new Point(171+sign*9,black?75:117);break;
            case Pastime.HighFive:if(sign!=interestSide)return;aim=new Point(171+sign*33,black?82:104);break;
            case Pastime.Eager:case Pastime.Teary:aim=new Point(171+sign*12,black?98:126);break;
            case Pastime.Celebrate:aim=new Point(171+sign*41,(black?87:111)+3*Math.Cos(Phase*8));break;
            case Pastime.Startled:aim=new Point(171+sign*21,black?111:132);break;
            default:return;
        }
        if(FullBeanMotion){
            switch(ActionNow){
                case Pastime.Ponder:
                    aim=new Point(171+sign*15,104+4*Math.Cos(Elapsed*3.8));break;
                case Pastime.HighFive:
                    aim=new Point(171+sign*(41+20*WaveBeat),84+10*Math.Cos(Elapsed*7.6));break;
                case Pastime.Celebrate:
                    double cheer=.5+.5*Math.Cos(Elapsed*8.4);
                    aim=new Point(171+sign*(32+24*cheer),117-40*cheer);break;
                case Pastime.Eager:
                    aim=new Point(171+sign*16,113-11*Math.Sin(Elapsed*5.2));break;
                case Pastime.Teary:
                    aim=new Point(171+sign*20,107+3*Math.Cos(Elapsed*2.4));break;
            }
        }
        var p=BodyMatrix.Transform(aim);x+=(p.X-x)*a;y+=(p.Y-y)*a;
    }
    private void UpdateSeat(double dt){
        bool sit=ListeningToMusic || ActionNow==Pastime.Ponder || ActionNow==Pastime.Teary ||
            ActionNow==Pastime.Eager || ActionNow==Pastime.Celebrate || ActionNow==Pastime.HighFive;
        seated.Follow(sit && !BusyMotion?1:0,12,dt);
        double sitAmount=ActionNow==Pastime.FloorSit || ActionNow==Pastime.KickCup || ActionNow==Pastime.Knead?1:seated.Value;
        double target=sitAmount*Ease(Elapsed/.5)*(1-Ease((Now-eventEnd+.65)/.65));
        floorPose.Follow(target,14,dt);
    }
    private Point FloorFoot(int side){
        bool black=Pref.Breed==3;
        return BodyMatrix.Transform(new Point(171+side*(black?31:36),black?163:174));
    }
    private void DouniHindLegs(DrawingContext d,int breed,Matrix pose,double heading,double stride,double amount,double pace=0){
        if(amount<=.001)return;
        double u=Math.Abs(heading);
        d.PushTransform(new MatrixTransform(pose));d.PushTransform(new ScaleTransform(1,amount,171,119));
        for(int k=0;k<2;k++){
            int side=(heading<0?-1:1)*(k==0?1:-1);
            double phase=stride+side*Math.PI*.5;
            double gait=Math.Sin(phase)*u*pace;
            double hipX=171+side*22*(1-u)-34*heading;
            double toeX=171+side*35*(1-u)-34*heading+side*7*u+10*gait;
            double toeY=174-5*u+(k==0?-5:2)*u-6*Math.Max(0,Math.Cos(phase))*u*pace;
            double kneeX=hipX+side*8*(1-u)+6*heading;
            double heelX=toeX-5*heading;
            var leg=new StreamGeometry();
            using(var g=leg.Open()){
                g.BeginFigure(new Point(hipX-8,139-22*u),true,true);
                g.BezierTo(new Point(kneeX-14,145-17*u),new Point(kneeX-12,156-13*u),new Point(heelX-7,toeY-6),true,true);
                g.BezierTo(new Point(toeX-10,toeY+3),new Point(toeX+6,toeY+5),new Point(toeX+7,toeY-2),true,true);
                g.BezierTo(new Point(heelX+5,toeY-8),new Point(kneeX+13,148-16*u),new Point(hipX+8,139-22*u),true,true);
            }
            // One outline from hock to toes. The brown tip follows that
            // silhouette instead of sitting on the ankle as a separate oval.
            d.DrawGeometry(B(Coat(breed)),null,leg);
            d.PushClip(leg);
            Oval(d,toeX,toeY+1,17,13,k==0 && breed==0?"#927C66":PawColor(breed),null,0);
            d.Pop();
            d.DrawGeometry(null,P(Ink,1.5),leg);
            d.PushTransform(new TranslateTransform(toeX,toeY));
            Shape(d,"M -3,2 Q -3,0 -2.4,-1.6 M 1,2.4 Q 1.1,.6 1.7,-.8",null,Ink,.75);
            d.Pop();
        }
        d.Pop();d.Pop();
    }
    private void FloorHindquarters(DrawingContext d){
        double a=floorPose.Value;if(a<.005)return;
        bool black=Pref.Breed==3;
        for(int sign=-1;sign<=1;sign+=2){
            var foot=FloorFoot(sign);
            // Keep the upper leg at the hip. The ankle folds before the toes swing out.
            double kick=sign>0?Kick:0;
            double tread=ActionNow==Pastime.Knead && AnimateDetails?a*(.5+.5*Math.Sin(Elapsed*8.2+sign*Math.PI/2)):0;
            if(kick>.001){
                double toeX=foot.X+(237-foot.X)*kick;
                double toeY=foot.Y+(155-foot.Y)*kick-8*Math.Sin(kick*Math.PI);
                var leg=new StreamGeometry();using(var g=leg.Open()){
                    g.BeginFigure(new Point(foot.X-8,foot.Y-20),true,true);
                    g.BezierTo(new Point(foot.X+8,foot.Y-30),new Point(toeX-12,toeY-10),new Point(toeX+3,toeY-5),true,true);
                    g.BezierTo(new Point(toeX+13,toeY-2),new Point(toeX+7,toeY+6),new Point(toeX-4,toeY+4),true,true);
                    g.BezierTo(new Point(foot.X+1,foot.Y+1),new Point(foot.X-12,foot.Y-4),new Point(foot.X-8,foot.Y-20),true,true);}
                d.DrawGeometry(B(Coat(Pref.Breed)),P(black?BlackRim:Ink,1.4),leg);
                d.PushClip(leg);Oval(d,toeX+2,toeY+1,10,7,PawColor(Pref.Breed),null,0);d.Pop();continue;
            }
            foot.Y-=3.8*tread;foot.X+=sign*2.2*tread;
            foot.X-=sign*(1-a)*13;foot.Y-=(1-a)*19;
            d.PushTransform(new TranslateTransform(foot.X,foot.Y));
            d.PushTransform(new ScaleTransform(sign,1));
            Shape(d,"M -8,-20 C 1,-32 13,-24 15,-15 C 17,-9 13,-3 7,0 L -5,1 Q -11,-5 -8,-20 Z",
                Coat(Pref.Breed),black?BlackRim:Ink,1.4);
            Oval(d,1,0,9,5.8,PawColor(Pref.Breed),black?BlackRim:Ink,1.25);
            Shape(d,"M 3,4 Q 4,2 4,1 M 7,3 L 7,1",null,black?BlackRim:Ink,.8);
            d.Pop();d.Pop();
        }
    }
    private void FootPads(DrawingContext d,bool black){
        string pad=black?"#C89EA7":"#634B3E";
        Oval(d,0,1.4,3.6,2.7,pad,null,0);
        Oval(d,-3.7,-2.2,1.25,1.5,pad,null,0);Oval(d,0,-3.5,1.4,1.55,pad,null,0);
        Oval(d,3.7,-2.2,1.25,1.5,pad,null,0);
    }
    private void StickerEyes(DrawingContext d,double x,double y,double scale){
        d.PushTransform(new TranslateTransform(x,y));d.PushTransform(new ScaleTransform(scale,scale));
        if(Expression==Pastime.Eager){
            Shape(d,"M 0,-9 Q 1,-2 8,0 Q 2,1 0,9 Q -2,2 -8,0 Q -2,-2 0,-9 Z","#FFDA78",null,0);
        }else if(Expression==Pastime.Teary || Expression==Pastime.HighFive){
            Oval(d,-4,-6,4.1,4.5,"#FFFCF0",null,0);Oval(d,4,2,1.8,1.8,"#FFFCF0",null,0);
            if(Expression==Pastime.Teary){
                Shape(d,"M -12,9 Q 0,16 12,7 Q 8,19 -1,18 Q -9,17 -12,9 Z","#ACDDE5","#779EA7",.75);
                double fall=(Phase*.85)%1;d.PushOpacity(1-fall);
                Oval(d,2,18+fall*11,3.1,3.7,"#B9E1EA","#739CA4",.6);d.Pop();
            }
        }
        d.Pop();d.Pop();
    }
}
}
