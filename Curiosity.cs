using System;
using System.Windows;
using System.Windows.Media;

namespace AzukiDesk {
internal enum SurfaceTarget { Desk, Cat, Cup }
internal enum TouchSpot { None, Brow, Ear, Cheek, Chin, Chest, Paw, Tail }
internal sealed partial class Scene {
    internal readonly Spring VerticalLook=new Spring(),Pupil=new Spring(1),Duck=new Spring();
    private TouchSpot touched,hovered;
    private int softStrokeCount;
    private double lastSoftStroke=-100,rubStart=-100;
    // Ramp in on the second stroke, hold briefly, then let the cheek settle.
    private double CheekRub {
        get {
            if(softStrokeCount<2 || Pref.Paused || Now-grumpy<2.4 || IsSwitching(Now)
                || ActionNow!=Pastime.None && ActionNow!=Pastime.Headphones
                || LastKey>lastSoftStroke || LastClick>lastSoftStroke)return 0;
            return Ease((Now-rubStart)/.32)*(1-Ease((Now-lastSoftStroke-.25)/.82));
        }
    }
    private double RubBreath {get{return AnimateDetails?CheekRub*(.5-.5*Math.Cos((Now-rubStart)*4.5)):0;}}
    private double touchedAt=-100, touchSide=1, interestSide=1, nextGlance, glanceX, glanceY;
    private int reaction;
    private readonly Spring leftEar=new Spring(),rightEar=new Spring();
    private double nextEarFlick,flickStart=-100,flickSide,flickStrength;
    private void UpdateEars(double dt){
        if(Pref.Reduced || Pref.Paused){leftEar.Reset(0);rightEar.Reset(0);return;}
        if(Now>=nextEarFlick){
            flickStart=Now;flickSide=random.Next(2)==0?-1:1;flickStrength=10+8*random.NextDouble();
            nextEarFlick=Now+2.8+4.4*random.NextDouble();
        }
        for(int side=-1;side<=1;side+=2){
            double t=Now-flickStart-(side==flickSide?0:.12);
            double flick=Accent(t,0,.07,.18)-.29*Accent(t,.19,.08,.18);
            double listen=ActionNow==Pastime.Listen && interestSide==side?11:0;
            double key=Now-LastKey;
            double perk=(Clack?6.2:4.8)*Accent(key,side==flickSide?.014:.04,.066,.21);
            double aim=Gaze.Value*.83+side*(flick*flickStrength*(side==flickSide?1:.28)+listen-perk);
            (side<0?leftEar:rightEar).Follow(aim,23,dt);
        }
    }
    private double TouchAmount(TouchSpot spot){
        return touched==spot?1-Ease((Now-touchedAt-0.55)/1.25):0;
    }
    private double EarTwitch {get{return TouchAmount(TouchSpot.Ear)*(14+7*Math.Cos((Now-touchedAt)*15));}}
    private void ResetCuriosity(){
        lastSoftStroke=rubStart=-100;softStrokeCount=0;
        touched=hovered=TouchSpot.None;touchedAt=-100;nextGlance=0;
        seated.Reset(0);floorPose.Reset(0);VerticalLook.Reset(0);Pupil.Reset(1);Duck.Reset(0);
        leftEar.Reset(0);rightEar.Reset(0);flickStart=-100;nextEarFlick=double.NegativeInfinity;
    }
    private Point ScenePoint(Point local){return new Point(local.X*W/ActualWidth,local.Y*H/ActualHeight);}
    private static bool Inside(Point p,double x,double y,double w,double h){
        double dx=(p.X-x)/w,dy=(p.Y-y)/h;return dx*dx+dy*dy<=1;
    }
    private static bool SoftSpot(TouchSpot spot){
        return spot==TouchSpot.Brow || spot==TouchSpot.Cheek || spot==TouchSpot.Chin;
    }
    internal TouchSpot SpotAt(Point p,out double side){return HitSpot(p,out side,false);}
    private TouchSpot HitSpot(Point p,out double side,bool behindFrontPaws){
        var m=BodyMatrix;m.Invert();Point h=m.Transform(p);
        side=h.X<171?-1:1;
        if(Duck.Value>12 || IsSwitching(Now))return TouchSpot.None;
        for(int i=0;i<2;i++){
            Point pad=PawContact(i);
            if(!behindFrontPaws && Inside(p,pad.X,pad.Y,11,10)){
                side=i==0?-1:1;return TouchSpot.Paw;
            }
        }
        bool black=Pref.Breed==3;
        if(floorPose.Value>.3){
            Point foot=FloorFoot(side<0?-1:1);
            if(Inside(p,foot.X,foot.Y-5,14,14))return TouchSpot.Paw;
        }
        double tailDir=black?1:-1;
        var root=BodyMatrix.Transform(new Point(171+tailDir*33,145));
        double u=(p.X-root.X)/(tailDir*(black?54:44));
        if(u>0 && u<1.18 && Math.Abs(p.Y-(root.Y+(115+FloorOffset-root.Y)*u*u))<12){side=tailDir;return TouchSpot.Tail;}
        Point chestCenter=OriginalClack?ClackTrunkPoint(231,271):new Point(171,black?128:139);
        bool chest=Inside(h,chestCenter.X,chestCenter.Y,black?29:39,21);
        // Use the same head transform as the renderer when testing Clack's face.
        var head=OriginalClack?ClackHeadMatrix:Matrix.Identity;
        if(!OriginalClack){
            head.Translate(0,Nod.Value);
            head.RotateAt(Tilt.Value,black?171:174,black?104:110);
        }
        head.Invert();h=head.Transform(h);
        side=h.X<171?-1:1;
        if(Inside(h,171+side*(black?17:19),black?25:40,black?9:13,23))return TouchSpot.Ear;
        if(!Inside(h,171,black?51:92,black?34:64,black?34:33))return chest?TouchSpot.Chest:TouchSpot.None;
        if(h.Y>(black?65:109) && Math.Abs(h.X-171)<35)return TouchSpot.Chin;
        if(Math.Abs(h.X-171)>(black?16:28) && h.Y>(black?48:86))return TouchSpot.Cheek;
        return TouchSpot.Brow;
    }
    private void Respond(TouchSpot spot,double side,double time){
        bool fresh=touched!=spot || time-touchedAt>.7;
        if(fresh){reaction=random.Next(3);playfulFace=random.Next(3);}
        Now=time;Wake(time);touchedAt=time;touched=spot;touchSide=side;
        if(spot==TouchSpot.Brow || spot==TouchSpot.Chin || spot==TouchSpot.Cheek){
            affection=time;grumpy=-100;effort=Math.Max(0,effort-4);
        }else affection=-100;
    }
    internal SurfaceTarget SurfaceAt(Point local,double time,out TouchSpot spot,out double side){
        spot=TouchSpot.None;side=1;Now=time;
        if(ActualWidth<=0 || ActualHeight<=0 || IsSwitching(time))return SurfaceTarget.Desk;
        if(OverCup(local,time))return SurfaceTarget.Cup;
        Point pos=ScenePoint(local);
        spot=SpotAt(pos,out side);
        if(spot!=TouchSpot.None)return SurfaceTarget.Cat;
        if(Duck.Value>.05 && pos.Y>156)return SurfaceTarget.Desk;
        pos.Y-=Duck.Value;var inverse=BodyMatrix;inverse.Invert();Point h=inverse.Transform(pos);
        bool black=Pref.Breed==3;
        bool silhouette=Inside(h,171,black?113:140,black?30:38,black?43:26)
            || Inside(h,171,black?51:92,black?32:63,black?32:35)
            || Inside(h,171+(h.X<171?-1:1)*19,black?25:40,11,23);
        return silhouette?SurfaceTarget.Cat:SurfaceTarget.Desk;
    }
    internal bool Tap(Point local,double time){
        if(Pref.Paused || ActualWidth<=0 || ActualHeight<=0)return false;
        Now=time;double side;var spot=SpotAt(ScenePoint(local),out side);
        return Touch(spot,side,time);
    }
    internal bool Touch(TouchSpot spot,double side,double time){
        if(Pref.Paused || spot==TouchSpot.None)return false;
        Respond(spot,side,time);
        if(spot==TouchSpot.Brow){pokes=time-lastPoke<1?pokes+1:1;lastPoke=time;if(pokes>=3){grumpy=time;affection=-100;}}
        return true;
    }
    private Point FlyingTarget {
        get {double t=Phase;return ActionNow==Pastime.Feather?
            new Point(171+interestSide*(42-18*t+9*Math.Sin(4*t)),47+17*t):
            new Point(171+interestSide*63*Math.Sin(t*1.65),83+31*Math.Cos(t*2.3));}
    }
    private bool Flying {get{return ActionNow==Pastime.Firefly || ActionNow==Pastime.Feather;}}
    private void Look(double dt,ref double tilt,ref double nod,ref double lid){
        if(Now>=nextGlance){
            nextGlance=Now+1+random.NextDouble()*2;glanceX=(random.NextDouble()-.5)*6;glanceY=(random.NextDouble()-.5)*4;
        }
        double x=Pref.Reduced?0:glanceX,y=Pref.Reduced?0:glanceY, pupil=1;
        if(Flying){
            Point f=FlyingTarget;x=(f.X-171)/8;y=(f.Y-92)/7;tilt+=x*.9;pupil=1.12;
        }else if(ActionNow==Pastime.Listen){x=7*interestSide;y=-3;tilt+=11*interestSide;}
        else if(ActionNow==Pastime.LookUp || ActionNow==Pastime.Peek){x=interestSide*6*Math.Tanh(2*Math.Sin(Phase*2));y=-6;}
        else if(ActionNow==Pastime.Inspect || ActionNow==Pastime.Knead){x=5*(ActionNow==Pastime.Knead?Math.Sin(Phase*6):interestSide);y=6;}
        else if(ActionNow==Pastime.Sniff){x=7;y=4;nod+=4*Math.Abs(Math.Sin(8*Phase));}
        else if(ActionNow==Pastime.Sneeze){double sneeze=Math.Exp(-Math.Pow((Phase-1.5)*6,2));nod+=10*sneeze;lid=Math.Max(lid,sneeze);y=-4;}
        else if(ActionNow==Pastime.SlowBlink){lid=Math.Max(lid,.96*Math.Pow(Math.Sin(Phase*2.7),4));}
        else if(ActionNow==Pastime.Shy){lid=.64;y=4;x=-3*interestSide;}
        else if(ActionNow==Pastime.Sip || ActionNow==Pastime.Push){x=6;y=5;}
        Toy toy=CurrentToy;
        if(toy!=null){
            Point f=ToyPosition(toy);double focus=Envelope(.36,3.9,.65);
            x+=(Clamp((f.X-171)/9,-6,6)-x)*focus;y+=(Clamp((f.Y-83)/10,-5,5)-y)*focus;
            tilt+=x*.65;
            if(ActionNow==Pastime.Flower || ActionNow==Pastime.Biscuit)nod+=focus*(1+Math.Sin(Phase*7))*2;
            if(ActionNow==Pastime.Book)x+=2.8*Math.Sin(Phase*3);
            if(ActionNow==Pastime.Snow && Phase>2.7)lid=Math.Max(lid,.72*Math.Exp(-Math.Pow((Phase-3.05)*4,2)));
            if(ActionNow==Pastime.Mirror)lid=Math.Max(lid,.36*Math.Pow(Math.Sin(Phase*2.2),6));
        }
        if(Grip.Value>.2 || AnimateDetails && Now-LastMouse<.18){
            // Look toward the real cursor before the paw reaches the drawn mouse.
            x=-6.7+mouseDX.Value*.24;y=4.4+mouseDY.Value*.31;
            if(screenCursorAim.HasValue){
                x=8*screenCursorAim.Value.X;
                y=7*screenCursorAim.Value.Y;
            }
            if(AnimateDetails){
                double tiltAim=screenCursorAim.HasValue?screenCursorAim.Value.X:-1;
                tilt+=(Clack?5.5:3.6)*Grip.Value*tiltAim;
                nod+=(Clack?1.2:.8)*Accent(Now-LastClick,0,.055,.16);
            }
        }
        if(Now-LastKey<.8 || held.Count>0){
            Limb watch=null;
            foreach(var l in Limbs)if((l.Busy(Now) || Now-l.Start<.8) && (watch==null || l.Start>watch.Start))watch=l;
            double aim=171;
            if(watch!=null && !Pref.Privacy){
                double key=watch.Cap==null?watch.X.Value:KeyCenter(watch.Cap).X;
                aim=Now-watch.Start<.11?key:watch.X.Value;
            }
            x=(aim-171)/(Clack?7.6:8.8);y=6.5;
            nod+=2+(AnimateDetails?(Clack?3:1.9)*Accent(Now-LastKey,.05,.06,.18):0);
            pupil=.84;
        }
        double cheek=TouchAmount(TouchSpot.Cheek), chin=TouchAmount(TouchSpot.Chin),ear=TouchAmount(TouchSpot.Ear);
        double paw=TouchAmount(TouchSpot.Paw),tail=TouchAmount(TouchSpot.Tail),chest=TouchAmount(TouchSpot.Chest);
        double touch=Math.Max(ear,Math.Max(paw,tail));
        x=x*(1-touch)+touchSide*7*touch;y+=5*paw-5*ear;
        tilt+=touchSide*((5+reaction)*cheek-5*ear+5*tail);
        nod-=chin*(7+reaction);nod+=3*chest*Math.Sin((Now-touchedAt)*6);
        double petBlink=AnimateDetails && (touched==TouchSpot.Cheek || touched==TouchSpot.Brow || touched==TouchSpot.Chin)?
            Accent(Now-touchedAt,.03,.11,.36):0;
        lid=Math.Max(lid,Math.Max(.65*chin,(Clack?.58:.43)*cheek));
        lid=Math.Max(lid,Math.Max(.85*petBlink,.87*CheekRub));
        if(AnimateDetails){
            tilt+=touchSide*(5*CheekRub+2*RubBreath);
            nod+=(touched==TouchSpot.Chin?-4:2)*CheekRub-2*RubBreath;
        }
        pupil-=.2*(ear+tail);
        if(Pref.Breed==3 && !Pref.Reduced && !Pref.Paused){
            tilt+=x*.40;nod+=y*.16;
            if((Now-LastKey)>.85 && ActionNow==Pastime.None && Grip.Value<.1)pupil+=.075*Math.Cos(Now*.83);
        }
        StickerLook(ref tilt,ref nod,ref lid,ref pupil);
        StoryLook(ref x,ref y,ref tilt,ref nod,ref lid);
        if(HeadsetGrip>.01){
            Point pad=HeadphoneCup(-1);
            Point eyes=BodyMatrix.Transform(new Point(171,Pref.Breed==3?51:88));
            x+=(Clamp((pad.X-eyes.X)/6,-6,6)-x)*HeadsetGrip;
            y+=(Clamp((pad.Y-eyes.Y)/6,-5,5)-y)*HeadsetGrip;
        }
        if(Pref.Paused){x=y=0;pupil=1;}
        bool tracking=Now-Math.Max(LastKey,LastMouse)<.64 || Flying || touchedAt>Now-.4;
        Gaze.Follow(Clamp(x,-8,8),tracking?32:17,dt);
        VerticalLook.Follow(Clamp(y,-7,7),tracking?29:16,dt);
        Pupil.Follow(pupil,14,dt);
    }
    private void PlayPaw(int i,ref double x,ref double y){
        double side=i==0?-1:1;
        ToyPaw(i,ref x,ref y);StickerPaws(i,ref x,ref y);
        y-=TouchAmount(TouchSpot.Chest)*(4+4*Math.Sin((Now-touchedAt)*8+i*Math.PI));
        if(touchSide==side)y-=TouchAmount(TouchSpot.Paw)*(14+reaction*2);
        if(ActionNow==Pastime.Knead && !Pref.Reduced){
            double cycle=(Elapsed/.78+i*.5)%1;
            double lift=Ease(cycle/.34)*(1-Ease((cycle-.40)/.23));
            double bend=Ease(Elapsed/.42)*(1-Ease((Now-eventEnd+.55)/.55));
            y-=(FullBeanMotion?29:23)*lift*bend;
            x+=side*(FullBeanMotion?6:3)*bend*Math.Sin(2*Math.PI*cycle);
        }
        if(ActionNow==Pastime.Shy || (ActionNow==Pastime.Inspect && side==interestSide)){
            double a=Envelope(.5,2.35,.65);x+=(171+side*19-x)*a;y+=((Pref.Breed==3?75:110)-y)*a;
        }
        if(Flying && side==interestSide && Phase>2){
            double a=Ease((Phase-2)/.35)*(1-Ease((Phase-2.65)/.55));Point f=FlyingTarget;
            x+=Clamp(f.X-x,-24,24)*a;y-=26*a;
        }
    }
    private void PaintPeekPaws(DrawingContext d){
        if(ActionNow!=Pastime.Peek || Pref.Reduced)return;
        for(int i=0;i<2;i++){
            double a=Ease((Phase-1.85-i*.32)/.26)*(1-Ease((Phase-3.92-i*.12)/.6));
            if(a<=.01)continue;
            double x=171+interestSide*(i==0?-23:23);
            d.PushClip(new RectangleGeometry(new Rect(x-14,140,28,21)));
            d.PushTransform(new TranslateTransform(x,167-12*a));
            Oval(d,0,0,9,6,PawColor(Pref.Breed),Pref.Breed==3?BlackRim:Ink,1.2);
            Shape(d,"M -3,5 Q -4,3 -3,2 M 3,5 Q 2,3 3,2",null,Ink,.8);
            d.Pop();d.Pop();
        }
    }
    private void PaintFlying(DrawingContext d){
        if(!Flying)return;
        Point f=FlyingTarget;d.PushOpacity(Envelope(.35,4.4,.6));d.PushTransform(new TranslateTransform(f.X,f.Y));
        if(ActionNow==Pastime.Firefly){
            d.PushOpacity(.25+.12*Math.Sin(7*Phase));Oval(d,0,0,7,7,"#C1DD81",null,0);d.Pop();
            Oval(d,0,0,2.6,2.6,"#E8F799","#9AAB60",.7);
        }else{
            d.PushTransform(new RotateTransform(25*Math.Sin(Phase*4)));
            Shape(d,"M -1,7 Q -9,1 -5,-7 Q 4,-6 3,1 Q 2,5 -1,7 Z","#B9CBD9","#78899C",1);
            Shape(d,"M -1,9 Q 0,2 -4,-5",null,"#78899C",1);d.Pop();
        }
        d.Pop();d.Pop();
    }
}
}
