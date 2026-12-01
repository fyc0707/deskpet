using System;
using System.Windows;
using System.Windows.Media;

namespace AzukiDesk {
internal sealed partial class Scene {
    private const double BeanScale=.775, BlackScale=.955;
    private readonly Spring weight=new Spring(),bow=new Spring(),sway=new Spring();
    private readonly Spring tailLag=new Spring();
    private double FloorOffset {get{return (Pref.Breed==3?-6:-14)*floorPose.Value;}}
    internal Matrix BodyMatrix {
        get {
            var m=Matrix.Identity;double k=Pref.Breed==3?BlackScale:BeanScale;
            if(OriginalClack){
                m.ScaleAt(k,k,171,158);
                m.Translate(0,FloorOffset);
                return m;
            }
            double cycle=Pref.Breed==3?(Now/3.82+.39)%1:(Now/3.4)%1;
            double breath=Pref.Reduced || Pref.Paused?0:Ease(cycle/.36)*(1-Ease((cycle-.38)/.62));
            m.ScaleAt(k*(1+.003*breath+storyWidth.Value),k*(1+.012*breath+.019*RubBreath+storyHeight.Value),171,158);m.RotateAt(sway.Value+storyLean.Value,171,158);
            m.Translate(weight.Value,bow.Value+FloorOffset);return m;
        }
    }
    private void UpdateWeight(double dt){
        double direction=-Grip.Value,down=Grip.Value*3;
        double total=Grip.Value>0?.6:0;
        for(int i=0;i<2;i++){
            var l=Limbs[i];if(!l.Busy(Now))continue;
            double x=l.Cap==null?l.Rest.X:KeyCenter(l.Cap).X;
            direction+=Clamp((x-171)/72,-1,1)*.95;total+=.75;
            down+=3+Math.Max(0,l.Y.Value-165)*.13;
        }
        if(total>1)direction/=total;
        if(ActionNow==Pastime.KickCup)direction+=.53*Accent(Elapsed,.25,.50,.65)-.82*Kick;
        if(ActionNow==Pastime.Push)direction+=.78*Envelope(.4,1.5,.8);
        if(ActionNow==Pastime.Sip)direction+=.55*Envelope(.4,3.7,.65);
        var toy=CurrentToy;
        if(toy!=null)direction+=Clamp((ToyPosition(toy).X-171)/95,-.65,.65)*Envelope(.45,3.65,.75);
        if(Flying)direction+=Clamp((FlyingTarget.X-171)/100,-.5,.5);
        if(ActionNow==Pastime.Sniff)direction+=.48*Envelope(.55,2.2,.8);
        if(ActionNow==Pastime.Knead && !Pref.Reduced)
            direction+=(FullBeanMotion?.40:.22)*Math.Sin(2*Math.PI*(Phase/.84-.10))*Envelope(.45,2.55,.42);
        if(ActionNow==Pastime.Stretch && !Pref.Reduced)
            down+=5*Stretch-2*Ease((Phase-2.35)/.25)*(1-Ease((Phase-2.60)/.38));
        double bounce=ActionNow==Pastime.Celebrate && !Pref.Reduced?-4*Math.Abs(Math.Sin(Phase*5))*Envelope(.4,3.5,.5):0;
        double rest=ActionNow==Pastime.Flopped?7*Envelope(.8,3.2,.8):0;
        double beat=ListeningToMusic && !Pref.Reduced?Math.Sin(Phase*5.5):0;
        double keyAge=Now-LastKey;
        // A slight preload, a heavier downbeat at key contact, then a smaller rebound.
        double impact=AnimateDetails?(-1.6*Accent(keyAge,0,.035,.045)
            +(Clack?5.8:4.4)*Accent(keyAge,.052,.053,.12)
            -1.9*Accent(keyAge,.16,.07,.18)):0;
        double shift=Clamp(direction,-1,1)*11-Grip.Value*11;
        double dip=Math.Min(7,down)+impact+beat*.9+bounce+rest;
        Vector adjustment=new Vector();int reaching=0;
        for(int i=0;i<2;i++){
            var limb=Limbs[i];Point aim;
            if(limb.Busy(Now) && limb.Cap!=null)aim=KeyCenter(limb.Cap);
            else if(i==0 && Grip.Value>.7)aim=new Point(MouseX,MouseY-3);
            else continue;
            var baseJoint=Shoulder(i)+new Vector(shift-weight.Value,dip-bow.Value);
            Vector travel=aim-baseJoint;double span=travel.Length,limit=Pref.Breed==3?76:62;
            if(span>limit)adjustment+=travel*(1-limit/span);
            reaching++;
        }
        if(reaching>0){shift+=adjustment.X/reaching;dip+=adjustment.Y/reaching;}
        weight.Follow(shift,15,dt);
        sway.Follow(Clamp(direction,-1,1)*(Clack?18:15)+beat*2.4,Clack?14:13,dt);
        bow.Follow(dip,Clack?23:20,dt);
        tailLag.Follow(sway.Value,7,dt);
    }
    private const string BlackRim="#C3C8CD";

