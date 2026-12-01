using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace AzukiDesk {
// Exact solution of a critically damped spring for a constant target over dt.
internal sealed class Spring {
    internal double Value, Velocity;
    internal Spring(double initial=0){Value=initial;}
    internal void Reset(double value){Value=value;Velocity=0;}
    internal double Follow(double target,double rate,double dt) {
        double offset=Value-target, b=Velocity+rate*offset, decay=Math.Exp(-rate*dt);
        Value=target+(offset+b*dt)*decay; Velocity=(Velocity-rate*b*dt)*decay;
        return Value;
    }
    internal void FollowClack(double target,bool striking,double dt,bool snap){
        if(snap){Reset(target);return;}
        int steps=Math.Max(1,(int)Math.Ceiling(dt*120));
        double step=dt/steps, stiffness=striking?3600:330, damping=striking?112:29;
        for(int i=0;i<steps;i++){
            Velocity+=((target-Value)*stiffness-Velocity*damping)*step;
            Value+=Velocity*step;
        }
    }
}
internal sealed class Limb {
    internal readonly Spring X,Y,Contact=new Spring();
    internal readonly Point Rest;
    internal Point Takeoff;
    internal Keycap Cap;
    internal int Code=-1;
    internal double Start=-100, End=-100;
    internal bool Down;
    internal Limb(double x,double y){Rest=new Point(x,y);X=new Spring(x);Y=new Spring(y);}
    internal bool Busy(double t){return Down || t<End;}
    internal void Clear(){Cap=null;Code=-1;Start=End=-100;Down=false;Contact.Reset(0);X.Reset(Rest.X);Y.Reset(Rest.Y);}
}
internal sealed partial class Scene {
    internal readonly Limb[] Limbs={new Limb(145,163),new Limb(198,163),new Limb(210,153),new Limb(95,114)};
    internal readonly Spring Grip=new Spring(), Gaze=new Spring(), Nod=new Spring(), Lid=new Spring(), Tilt=new Spring();
    private readonly Spring mouseDX=new Spring(),mouseDY=new Spring(),tailWork=new Spring();
    private readonly HashSet<int> held=new HashSet<int>();
    private Vector? screenCursorAim;
    private readonly Spring cursorGazeX=new Spring(),cursorGazeY=new Spring();
    internal double PupilGazeX {get{return cursorGazeX.Value;}}
    internal double PupilGazeY {get{return cursorGazeY.Value;}}

    private double advanced=double.NaN, activity, affection=-100, woke=-100, petSample=-100;
    private double mouseBatch=-100, batchX,batchY,targetMouseX,targetMouseY,nextStroke,effort;
    private Point? previousStroke,absoluteSample;
    private double strokeDistance;
    private bool Clack {get{return Pref.Breed==3;}}
    private bool OriginalClack {get{return Clack && ActionNow==Pastime.None && headsetPhase<=.01;}}
    private bool ClackSleeping {get{return OriginalClack && !Pref.Paused && held.Count==0 && Now-activity>25;}}
    private double clackTime,clackReady,clackReadyUntil,clackDirection,clackTrunkX,clackTrunkY;
    private double clackHeadX,clackHeadY,clackTurn,clackYaw,clackPitch;
    private double clackTail,clackTailTip,clackTailPhase,clackBreathPhase,clackBreath,clackBlinkAt=2.4;
    private int clackBlinkIndex;
    private readonly Dictionary<int,double> clackPresses=new Dictionary<int,double>();
    private static readonly double[] ClackBlinkGaps={4.1,5.7,3.3};
    private double clackGraspAt;
    private bool clackGrasp;
    private Point clackGraspFrom;
    private bool AnimateDetails {get{return !Pref.Reduced && !Pref.Paused;}}

    // A short eased accent with an independently timed attack and release.
    private static double Accent(double time,double start,double attack,double release){
        double elapsed=time-start;
        return Ease(elapsed/attack)*(1-Ease((elapsed-attack)/release));
    }
    internal string Mood {
        get {
            if(Now-grumpy<2.4 || ActionNow==Pastime.Sulk)return "生气";
            if(Now-affection<3.2) return "开心";
            if(Now-woke<1.2)return "刚睡醒";
            if(ActionNow==Pastime.Nap || ClackSleeping)return "打盹";
            int sticker=(int)Expression-(int)Pastime.Ponder;
            if(sticker>=0)return StickerNames[sticker];
            if(effort>15)return "忙得冒汗";
            if(held.Count>0 || Now-LastKey<.85)return "专注";
            if(Now-LastMouse<1.4)return "好奇";
            return "放松";
        }
    }
    internal bool BusyMotion {get{return held.Count>0 || Now-Math.Max(Math.Max(LastKey,LastMouse),affection)<1.6 || Now-woke<1.4;}}
    internal bool PerformingIdleGesture {get{return !Pref.Reduced && (ActionNow!=Pastime.None || Groom>.001 || Stretch>.001 || Now%4.9>4.45);}}
    internal void Greet(double time){
        Now=time;Wake(time);pokes=time-lastPoke<1?pokes+1:1;lastPoke=time;
        if(pokes>=3){grumpy=time;affection=-100;}else {affection=time;playfulFace=random.Next(3);}
    }
    private void Wake(double time){InterruptDay(time);activity=time;}
    internal void Restart(double time) {
        foreach(var limb in Limbs)limb.Clear(); held.Clear(); ResetDay(time);ResetCuriosity();weight.Reset(0);sway.Reset(0);bow.Reset(0);
        tailLag.Reset(0);advanced=time;Now=time;activity=time;affection=woke=petSample=-100;
        absoluteSample=previousStroke=null;strokeDistance=batchX=batchY=effort=0;targetMouseX=targetMouseY=0;
        Grip.Reset(0);Gaze.Reset(0);Nod.Reset(0);Tilt.Reset(0);Lid.Reset(0);tailWork.Reset(0);mouseDX.Reset(0);mouseDY.Reset(0);
        ClearCursor();cursorGazeX.Reset(0);cursorGazeY.Reset(0);
        ResetStory();
        clackTime=clackReady=clackReadyUntil=clackDirection=clackTrunkX=clackTrunkY=0;
        clackPresses.Clear();
        clackHeadX=clackHeadY=clackTurn=clackYaw=clackPitch=0;
        clackTail=clackTailTip=clackTailPhase=clackBreathPhase=clackBreath=0;
        clackBlinkAt=2.4;clackBlinkIndex=0;clackGrasp=false;
    }
    internal void ActivateKey(int code,string label,bool heldDown) {
        Advance(Now);if(ManualActionPlaying(Now))return;Wake(Now); LastKey=Now;
        if(!Pref.Privacy && heldDown && !held.Add(code))return;
        effort=Math.Min(25,effort+1);
        var cap=Pref.Privacy?null:Keys.Find(k=>k.Code==code);
        Hit=cap;Bubble=Pref.Privacy?"":cap==null?label:cap.Label;
        if(Pref.Privacy) {for(int i=0;i<2;i++)StartLimb(i,-1,null,false);return;}
        double x=cap==null?171:KeyCenter(cap).X;
        int first=x<163?0:x>180?1:LeftPaw?1:0;
        if(OriginalClack){
            int paw=x<171?0:1;
            if(heldDown)clackPresses[code]=Now;
            StartLimb(paw,code,cap,heldDown);LeftPaw=paw==0;
            return;
        }
        if(Grip.Value>.6 && Now-LastMouse<.4 && !Limbs[1].Busy(Now))first=1;
        int lane=first;
        if(Limbs[first].Busy(Now)){
            double best=double.PositiveInfinity;lane=-1;
            for(int i=0;i<Limbs.Length;i++){
                if(Limbs[i].Busy(Now))continue;
                double anchor=i==3 && Pref.Breed==3?244:Limbs[i].Rest.X;
                double cost=Math.Abs(x-anchor)+(i<2?0:i==3 && code==32?0:24);
                if(i==2 && cap!=null && (KeyCenter(cap)-new Point(194,153)).Length>40)cost+=150;
                if(i<2 && Math.Abs(x-anchor)>72)cost+=120;
                if(cost<best){best=cost;lane=i;}
            }
        }
        if(lane>=0){StartLimb(lane,code,cap,heldDown);LeftPaw=lane==0;}
    }
    private void StartLimb(int index,int code,Keycap cap,bool down){
        var l=Limbs[index];l.Takeoff=new Point(l.X.Value,l.Y.Value);
        l.Cap=cap;l.Code=code;l.Down=down;l.Start=Now;l.End=Now+(OriginalClack?.120:.135);
    }
    internal void ReleaseKey(int code) {
        if(!held.Remove(code))return;
        clackPresses.Remove(code);
        foreach(var l in Limbs)if(l.Code==code && l.Down){l.Down=false;l.End=Math.Max(l.Start+.105,Now+.018);}
    }
    internal void PointerPacket(int x,int y,int button,bool absolute,double time) {
        Now=time;
        if(ManualActionPlaying(time)){absoluteSample=null;return;}
        if(absolute) {
            var pos=new Point(x,y);var prev=absoluteSample;absoluteSample=pos;
            x=prev.HasValue?(int)((pos.X-prev.Value.X)/18):0;
            y=prev.HasValue?(int)((pos.Y-prev.Value.Y)/18):0;
        }
        if(time-petSample<.28)return;
        if(time-mouseBatch>.13){batchX=batchY=0;mouseBatch=time;}
        batchX=Clamp(batchX+x,-128,128);batchY=Clamp(batchY+y,-128,128);
        if(button==0 && Math.Abs(batchX)+Math.Abs(batchY)<6)return;
        x=(int)batchX;y=(int)batchY;batchX=batchY=0;
        MouseMoved(time);
        targetMouseX=Clamp(targetMouseX+x*(Clack?.0864:.11),-8,8);
        targetMouseY=Clamp(targetMouseY+y*(Clack?.0864:.08),-5,5);
        if(button!=0){MouseButton=button;LastClick=time;}
    }
    internal bool Stroke(Point screenLocal,double time) {
        if(ManualActionPlaying(time))return false;
        if(ActualWidth<=0 || ActualHeight<=0)return false;
        var p=ScenePoint(screenLocal);double side;
        var spot=SpotAt(p,out side);
        // A raised paw can cover the cheek midway through the same stroke.
        if(spot==TouchSpot.Paw && SoftSpot(hovered) && time-petSample<.4){
            double faceSide;var face=HitSpot(p,out faceSide,true);
            if(SoftSpot(face)){spot=face;side=faceSide;}
        }
        if(spot==TouchSpot.None){previousStroke=null;strokeDistance=0;hovered=spot;return false;}
        if(time-petSample>.4 || hovered!=spot && !(SoftSpot(hovered) && SoftSpot(spot))){previousStroke=null;strokeDistance=0;}
        hovered=spot;
        if(previousStroke.HasValue)strokeDistance+=Math.Min(18,(p-previousStroke.Value).Length);
        previousStroke=p;petSample=time;
        if(strokeDistance>=9 && time>=nextStroke){
            Respond(spot,side,time);
            if(SoftSpot(spot)){
                if(time-lastSoftStroke>.58)softStrokeCount=0;
                lastSoftStroke=time;
                if(++softStrokeCount==2)rubStart=time;
            }else softStrokeCount=0;
            strokeDistance=0;nextStroke=time+.12;
        }
        return true;
    }
    internal bool IsSwitching(double t){return Swap>=0 && t>=Swap && t-Swap<HandoverDuration;}
    private bool KeyLit(Keycap k) {
        if(ActionNow==Pastime.KeyDance && !Pref.Privacy && DanceKeyLit(k.Code))return true;
        if(Pref.Privacy)return false;
        if(held.Contains(k.Code))return true;
        foreach(var l in Limbs)if(l.Cap==k && l.Busy(Now))return true;
        return false;
    }
    private double Groom {
        get {return ActionNow==Pastime.Wash && !Pref.Reduced?Envelope(.55,2.3,.65):0;}
    }
    private double Stretch {
        get {return ActionNow==Pastime.Stretch && !Pref.Reduced?Envelope(.65,2.2,.8):0;}
    }
    internal void TrackScreenCursor(Point position,Rect screen) {
        if(screen.Width<=0 || screen.Height<=0){ClearCursor();return;}
        screenCursorAim=new Vector(
            Clamp(2*(position.X-screen.X)/screen.Width-1,-1,1),
            Clamp(2*(position.Y-screen.Y)/screen.Height-1,-1,1));
    }
    internal void ClearCursor(){screenCursorAim=null;}
    private void UpdatePupilGaze(double dt){
        double x=Gaze.Value,y=VerticalLook.Value;
        if(screenCursorAim.HasValue && !Pref.Paused){
            var aim=screenCursorAim.Value;
            x=9*aim.X;
            y=(OriginalClack?5:7)*aim.Y;
        }
        cursorGazeX.Follow(x,32,dt);
        cursorGazeY.Follow(y,32,dt);
    }
    internal void Advance(double time) {
        Now=time;
        double dt=double.IsNaN(advanced)?.016:Clamp(time-advanced,0,.3);advanced=time;
        if(dt<=0)return;
        effort*=Math.Exp(-dt*.15);UpdateDay(time);UpdateHeadset(dt);sipTravel.Follow(SipLift,20,dt);
        if(OriginalClack){
            UpdateStory(dt);UpdateSeat(dt);
            UpdateClackPose(Math.Min(dt,.06));
            UpdatePupilGaze(dt);
            return;
        }
        clackGrasp=false;
        bool petting=time-petSample<.3, sleep=Mood=="打盹", happy=Mood=="开心";
        double age=time-LastMouse;
        double grip=petting || Limbs[0].Busy(time)?0:1-Ease((age-.66)/.48);
        // The eyes pick up mouse activity immediately. The paw and torso follow.
        Grip.Follow(grip,grip>Grip.Value?(Clack?18:16):(Clack?10:9),dt);
        if(age>.8){targetMouseX*=Math.Exp(-dt*3);targetMouseY*=Math.Exp(-dt*3);}
        mouseDX.Follow(targetMouseX,18,dt);mouseDY.Follow(targetMouseY,18,dt);
        UpdateStory(dt);UpdateSeat(dt);UpdateWeight(dt);
        double tilt=happy?-5:sleep?4:Grip.Value*-4;
        double nod=sleep?5:happy?1.8:time-LastKey<.25?2:0;
        double blinkTime=time%4.9-4.49;
        double blink=AnimateDetails?Accent(blinkTime,0,.065,.16):0;
        double lid=sleep?.96:happy?.04:Mood=="刚睡醒"?.62:Math.Max(blink,Groom*.45);
        Look(dt,ref tilt,ref nod,ref lid);
        UpdateEars(dt);
        nod+=HeadsetGrip*(Pref.Breed==3?9:14);
        bool beanGesture=FullBeanMotion && ActionNow!=Pastime.None;
        Tilt.Follow(tilt+Gaze.Value*.38,beanGesture?18:Clack?12:10,dt);
        Nod.Follow(nod,beanGesture?20:Clack?14:11,dt);
        Lid.Follow(lid,sleep?4:lid>Lid.Value?44:25,dt);
        double dive=ActionNow==Pastime.Peek && headsetPhase<=.01 && !Pref.Reduced?
            146*Ease(Phase/.85)*(1-.70*Ease((Phase-1.5)/.62))*(1-Ease((Phase-3.65)/1.12)):0;
        Duck.Follow(dive,17,dt);
        for(int i=0;i<Limbs.Length;i++) {
            var l=Limbs[i];bool busy=l.Busy(time);
            double travelTime=Clack?.080:.093;
            double u=Clamp((time-l.Start)/travelTime,0,1);
            double x=l.Rest.X,y=l.Rest.Y;
            if(Pref.Breed==3 && i<2){x=i==0?148:194;y=159;}
            if(busy){
                Point key=l.Cap==null?new Point(x,y+10):KeyCenter(l.Cap);
                x=key.X;y=key.Y;
                if(!Pref.Reduced){
                    double reach=Ease(u), drop=Ease((u-.24)/.76);
                    double lift=Accent(u,0,.31,.69);
                    double height=(Clack?13:11)+Math.Min(12,Math.Abs(x-l.Takeoff.X)*.16);
                    x=l.Takeoff.X+(x-l.Takeoff.X)*reach;
                    y=l.Takeoff.Y+(y-l.Takeoff.Y)*drop-height*lift;
                }
            } else if(i==0) {
                x+=(MouseX-x)*Grip.Value;y+=(MouseY-3-y)*Grip.Value;
                x+=Groom*9;y-=Groom*(47+Math.Sin(time*7)*3);
            } else if(i==1 && Pref.Breed==3){
                // Brace beside the leaning chest while the other paw uses the mouse.
                Point brace=BodyMatrix.Transform(new Point(194,155));
                x+=(brace.X-x)*Grip.Value;y+=(brace.Y-y)*Grip.Value;
            }
            if(!busy && i<2){y+=Stretch*10;ActivityPaw(i,ref x,ref y);PlayPaw(i,ref x,ref y);}
            if(!busy && i<2 && floorPose.Value>.001 && (ActionNow==Pastime.FloorSit || Pref.Breed==3 && ActionNow==Pastime.None && !BusyMotion)){
                double spacing=Pref.Breed==3?22:21;
                Point planted=BodyMatrix.Transform(new Point(171+(i==0?-1:1)*spacing,Pref.Breed==3?162:175));
                x+=(planted.X-x)*floorPose.Value;y+=(planted.Y-y)*floorPose.Value;
            }
            if(!busy && !Pref.Reduced){
                double release=time-l.End;
                y-=(Clack?10:8)*Accent(release,0,.045,.125);
                if(i==0)y-=(Clack?15:11)*Math.Sin(Math.PI*Grip.Value);
            }
            l.X.Follow(x,busy?85:beanGesture?39:24,dt);
            l.Y.Follow(y,busy?100:beanGesture?48:30,dt);
            l.Contact.Follow(busy?Ease((u-.45)/.55):0,44,dt);
            if(!busy && time-l.End>.5){l.Cap=null;l.Code=-1;}
        }
        tailWork.Follow(Limbs[3].Busy(time)?1:0,18,dt);
        UpdatePupilGaze(dt);
    }
    private static double Approach(double value,double goal,double rate,double dt){
        return value+(goal-value)*(1-Math.Exp(-rate*dt));
    }

    // Clack 0.2.32: the input layer supplies targets in our keyboard space.
    // The original pose solver uses 120 Hz paw springs and independent lags.
    private void UpdateClackPose(double dt){
        clackTime+=dt;
        bool animated=AnimateDetails;
        bool sleeping=ClackSleeping;
        bool pointer=Now-petSample>=.28 && (Now-LastMouse<.45 || Now-LastClick<.18) && !Pref.Paused;
        bool anonymous=Pref.Privacy && Now-LastKey<.12 && !Pref.Paused;
        if(anonymous)pointer=false;
        Grip.Reset(Approach(Grip.Value,pointer?1:0,18,dt));
        mouseDX.Reset(Approach(mouseDX.Value,targetMouseX,24,dt));
        mouseDY.Reset(Approach(mouseDY.Value,targetMouseY,24,dt));

        RestoreHeldClackPaw(0);
        RestoreHeldClackPaw(1);
        Limb left=Limbs[0],right=Limbs[1];
        Limb rightStrike=pointer && left.Busy(Now) && (!right.Busy(Now) || left.Start>right.Start)?left:right;
        bool pressing=left.Busy(Now)||right.Busy(Now);
        if(pressing)clackReadyUntil=Now+.44;
        bool ready=!Pref.Paused && (Now<clackReadyUntil || anonymous);
        if(pressing){
            double sum=0;int count=0;
            for(int i=0;i<2;i++)if(Limbs[i].Busy(Now) && Limbs[i].Cap!=null){
                sum+=KeyCenter(Limbs[i].Cap).X;count++;
            }
            if(count>0)clackDirection=Clamp((sum/count-173)/62,-1,1);
        }
        clackReady=animated?Approach(clackReady,ready?1:0,ready?14:5,dt):0;
        double key=clackReady,grip=Grip.Value;
        double trunkX=((-134+mouseDX.Value/ClackArtScale)*.53*grip*(1-.48*key)+23*clackDirection*key*(1-.65*grip));
        double trunkY=13*grip+24*key-10*grip*key;
        clackTrunkX=animated?Approach(clackTrunkX,trunkX,7.4,dt):0;
        clackTrunkY=animated?Approach(clackTrunkY,trunkY,7.4,dt):0;
        double rub=animated?CheekRub:0;
        clackHeadX=Approach(clackHeadX,clackTrunkX+touchSide*(8*rub+3*RubBreath),14,dt);
        clackHeadY=Approach(clackHeadY,clackTrunkY+(touched==TouchSpot.Chin?-8:2)*rub,14,dt);
        double focus=key*(1-grip)*.85;
        double aimX=pointer?Clamp((MouseX-171)/90,-1,1):0;
        double aimY=pointer?Clamp((MouseY-74)/106,-1,1):0;
        if(pointer && screenCursorAim.HasValue){
            aimX=screenCursorAim.Value.X;
            aimY=screenCursorAim.Value.Y;
        }
        Gaze.Reset(Approach(Gaze.Value,7*aimX*(1-focus)+6*clackDirection*focus,13,dt));
        VerticalLook.Reset(Approach(VerticalLook.Value,5*aimY*(1-focus)+5*focus,13,dt));
        clackTurn=Approach(clackTurn,Gaze.Value*.7+touchSide*(9*rub+3*RubBreath),6,dt);
        clackYaw=animated?Approach(clackYaw,.44*aimX*(1-.82*focus),8,dt):0;
        clackPitch=animated?Approach(clackPitch,.23*aimY*(1-.82*focus),8,dt):0;
        Tilt.Reset(clackTurn*.008*180/Math.PI);
        Pupil.Reset(1);

        double blinkAge=clackTime-clackBlinkAt;
        double blink=Clamp(Math.Min(blinkAge/.09,(.29-blinkAge)/.16),0,1);
        if(blinkAge>=.29){clackBlinkAt+=ClackBlinkGaps[clackBlinkIndex++%ClackBlinkGaps.Length];}
        double lid=sleeping||Pref.Privacy?1:animated?blink:0;
        if(!Pref.Privacy)lid=Math.Max(lid,.97*CheekRub);
        Lid.Reset(Approach(Lid.Value,lid,32,dt));
        if(animated){
            clackBreathPhase+=dt*(sleeping?1.25:2);
            clackBreath=Math.Sin(clackBreathPhase)*1.35-3.0*RubBreath;
            bool active=ready || pointer || key>.02;
            clackTailPhase+=dt*(sleeping?.72:active?2.35:1.45);
            clackTail=Approach(clackTail,(sleeping?2:active?7:5)*Math.Sin(clackTailPhase),5,dt);
            clackTailTip=Approach(clackTailTip,clackTail*1.85,3,dt);
            double flickPhase=(clackTime+4.3)%7.6;
            double flick=!sleeping && flickPhase<.42?9*Math.Pow(Math.Sin(Math.PI*flickPhase/.42),2):0;
            double pet=Now-petSample<.3?3:0;
            double ears=sleeping?0:Gaze.Value*.65;
            leftEar.Reset(Approach(leftEar.Value,ears-(sleeping?5:pet)-flick,12,dt));
            rightEar.Reset(Approach(rightEar.Value,ears+(sleeping?5:pet),12,dt));
        }else{
            clackBreath=clackTail=clackTailTip=0;leftEar.Reset(0);rightEar.Reset(0);
        }

        Nod.Reset(clackBreath*ClackArtScale);
        if(pointer){
            if(!clackGrasp){clackGrasp=true;clackGraspAt=Now;clackGraspFrom=new Point(left.X.Value,left.Y.Value);}
            double u=animated?Clamp((Now-clackGraspAt)/.12,0,1):1;
            Point gripPoint=new Point(MouseX,MouseY-3);
            Point paw=clackGraspFrom+(gripPoint-clackGraspFrom)*Ease(u);
            left.X.Reset(paw.X);left.Y.Reset(paw.Y-2.7*Math.Pow(Math.Sin(Math.PI*u),2));
        }else{
            clackGrasp=false;FollowClackPaw(left,left,0,dt,anonymous);
        }
        FollowClackPaw(right,rightStrike,1,dt,anonymous);
        for(int i=0;i<2;i++){
            Limbs[i].Contact.Reset(0);
            if(!Limbs[i].Busy(Now) && Now-Limbs[i].End>.5){Limbs[i].Cap=null;Limbs[i].Code=-1;}
        }
        Limbs[2].Contact.Reset(0);Limbs[3].Contact.Reset(0);tailWork.Reset(0);
    }

    private void RestoreHeldClackPaw(int side){
        Limb limb=Limbs[side];
        if(limb.Busy(Now) || Pref.Privacy || Pref.Paused || held.Count==0)return;
        Keycap latest=null;
        double start=double.NegativeInfinity;
        foreach(var press in clackPresses){
            if(press.Value<start || !held.Contains(press.Key))continue;
            Keycap cap=Keys.Find(k=>k.Code==press.Key);
            if(cap==null || (KeyCenter(cap).X<171?0:1)!=side)continue;
            latest=cap;start=press.Value;
        }
        if(latest==null)return;
        StartLimb(side,latest.Code,latest,true);
        limb.Start=start;
    }

    private void FollowClackPaw(Limb paw,Limb strike,int side,double dt,bool anonymous){
        bool keyDown=strike.Busy(Now) && strike.Cap!=null && !Pref.Paused;
        Point goal=ClackPoint(side==0?209:250,side==0?322:323);
        if(keyDown){
            goal=KeyCenter(strike.Cap);
            if(AnimateDetails)goal.Y-=ClackArtScale*16*Clamp(1-(Now-strike.Start)/.055,0,1);
        }else if(anonymous){
            goal=ClackPoint(side==0?201:272,side==0?348:350);
            if(AnimateDetails)goal.Y+=ClackArtScale*3*Math.Sin(clackTime*14);
        }else{
            Point ready=ClackPoint(side==0?214:251,258);
            ready=BodyMatrix.Transform(ready);
            goal+=(ready-goal)*clackReady;
        }
        paw.X.FollowClack(goal.X,keyDown,dt,Pref.Reduced||Pref.Paused);
        paw.Y.FollowClack(goal.Y,keyDown,dt,Pref.Reduced||Pref.Paused);
    }

    private static Point ClackPoint(double x,double y){
        return new Point(171+(x-231)*ClackArtScale,160+(y-330)*ClackArtScale);
    }

    private void DrawClackTail(DrawingContext d){
        var matrix=BodyMatrix;
        Point root=matrix.Transform(ClackTrunkPoint(282,288));
        Vector shift=root-ClackPoint(282,288);
        double bend=clackTail*.28,end=clackTailTip*.38;
        var tail=new StreamGeometry();
        using(var shape=tail.Open()){
            shape.BeginFigure(root,false,false);
            shape.BezierTo(ClackPoint(304,289)+shift,ClackPoint(314,297)+shift,ClackPoint(325,279+bend)+shift,true,true);
            shape.BezierTo(ClackPoint(335,262+bend)+shift,ClackPoint(343,252+end)+shift,ClackPoint(363,252+end)+shift,true,true);
        }
        d.DrawGeometry(null,P(BlackRim,18.5*ClackArtScale+2.8),tail);
        d.DrawGeometry(null,P("#333036",18.5*ClackArtScale),tail);
        d.DrawGeometry(null,P(Coat(3),17*ClackArtScale),tail);
    }

    internal void DrawTailOnKeyboard(DrawingContext d){
        if(tailWork.Value<.02)return;
        var keys=new GeometryGroup{Transform=new MatrixTransform(KeyboardMatrix)};
        keys.Children.Add(GetShape(KeyboardShell));d.PushClip(keys);
        Tail(d);d.Pop();
    }
    private void Tail(DrawingContext d) {
        if(OriginalClack){DrawClackTail(d);return;}
        double work=tailWork.Value;
        bool black=Pref.Breed==3;double dir=black?1:-1;
        var basePoint=BodyMatrix.Transform(new Point(171+dir*33,145));
        double root=basePoint.X, tip=root+dir*(black?54:44), y=115+FloorOffset;
        double curl=0;
        if(!Pref.Reduced){
            double loose=1-work;
            double wave=Math.Sin(Now*1.46+.35*Math.Sin(Now*.57));
            double recoil=Accent(Now-LastKey,.06,.12,.26);
            tip-=(tailLag.Value*.65+dir*recoil*(black?5:3))*loose;
            y+=(wave*(black?4.8:3.1)+TouchAmount(TouchSpot.Cheek)*wave*3-(black?8:5)*recoil)*loose;
            curl=(black?9:4)*(1+.42*wave+.65*recoil)*loose;
            if(Mood=="开心")y+=4*Math.Sin((Now-affection)*3.4)*Ease((Now-affection)/.3)*(1-Ease((Now-affection-2.5)/.65));
        }
        y-=TouchAmount(TouchSpot.Tail)*(10+6*Math.Sin((Now-touchedAt)*13));
        tip+=(Limbs[3].X.Value-tip)*work;y+=(Limbs[3].Y.Value-y)*work;
        var shape=new StreamGeometry();
        using(var g=shape.Open()){
            g.BeginFigure(basePoint,false,false);
            g.BezierTo(new Point(root+dir*(45+work*14),156+FloorOffset),new Point(tip-dir*(curl-3),y+curl-17*work),new Point(tip,y),true,false);
        }
        d.DrawGeometry(null,P(black?BlackRim:Ink,black?11:13),shape);
        d.DrawGeometry(null,P(black?"#19171b":Pref.Breed==2?Coat(2):PointColor(Pref.Breed),black?8.5:10.4),shape);
        if(Pref.Breed==2)TabbyBands(d,shape,10.4);
    }
    private void DrawInputDevices(DrawingContext d,bool tailOnKeys){
        Desk(d);
        if(tailOnKeys)DrawTailOnKeyboard(d);
        PaintMouse(d,Grip.Value);
    }
    private void DrawWorkingCat(DrawingContext d) {
        bool black=Pref.Breed==3;
        var matrix=BodyMatrix;
        bool peeking=Duck.Value>.05;
        PaintNobeko(d);
        if(floorPose.Value>.01){
            Point left=FloorFoot(-1),right=FloorFoot(1);
            d.PushOpacity(.16*floorPose.Value);
            Oval(d,(left.X+right.X)/2,Math.Max(left.Y,right.Y)+4,(right-left).Length/2+10,3.8,"#5A4C44",null,0);
            d.Pop();
        }
        if(peeking){d.PushClip(new RectangleGeometry(new Rect(0,0,W,156)));d.PushTransform(new TranslateTransform(0,Duck.Value));}
        Tail(d);
        FloorHindquarters(d);
        DouniArm[] arms=null;
        if(!black){
            if(peeking)d.Pop();
            arms=new[]{DouniForeleg(0),DouniForeleg(1)};
            DouniBody(d,matrix,arms,Duck.Value,Pref.Breed,atKeyboard:!peeking);
            if(peeking)d.PushTransform(new TranslateTransform(0,Duck.Value));
        }
        d.PushTransform(new MatrixTransform(matrix));
        if(!black)PaintCookingApron(d,false);
        if(black){
            if(OriginalClack){
                DrawClackTorso(d);
                d.PushTransform(new MatrixTransform(ClackHeadMatrix));
            }else{
                BlackLayer(d,27,171,160);
                PaintCookingApron(d,true);
                var head=Matrix.Identity;
                head.Translate(0,Nod.Value);
                head.RotateAt(Tilt.Value,171,104);
                d.PushTransform(new MatrixTransform(head));
            }
            BlackFace(d);BlackEyes(d);d.Pop();
        } else DrawCat(d,Pref.Breed,171,0,Tilt.Value,Grip.Value,true,WorkingYaw,trackCursor:true);
        d.Pop();if(peeking){d.Pop();d.Pop();}
        if(arms==null || peeking)DrawInputDevices(d,!peeking);
        PaintScratchboard(d);
        PaintToy(d);
        PaintCookingPan(d);
        Headset(d);
        double foregroundBottom=H+(154-H)*Ease(Duck.Value/20);
        d.PushClip(new RectangleGeometry(new Rect(0,0,W,foregroundBottom)));
        HindFoot(d,matrix.Transform(new Point(198,150)),Limbs[2]);
        double grip=HeadsetGrip;
        if(grip>0){
            double edge=KeyboardMatrix.Transform(new Point(141,155)).Y;
            d.PushClip(new RectangleGeometry(new Rect(0,0,W,H+(edge-H)*Ease(grip))));
        }
        for(int i=0;i<2;i++){
            if(black)ClackForeleg(d,i==0?-1:1,Shoulder(i),PawContact(i));
            else DouniFrontPaw(d,arms[i],i==0?-1:1);
        }
        if(grip>0)d.Pop();
        d.Pop();PaintBlanket(d);PaintPeekPaws(d);
        double cupOpacity=1-CookLift;
        if(cupOpacity>.01){d.PushOpacity(cupOpacity);PaintCup(d);d.Pop();}
        PaintFlying(d);PaintToyBox(d);
        if(!OriginalClack && Mood=="开心" && !Pref.Reduced) {
            d.PushOpacity(.7*(1-Ease((Now-affection-1.3)/1.6)));
            d.PushTransform(new TranslateTransform(219,51-5*Clamp(Now-affection,0,2)));
            Shape(d,"M 0,3 C -9,-3 -5,-9 0,-5 C 6,-10 10,-3 0,3 Z","#D58583",null,0);d.Pop();d.Pop();
        } else if(ClackSleeping){
            double lift=AnimateDetails?Math.Sin(clackTime)*1.6:0;
            Text(d,"z",199,54+lift,10,"#6D9475");Text(d,"z",205,45+lift,7,"#6D9475");
        } else if(Mood=="打盹") Text(d,"z",218,53,12,"#86A095");
        else if(!OriginalClack && Mood=="忙得冒汗" && !peeking && Now-LastKey<.72){
            d.PushTransform(new MatrixTransform(matrix));
            d.PushTransform(new TranslateTransform(0,Nod.Value));
            d.PushTransform(new RotateTransform(Tilt.Value,black?171:174,black?104:110));
            d.PushTransform(new TranslateTransform(black?196:221,(black?55:94)+(Pref.Reduced?0:2*Ease((Now-LastKey)/.65))));
            Shape(d,"M 0,-3.6 Q -4.4,1 -2.4,3.3 Q 0,5.6 2.4,3.2 Q 3.6,1 0,-3.6 Z","#ADD8DB","#78999B",.8);
            d.Pop();d.Pop();d.Pop();
            d.Pop();
        }
    }
}
}
