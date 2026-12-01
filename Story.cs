using System;
using System.Windows;
using System.Windows.Media;

namespace AzukiDesk {
internal sealed partial class Scene {
    private readonly Spring storyWidth=new Spring(),storyHeight=new Spring(),storyLean=new Spring();
    private readonly Spring visit=new Spring(),contact=new Spring(),quilt=new Spring(),board=new Spring();
    private Pastime visitorAction;
    private static bool IsVisit(Pastime action){return action==Pastime.NobekoPalm || action==Pastime.NobekoNuzzle;}
    internal bool CanPlay(Pastime action){return !IsVisit(action) || Pref.Breed!=3;}
    private void ResetStory(){
        storyWidth.Reset(0);storyHeight.Reset(0);storyLean.Reset(0);
        visit.Reset(0);contact.Reset(0);quilt.Reset(0);board.Reset(0);visitorAction=Pastime.None;
    }
    private double Beat {get{return Pref.Reduced?0:Math.Sin(Elapsed*(FullBeanMotion?12.6:7.8));}}
    private double WaveBeat {get{return Math.Sin(Elapsed*7.6);}}
    private bool FullBeanMotion {get{return Pref.Breed!=3 && !Pref.Reduced && !Pref.Paused;}}
    private double VisitContact {get{return Ease((Phase-1.15)/.85)*(1-Ease((Phase-4.4)/.8));}}
    private void UpdateStory(double dt){
        double w=0,h=0,r=0,a=Envelope(.65,3.56,.8);
        bool guest=IsVisit(ActionNow) && CanPlay(ActionNow);
        if(guest)visitorAction=ActionNow;
        switch(ActionNow){
            case Pastime.Scratchboard:w=.07*a;h=-.18*a;r=(2+2*Beat)*a;break;
            case Pastime.BlanketLoaf:w=.085;h=-.24;r=-7;break;
            case Pastime.KeyDance:w=-.025*a;h=(.045+.055*Math.Abs(Beat))*a;r=5*Beat*a;break;
            case Pastime.Eavesdrop:w=-.055*a;h=.15*a;r=9*interestSide*a;break;
            case Pastime.NobekoNuzzle:w=.035*VisitContact;h=-.065*VisitContact;r=12*VisitContact;break;
            case Pastime.NobekoPalm:h=.065*VisitContact;r=5*VisitContact;break;
            case Pastime.Cook:
                h=-.05*CookLift+.06*Toss;
                r=(Clack?10:8)*CookLift-9*Toss;
                break;
        }
        if(ActionNow==Pastime.BlanketLoaf){double tuck=Envelope(.85,4.65,1);w*=tuck;h*=tuck;r*=tuck;}
        if(FullBeanMotion){
            // Keep the quiet poses distinct at tray-pet scale. The slow
            // anticipation and recovery follow the envelope of the gesture.
            switch(ActionNow){
                case Pastime.Ponder:r=interestSide*(10+3*Math.Sin(Elapsed*3.8))*a;h=-.065*a;break;
                case Pastime.Eager:h=(.08+.075*Math.Sin(Elapsed*5.2))*a;break;
                case Pastime.Teary:w=.055*a;h=-.105*a;break;
                case Pastime.HighFive:r=interestSide*(7+5*WaveBeat)*a;h=.08*a;break;
                case Pastime.Scratchboard:r=(5+6*Beat)*a;break;
                case Pastime.KeyDance:r=11*Beat*a;break;
                case Pastime.Eavesdrop:r=interestSide*13*a;break;
            }
        }
        double follow=FullBeanMotion?22:13;
        storyWidth.Follow(w,follow,dt);storyHeight.Follow(h,follow,dt);storyLean.Follow(r,follow,dt);
        quilt.Follow(ActionNow==Pastime.BlanketLoaf?Envelope(.9,4.6,1):0,16,dt);
        board.Follow(ActionNow==Pastime.Scratchboard?Envelope(.45,3.75,.6):0,18,dt);
        visit.Follow(guest?Envelope(1.05,5.05,1.05):0,16,dt);
        double pulse=Pref.Reduced?1:1-(ActionNow==Pastime.NobekoPalm?.60:.16)*Math.Pow(.5+.5*Math.Cos(Elapsed*2.7),4);
        contact.Follow(guest?VisitContact*pulse:0,16,dt);
    }
    private void StoryLook(ref double x,ref double y,ref double tilt,ref double nod,ref double lid){
        switch(ActionNow){
            case Pastime.KickCup:x=Elapsed<2.9?7:-4;y=Elapsed<2.9?6:-2;tilt+=Kick*5;nod+=Kick*3;break;
            case Pastime.Scratchboard:x=Beat*2;y=6;nod+=4;break;
            case Pastime.BlanketLoaf:lid=Math.Max(lid,.99*quilt.Value);nod+=7*quilt.Value;break;
            case Pastime.KeyDance:x=Beat*5;y=5;break;
            case Pastime.Eavesdrop:x=7*interestSide;y=-4;tilt+=6*interestSide;break;
            case Pastime.NobekoNuzzle:x=7;tilt+=6*contact.Value;lid=Math.Max(lid,.99*contact.Value);break;
            case Pastime.NobekoPalm:x=7;y=1;tilt-=3*contact.Value;break;
            case Pastime.Cook:
                x=5.9*CookLift;y=(5-10*Toss)*CookLift;
                tilt+=4*CookLift;nod+=(Clack?4:2.5)*CookLift-4*Toss;
                break;
        }
    }
    private bool DanceKeyLit(int code){
        return Phase>.5 && Phase<3.65 && ((code==74 && Beat<-.53) || (code==70 && Beat>.53));
    }
    private Point BoardCenter {get{return new Point(172,166+26*(1-board.Value));}}
    private void StoryPaw(int i,ref double x,ref double y){
        int side=i==0?-1:1;
        double a=Envelope(.45,3.65,.65);
        Point p;
        switch(ActionNow){
            case Pastime.Scratchboard:
                p=BoardCenter+new Vector(side*14+side*Beat*(FullBeanMotion?7:2),side*Beat*(FullBeanMotion?13:5)-2);a=board.Value;break;
            case Pastime.BlanketLoaf:
                p=BodyMatrix.Transform(new Point(171+side*14,Pref.Breed==3?124:132));a=quilt.Value;break;
            case Pastime.KeyDance:
                var key=Keys.Find(k=>k.Code==(i==0?74:70));
                p=KeyCenter(key);p.Y-=(FullBeanMotion?36:11)*Math.Max(0,-side*Beat);break;
            case Pastime.Eavesdrop:
                p=BodyMatrix.Transform(new Point(171+side*20,(side==interestSide?131:160)-(Pref.Breed==3?25:0)));break;
            case Pastime.NobekoNuzzle:
                p=BodyMatrix.Transform(new Point(171+side*17,151));a=contact.Value;break;
            case Pastime.NobekoPalm:
                if(i==0)return;
                p=BodyMatrix.Transform(new Point(242,95));a=contact.Value;break;
            case Pastime.Cook:
                if(i==0)return;
                p=PanGrip;a=CookLift;break;
            default:return;
        }
        x+=(p.X-x)*a;y+=(p.Y-y)*a;
    }
    private double CookLift {get{return ActionNow==Pastime.Cook?Envelope(.92,5.24,.82):0;}}
    private double Toss {get{
        return ActionNow==Pastime.Cook && AnimateDetails?
            Accent(Phase,1.56,.18,.51)+Accent(Phase,3.22,.19,.55):0;
    }}
    private Point PanGrip {get{return new Point(211+8*CookLift-5*Toss,155-29*CookLift-10*Toss);}}
    private void PaintCookingApron(DrawingContext d,bool black){
        double a=CookLift;
        if(a<.005)return;
        d.PushOpacity(a);
        d.PushTransform(new TranslateTransform(171,black?107:120));
        double len=black?1:.77;
        d.PushTransform(new ScaleTransform(black?.83:1,len));
        Shape(d,"M -10,-2 Q -15,-7 -17,-13 M 10,-2 Q 15,-7 17,-13",null,"#DA835D",2.2);
        Shape(d,"M -11,-3 Q 0,1 11,-3 L 17,34 Q 0,40 -17,34 Z","#F8E3A9","#8C6143",1.25);
        Shape(d,"M -7,17 Q 0,19 7,17 L 6,26 Q 0,29 -6,26 Z","#E9A877","#BC7956",.9);
        d.Pop();d.Pop();d.Pop();
    }
    private void PaintCookingPan(DrawingContext d){
        double a=CookLift;
        if(a<.005)return;
        Point grip=PawContact(1)+new Vector(2,-1);
        double toss=Toss;
        d.PushOpacity(a);
        d.PushTransform(new TranslateTransform(grip.X,grip.Y));
        d.PushTransform(new RotateTransform(10-28*toss));
        Shape(d,"M -3,-2 L 23,-2 23,3 -3,3 Q -6,1 -3,-2 Z","#956755","#513D35",1.25);
        Shape(d,"M 16,0 Q 22,12 35,12 Q 49,12 54,0 Z","#5C525B","#30282C",1.3);
        Oval(d,35,0,19,5.3,"#847780","#392F34",1.3);
        Oval(d,36,.2,12,3.0,"#D6A45E",null,0);
        d.Pop();
        if(AnimateDetails){
            for(int i=0;i<3;i++){
                double rise=(Elapsed*.64+i*.33)%1;
                double opacity=Accent(rise,0,.20,.80)*(1-.55*toss);
                d.PushOpacity(opacity*.8);
                d.PushTransform(new TranslateTransform(28+7*i+Math.Sin(rise*5+i)*4,-8-26*rise-11*toss));
                Shape(d,"M 0,4 Q -4,1 0,-2 Q 3,-5 0,-8",null,"#CAD9DD",1.45);
                d.Pop();d.Pop();
            }
            if(toss>.012){
                d.PushOpacity(Ease(toss/.12));
                d.PushTransform(new TranslateTransform(34+toss*6,-6-39*toss));
                d.PushTransform(new RotateTransform(toss*152));
                Shape(d,"M -6,1 Q -4,-4 1,-3 Q 7,-2 6,2 Q 1,5 -6,1 Z","#EFBA62","#925532",1.05);
                Oval(d,1,-1,2,1,"#A3AF70",null,0);
                d.Pop();d.Pop();d.Pop();
            }
        }
        d.Pop();d.Pop();
    }
    private void PaintScratchboard(DrawingContext d){
        double a=board.Value;if(a<.006)return;
        var p=BoardCenter;
        d.PushTransform(new TranslateTransform(p.X,p.Y));d.PushTransform(new ScaleTransform(a,a));
        Shape(d,"M -38,-9 L 35,-9 41,8 37,13 -41,13 -42,8 Z","#CF9A68",Ink,1.5);
        Shape(d,"M -36,-7 L 32,-7 37,7 -38,7 Z","#E7C597","#966C48",1);
        for(int i=-32;i<=31;i+=4)d.DrawLine(P("#B28B60",1),new Point(i,-5),new Point(i-2,5));
        d.Pop();d.Pop();
    }
    private void PaintBlanket(DrawingContext d){
        double a=quilt.Value;if(a<.005)return;
        double floor=KeyboardMatrix.Transform(new Point(171,155)).Y;
        d.PushTransform(new TranslateTransform(172,floor));d.PushTransform(new ScaleTransform(.84+.16*a,a));
        Shape(d,"M -57,-1 Q -57,-14 -41,-21 Q -31,-30 -12,-25 Q 2,-22 17,-28 Q 35,-33 47,-21 Q 58,-15 60,-2 Q 3,2 -57,-1 Z","#F5D5AE","#8B7262",1.35);
        Shape(d,"M -47,-16 Q -31,-30 -13,-22 Q 1,-18 15,-24 Q 32,-31 43,-22",null,"#FFF0CF",3.2);
        for(int i=0;i<5;i++){
            double x=-40+i*19,y=-8-(i%2)*5;
            Oval(d,x,y,3.5,3,"#E5A076",null,0);d.DrawLine(P("#82927D",1.3),new Point(x,y-2),new Point(x+2,y-4));
        }
        d.Pop();d.Pop();
    }
    private const string OwnerPaper="#FFFEFC",OwnerInk="#352E2B";
    private static void OwnerArm(DrawingContext d,Point shoulder,Point elbow,Point wrist,double palmAngle){
        // The two contours meet a small open hand. Fingers turn about the
        // wrist independently of the elbow as the palm meets the cat.
        Vector upper=elbow-shoulder,lower=wrist-elbow;
        if(upper.Length<1 || lower.Length<1)return;
        upper.Normalize();lower.Normalize();
        Vector a=new Vector(-upper.Y,upper.X),b=new Vector(-lower.Y,lower.X);
        Point start=shoulder+a*5,end=shoulder-a*5;
        var arm=new StreamGeometry();
        using(var g=arm.Open()){
            g.BeginFigure(start,true,true);
            g.QuadraticBezierTo(elbow+(a+b)*4.2,wrist+b*3.9,true,true);
            g.QuadraticBezierTo(wrist+lower*4,wrist-b*3.9,true,true);
            g.QuadraticBezierTo(elbow-(a+b)*4.2,end,true,true);
            g.QuadraticBezierTo(shoulder-upper*4,start,true,true);
        }
        d.DrawGeometry(B(OwnerPaper),P(OwnerInk,1.15),arm);
        d.PushTransform(new TranslateTransform(wrist.X,wrist.Y));
        d.PushTransform(new RotateTransform(palmAngle));
        Shape(d,"M 3,3 C 0,5 -4,5 -6,2 L -8,-1 Q -10,-4 -8,-4.5 Q -7,-5 -4,-2.7 L -6.4,-6.5 Q -8,-9.1 -6,-9.4 Q -4.8,-9.7 -2.3,-6 L -3.4,-9 Q -4.3,-12 -2,-11.4 Q -.8,-11 1,-6.8 Q .9,-10 2.8,-9.7 Q 4.3,-9.3 4,-4 Q 6.5,-6 6.8,-3.8 Q 7,-1.8 3,3 Z",OwnerPaper,OwnerInk,1.05);
        d.Pop();d.Pop();
    }
    private static void OwnerHead(DrawingContext d,Point head,double turn,double tilt,double fond){
        d.PushTransform(new TranslateTransform(head.X,head.Y));
        d.PushTransform(new RotateTransform(tilt));
        // Rounded cheeks, two narrow upright ears and a short level crown.
        Shape(d,"M -32,1 C -33,-7 -28,-13 -20,-17 C -19,-25 -18,-36 -15,-37 C -12,-39 -9,-28 -7,-19 Q -3,-19 1,-19 C 3,-31 5,-38 8,-37 C 12,-36 15,-24 16,-17 C 27,-14 33,-8 33,1 C 34,13 23,20 8,21 C -7,23 -22,20 -28,14 Q -33,8 -32,1 Z",OwnerPaper,OwnerInk,1.45);
        double facing=-6*turn;
        if(fond>.01){
            d.PushOpacity(fond*.60);
            Oval(d,-23+facing*.3,7.7,6.3,3.3,"#F4C6C4",null,0);
            Oval(d,23+facing*.4,7.5,6.4,3.4,"#F4C6C4",null,0);d.Pop();
        }
        for(int i=0;i<2;i++){
            double rx=(i==0?7.6-2.5*turn:8.1);
            double ex=(i==0?-13:10)+facing;
            d.PushTransform(new TranslateTransform(ex,i==0?-.6:0));
            Oval(d,0,0,rx,8,OwnerPaper,OwnerInk,1.25);
            // A relaxed diagonal lid gives way to a little arch inside the
            // outlined eye; both eyes share the same expression timing.
            double delight=Ease(fond);
            var lid=new StreamGeometry();
            using(var g=lid.Open()){
                double breadth=rx*(.93-.42*delight),slope=(i==0?-1:1)*(1-delight);
                g.BeginFigure(new Point(-breadth,2+slope),false,false);
                g.BezierTo(new Point(-breadth*.50,1-8*delight),new Point(breadth*.34,1-8*delight),new Point(breadth,1.5-slope),true,false);
            }
            d.DrawGeometry(null,P(OwnerInk,1.2),lid);d.Pop();
        }
        d.Pop();d.Pop();
    }
    private Point BeanVisitorCheek(){
        var m=Matrix.Identity;
        m.RotateAt(Tilt.Value,103,101);
        m.Translate(71,9+Nod.Value);m.Append(BodyMatrix);
        return m.Transform(new Point(158,65));
    }
    private void PaintNobeko(DrawingContext d){
        if(Pref.Breed==3 || visit.Value<.005)return;
        bool nuzzle=visitorAction==Pastime.NobekoNuzzle;
        double arrive=visit.Value,touch=contact.Value,meet=Ease((touch-.16)/.72);
        double breath=Pref.Reduced?0:Math.Sin(Elapsed*2.6);
        double step=1-arrive;
        Point basePoint=new Point(281+123*step,153+3*step);
        Point cheek=BeanVisitorCheek();
        Point head=new Point(basePoint.X-4,basePoint.Y-74);
        if(nuzzle)head+=(cheek+new Vector(26,-15+breath*1.2)-head)*meet;
        else head+=new Vector(-12*meet,3*meet);
        double hip=basePoint.X-(nuzzle?15:8)*meet;
        Point farShoulder=head+new Vector(-12,13),nearShoulder=head+new Vector(13,13);
        Point knee=new Point(hip-18,basePoint.Y-4);
        Point rump=new Point(hip+18,basePoint.Y-12);
        var tucked=new StreamGeometry();
        using(var g=tucked.Open()){
            g.BeginFigure(nearShoulder+new Vector(-2,-2),true,true);
            g.BezierTo(nearShoulder+new Vector(21,5),rump+new Vector(19,-10),rump+new Vector(5,0),true,true);
            g.QuadraticBezierTo(rump+new Vector(-1,3),rump+new Vector(-3,-2),true,true);
            g.QuadraticBezierTo(rump+new Vector(6,-16),nearShoulder-new Vector(3,0),true,true);
        }
        d.DrawGeometry(B(OwnerPaper),P(OwnerInk,1.2),tucked);
        // The pelvis stays over the folded legs while the back follows the
        // leaning shoulders. No separate neck piece is stretched to the face.
        var trunk=new StreamGeometry();
        using(var g=trunk.Open()){
            g.BeginFigure(farShoulder,true,true);
            g.BezierTo(farShoulder+new Vector(-6,12),new Point(hip-11,basePoint.Y-29),new Point(hip-11,basePoint.Y-20),true,true);
            g.BezierTo(knee+new Vector(-14,-6),knee+new Vector(-12,7),knee+new Vector(2,5),true,true);
            g.QuadraticBezierTo(new Point(hip+18,basePoint.Y+2),rump,true,true);
            g.BezierTo(rump+new Vector(4,-17),nearShoulder+new Vector(12,6),nearShoulder,true,true);
        }
        d.DrawGeometry(B(OwnerPaper),P(OwnerInk,1.4),trunk);
        d.PushTransform(new TranslateTransform(hip,basePoint.Y));
        Shape(d,"M 6,-21 C -3,-18 -13,-12 -16,-6 C -19,1 -10,3 -4,2 L 16,0 Q 23,-1 28,0 Q 31,0 30,-2 Q 27,-6 22,-7 Q 20,-8 17,-7",OwnerPaper,OwnerInk,1.25);
        d.Pop();
        Point rest=nearShoulder+new Vector(-16,31);
        // The near hand rests on the folded knee before lifting to the cheek or paw.
        Point tip=nuzzle?cheek+new Vector(3,15):PawContact(1)+new Vector(2,-1);
        double angle=nuzzle?-42:-15;
        double radians=angle*Math.PI/180;
        Point palmWrist=tip-new Vector(-6*Math.Cos(radians)+8*Math.Sin(radians),-6*Math.Sin(radians)-8*Math.Cos(radians));
        Point wrist=rest+(palmWrist-rest)*meet;
        Point elbow=nearShoulder+(wrist-nearShoulder)*.48+new Vector(12,18+5*meet);
        OwnerArm(d,nearShoulder,elbow,wrist,angle*meet-55*(1-meet));
        OwnerHead(d,head,nuzzle?.22+.56*meet:.28+.20*meet,nuzzle?-5-12*meet:-6-5*meet,arrive*(.18+.82*meet));
    }
}
}