    // Side reaches move the original contour points from the neck down.
    // The bottom of the torso stays planted and the head keeps its volume.
    private Point ClackTrunkPoint(double x,double y){
        double upper=Clamp((312-y)/186,0,1);
        double weight=upper*(.8+.2*upper);
        return ClackPoint(x+clackTrunkX*weight,y+(clackTrunkY+clackBreath)*weight);
    }
    private Vector ClackHeadOffset {get{
        return new Vector((clackHeadX+clackTurn*1.35)*ClackArtScale,
            (clackHeadY+VerticalLook.Value*.65+clackBreath)*ClackArtScale);
    }}
    private Matrix ClackHeadMatrix {
        get {
            var transform=Matrix.Identity;
            Point pivot=ClackPoint(231,126);
            transform.RotateAt(Tilt.Value,pivot.X,pivot.Y);
            var offset=ClackHeadOffset;
            transform.Translate(offset.X,offset.Y);
            return transform;
        }
    }
    private void DrawClackTorso(DrawingContext d){
        var outline=new StreamGeometry();
        var head=ClackHeadOffset;
        using(var g=outline.Open()){
            g.BeginFigure(ClackPoint(190,148)+head,true,true);
            g.BezierTo(ClackTrunkPoint(185,183),ClackTrunkPoint(169,216),ClackTrunkPoint(163,254),true,true);
            g.BezierTo(ClackTrunkPoint(158,277),ClackTrunkPoint(161,302),ClackPoint(175,314),true,true);
            g.BezierTo(ClackPoint(172,319.5),ClackPoint(172.75,324.25),ClackPoint(175.5,327.25),true,true);
            g.BezierTo(ClackPoint(178.25,330.25),ClackPoint(183,331.5),ClackPoint(188,330),true,true);
            g.BezierTo(ClackPoint(192.67,329.33),ClackPoint(194.67,326.67),ClackPoint(194,322),true,true);
            g.BezierTo(ClackPoint(209,326),ClackPoint(249,326),ClackPoint(265,322),true,true);
            g.BezierTo(ClackPoint(264.5,327),ClackPoint(267.25,330),ClackPoint(271,330.875),true,true);
            g.BezierTo(ClackPoint(274.75,331.75),ClackPoint(279.5,330.5),ClackPoint(283,327),true,true);
            g.BezierTo(ClackPoint(286.33,324.33),ClackPoint(286.67,320.33),ClackPoint(284,315),true,true);
            g.BezierTo(ClackTrunkPoint(304,295),ClackTrunkPoint(304,260),ClackTrunkPoint(294,229),true,true);
            g.BezierTo(ClackTrunkPoint(288,209),ClackTrunkPoint(277,176),ClackPoint(271,148)+head,true,true);
        }
        d.DrawGeometry(null,P(BlackRim,2.8),outline);
        d.DrawGeometry(B(Coat(3)),P("#333036",.55),outline);
    }
    // The seated torso leans slightly left. Both sockets sit just inside its
    // side contours at the height where the neck opens into the shoulders.
    private static Point DouniShoulder(int side){return new Point(168+side*33,128);}
    private Point Shoulder(int index){
        bool black=Pref.Breed==3;
        int side=index==0?-1:1;
        // Clack's neutral arm roots are (200,211) and (265,211) about its
        // (231,330) anchor. Use the torso sprite's scale before applying its pose.
        Point socket=black?new Point(171+(side<0?-31:34)*ClackArtScale,160-119*ClackArtScale):DouniShoulder(side);
        if(OriginalClack)socket=ClackTrunkPoint(side<0?200:265,211);
        if(!black)socket.Y+=3*HeadsetGrip;
        var root=BodyMatrix.Transform(socket);
        return root+new Vector(0,Duck.Value);
    }
    internal Point PawContact(int index){
        int side=index==0?-1:1;
        Point shoulder=Shoulder(index);
        var target=new Point(Limbs[index].X.Value,Limbs[index].Y.Value);
        double hold=HeadsetGrip;
        if(hold>0){
            Point rim=HeadphoneCup(side)+new Vector(side*3,5);
            target+=(rim-target)*hold;
        }
        Vector reach=target-shoulder;
        double max=Pref.Breed==3?(OriginalClack?105+Math.Max(0,Pref.KeyboardScale-100)*1.60:81)+30*hold:64+12*hold;
        if(reach.Length>max){reach.Normalize();reach*=max;}
        return shoulder+reach;
    }
    internal double MouseContactError(){return (PawContact(0)-new Point(MouseX,MouseY-3)).Length;}
    private sealed class DouniArm {
        internal Geometry Skin,ShoulderBlend,RaisedForearm;
        internal Brush Fur;
        internal Pen FrontEdge;
        internal Point Wrist;
        internal double Rotation;
    }
    private DouniArm DouniForeleg(int index){
        // Start inside the ribcage; the visible shoulder is where the two
        // silhouettes meet, independent of the direction the paw is pointing.
        Point chest=BodyMatrix.Transform(new Point(171,136))+new Vector(0,Duck.Value);
        return DouniForeleg(index==0?-1:1,Shoulder(index),PawContact(index),chest,BodyMatrix,Pref.Breed);
    }
    private static DouniArm DouniForeleg(int side,Point shoulder,Point pad,Point chest,Matrix body,int breed,double profile=0){
        Point root=shoulder+(chest-shoulder)*(.045+.255*profile);
        Vector travel=pad-root;
        double length=travel.Length;
        if(length<1)return null;
        Vector axis=travel/length,normal=new Vector(-axis.Y,axis.X);
        double lift=Ease((.42-axis.Y)/1.25);
        Vector bend=new Vector(side*(4+5*profile+18*lift),5+8*lift);
        double lateral=Clamp(Vector.Multiply(bend,normal),-.4*length,.4*length);
        Point elbow=root+.5*travel+lateral*normal;
        Vector lower=pad-elbow;lower.Normalize();
        double width=(9.6-1.7*profile)*(.83+.17*Ease(length/25));
        Point wrist=pad-lower*Math.Min(width*.48,length*.2);
        Point upperGuide=root+(elbow-root)*(2.0/3.0);
        Point lowerGuide=wrist+(elbow-wrist)*(2.0/3.0);
        // Let the upper arm drop along the flank before the forearm turns
        // toward a distant key or back up to the face.
        upperGuide+=new Vector(0,Math.Min(7,length*.22)*(1-profile)*(1-Math.Max(0,axis.Y)));
        const int steps=20;
        var near=new Point[steps+1];var far=new Point[steps+1];
        for(int i=0;i<=steps;i++){
            double t=i/(double)steps;
            Point a=root+(upperGuide-root)*t,b=upperGuide+(lowerGuide-upperGuide)*t,c=lowerGuide+(wrist-lowerGuide)*t;
            Point ab=a+(b-a)*t,bc=b+(c-b)*t;
            Point center=ab+(bc-ab)*t;
            Vector tangent=bc-ab;
            if(tangent.LengthSquared<1e-8)tangent=axis;
            tangent.Normalize();
            Vector cross=new Vector(-tangent.Y,tangent.X);
            double radius=width*(.87+.13*Ease(t/.55));
            near[i]=center+cross*radius;far[i]=center-cross*radius;
        }
        var skin=new StreamGeometry();
        using(var g=skin.Open()){
            g.BeginFigure(near[0],true,true);
            for(int i=1;i<=steps;i++)g.LineTo(near[i],true,true);
            g.BezierTo(near[steps]+lower*width*1.1,far[steps]+lower*width*1.1,far[steps],true,true);
            for(int i=steps-1;i>=0;i--)g.LineTo(far[i],true,true);
            Vector back=root-upperGuide;
            if(back.LengthSquared<1e-8)back=-axis;
            back.Normalize();
            g.BezierTo(far[0]+back*width,near[0]+back*width,near[0],true,true);
        }
        // Blend the flank into the outer arm rail behind the head. The curve
        // leaves the collar under the cheek and arrives tangent to the limb.
        var rail=side<0?near:far;
        const int join=8;
        Vector down=body.Transform(new Vector(0,1));
        Vector outward=body.Transform(new Vector(side,0));
        Point collar=shoulder-22*down-5*outward;
        Point contact=rail[join];
        Vector along=rail[join+1]-rail[join-1];
        if(along.LengthSquared<1e-8)along=axis;
        along.Normalize();
        double handle=Math.Min(11,(contact-collar).Length*.35);
        var blend=new StreamGeometry();
        using(var g=blend.Open()){
            g.BeginFigure(collar,true,true);
            g.BezierTo(collar+down*handle+outward*(handle*.45),contact-along*handle,contact,true,true);
            g.LineTo(root,true,true);g.LineTo(collar-outward*8,true,true);
        }
        var fur=new LinearGradientBrush {MappingMode=BrushMappingMode.Absolute,StartPoint=root,EndPoint=pad};
        if(breed==2){
            fur.GradientStops.Add(new GradientStop(((SolidColorBrush)B(Coat(2))).Color,0));
            fur.GradientStops.Add(new GradientStop(((SolidColorBrush)B(TabbyStripe)).Color,.58));
            fur.GradientStops.Add(new GradientStop(((SolidColorBrush)B(Coat(2))).Color,.70));
            fur.GradientStops.Add(new GradientStop(((SolidColorBrush)B(TabbyWhite)).Color,.84));
        }else{
            fur.GradientStops.Add(new GradientStop(((SolidColorBrush)B(Coat(breed))).Color,.24));
            fur.GradientStops.Add(new GradientStop(((SolidColorBrush)B(PointColor(breed))).Color,.84));
        }
        var edge=new LinearGradientBrush {MappingMode=BrushMappingMode.Absolute,StartPoint=root,EndPoint=pad};
        edge.GradientStops.Add(new GradientStop(Colors.Transparent,.14));
        edge.GradientStops.Add(new GradientStop(((SolidColorBrush)B(Ink)).Color,.44));
        StreamGeometry raised=null;
        if(pad.Y<shoulder.Y){
            raised=new StreamGeometry();
            using(var g=raised.Open()){
                int seam=2+(int)Math.Round(4*Ease((pad.Y-shoulder.Y+20)/20));
                g.BeginFigure(near[seam],true,true);
                for(int i=seam+1;i<=steps;i++)g.LineTo(near[i],true,true);
                g.BezierTo(near[steps]+lower*width*1.1,far[steps]+lower*width*1.1,far[steps],true,true);
                for(int i=steps-1;i>=seam;i--)g.LineTo(far[i],true,true);
            }
        }
        return new DouniArm{Skin=skin,ShoulderBlend=blend,Fur=fur,RaisedForearm=raised,FrontEdge=new Pen(edge,1.35){LineJoin=PenLineJoin.Round},
            Wrist=wrist,Rotation=Math.Atan2(-lower.X,lower.Y)*180/Math.PI};
    }
    // Start at the same upper shoulder and trace the same six segments as
    // TorsoPath. This gives the handover the exact resting contour at zero yaw.
    private static Geometry DouniTrunk(double heading,double u){
        var shape=new StreamGeometry();
        Func<double,double,double,double,Point> pt=(x,y,sx,sy)=>new Point(
            x+(sx-x)*u-4*heading,y+(sy-y)*u+(sx-100)*heading*.035);
        using(var g=shape.Open()){
            g.BeginFigure(pt(68,101,65,99),true,true);
            g.BezierTo(pt(66,116,49,106),pt(45,124,48,130),pt(49,148,60,140),true,true);
            g.BezierTo(pt(49,160,68,147),pt(63,166,80,148),pt(91,165,95,148),true,true);
            g.BezierTo(pt(100,165,105,148),pt(110,165,116,148),pt(119,165,125,145),true,true);
            g.QuadraticBezierTo(pt(139,162,146,140),pt(137,143,145,121),true,true);
            g.BezierTo(pt(137,143,145,110),pt(132,103,139,101),pt(132,103,130,98),true,true);
            g.BezierTo(pt(132,103,112,91),pt(68,101,82,91),pt(68,101,65,99),true,true);
        }
        return shape;
    }
    private void DouniBody(DrawingContext d,Matrix body,DouniArm[] arms,double duck,int breed,double heading=0,bool atKeyboard=false,double walking=0){
        // Ink all silhouettes first, then paint their interiors. This erases
        // internal borders at the arm sockets without tracing a shoulder cap.
        var torsoMatrix=Matrix.Identity;torsoMatrix.Translate(71,9);torsoMatrix.Append(body);
        torsoMatrix.Translate(0,duck);
        var transform=new MatrixTransform(torsoMatrix);
        d.PushTransform(transform);
        double heel=1-walking;
        if(heel>0){
            Oval(d,66+12*(1-heel),153-8*(1-heel),17*heel,8.5*heel,PawColor(breed),Ink,1.6);
        }
        var torso=walking==0?GetShape(TorsoPath):DouniTrunk(heading,walking);
        d.DrawGeometry(B(Coat(breed)),P(Ink,2),torso);d.Pop();
        var pen=P(Ink,1.35);
        var coat=B(Coat(breed));
        foreach(var arm in arms)if(arm!=null){
            d.DrawGeometry(coat,pen,arm.ShoulderBlend);
            d.DrawGeometry(arm.Fur,pen,arm.Skin);
        }
        d.PushTransform(transform);d.DrawGeometry(B(Coat(breed)),null,torso);
        if(breed==2){
            d.PushClip(torso);d.PushTransform(new TranslateTransform(24*heading,0));
            Shape(d,"M 58,110 Q 74,102 88,116 M 62,124 Q 78,116 90,136 M 56,140 Q 74,130 88,154 M 128,108 Q 118,118 126,134 M 124,124 Q 112,132 118,150 M 132,138 Q 116,148 122,162",null,TabbyStripe,3.1);
            Shape(d,"M 90,106 C 76,116 70,134 78,154 C 86,164 118,164 126,152 C 134,136 126,116 112,106 C 104,100 98,100 90,106 Z",TabbyWhite,null,0);
            d.Pop();d.Pop();
        }
        d.Pop();
        foreach(var arm in arms)if(arm!=null)d.DrawGeometry(coat,null,arm.ShoulderBlend);
        // The shell, including its outline, is behind the full reaching arms.
        // Put the desk here while the head can still cover the shoulder sockets.
        if(atKeyboard)DrawInputDevices(d,true);
        foreach(var arm in arms)if(arm!=null)d.DrawGeometry(arm.Fur,arm.FrontEdge,arm.Skin);
    }
    private void DouniFrontPaw(DrawingContext d,DouniArm arm,int side){
        if(arm==null)return;
        // Restore paws over props; include the whole shell stroke during a handover.
        double lip=KeyboardMatrix.Transform(new Point(0,155-KeyboardOutline/2)).Y-2;
        if(arm.RaisedForearm!=null){
            d.PushClip(arm.RaisedForearm);d.DrawGeometry(arm.Fur,arm.FrontEdge,arm.Skin);d.Pop();
        }
        d.PushClip(new RectangleGeometry(new Rect(0,lip,W,H-lip)));
        d.DrawGeometry(arm.Fur,arm.FrontEdge,arm.Skin);d.Pop();
        d.PushTransform(new TranslateTransform(arm.Wrist.X,arm.Wrist.Y));
        d.PushTransform(new RotateTransform(arm.Rotation));
        if(ActionNow==Pastime.HighFive && interestSide==side || ActionNow==Pastime.NobekoPalm && side>0)FootPads(d,false);
        else Shape(d,"M -3,4 Q -3.3,2.7 -3,1.8 M 2,4.6 Q 1.7,3 2,2",null,Ink,.8);
        d.Pop();d.Pop();
    }
    // Clack 0.2.32 drawArm: two quadratic rails and one rounded toe.
    // Its mouse pose also bends the elbow and widens the last part of the paw.
    private void ClackForeleg(DrawingContext d,int side,Point shoulder,Point pad){
        const double unit=ClackArtScale*BlackScale;
        Vector reach=pad-shoulder;
        if(reach.Length<1)return;
        double lift=Clamp((159-pad.Y)/(48*unit),0,1);
        Point mid=shoulder+.5*reach;
        Point control=mid+new Vector(side*(4+20*lift)*unit,(9+27*lift)*unit);
        double grip=side<0?Clamp(Grip.Value/.85,0,1)*Clamp((-reach.X/unit-8)/42,0,1):0;
        if(grip>0){
            double arc=.26*Math.Sqrt(Math.Max(0,98*98*unit*unit-reach.LengthSquared*.25));
            Point mouseBend=mid+new Vector(-reach.Y,reach.X)*(arc/reach.Length);
            control+=(mouseBend-control)*grip;
        }
        Vector upper=control-shoulder,lower=pad-control;
        if(upper.Length<.01 || lower.Length<.01)return;
        upper.Normalize();lower.Normalize();
        Vector u=new Vector(-upper.Y,upper.X),v=new Vector(-lower.Y,lower.X);
        double rootWidth=(15+7*grip)*unit,wristWidth=10.2*unit;
        Vector bend=(u+v)*((6.5+1.2*grip)*unit);
        // Clack measures from the wrist; our input rig tracks the toe on the key.
        double toe=Math.Min(14*unit,reach.Length*.34);
        Point wrist=pad-lower*(.75*toe);
        var arm=new StreamGeometry();
        using(var g=arm.Open()){
            g.BeginFigure(shoulder+u*rootWidth,true,true);
            g.QuadraticBezierTo(control+bend,wrist+v*wristWidth,true,true);
            g.BezierTo(wrist+v*wristWidth+lower*toe,wrist-v*wristWidth+lower*toe,wrist-v*wristWidth,true,true);
            g.QuadraticBezierTo(control-bend,shoulder-u*rootWidth,true,true);
        }
        // A separate rounded palm merges with the arm as the mouse is gripped.
        StreamGeometry palm=null;
        if(grip>.001){
            double width=(10.2+2*grip)*unit;
            Point basePoint=wrist-lower*(31*unit*grip);
            Point knuckle=wrist-lower*(5*unit*grip);
            palm=new StreamGeometry();
            using(var g=palm.Open()){
                g.BeginFigure(basePoint+v*(8*unit),true,true);
                g.BezierTo(basePoint+lower*(13*unit*grip)+v*(8*unit),knuckle-lower*(8*unit*grip)+v*width,knuckle+v*width,true,true);
                g.LineTo(wrist+v*width,true,true);
                g.BezierTo(wrist+lower*toe+v*width,wrist+lower*toe-v*width,wrist-v*width,true,true);
                g.LineTo(knuckle-v*width,true,true);
                g.BezierTo(knuckle-lower*(8*unit*grip)-v*width,basePoint+lower*(13*unit*grip)-v*(8*unit),basePoint-v*(8*unit),true,true);
            }
        }
        var edge=new LinearGradientBrush{MappingMode=BrushMappingMode.Absolute,StartPoint=shoulder,EndPoint=pad};
        edge.GradientStops.Add(new GradientStop(Colors.Transparent,.20));
        edge.GradientStops.Add(new GradientStop(((SolidColorBrush)B(BlackRim)).Color,.54));
        var outline=new Pen(edge,3.6*unit){LineJoin=PenLineJoin.Round};
        var fur=B(Coat(3));
        d.DrawGeometry(null,outline,arm);
        if(palm!=null)d.DrawGeometry(null,outline,palm);
        d.DrawGeometry(fur,null,arm);
        if(palm!=null)d.DrawGeometry(fur,null,palm);
        if(ActionNow==Pastime.HighFive && interestSide==side){
            d.PushTransform(new TranslateTransform(wrist.X,wrist.Y));
            d.PushTransform(new RotateTransform(Math.Atan2(-lower.X,lower.Y)*180/Math.PI));
            FootPads(d,true);d.Pop();d.Pop();
        }
    }
    private void HindFoot(DrawingContext d,Point hip,Limb leg){
        double work=leg.Contact.Value;
        if(work<.035)return;
        Point toe=new Point(leg.X.Value,leg.Y.Value);
        Vector delta=toe-hip;
        if(delta.Length>32){delta.Normalize();delta*=32;}
        Point foot=hip+delta*work;
        Vector axis=foot-hip;
        if(axis.Length<1)return;
        axis.Normalize();
        Vector normal=new Vector(-axis.Y,axis.X);
        Point knee=hip+(foot-hip)*.44+new Vector(5,2);
        var legShape=new StreamGeometry();
        using(var g=legShape.Open()){
            g.BeginFigure(hip+normal*6,true,true);
            g.QuadraticBezierTo(knee+normal*8,foot+normal*4.7,true,true);
            g.LineTo(foot-normal*4.7,false,true);
            g.QuadraticBezierTo(knee-normal*7,hip-normal*6,true,true);
        }
        string edge=Pref.Breed==3?BlackRim:Ink;
        d.DrawGeometry(B(Coat(Pref.Breed)),P(edge,1.2),legShape);
        Oval(d,foot.X,foot.Y,7.8*Ease(work),5.2*Ease(work),PawColor(Pref.Breed),edge,1.2);
    }
}
}
