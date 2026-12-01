using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace AzukiDesk {
internal enum Pastime { None, Headphones, Sip, Push, LookUp, Wash, Stretch, Nap, Sulk, Peek, Firefly, Feather, Knead, Inspect, Listen, Sniff, Sneeze, Shy, SlowBlink,
    FloorSit, Yarn, Bell, Pencil, Car, Bubble, Leaf, Snow, Plane, Dandelion, Fish, Shuttle, Jack, Balloon, Pinwheel, Top, Button, Mirror, Flower, Biscuit, Book, Letter, Gift, Ponder, Eager, Teary, Startled, Celebrate, Flopped, HighFive,
    Scratchboard, BlanketLoaf, KeyDance, Eavesdrop, NobekoNuzzle, NobekoPalm, Cook, KickCup }
internal sealed partial class Scene {
    private readonly Random random=new Random();
    private readonly List<Pastime> upcoming=new List<Pastime>();
    internal Pastime ActionNow {get;private set;}
    internal double DrinkLevel {get;private set;}
    private bool cupReady,sipCancelled,kicked;
    private double sipStartLevel,sipProgress,refillStartLevel;
    private const double RefillDuration=.58;
    private double fallenAt=double.NegativeInfinity,nextMischief,nextNap;
    private static readonly Pastime[] BlackPlay={Pastime.Yarn,Pastime.Feather,Pastime.Knead,Pastime.Push};
    private double CupAge {get{return Now-fallenAt;}}
    private bool CupDown {get{return CupAge<16;}}
    private double Kick {get{return ActionNow==Pastime.KickCup?Accent(Elapsed,1.56,.31,.52):0;}}
    private double CupTip {get{return CupDown?Ease(CupAge/.52)*(1-Ease((CupAge-15)/1)):0;}}
    internal string Drink {get;private set;}
    private static readonly string[][] Drinks={
        new[]{"喜茶·多肉葡萄","一点点·珍珠奶茶","咖啡","牛奶","草莓奶昔","橙汁","柠檬汽水"},
        new[]{"喜茶·多肉葡萄","一点点·珍珠奶茶","可乐","柠檬汽水","草莓奶昔","牛奶","橙汁","冰咖啡"},
        new[]{"喜茶·多肉葡萄","一点点·珍珠奶茶","晚间果酒","葡萄汽水","可乐","牛奶","草莓奶昔"}
    };
    private double eventStart,eventEnd,nextEvent=7,fillTime=-100,grumpy=-100,lastPoke=-100;
    private double nextSip,nextHeadphones,nextFloor,manualUntil;
    private bool ManualActionPlaying(double time) {return ActionNow!=Pastime.None && time<manualUntil;}
    private readonly Spring sipTravel=new Spring();
    private int pokes,playfulFace,toyVariant;
    private Pastime previousEvent;
    private double authoredDuration;
    private double phraseStart,phraseEnd,phraseRate;
    private int extraPhrases,scheduledBreaks;
    private double Elapsed {get{return Math.Max(0,Now-eventStart);}}
    private double Phase {get{
        double elapsed=Elapsed,total=eventEnd-eventStart;
        if(authoredDuration<=0 || total<=authoredDuration)return elapsed;
        if(FullBeanMotion && ActionNow!=Pastime.None && phraseRate>0){
            double position=Math.Min(total,elapsed)*phraseRate;
            double length=phraseEnd-phraseStart;
            double repeated=extraPhrases*length;
            if(position<=phraseStart)return position;
            if(position<phraseEnd+repeated)return phraseStart+(position-phraseStart)%length;
            return Math.Min(authoredDuration,position-repeated);
        }
        const double intro=1.05,outro=.8;
        if(elapsed<=intro)return elapsed;
        if(elapsed>=total-outro)return authoredDuration-total+elapsed;
        return intro+(elapsed-intro)*(authoredDuration-intro-outro)/(total-intro-outro);
    }}
    private void TimeBeanRoutine(Pastime action,double total){
        // Complete an integral number of gestures, then play the original
        // release. Prop-based scenes repeat only where both poses match.
        phraseStart=0;phraseEnd=authoredDuration;phraseRate=0;
        switch(action){
            case Pastime.Nap:case Pastime.FloorSit:case Pastime.Headphones:
            case Pastime.BlanketLoaf:case Pastime.SlowBlink:return;
            case Pastime.NobekoPalm:case Pastime.NobekoNuzzle:
                phraseStart=2.15;phraseEnd=4.3;break;
            case Pastime.Cook:phraseStart=1.12;phraseEnd=4.6;break;
            case Pastime.Sip:phraseStart=2.3;phraseEnd=2.8;break;
            case Pastime.HighFive:case Pastime.Celebrate:case Pastime.Eager:
            case Pastime.Teary:case Pastime.Ponder:case Pastime.KeyDance:
            case Pastime.Scratchboard:case Pastime.Eavesdrop:
                phraseStart=1.15;phraseEnd=3.4;break;
        }
        double length=phraseEnd-phraseStart;
        extraPhrases=Math.Max(0,(int)Math.Round((total*1.45-authoredDuration)/length));
        phraseRate=(authoredDuration+extraPhrases*length)/total;
    }
    private double Envelope(double enter,double hold,double exit) {
        return Ease(Phase/enter)*(1-Ease((Phase-hold)/exit));
    }
    internal static int Period(int hour){return hour<6 || hour>=19?2:hour<12?0:1;}
    private void Pour(int hour){
        var options=Drinks[Period(hour)];
        Drink=options[random.Next(options.Length)];
    }
    private void ResetDay(double time) {
        if(!cupReady){DrinkLevel=1;Pour(DateTime.Now.Hour);cupReady=true;}
        ActionNow=Pastime.None;scheduledBreaks=0;manualUntil=0;nextEvent=time+4+random.NextDouble()*4;
        fallenAt=double.NegativeInfinity;nextNap=time+46+random.NextDouble()*16;nextMischief=time+48+random.NextDouble()*23;
        nextSip=time+14+random.NextDouble()*10;
        nextHeadphones=time+28+random.NextDouble()*18;
        nextFloor=time+20+random.NextDouble()*20;
        grumpy=lastPoke=-100;pokes=0;sipTravel.Reset(0);headsetPhase=0;
    }
    internal void BeginManualPastime(Pastime action,double time) {
        Now=time;
        if(!cupReady)ResetDay(time);
        // Explicit requests own the pose until completion. Raw input from closing
        // the menu, moving away or typing must not immediately cancel them.
        Swap=-10;held.Clear();foreach(var limb in Limbs)limb.Clear();
        Hit=null;Bubble="";LastKey=LastMouse=LastClick=-10;Grip.Reset(0);
        affection=grumpy=touchedAt=petSample=-100;pokes=0;
        previousStroke=null;strokeDistance=batchX=batchY=0;
        BeginPastime(action,time);
        manualUntil=eventEnd;
    }
    internal void BeginPastime(Pastime action,double time) {
        manualUntil=0;
        if(action==Pastime.KickCup && CupDown)fallenAt=double.NegativeInfinity;
        if(action==Pastime.Sip && CupDown)fallenAt=double.NegativeInfinity;
        if(action==Pastime.Sip && DrinkLevel<.01)action=Pastime.Teary;
        kicked=false;
        if(action==Pastime.Nap)nextNap=time+66+random.NextDouble()*28;
        if(action==Pastime.KickCup)nextMischief=time+90+random.NextDouble()*42;
        toyVariant=random.Next(3);
        interestSide=random.Next(2)==0?-1:1;previousEvent=ActionNow=action;eventStart=time;
        if(action==Pastime.Sip){
            sipStartLevel=DrinkLevel;sipProgress=0;sipCancelled=false;
            nextSip=time+30+random.NextDouble()*16;
        }
        if(action==Pastime.Headphones)nextHeadphones=time+65+random.NextDouble()*44;
        if(action==Pastime.FloorSit)nextFloor=time+48+random.NextDouble()*40;
        double duration=action==Pastime.Headphones?11:action==Pastime.Nap?7:
            IsVisit(action)?6.4:action==Pastime.Cook?6.2:action==Pastime.BlanketLoaf?6:action==Pastime.FloorSit?7+random.NextDouble()*3:
            (int)action>=(int)Pastime.Ponder?4.4:CurrentToy!=null?4.7:action==Pastime.Peek?5.8:Flying?5:action==Pastime.Sip?4.5:action==Pastime.Push?3.3:3.0;
        authoredDuration=duration;
        eventEnd=time+Math.Min(18,Math.Max(8,duration*2.15));nextEvent=eventEnd+2.3+random.NextDouble()*4.4;
        TimeBeanRoutine(action,eventEnd-time);
    }
    private void UpdateDay(double time) {
        if(!cupReady)ResetDay(time);
        if(ActionNow==Pastime.Sip && !sipCancelled){
            // The sip pose can loop; the liquid must only move down.
            sipProgress=Math.Max(sipProgress,Ease((Phase-1.64)/1.10));
            DrinkLevel=sipStartLevel-Math.Min(sipStartLevel,.34)*sipProgress;
        }
        if(ActionNow==Pastime.KickCup && !kicked && Elapsed>=1.87){
            fallenAt=eventStart+1.87;kicked=true;DrinkLevel=0;
        }
        if(time>=eventEnd)ActionNow=Pastime.None;
        if(!Pref.DailyLife || Pref.Paused || IsSwitching(time) || ActionNow!=Pastime.None)return;
        if(time-activity<2.2 || held.Count!=0){
            if(!Clack && time>=nextHeadphones)BeginPastime(Pastime.Headphones,time);
            return;
        }
        if(!CupDown && DrinkLevel>.01 && time>=nextSip){
            BeginPastime(Pastime.Sip,time);
            return;
        }
        if(time<nextEvent)return;
        if(Clack && time-activity>=18 && time-activity<44)return;
        if(!Clack && scheduledBreaks>=2){
            scheduledBreaks=0;PickEvent(time,false);return;
        }
        if(time>=nextNap && time-activity>24){scheduledBreaks++;BeginPastime(Pastime.Nap,time);return;}
        if(time>=nextMischief && !CupDown){scheduledBreaks++;BeginPastime(Pastime.KickCup,time);return;}
        if(Clack){
            int pick=random.Next(BlackPlay.Length);
            if(BlackPlay[pick]==previousEvent)pick=(pick+1)%BlackPlay.Length;
            BeginPastime(BlackPlay[pick],time);
            nextEvent=eventEnd+10+random.NextDouble()*8;
            return;
        }
        double oldest=Math.Min(nextHeadphones,nextFloor);
        if(time>=oldest){
            scheduledBreaks++;BeginPastime(oldest==nextFloor?Pastime.FloorSit:Pastime.Headphones,time);
        }else{scheduledBreaks=0;PickEvent(time,false);}
    }
    internal void PickEvent(double time,bool manual){
        Now=time;
        if(!manual && IsSwitching(time))return;
        if(manual){affection=grumpy=touchedAt=-100;pokes=0;}
        Predicate<Pastime> skip=a=>!CanPlay(a) || a==Pastime.Sip && DrinkLevel<.01 || (manual?
            a==previousEvent || a==ActionNow:a==Pastime.Sip || a==Pastime.Headphones || a==Pastime.FloorSit || a==Pastime.KickCup || a==Pastime.Nap);
        upcoming.RemoveAll(skip);
        if(upcoming.Count==0){
            foreach(Pastime a in Enum.GetValues(typeof(Pastime)))if(a!=Pastime.None && !skip(a))upcoming.Add(a);
            for(int i=upcoming.Count-1;i>0;i--){int j=random.Next(i+1);var a=upcoming[j];upcoming[j]=upcoming[i];upcoming[i]=a;}
        }
        int n=upcoming.Count-1;
        // Bias the remaining deck after a recent interaction. Drawing from the
        // same deck still gives every event a turn during sustained idle time.
        if(random.Next(3)==0){
            Pastime wanted=time-touchedAt<12?Pastime.Knead:time-LastKey<12?Pastime.Stretch:
                time-LastMouse<12?Pastime.Bubble:Pastime.None;
            int index=upcoming.IndexOf(wanted);if(index>=0)n=index;
        }
        if(upcoming.Count>1 && upcoming[n]==previousEvent){int other=upcoming.FindIndex(a=>a!=previousEvent);if(other>=0)n=other;}
        var next=upcoming[n];upcoming.RemoveAt(n);
        if(manual)BeginManualPastime(next,time);else BeginPastime(next,time);
    }
    private void InterruptDay(double time){
        if(ManualActionPlaying(time))return;
        if(ActionNow==Pastime.Nap)woke=time;
        if(ActionNow!=Pastime.Headphones){ActionNow=Pastime.None;nextEvent=Math.Max(time+3,Math.Min(nextEvent,time+7));}
    }
    private const double CupRadiusX=32,CupRadiusY=38;
    internal bool OverCup(Point local,double time) {
        if(ActualWidth<=0 || ActualHeight<=0 || IsSwitching(time) || CookLift>.4)return false;
        var xy=new Point(local.X*W/ActualWidth,local.Y*H/ActualHeight);
        var pos=CupCenter;
        if(Math.Abs(xy.X-pos.X)<=12 && Math.Abs(xy.Y-pos.Y)<=13)return true;
        double side;
        return Inside(xy,pos.X,pos.Y,CupRadiusX,CupRadiusY) && SpotAt(xy,out side)==TouchSpot.None;
    }
    internal bool ClickCup(Point local,double time) {
        if(!OverCup(local,time))return false;
        Refill(time);return true;
    }
    internal void Refill(double time){
        Now=time;
        if(!cupReady)ResetDay(time);
        refillStartLevel=DisplayedDrinkLevel;fillTime=time;
        activity=time;fallenAt=double.NegativeInfinity;DrinkLevel=1;
        nextSip=time+14+random.NextDouble()*10;
        if(ActionNow==Pastime.Sip)sipCancelled=true;
        if(ActionNow==Pastime.KickCup)kicked=true;
    }
    internal void NextDrink(double time){
        int index=Array.IndexOf(DrinkNames,Drink);
        SelectDrink(DrinkNames[(index+1)%DrinkNames.Length],time);
    }
    internal double DisplayedDrinkLevel {get{
        if(Now-fillTime<RefillDuration)
            return refillStartLevel+(DrinkLevel-refillStartLevel)*Ease((Now-fillTime)/RefillDuration);
        return DrinkLevel;
    }}
    private double SipLift {get{return ActionNow==Pastime.Sip?Ease((Phase-.55)/.85)*(1-Ease((Phase-2.85)/1.0)):0;}}
    private Point CupCenter {
        get {double a=sipTravel.Value;
            // Travel with the animated muzzle during a sip.
            Point mouth=BodyMatrix.Transform(new Point(174,Pref.Breed==3?68:109));
            double baseY=144+12*floorPose.Value;
            if(CupDown){
                double slide=Ease(CupAge/.48),drop=Clamp((CupAge-.19)/.55,0,1);
                double rebound=Accent(CupAge,.74,.13,.19);
                double stay=1-Ease((CupAge-15)/1);
                return new Point(237+stay*(23*slide+14*drop),baseY+stay*((208-baseY)*drop*drop-9*rebound));
            }
            // Match the lip or straw tip after the enlarged vessel is tilted.
            double tipX=0,tipY=-11;
            switch(Drink){
                case "咖啡":tipY=-7;break;
                case "牛奶":tipX=7;tipY=-10;break;
                case "晚间果酒":tipY=-14;break;
                case "柠檬汽水":case "葡萄汽水":tipY=-18;break;
                case "冰咖啡":tipX=3;tipY=-23;break;
                case "草莓奶昔":tipX=5;tipY=-25;break;
                case "橙汁":tipX=-4;tipY=-22;break;
                case "喜茶·多肉葡萄":case "一点点·珍珠奶茶":tipX=4;tipY=-24;break;
            }
            double tx=tipX*VesselScale,ty=tipY*VesselScale-3.5,angle=-24*Math.PI/180;
            double dx=tx*Math.Cos(angle)-ty*Math.Sin(angle),dy=tx*Math.Sin(angle)+ty*Math.Cos(angle);
            return new Point(237+(mouth.X-dx-237)*a,baseY+(mouth.Y-dy-baseY)*a-5*Math.Sin(a*Math.PI));}
    }
    private double PushAmount {get{return ActionNow==Pastime.Push?Ease((Phase-1.0)/.75):0;}}
    private void ActivityPaw(int i,ref double x,ref double y) {
        if(ActionNow==Pastime.KickCup){
            double reach=i==1?Accent(Elapsed,.28,.46,.54):Accent(Elapsed,1.34,.36,.8);
            double targetX=i==1?CupCenter.X-8:148;
            x+=(targetX-x)*reach;y+=((i==1?CupCenter.Y+2:160)-y)*reach;
        }else if(i==1 && ActionNow==Pastime.Sip){
            var cup=CupCenter;double hold=Envelope(.48,3.86,.48);
            x+=(cup.X+8-x)*hold;y+=(cup.Y+4-y)*hold;
        } else if(i==1 && ActionNow==Pastime.Push){
            double hit=Envelope(.62,1.35,.55);x+=(221+PushAmount*23-x)*hit;y+=(150-y)*hit;
        } else if(i==1 && Mood=="开心" && playfulFace==1){
            Point cheek=BodyMatrix.Transform(new Point(Pref.Breed==3?195:203,Pref.Breed==3?64:99));double u=1-Ease((Now-affection-1.7)/1.3);
            x+=(cheek.X+3-x)*u;y+=(cheek.Y+6-y)*u;
        }
    }
    private void PaintCup(DrawingContext d) {
        Point q=CupCenter;
        // A layered window passes fully transparent pixels to the app below.
        d.DrawEllipse(B("#01000000"),null,q,CupRadiusX,CupRadiusY);
        d.PushTransform(new TranslateTransform(q.X,q.Y));
        d.PushTransform(new RotateTransform(-24*sipTravel.Value+82*CupTip));
        double level=DisplayedDrinkLevel;
        PaintVessel(d,Drink,level);
        d.Pop();
        if(Drink=="咖啡" || Drink=="牛奶" || Drink=="可乐"){
            double feedback=Math.Max(
                ActionNow==Pastime.Sip?Ease((Phase-.8)/.3):0,
                1-Ease((Now-fillTime-RefillDuration)/.35));
            if(feedback>0)PaintVolume(d,level,feedback);
        }
        d.Pop();
    }
    internal static void PaintVessel(DrawingContext d,string drink,double level){PaintDetailedDrink(d,drink,level);}
    private void PaintToy(DrawingContext d) {
        if(ActionNow!=Pastime.Push)return;
        double a=PushAmount;d.PushOpacity(Envelope(.3,2.7,.6));
        d.PushTransform(new TranslateTransform(220+36*a,149-Math.Sin(a*Math.PI)*2));
        d.PushTransform(new RotateTransform(270*a));
        Oval(d,0,0,5.2,5.2,"#E9B582","#8D6954",1.1);
        Shape(d,"M -4,-2 Q 2,-1 3,4 M -2,-4 Q 4,-2 5,0",null,"#A97D60",.9);
        d.Pop();d.Pop();d.Pop();
    }
    private double headsetPhase;
    internal bool ReturningHeadset {get{return headsetPhase>0;}}
    internal void StowForHandover(double time){
        if(ActionNow==Pastime.Headphones)ActionNow=Pastime.None;
        nextEvent=Math.Max(nextEvent,time+2.4);
    }
    internal bool ListeningToMusic {get{return ActionNow==Pastime.Headphones && headsetPhase>=.99;}}
    private void UpdateHeadset(double dt){
        bool puttingOn=ActionNow==Pastime.Headphones && Now<eventEnd-2.35;
        headsetPhase=Clamp(headsetPhase+(puttingOn?dt:-dt)/2.25,0,1);
    }
    private double HeadsetGrip {get{return Ease(headsetPhase/.19)*(1-Ease((headsetPhase-.80)/.20));}}
    private double BeanEarAngle(int side){
        double twitch=side*touchSide>0?EarTwitch:0;
        double angle=(side<0?leftEar:rightEar).Value+side*(twitch+(Mood=="生气"?22:0));
        return angle*(1-.82*Ease((headsetPhase-.58)/.18));
    }
    internal Point EarPad(int side){
        bool black=Pref.Breed==3;
        Point p=black?new Point(171+side*20,25):new Point(side<0?147:196,50);
        Matrix head=Matrix.Identity;
        if(!black)head.RotateAt(BeanEarAngle(side),side<0?152:188,side<0?63:62);
        if(black)head.Translate(0,Nod.Value);
        head.RotateAt(Tilt.Value,black?171:174,black?104:110);
        if(!black)head.Translate(0,Nod.Value);
        return BodyMatrix.Transform(head.Transform(p));
    }
    internal Point StoredHeadphoneCup(int side){return KeyboardMatrix.Transform(new Point(141+side*13,176-side));}
    internal Point HeadphoneCup(int side){
        double travel=Ease((headsetPhase-.20)/.58);
        var dock=StoredHeadphoneCup(side);
        Point ear=EarPad(side);
        double arc=Math.Sin(Math.PI*travel);
        return dock+(ear-dock)*travel+new Vector(arc*(side*4-3),-arc*11);
    }
    private void Headset(DrawingContext d){
        if(headsetPhase<=0)return;
        double edge=KeyboardMatrix.Transform(new Point(141,155)).Y;
        d.PushClip(new RectangleGeometry(new Rect(0,0,W,edge)));
        Point left=HeadphoneCup(-1),right=HeadphoneCup(1);
        Vector span=right-left;double w=span.Length*.5;
        Point center=left+span*.5;
        double archHeight=w*(.95+(Pref.Breed==3?.22:.77)*Ease((headsetPhase-.2)/.58));
        d.PushTransform(new TranslateTransform(center.X,center.Y));
        d.PushTransform(new RotateTransform(Math.Atan2(span.Y,span.X)*180/Math.PI));
        var arch=new StreamGeometry();using(var g=arch.Open()){
            g.BeginFigure(new Point(-w,0),false,false);g.BezierTo(new Point(-w-2,-archHeight),new Point(w+2,-archHeight),new Point(w,0),true,false);}
        d.DrawGeometry(null,P("#483F4B",4),arch);d.DrawGeometry(null,P("#BDABBC",1.6),arch);
        foreach(int sign in new[]{-1,1}){
            d.PushTransform(new RotateTransform(-sign*12,sign*w,0));
            d.DrawRoundedRectangle(B("#746678"),P("#443A49",1.2),new Rect(sign*w-4.8,-6.8,9.6,13.6),3.8,3.8);
            d.DrawLine(P("#D8C2C9",1.6),new Point(sign*w,-3),new Point(sign*w,2));
            d.Pop();
        }
        if(ListeningToMusic)Text(d,"♪",w+12,-10-Math.Sin(Phase*3)*3,12,"#A6849C");
        d.Pop();d.Pop();d.Pop();
    }
}
}
