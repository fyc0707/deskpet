using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace AzukiDesk {
internal sealed class Keycap {
    internal int Code;
    internal string Label;
    internal Rect Bounds;
    internal Keycap(int code, string label, double x, double y, double w) {
        Code = code; Label = label; Bounds = new Rect(x,y,w,8);
    }
}

internal sealed partial class Scene : FrameworkElement {
    internal const int W = 348, H = 236;
    internal readonly List<Keycap> Keys = new List<Keycap>();
    internal readonly Preferences Pref;
    internal double Now, LastKey = -10, LastMouse = -10, LastClick = -10, Swap = -10;

    internal int MouseButton, OldCat;
    internal Keycap Hit;
    internal string Bubble = "";
    internal bool LeftPaw;
    private static readonly Dictionary<string, Brush> brushes = new Dictionary<string, Brush>();
    private static readonly Dictionary<string, Geometry> shapes = new Dictionary<string, Geometry>();
    private static readonly Dictionary<string, FormattedText> legends = new Dictionary<string, FormattedText>();
    private static readonly Typeface font = new Typeface("Segoe UI");
    private const string Ink = "#352923";

    internal Scene(Preferences pref) {
        Pref = pref;
        Row(165, new int[]{27,112,113,114,115,116,117,118,119,120,121,122,123,46}, "Esc F1 F2 F3 F4 F5 F6 F7 F8 F9 F10 F11 F12 Del");
        Row(175, new int[]{192,49,50,51,52,53,54,55,56,57,48,189,187,8}, "~ 1 2 3 4 5 6 7 8 9 0 - + ←");
        Row(185, new int[]{9,81,87,69,82,84,89,85,73,79,80,219,221,220}, "Tab Q W E R T Y U I O P [ ] \\");
        Row(195, new int[]{20,65,83,68,70,71,72,74,75,76,186,222,13}, "Caps A S D F G H J K L : ' ↵");
        Row(205, new int[]{16,90,88,67,86,66,78,77,188,190,191,38,161}, "⇧ Z X C V B N M , . / ↑ ⇧");
        Row(215, new int[]{17,91,18,32,165,163,37,40,39}, "Ctrl Win Alt Space Alt Ctrl ← ↓ →");
    }
    private void Row(int y, int[] codes, string labels) {
        string[] names = labels.Split(' ');
        double total = 0, x = 50 + (y-165)*.09;
        foreach (string n in names) total += Weight(n);
        for (int i=0;i<codes.Length;i++) {
            double w = 211 * Weight(names[i]) / total;
            double depth=(215-y)/50.0, nearWidth=166+depth*14;
            double left=185-nearWidth/2;
            double logical=(x-(50+(y-165)*.09)+w)/211;
            var cap=new Keycap(codes[i],names[i],left+(1-logical)*nearWidth,159+depth*39,w*nearWidth/211-1);
            cap.Bounds.Height=5.8+depth*.9;Keys.Add(cap); x += w;
        }
    }
    private static double Weight(string name) { return name=="Space" ? 5.8 : name.Length>2 ? 1.35 : 1; }
    internal void PressKey(int code, string fallback) {
        ActivateKey(code,fallback,false);
    }
    internal void ResetInput() {
        Hit=null; Bubble=""; LastKey=LastClick=LastMouse=-10; Restart(Now);
    }
    internal void MouseMoved(double time) {
        if(ManualActionPlaying(time))return;
        Wake(time);
        Now=LastMouse=time;
    }
    internal void ForgetKey() { if(Now-LastKey>.65) { Hit=null; Bubble=""; } }
    internal void ChangeCat(int breed) {
        if(breed==Pref.Breed) return;
        if(Pref.Breed!=3){
            departingBody=BodyMatrix;departingSeat=floorPose.Value;
            for(int i=0;i<2;i++)departingPads[i]=PawContact(i);
        }
        OldCat=Pref.Breed; Pref.Breed=breed;
        Swap=Pref.Handover && !Pref.Reduced ? Now : -10;
        ResetInput();
        if(Swap>=0 && Clack)nextEvent+=HandoverDuration;
    }
    private static Brush B(string hex) {
        Brush b;
        if(!brushes.TryGetValue(hex,out b)) {
            b=(Brush)new BrushConverter().ConvertFromString(hex); b.Freeze(); brushes.Add(hex,b);
        }
        return b;
    }
    private static Pen P(string hex,double width) {
        return new Pen(B(hex),width){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};
    }
    private static Geometry GetShape(string data){
        Geometry g;
        if(!shapes.TryGetValue(data,out g)) { g=Geometry.Parse(data); g.Freeze(); shapes.Add(data,g); }
        return g;
    }
    private static void Shape(DrawingContext d,string data,string fill,string edge,double w) {
        d.DrawGeometry(fill==null?null:B(fill),edge==null?null:P(edge,w),GetShape(data));
    }
    private static void Oval(DrawingContext d,double x,double y,double rx,double ry,string fill,string edge,double width) {
        d.DrawEllipse(B(fill),edge==null?null:P(edge,width),new Point(x,y),rx,ry);
    }
    private static void Text(DrawingContext d,string value,double x,double y,double size,string color) {
        FormattedText t;
        if(size!=5.45 || !legends.TryGetValue(value,out t)) {
            t=new FormattedText(value,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,font,size,B(color),1);
            if(size==5.45) legends[value]=t;
        }
        d.DrawText(t,new Point(x-t.Width/2,y));
    }
    private static double Clamp(double v,double min,double max) { return Math.Max(min,Math.Min(max,v)); }
    private static double Ease(double t) { t=Clamp(t,0,1); return t*t*(3-2*t); }
    private const double ClackSeatedTime=10.20;
    private const int ClackSeatedTile=80; // Final whole-cat frame of the arrival strip.
    private bool UsesClackHandover {get{return OldCat==3 || Clack;}}
    internal double HandoverDuration {get{return UsesClackHandover?10.58:5.45;}}
    internal static bool IsDuel(double elapsed) {return elapsed>=.85 && elapsed<3.85;}
    internal bool HandoverDuel(double time){
        double elapsed=time-Swap;
        return UsesClackHandover?elapsed>=2.42 && elapsed<5.42:IsDuel(elapsed);
    }
    // Keep the existing Bean gait in mixed exchanges, with contacts aligned
    // to Clack's real approach, three-second face-off, exit, and return.
    private static double BeanExchangeTime(double time){
        if(time<2.42)return time*.85/2.42;
        if(time<5.42)return .85+(time-2.42);
        if(time<6)return 3.85;
        if(time<7.92)return 3.85+(time-6)*.8/1.92;
        if(time<8.15)return 4.65;
        return 4.65+(time-8.15)*.8/2.43;
    }
    protected override void OnRender(DrawingContext d) {
        base.OnRender(d);
        d.PushTransform(new ScaleTransform(ActualWidth/W,ActualHeight/H));
        double elapsed=Now-Swap;
        double t=UsesClackHandover?BeanExchangeTime(elapsed):elapsed;
        // Once the visitor is seated the outgoing cat is already off-screen.
        // Draw the live torso and paws together from here through the first input.
        bool switching=IsSwitching(Now) && !(Clack && elapsed>=ClackSeatedTime);
        Advance(Now);
        if(switching) {
            double inX=-90+200*Ease(t/.85)+61*Ease((t-4.65)/.8);
            double outX=171+54*Ease(t/.85)+215*Ease((t-3.85)/.8);
            double outPlant=0,inPlant=0;
            DouniArm[] retiring=null,arriving=null;
            if(OldCat==3)ClackHandover(d,elapsed,false);
            else retiring=DouniHandover(d,OldCat,outX,t,false,out outPlant);
            if(Pref.Breed==3)ClackHandover(d,elapsed,true);
            else arriving=DouniHandover(d,Pref.Breed,inX,t,true,out inPlant);
            Desk(d);
            DrawPlantedPaws(d,retiring,outPlant);
            DrawPlantedPaws(d,arriving,inPlant);
            if(Pref.Breed!=3 && t>4.65){
                d.PushOpacity(Ease((t-4.65)/.60));PaintCup(d);d.Pop();
            }
        } else {
            Point key=Hit==null?new Point(LeftPaw?124:204,186):KeyCenter(Hit);
            DrawWorkingCat(d);
            if(Pref.Bubbles && !Pref.Privacy && Bubble.Length>0 && Now-LastKey<.62) {
                double x=Clamp(key.X,24,W-24), y=key.Y-26-(Pref.Reduced?0:12*(Now-LastKey));
                double width=Math.Max(23,Bubble.Length*6.4+12);
                d.PushOpacity(1-Ease((Now-LastKey-.42)/.2));
                d.DrawRoundedRectangle(B("#40342F"),null,new Rect(x-width/2,y,width,16),6,6);
                Text(d,Bubble,x,y+1,10,"#FFF5E3"); d.Pop();
            }
        }
        if(switching){PaintMouse(d,0);Headset(d);}
        d.Pop();
    }
    private double MouseX { get { return 77+mouseDX.Value-Math.Max(0,Pref.KeyboardScale-100)*.78; } }
    private double MouseY { get { return 175+mouseDY.Value+10*floorPose.Value; } }
    private Matrix KeyboardMatrix {
        get{
            double k=Pref.KeyboardScale/100.0;
            var matrix=Matrix.Identity;matrix.ScaleAt(k,k,171,155);
            matrix.Translate(0,10*floorPose.Value);return matrix;
        }
    }
    internal Point KeyCenter(Keycap key){var b=key.Bounds;return KeyboardMatrix.Transform(new Point(b.X+b.Width/2,b.Y+b.Height/2));}
    private DrawingGroup keyboardDrawing;
    private bool[] litKeys;
    private bool keyboardLabels;
    private void Desk(DrawingContext d) {
        if(litKeys==null)litKeys=new bool[Keys.Count];
        bool labels=Pref.Labels && !Pref.Privacy;
        bool changed=keyboardDrawing==null || labels!=keyboardLabels;
        for(int i=0;i<Keys.Count;i++){
            bool lit=KeyLit(Keys[i]);changed|=litKeys[i]!=lit;litKeys[i]=lit;
        }
        if(changed){
#if NET8_0_OR_GREATER
            keyboardDrawing?.Dispose();
#endif
            keyboardDrawing=new DrawingGroup();keyboardLabels=labels;
            using(var layer=keyboardDrawing.Open())DrawKeyboard(layer);
            keyboardDrawing.Freeze();
        }
        d.PushTransform(new MatrixTransform(KeyboardMatrix));d.DrawDrawing(keyboardDrawing);d.Pop();
    }
    private const string KeyboardShell="M 101,155 Q 99,155 98,158 L 89,205 Q 88,210 93,211 L 279,211 Q 283,211 282,206 L 273,158 Q 272,155 269,155 Z";
    private const double KeyboardOutline=1.6;
    private void DrawKeyboard(DrawingContext d) {
        Shape(d,KeyboardShell,"#AF9C90","#59483F",KeyboardOutline);
        Shape(d,"M 102,155 L 269,155 Q 272,155 273,159 L 280,203 Q 281,206 277,206 L 94,206 Q 91,206 92,203 L 99,159 Q 99,155 102,155 Z","#DDD0BF",null,0);
        for(int i=0;i<Keys.Count;i++) {
            Keycap k=Keys[i];bool hit=litKeys[i];
            string fill=hit?"#F59178":k.Code==27?"#C88C74":k.Code==13?"#9FB8AA":"#FFF2DA";
            var keyBounds=k.Bounds;
            if(hit)keyBounds.Offset(0,1.1);
            d.DrawRoundedRectangle(B(fill),P("#8B7974",.68),keyBounds,1.6,1.6);
            if(keyboardLabels) {
                double cx=keyBounds.X+keyBounds.Width/2,cy=keyBounds.Y+keyBounds.Height/2;
                d.PushTransform(new RotateTransform(180,cx,cy));
                Text(d,k.Label,cx,cy-3.5,5.45,"#51463E");d.Pop();
            }
        }
    }
    private void PaintMouse(DrawingContext d,double reach) {
        d.PushTransform(new TranslateTransform(MouseX,MouseY));
        d.PushTransform(new RotateTransform(176+reach*4));
        const string shell="M -11,-8 C -10,-16 -6,-20 1,-20 C 9,-20 13,-13 13,-4 C 13,2 10,4 10,9 C 10,16 6,20 -1,19 C -10,18 -13,12 -12,5 Z";
        Shape(d,shell,"#637C78",Ink,1.5);
        Shape(d,"M -9,-9 Q -8,-18 0,-18 Q 8,-19 10,-10 L 10,-2 Q 7,2 6,7 Q 4,15 -3,15 Q -11,14 -10,6 Z","#C4D8CB",null,0);
        double pressure=1-Ease((Now-LastClick)/.2);
        bool click=pressure>.01;
        if(click) Oval(d,MouseButton==1?-4:MouseButton==2?4:0,-7,4,7,"#EC9C83",null,0);
        Shape(d,"M 1,-18 L 1,-2 M -10,-2 Q -1,2 10,-3 M 10,4 l -1,4 M 9,10 l -1,3",null,"#516663",1);
        d.DrawRoundedRectangle(B("#425751"),null,new Rect(-1.6,-13,4.8,9),2,2);
        Shape(d,"M 0,-11 l 1.4,0 M 0,-9 l 1.4,0 M 0,-7 l 1.4,0",null,"#AAC4B7",.7);
        if(click && MouseButton>=4)d.DrawLine(P("#FFF2DA",1.2),new Point(-1.4,-10+(MouseButton==4?1:-1)*pressure*2),new Point(1.4,-10+(MouseButton==4?1:-1)*pressure*2));
        d.Pop(); d.Pop();
    }
    private const string TabbyWhite="#F4F1EB", TabbyStripe="#3A322C";
    private static string Coat(int c) { return c==3?"#19171B":c==1?"#48424B":c==2?"#7A6E62":"#F8EBDD"; }
    private static string PointColor(int c) { return c==3?"#19171B":c==1?"#39343B":c==2?"#3E352F":"#A18A70"; }
    private static string PawColor(int c) { return c==2?TabbyWhite:PointColor(c); }
    private static void TabbyBands(DrawingContext d,Geometry tail,double width){
        var bands=new Pen(B(TabbyStripe),width*.62){StartLineCap=PenLineCap.Flat,EndLineCap=PenLineCap.Flat,DashCap=PenLineCap.Flat,
            DashStyle=new DashStyle(new double[]{.65,1.15},.15)};
        d.DrawGeometry(null,bands,tail);
    }
    // Positive yaw faces right. The head leads each pivot; hips and planted
    // paws finish it later. All angles run through the same front drawing.
    private static double HandoverYaw(double t,bool entering){
        if(entering)return 1.32*(1-Ease((t-4.65)/.67));
        return 1.32*(Ease(t/.34)-2*Ease((t-.34)/.62)+2*Ease((t-3.52)/.73));
    }
    private double WorkingYaw {get{return Pref.Reduced?0:Gaze.Value*.019*(1-Ease(headsetPhase/.60));}}
    private Matrix departingBody=Matrix.Identity;
    private double departingSeat;
    private readonly Point[] departingPads=new Point[2];
    private void DrawPlantedPaws(DrawingContext d,DouniArm[] paws,double planted){
        if(paws==null || planted<=0)return;
        d.PushClip(new RectangleGeometry(new Rect(0,0,W,155+(H-155)*planted)));
        for(int i=0;i<2;i++)DouniFrontPaw(d,paws[i],i==0?-1:1);
        d.Pop();
    }
    private DouniArm[] DouniHandover(DrawingContext d,int breed,double x,double t,bool entering,out double planted){
        double yaw=HandoverYaw(t,entering),hips=HandoverYaw(t-.12,entering);
        double restLook=WorkingYaw*(1-Ease(Math.Abs(yaw)/.55));
        double s=Math.Sin(hips),c=Math.Cos(hips);
        double distance=x-(entering?-90:171),first=entering?200:54;
        double strides=Math.Min(first,distance)/first*(entering?3:1)+Math.Max(0,distance-first)/(entering?61:215)*(entering?1:3);
        double step=Math.Sin(2*Math.PI*strides);
        double greeting=Ease((t-.85)/.25)*(1-Ease((t-3.55)/.3));
        double sniff=UsesClackHandover?0:GreetingSniff(t,entering);
        if(UsesClackHandover)x+=(entering?1:-1)*6*greeting;
        double run=entering?(t<.85?t/.85:(t-4.65)/.8):(t<.85?t/.85:(t-3.85)/.8);
        double pace=Math.Sin(Math.PI*Clamp(run,0,1));
        double dip=greeting*(1.4+2.2*sniff)-3.6*step*step;
        // A walking cat can face the viewer halfway through its pivot. Only
        // the ends of the exchange should bring its paws back to the keys.
        double onFeet=entering?1-Ease((t-4.86)/.56):Ease(t/.42);
        double blend=onFeet+(1-onFeet)*Ease(Math.Abs(s));
        var pose=entering?BodyMatrix:departingBody;
        double seat=entering?floorPose.Value:departingSeat;
        pose.Translate(x-171-23*s*greeting+(entering?1:-1)*3.5*sniff,dip-14*(1-seat)*blend);
        var body=pose;
        var chest=body.Transform(new Point(171+20*s,136+9*blend));
        planted=entering?Ease((t-4.76)/.69):1-Ease(t/.42);
        // The tail swings around the hips rather than mirroring in one frame.
        Point basePoint=body.Transform(new Point(171-33*c-42*s,145-11*blend));
        double wave=2*Math.Sin(Now*1.46+.35*Math.Sin(Now*.57));
        Point restTip=new Point(basePoint.X-44*c,115-14*seat+dip+wave);
        Point tallTip=body.Transform(new Point(171-52*s+3*step*pace,64+wave+2*step*pace));
        Point tip=restTip+(tallTip-restTip)*blend;
        Point rootGuide=new Point(basePoint.X-45*c,156-14*seat+dip);
        Point tipGuide=new Point(tip.X-3*c,tip.Y);
        rootGuide+=(body.Transform(new Point(171-61*s,128))-rootGuide)*blend;
        tipGuide+=(body.Transform(new Point(171-46*s,85+wave))-tipGuide)*blend;
        var tail=new StreamGeometry();
        using(var g=tail.Open()){
            g.BeginFigure(basePoint,false,false);
            g.BezierTo(rootGuide,tipGuide,tip,true,false);
        }
        d.DrawGeometry(null,P(Ink,13-2*blend),tail);d.DrawGeometry(null,P(breed==2?Coat(2):PointColor(breed),10.4-2*blend),tail);
        if(breed==2)TabbyBands(d,tail,10.4-2*blend);
        var paws=new DouniArm[2];
        DouniHindLegs(d,breed,pose,s,strides*2*Math.PI,blend,pace);
        for(int i=0;i<2;i++){
            int side=i==0?-1:1;
            double gait=Math.Sin(2*Math.PI*strides-side*Math.PI*.5);
            Point frontSocket=DouniShoulder(side);
            Point walkSocket=new Point(170+side*25*c+26*s,143+side*3*s);
            Point joint=body.Transform(frontSocket+(walkSocket-frontSocket)*blend);
            Point walkPad=body.Transform(new Point(171+side*25*c+27*s+side*5*blend+9*gait*pace,169-side*4*s-6*Math.Max(0,side*step)*pace));
            Point restPad=entering?PawContact(i):departingPads[i];
            restPad+=new Vector(x-171,dip);
            if(entering)joint+=(Shoulder(i)+new Vector(x-171,dip)-joint)*(1-blend);
            paws[i]=DouniForeleg(side,joint,restPad+(walkPad-restPad)*blend,chest,body,breed,blend);
        }
        DouniBody(d,body,paws,0,breed,s,walking:blend);
        // The far paw passes behind the near paw as the cat turns.
        int far=s>=0?1:0;
        DouniFrontPaw(d,paws[far],far==0?-1:1);
        DouniFrontPaw(d,paws[1-far],far==0?1:-1);
        d.PushTransform(new MatrixTransform(pose));
        // Only the walking profile uses the smaller head. Match the working
        // rig at the front endpoint, including when the eyes glance sideways.
        double headScale=1-.20*blend;
        double headX=171+34*s,drop=(31+2*greeting)*blend;
        // In the walking stickers the body is side-on while the face watches
        // the viewer. During the greeting it turns a little toward the other cat.
        double faceYaw=yaw*(.40+.10*greeting)+restLook;
        d.PushTransform(new ScaleTransform(headScale,headScale,headX,54+drop));
        DrawCat(d,breed,headX,-drop,Tilt.Value+step*1.4*pace+2*s,0,true,faceYaw,blend);d.Pop();d.Pop();
        return paws;
    }
    private double GreetingSniff(double time,bool entering){
        if(!AnimateDetails)return 0;
        double approach=time-(entering?.99:.90);
        return Accent(approach,0,.27,.31)+.59*Accent(approach,.69,.20,.42);
    }
    private void ClackHandover(DrawingContext d,double time,bool entering){
        double approach=Ease(time/1.55),brace=Ease((time-1.55)/.87);
        double leave=Clamp((time-6)/1.92,0,1),walk=Ease((time-8.15)/1.1);
        double rise=entering?1:brace,turn=Ease((time-5.56)/.44);
        double sit=entering?Ease((time-9.53)/.67):1-rise;
        double x,step,stride;
        if(entering){
            x=-90+167*approach+33*brace+61*walk;
            step=(x+90)/(86*ClackArtScale)*2*Math.PI;
            stride=Math.Sin(Math.PI*approach)+.5*Math.Sin(Math.PI*brace)+Math.Sin(Math.PI*walk);
        }else{
            if(time>=7.92)return;
            double distance=215*(leave<.16?leave*leave/.32:leave-.08)/.92;
            x=171+54*brace+distance;
            step=brace*Math.PI*2.5+turn*Math.PI+distance/(118*ClackArtScale)*2*Math.PI;
            stride=.75*Math.Sin(Math.PI*brace)+.38*Math.Sin(Math.PI*turn)+Ease(leave/.16);
        }
        double encounter=Ease((time-1.75)/.67)*(1-Ease((time-5.46)/.68));
        x+=(entering?1:-1)*6.5*encounter;
        double crouch=entering?Ease((time-9.38)/.22)*(1-sit):Math.Sin(Math.PI*brace)+.22*Math.Sin(Math.PI*turn);
        double y=160-3.24*(entering?1-walk:brace);
        // These twelve-pose strips include Clack's original crouch, feet and
        // crown rotation through stand, pivot and return to the keyboard.
        int transition=0;
        if(entering && time>=9.2 && time<ClackSeatedTime)transition=69+(int)Math.Round(11*Clamp((time-9.2),0,1));
        else if(!entering && time>=1.55 && time<2.42)transition=81+(int)Math.Round(11*Clamp((time-1.55)/.87,0,1));
        else if(!entering && time>=5.42 && time<6)transition=93+(int)Math.Round(11*Clamp((time-5.42)/.58,0,1));
        d.PushTransform(new ScaleTransform(BlackScale,BlackScale,x,160));
        if(transition!=0){BlackLayer(d,transition,x,y);d.Pop();return;}
        if(AnimateDetails)y+=ClackArtScale*(12*crouch-2.4*stride*Math.Pow(Math.Sin(step),2));
        double heading=entering?1-Ease((time-9.17)/.50):2*turn-1;
        // The atlas already projects the side and turning poses.
        if(sit>=.50){
            // A separately outlined foreleg tile adds a silver cap across each shoulder.
            BlackLayer(d,ClackSeatedTile,x,160);
        }else{
            d.PushTransform(new ScaleTransform(heading<0?-1:1,1,x,y));
            double tension=Ease((time-1.74)/.68)*(1-Ease((time-5.46)/.68));
            double duel=Clamp((time-2.42)/3,0,1);
            double push=tension*(1.55*Ease(duel/.16)+.3*Math.Sin(duel*Math.PI*4))*ClackArtScale;
            int frame=(int)Math.Round(step*12/Math.PI)%24;
            BlackLayer(d,tension>.70?26:2+frame,x+push,y);
            d.Pop();
        }
        d.Pop();
    }
    private const string TorsoPath="M 68,101 C 66,116 45,124 49,148 C 49,160 63,166 91,165 L 119,165 Q 139,162 137,143 L 132,103 Z";
    private static readonly RadialGradientBrush[] BeanCheekFur={
        CheekFur("#FCF1E4",Coat(0),"#E7D5C1"),
        CheekFur("#5A535C",Coat(1),"#3C373F"),
        CheekFur("#9C8E80",Coat(2),"#4A4038")
    };
    private static RadialGradientBrush CheekFur(string light,string baseColor,string shadow){
        var b=new RadialGradientBrush{Center=new Point(.43,.39),GradientOrigin=new Point(.41,.34),RadiusX=.70,RadiusY=.78};
        b.GradientStops.Add(new GradientStop(((SolidColorBrush)B(light)).Color,0));
        b.GradientStops.Add(new GradientStop(((SolidColorBrush)B(baseColor)).Color,.62));
        b.GradientStops.Add(new GradientStop(((SolidColorBrush)B(shadow)).Color,1));b.Freeze();return b;
    }
    private static Transform FacePlane(double anchor,double depth,double width,double yaw,double heightOffset=0){
        double projected=103+(anchor-103)*Math.Cos(yaw)+depth*Math.Sin(yaw);
        return new MatrixTransform(width,0,0,1,projected-anchor*width,heightOffset);
    }
    private static void CrownBetweenEars(DrawingContext d,Transform left,Transform right){
        // Continue the forehead outline only across the gaps between the ear bases.
        double l=left.Transform(new Point(62,50)).X,r=left.Transform(new Point(93,50)).X;
        double l2=right.Transform(new Point(107,50)).X,r2=right.Transform(new Point(138,50)).X;
        var gaps=new GeometryGroup();
        gaps.Children.Add(new RectangleGeometry(new Rect(0,40,l,20)));
        if(l2>r)gaps.Children.Add(new RectangleGeometry(new Rect(r,40,l2-r,20)));
        gaps.Children.Add(new RectangleGeometry(new Rect(Math.Max(r,r2),40,200-Math.Max(r,r2),20)));
        d.PushClip(gaps);
        Shape(d,"M 61,51 Q 78,47 93,49 Q 100,51 107,49 Q 123,47 140,52",null,Ink,2.35);
        d.Pop();
    }
    private void DrawCat(DrawingContext d,int c,double center,double rise,double lean,double reaching,bool joinedTorso=false,double yaw=0,double walk=0,bool trackCursor=false) {
        string coat=Coat(c),mark=PointColor(c);
        d.PushTransform(new TranslateTransform(center-100,9-rise));

        if(!joinedTorso){
            Shape(d,TorsoPath,coat,Ink,2);
            Oval(d,66,153,17,8.5,c==2?TabbyWhite:mark,Ink,1.6);
        }
        d.PushTransform(new TranslateTransform(0,Nod.Value));
        d.PushTransform(new RotateTransform(lean,103,101));
        double sn=Math.Sin(yaw),cs=Math.Cos(yaw);
        double skullWidth=Math.Sqrt(cs*cs+.65*sn*sn);
        d.PushTransform(new ScaleTransform(skullWidth,1,103,84));
        double earYaw=yaw*.78;
        var leftEarPlane=FacePlane(81,-20,.80+.20*cs+.11*sn,earYaw,-sn*3.8);
        var rightEarPlane=FacePlane(117,-20,.80+.20*cs-.11*sn,earYaw,sn*3.8);
        d.PushTransform(leftEarPlane);
        d.PushTransform(new RotateTransform(BeanEarAngle(-1),81,54));
        Shape(d,"M 60,59 C 66,42 74,14 82,10 C 88,7 91,31 93,51 Z",mark,Ink,2.2);
        Shape(d,"M 69,43 l 3,7 M 77,41 l 2,8",null,Ink,1.25);
        d.Pop();d.Pop();
        d.PushTransform(rightEarPlane);
        d.PushTransform(new RotateTransform(BeanEarAngle(1),117,53));
        Shape(d,"M 106,51 C 109,34 112,11 119,10 C 126,9 135,35 141,58 Z",mark,Ink,2.2);
        Shape(d,"M 115,40 l -1,8 M 121,43 l -2,7",null,Ink,1.25);d.Pop();d.Pop();
        // The exposed cheek contour meets the ears without an ink line across their bases.
        const string cheeks="M 140,52 C 157,57 166,69 166,84 C 166,99 156,108 141,113 C 130,116 118,117 102,117 C 85,117 71,117 59,112 C 44,108 36,99 36,83 C 36,68 46,56 61,51";
        const string face=cheeks+" Q 78,47 93,49 Q 100,51 107,49 Q 123,47 140,52 Z";
        var outline=GetShape(face);
        d.DrawGeometry(BeanCheekFur[c],null,outline);
        Shape(d,cheeks,null,Ink,2.35);
        CrownBetweenEars(d,leftEarPlane,rightEarPlane);
        if(c==0){
            d.PushClip(outline);d.PushTransform(FacePlane(102,51-25*walk,.40+.60*cs,yaw,1.8*sn*sn));
            Shape(d,"M 75,80 C 77,69 88,62 101,62 C 115,62 127,70 129,82 C 127,94 117,99 103,100 C 88,100 76,92 75,80 Z",mark,null,0);
            d.Pop();d.Pop();
        }
        if(c==2){
            d.PushClip(outline);
            d.PushTransform(FacePlane(103,16,.84+.16*cs,yaw));
            Shape(d,"M 95,66 L 99,50 L 103,62 L 107,50 L 111,66",null,TabbyStripe,2.5);
            //Shape(d,"M 54,72 Q 66,82 58,96 M 152,72 Q 140,82 148,96",null,TabbyStripe,2.3);
            Shape(d,"M 93,70 C 86,82 74,96 68,110 C 76,120 90,121 103,119 C 116,121 130,120 138,110 C 132,96 120,82 113,70 C 107,62 99,62 93,70 Z",TabbyWhite,null,0);
            Shape(d,"M 97,94 L 109,94 L 103,104 Z","#E7A397",null,0);
            d.Pop();d.Pop();
            d.PushTransform(FacePlane(103,16,.84+.16*cs,yaw));
            Shape(d,"M 70,102 l -24,-7 M 72,108 l -26,1 M 74,114 l -22,9 M 136,102 l 24,-7 M 134,108 l 26,1 M 132,114 l 22,9",null,TabbyWhite,1.2);
            d.Pop();
        }
        d.PushTransform(FacePlane(101,7,.86+.14*cs,yaw));
        if(c!=2)Shape(d,"M 51,49 l -3,-5 M 55,47 l -2,-5 M 147,47 l 2,-5 M 152,49 l 3,-5",null,Ink,1.35);
        d.Pop();
        bool happy=Mood=="开心",angry=Mood=="生气";
        double gaze=(trackCursor?PupilGazeX:Gaze.Value)*.72;
        double eyeHeight=trackCursor?PupilGazeY:VerticalLook.Value;
        bool cheer=Expression==Pastime.Celebrate,closed=!angry && (Lid.Value>.88 && !happy || CheekRub>.76 && Lid.Value>.80);
        {
            d.PushTransform(new ScaleTransform(1,cheer || closed?1:angry?.82:1-.76*Lid.Value,103,78));
            for(int i=0;i<2;i++){
                double x=i==0?78:128,y=79;
                int side=i==0?-1:1;
                double eyeWidth=Clamp(cs-side*.62*sn,0,1.04);
                eyeWidth+=(1-.12*(1-cs)-side*.09*sn-eyeWidth)*walk;
                if(eyeWidth<=.001)continue;
                d.PushTransform(FacePlane(x,39-15*walk,eyeWidth,yaw,side*sn*2));
                if(cheer || closed){
                    string lidInk=c==1?"#B7A9AB":Ink;
                    if(cheer)Shape(d,i==0?"M 69,70 L 88,79 69,87":"M 136,70 L 117,79 136,87",null,lidInk,2.4);
                    else Shape(d,i==0?"M 64,76 C 67,91 89,91 95,76":"M 110,76 C 115,91 136,91 141,76",null,lidInk,2.2);
                    d.Pop();continue;
                }
                Eye(d,x,y,gaze,c,eyeHeight,Pupil.Value);
                StickerEyes(d,x+gaze*.65,y+eyeHeight*.55,1);
                if(happy){
                    Oval(d,x-4+gaze*.8,y-8+eyeHeight*.8,4.1,5,"#FFF8E8",null,0);
                    Oval(d,x+5+gaze*.8,y+3+eyeHeight*.8,2.1,2.1,"#FFF8E8",null,0);
                }
                d.Pop();
            }
            if(angry){
                Shape(d,"M 60,64 L 100,71 Q 80,68 60,69 Z",coat,null,0);
                Shape(d,"M 106,71 L 146,64 L 146,69 Q 126,68 106,71 Z",coat,null,0);
                Shape(d,"M 63,68 Q 80,67 97,71 M 109,71 Q 126,67 143,68",null,Ink,1.8);
            }
            d.Pop();
        }
        if(happy){
            Oval(d,56,93,7,3.5,"#E8B7A8",null,0);Oval(d,147,89,7,3.5,"#E8B7A8",null,0);
            if(playfulFace==0)Shape(d,"M 148,47 l 2,-6 2,5 4,1 -4,2 -1,4 -2,-4 -4,-1 Z","#F7CC77",null,0);
        }
        d.Pop();d.Pop();d.Pop();d.Pop();
    }
    private static void Eye(DrawingContext d,double x,double y,double shift,int breed,double vertical=0,double dilation=1) {
        Oval(d,x,y,19,19.5,breed==1?"#C1D1AA":breed==2?"#D0CB6A":"#C3E0DC",Ink,1.7);
        d.PushClip(new EllipseGeometry(new Point(x,y),18.2,18.6));
        Oval(d,x+shift,y-2+vertical,14.2*dilation,15.3*dilation,"#171316",null,0);
        d.Pop();
    }
    private static readonly Lazy<BitmapSource> blackAtlas=new Lazy<BitmapSource>(()=> {
        using(var resource=typeof(Scene).Assembly.GetManifestResourceStream("clack-black.png")) {
            var bitmap=new BitmapImage();bitmap.BeginInit();bitmap.CacheOption=BitmapCacheOption.OnLoad;
            bitmap.StreamSource=resource;bitmap.EndInit();bitmap.Freeze();return bitmap;
        }
    });
    private static readonly BitmapSource[] blackTiles=new BitmapSource[105];
    private void BlackFace(DrawingContext d){
        int left=46+(int)Math.Round((Clamp(-BeanEarAngle(-1),-12,32)+12)/2);
        int right=46+(int)Math.Round((Clamp(BeanEarAngle(1),-12,32)+12)/2);
        if(left==right){BlackLayer(d,left,171,160);return;}
        // Both frames share the crown, muzzle and whiskers. Overlap the
        // unchanged middle strip so fractional display scales have no seam.
        d.PushClip(new RectangleGeometry(new Rect(0,0,172,H)));BlackLayer(d,left,171,160);d.Pop();
        d.PushClip(new RectangleGeometry(new Rect(171,0,W-171,H)));BlackLayer(d,right,171,160);d.Pop();
    }
    private const double ClackArtScale=.54;
    private static void BlackLayer(DrawingContext d,int tileId,double center,double baseY) {
        var tile=blackTiles[tileId];
        if(tile==null) {
            tile=new CroppedBitmap(blackAtlas.Value,new Int32Rect((tileId%7)*380,(tileId/7)*370,380,370));
            tile.Freeze();blackTiles[tileId]=tile;
        }
        const double scale=ClackArtScale;
        d.DrawImage(tile,new Rect(center+(50-231)*scale,baseY+(34-330)*scale,380*scale,370*scale));
    }
}
}
