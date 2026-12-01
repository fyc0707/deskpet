using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Xml.Serialization;

namespace AzukiDesk {
internal sealed partial class Scene {
    internal BitmapSource TrayPortrait(int size){
        var visual=new DrawingVisual();
        using(var d=visual.RenderOpen()){
            double scale=size/142.0;
            d.PushTransform(new ScaleTransform(scale,scale));
            d.PushTransform(new TranslateTransform(-30,-3));
            DrawCat(d,0,100,9,0,0,true);
            d.Pop();d.Pop();
        }
        var bitmap=new RenderTargetBitmap(size,size,96,96,PixelFormats.Pbgra32);
        bitmap.Render(visual);
        return bitmap;
    }
    // An isolated foreground pass provides the expected fur pixels without desk ink.
    internal void ReferenceTypingArms(DrawingContext d){
        for(int i=0;i<2;i++){
            var arm=DouniForeleg(i);
            if(arm!=null)d.DrawGeometry(arm.Fur,null,arm.Skin);
        }
    }
    internal double KeyboardRearY {get{return KeyboardMatrix.Transform(new Point(0,155)).Y;}}
    internal Rect DrinkTestBounds {get{return new Rect(CupCenter.X-CupRadiusX,CupCenter.Y-CupRadiusY,2*CupRadiusX,2*CupRadiusY);}}
}
internal static class Verification {
    private static void Check(bool condition,string what) { if(!condition)throw new InvalidOperationException(what); }
    private static BitmapSource Render(Scene scene) {
        var sz=new Size(Scene.W,Scene.H);
        scene.Measure(sz);scene.Arrange(new Rect(sz));scene.InvalidateVisual();scene.UpdateLayout();
        var target=new RenderTargetBitmap(Scene.W*2,Scene.H*2,192,192,PixelFormats.Pbgra32);
        target.Render(scene);
        return target;
    }
    private static byte[] Data(BitmapSource bitmap) {
        var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bitmap));
        using(var stream=new MemoryStream()){ enc.Save(stream);return stream.ToArray(); }
    }
    private static byte[] IconDib(BitmapSource face){
        int n=face.PixelWidth,row=n*4,maskRow=((n+31)/32)*4;
        byte[] pixels=new byte[n*row],mask=new byte[n*maskRow];
        var straight=new FormatConvertedBitmap(face,PixelFormats.Bgra32,null,0);
        straight.CopyPixels(pixels,row,0);
        using(var stream=new MemoryStream())using(var b=new BinaryWriter(stream)){
            b.Write(40);b.Write(n);b.Write(n*2);b.Write((short)1);b.Write((short)32);
            b.Write(0);b.Write(n*row);b.Write(0);b.Write(0);b.Write(0);b.Write(0);
            for(int y=0;y<n;y++){
                int start=(n-1-y)*row;b.Write(pixels,start,row);
                for(int x=0;x<n;x++)if(pixels[start+4*x+3]==0)mask[y*maskRow+x/8]|=(byte)(128>>(x%8));
            }
            b.Write(mask);return stream.ToArray();
        }
    }
    internal static int Still(string path) {
        var scene=new Scene(new Preferences{Breed=2,DailyLife=false});
        scene.Restart(0);scene.Now=2;
        File.WriteAllBytes(path,Data(Render(scene)));
        return 0;
    }
    internal static void Preview(string path,bool life=false,bool pair=false) {
        var p=new Preferences{DailyLife=false};var scene=new Scene(p);scene.Restart(0);var gif=new GifBitmapEncoder();
        var size=new Size(Scene.W,Scene.H);
        for(int i=0;i<(pair?525:life?435:565);i++) {
            scene.Now=i*.04;
            if(pair){
                if(i==6)scene.BeginPastime(Pastime.Eager,scene.Now);
                if(i==75)scene.BeginPastime(Pastime.Teary,scene.Now);
                if(i==130)scene.ChangeCat(3);
                if(i>=275 && i<300 && i%4==0)scene.PointerPacket(-7,2,i==287?1:0,false,scene.Now);
                if(i>=320 && i<351 && i%4==0)scene.PressKey(i%8==0?65:13,"");
                if(i==355)scene.BeginPastime(Pastime.Celebrate,scene.Now);
                if(i==440)scene.BeginPastime(Pastime.Ponder,scene.Now);
            }else if(life){
                if(i>8 && i<42 && i%4==0)scene.PressKey(i%8==0?65:13,"");
                if(i==46)scene.Tap(scene.BodyMatrix.Transform(new Point(152,39)),scene.Now);
                if(i==89)scene.Tap(scene.BodyMatrix.Transform(new Point(219,98)),scene.Now);
                if(i==135)scene.BeginPastime(Pastime.Peek,scene.Now);
                if(i==280)scene.BeginPastime(Pastime.Firefly,scene.Now);
                if(i==394)scene.BeginPastime(Pastime.Knead,scene.Now);
            }else{
            if(i>=12 && i<52 && i%4==0){int[] codes={65,74,68,75};scene.PressKey(codes[(i/4)%4],"");}
            if(i==53)foreach(int vk in new[]{17,16,32,75})scene.ActivateKey(vk,"",true);
            if(i==74)foreach(int vk in new[]{17,16,32,75})scene.ReleaseKey(vk);
            if(i>=80 && i<100)scene.PointerPacket((int)(8*Math.Sin(i*.28)),3,i==94?1:0,false,scene.Now);
            if(i>=116 && i<140)scene.Stroke(new Point(168+15*Math.Sin(i*.5),104),scene.Now);
            if(i==142){scene.Greet(scene.Now);scene.Greet(scene.Now+.001);scene.Greet(scene.Now+.002);}
            if(i==175)scene.BeginPastime(Pastime.Headphones,scene.Now);
            if(i==234)scene.BeginPastime(Pastime.Sip,scene.Now);
            if(i==341)scene.BeginPastime(Pastime.Push,scene.Now);
            if(i==410)scene.ChangeCat(3);
            if(i==551 || i==558)scene.PressKey(i==551?65:74,"");
            }
            scene.ForgetKey();scene.Measure(size);scene.Arrange(new Rect(size));scene.InvalidateVisual();scene.UpdateLayout();
            var visual=new DrawingVisual();
            using(var dc=visual.RenderOpen()) {
                dc.DrawRectangle(new SolidColorBrush(pair && i>=130?Color.FromRgb(29,31,36):Color.FromRgb(232,225,211)),null,new Rect(size));
                dc.DrawImage(Render(scene),new Rect(size));
            }
            var target=new RenderTargetBitmap(Scene.W,Scene.H,96,96,PixelFormats.Pbgra32);target.Render(visual);
            var meta=new BitmapMetadata("gif");meta.SetQuery("/grctlext/Delay",(ushort)4);
            gif.Frames.Add(BitmapFrame.Create(target,null,meta,null));
        }
        // The Windows GIF encoder emits per-frame control blocks with a zero delay.
        // Set timing on the parsed control blocks and insert the standard loop extension.
        using(var raw=new MemoryStream()) {
            gif.Save(raw);byte[] bytes=raw.ToArray();
            int start=13+((bytes[10]&128)==0?0:3*(2<<(bytes[10]&7)));
            int pos=start, timed=0;
            while(pos<bytes.Length && bytes[pos]!=0x3b) {
                if(bytes[pos]==0x21) {
                    if(bytes[pos+1]==0xf9 && bytes[pos+2]==4){bytes[pos+4]=4;bytes[pos+5]=0;timed++;}
                    pos+=2;
                } else if(bytes[pos]==0x2c) {
                    int flags=bytes[pos+9]; pos+=10+((flags&128)==0?0:3*(2<<(flags&7)))+1;
                } else throw new InvalidDataException("Invalid GIF block");
                while(bytes[pos]!=0)pos+=1+bytes[pos];
                pos++;
            }
            Check(timed==gif.Frames.Count,"GIF frame timing");
            using(var file=File.Create(path)) using(var writer=new BinaryWriter(file)) {
                writer.Write(bytes,0,start);writer.Write(new byte[]{0x21,0xff,11});
                writer.Write(System.Text.Encoding.ASCII.GetBytes("NETSCAPE2.0"));
                writer.Write(new byte[]{3,1,0,0,0});writer.Write(bytes,start,bytes.Length-start);
            }
        }
    }
    private static void VerifyTailLayer(Scene scene,bool planted){
        var layer=new DrawingVisual();using(var d=layer.RenderOpen())scene.DrawTailOnKeyboard(d);
        var bitmap=new RenderTargetBitmap(Scene.W,Scene.H,96,96,PixelFormats.Pbgra32);bitmap.Render(layer);
        byte[] pixels=new byte[Scene.W*Scene.H*4];bitmap.CopyPixels(pixels,Scene.W*4,0);
        int solid=0;
        for(int i=3;i<pixels.Length;i+=4){
            if((i/4)/Scene.W<155)Check(pixels[i]==0,"foreground tail must not paint on chest above keyboard");
            if(pixels[i]==255)solid++;
        }
        if(planted)Check(solid>8,"tail lands opaquely on keys");
    }
    private static void VerifyKeyboardEdge(){
        foreach(int scale in new[]{Preferences.MinKeyboardScale,100,Preferences.MaxKeyboardScale}){
            var cat=new Scene(new Preferences{DailyLife=false,Bubbles=false,KeyboardScale=scale});
            cat.Restart(0);
            int compared=0;
            for(int frame=1;frame<=165;frame++){
                cat.Now=frame/60.0;
                if(frame==20)cat.ActivateKey(65,"A",true);
                if(frame==25)cat.ActivateKey(13,"Enter",true);
                if(frame==50)cat.ReleaseKey(65);
                if(frame==65)cat.ReleaseKey(13);
                if(frame==101)cat.BeginPastime(Pastime.FloorSit,cat.Now);
                if(frame==145)cat.ActivateKey(13,"Enter",true);
                cat.Advance(cat.Now);
                if(frame%5!=0)continue;
                var actual=Render(cat);
                var visual=new DrawingVisual();
                using(var d=visual.RenderOpen())cat.ReferenceTypingArms(d);
                var reference=new RenderTargetBitmap(actual.PixelWidth,actual.PixelHeight,192,192,PixelFormats.Pbgra32);
                reference.Render(visual);
                int rear=(int)Math.Round(cat.KeyboardRearY*2);
                var strip=new Int32Rect(0,rear-5,actual.PixelWidth,10);
                int stride=strip.Width*4;
                byte[] fur=new byte[stride*strip.Height],scene=new byte[fur.Length];
                reference.CopyPixels(strip,fur,stride,0);actual.CopyPixels(strip,scene,stride,0);
                for(int y=2;y<strip.Height-2;y++)for(int x=4;x<strip.Width-4;x++){
                    int n=y*stride+x*4;
                    if(cat.DrinkTestBounds.Contains(new Point(x/2.0,(rear-5+y)/2.0)))continue;
                    // Sample opaque interiors, clear of outlines, toe marks and props.
                    if(fur[n+3]!=255 || fur[n+2]<174 || fur[n-16+3]!=255 || fur[n+16+3]!=255 ||
                        fur[n-2*stride+3]!=255 || fur[n+2*stride+3]!=255)continue;
                    compared++;
                    Check(Math.Abs(scene[n+2]-fur[n+2])<=5,"keyboard edge across paw at scale "+scale+" frame "+frame+" x "+x+" y "+(rear-5+y));
                }
            }
            Check(compared>100,"keyboard edge test sampled foreground fur");
        }
    }
    private static void VerifyInteraction(string dir) {
        for(int breed=0;breed<4;breed++){
            // A monitor left of the primary and above it has a negative origin.
            var screen=new Rect(-1920,-200,1920,1080);
            var tracker=new Scene(new Preferences{Breed=breed,DailyLife=false});tracker.Restart(0);
            tracker.TrackScreenCursor(new Point(-1824,-146),screen);
            tracker.Advance(.25);
            Check(tracker.Grip.Value<.1 && tracker.PupilGazeX<-4 && tracker.PupilGazeY<-1.5,
                "breed "+breed+" follows the cursor while idle");
            tracker.Restart(0);
            tracker.TrackScreenCursor(new Point(-1824,-146),screen);
            for(int step=1;step<=16;step++){
                double time=step/60.0;tracker.PointerPacket(-9,0,0,false,time);tracker.Advance(time);
            }
            Check(tracker.Grip.Value>.8 && tracker.PupilGazeX<-4 && tracker.PupilGazeY<-1.5,
                "breed "+breed+" follows upper-left cursor while holding mouse");
            Check(tracker.Gaze.Value<0 && tracker.VerticalLook.Value<0,"head follows upper-left cursor");
            tracker.TrackScreenCursor(new Point(-96,826),screen);
            for(int step=17;step<=36;step++){
                double time=step/60.0;tracker.PointerPacket(-9,0,0,false,time);tracker.Advance(time);
            }
            Check(tracker.Grip.Value>.8 && tracker.PupilGazeX>4 && tracker.PupilGazeY>1.5,
                "breed "+breed+" follows lower-right cursor independently of mouse deltas");
            Check(tracker.Gaze.Value>0 && tracker.VerticalLook.Value>0,"head follows lower-right cursor");
            tracker.TrackScreenCursor(new Point(-960,340),screen);
            for(int step=37;step<=60;step++)tracker.Advance(step/60.0);
            Check(Math.Abs(tracker.PupilGazeX)<.1 && Math.Abs(tracker.PupilGazeY)<.1,
                "breed "+breed+" looks straight ahead at monitor center");
        }
        VerifyKeyboardEdge();
        foreach(var visit in new[]{Pastime.NobekoNuzzle,Pastime.NobekoPalm}){
            var pair=new Scene(new Preferences{DailyLife=false});pair.Restart(0);
            pair.BeginManualPastime(visit,0);
            for(int i=1;i<=720;i++){
                pair.Advance(i/60.0);
                if(i==90 || i==240 || i==345 || i==420 || i==510 || i==630)
                    File.WriteAllBytes(Path.Combine(dir,"visitor-"+visit+"-"+i+".png"),Data(Render(pair)));
            }
        }
        string[] drinks={"咖啡","冰咖啡","草莓奶昔","牛奶","可乐","柠檬汽水","葡萄汽水","橙汁","晚间果酒"};
        var lineup=new DrawingVisual();
        using(var d=lineup.RenderOpen()){
            d.DrawRectangle(Brushes.Linen,null,new Rect(0,0,drinks.Length*48,54));
            for(int i=0;i<drinks.Length;i++){
                d.PushTransform(new TranslateTransform(i*48+23,32));d.PushTransform(new ScaleTransform(1.45,1.45));
                Scene.PaintVessel(d,drinks[i],1);d.Pop();d.Pop();
            }
        }
        var vessels=new RenderTargetBitmap(drinks.Length*96,108,192,192,PixelFormats.Pbgra32);
        vessels.Render(lineup);File.WriteAllBytes(Path.Combine(dir,"drink-vessels.png"),Data(vessels));
        foreach(int breed in new[]{0,1,2,3})foreach(int fps in new[]{30,60,120}){
            var cat=new Scene(new Preferences{Breed=breed,DailyLife=false});cat.Restart(0);
            for(int f=1;f<=fps;f++)cat.Advance(f/(double)fps);
            cat.ActivateKey(65,"A",true);
            var paw=cat.Limbs.Single(l=>l.Down);
            double startY=paw.Y.Value,minY=startY;
            for(int f=1;f<=fps/3;f++){
                cat.Advance(1+f/(double)fps);
                minY=Math.Min(minY,paw.Y.Value);
            }
            if(breed==3)Check(minY<cat.KeyCenter(paw.Cap).Y-3,"Clack attacks from above the key at "+fps+" fps");
            else Check(minY<startY-2,"paw clears desk on approach, breed "+breed+" at "+fps+" fps");
            Check(Math.Abs(paw.Y.Value-cat.KeyCenter(paw.Cap).Y)<.25,"held paw plants on key");
            cat.ReleaseKey(65);
            for(int f=1;f<=fps*(breed==3?2:1);f++)cat.Advance(1+(fps/3+f)/(double)fps);
            double restingY=breed==3?160+(cat.Limbs[0]==paw?322-330:323-330)*.54:paw.Rest.Y;
            Check(Math.Abs(paw.Y.Value-restingY)<.15,"paw settles after release, breed "+breed+" at "+fps+" fps");
        }
        var clack=new Scene(new Preferences{Breed=3,DailyLife=false});clack.Restart(0);
        for(int i=1;i<=1620;i++)clack.Advance(i/60.0);
        Check(clack.Mood=="打盹" && clack.Lid.Value>.93,"Clack sleeps after 25 seconds without input");
        File.WriteAllBytes(Path.Combine(dir,"clack-sleep.png"),Data(Render(clack)));
        clack.PointerPacket(-16,0,0,false,27.01);
        for(int i=1;i<=18;i++)clack.Advance(27.01+i/60.0);
        Check(clack.Mood!="打盹" && clack.Grip.Value>.94 && clack.MouseContactError()<8,"Clack wakes and reaches mouse");
        for(int i=19;i<=60;i++)clack.Advance(27.01+i/60.0);
        Check(clack.Grip.Value<.01,"Clack releases after its .45 second mouse window");
        var pref=new Preferences{DailyLife=false};var scene=new Scene(pref);scene.Restart(0);
        var size=new Size(Scene.W,Scene.H);scene.Measure(size);scene.Arrange(new Rect(size));
        for(int i=1;i<=180;i++) {scene.PointerPacket(i%2==0?1:-1,0,0,false,i*.1);scene.Advance(i*.1);}
        Check(scene.Grip.Value<.01 && scene.Mood=="放松","isolated pointer jitter");
        for(int i=1;i<=700;i++){double t=18+i*.001;scene.PointerPacket(i%2==0?1:-1,0,0,false,t);scene.Advance(t);}
        Check(scene.Grip.Value<.01,"stationary high-polling mouse");
        Check(scene.Keys.Find(k=>k.Code==27).Bounds.X>scene.Keys.Find(k=>k.Code==46).Bounds.X,"desk faces the cat horizontally");
        Check(scene.Keys.Find(k=>k.Code==32).Bounds.Y<scene.Keys.Find(k=>k.Code==112).Bounds.Y,"space bar nearest cat");
        scene.Now=19;foreach(int vk in new[]{17,16,32,75})scene.ActivateKey(vk,"",true);
        for(int i=1;i<=24;i++){scene.Advance(19+i/120.0);VerifyTailLayer(scene,i==24);}
        Check(scene.Limbs.All(l=>l.Down && l.Contact.Value>.85),"four simultaneous contacts including tail");
        foreach(var l in scene.Limbs) {
            double target=l.Cap.Bounds.X+l.Cap.Bounds.Width/2;
            Check(Math.Abs(l.X.Value-target)<1.5,"physical target alignment");
        }
        File.WriteAllBytes(Path.Combine(dir,"chord.png"),Data(Render(scene)));
        foreach(int vk in new[]{17,16,32,75})scene.ReleaseKey(vk);
        scene.Advance(20);Check(scene.Limbs.All(l=>!l.Busy(20)),"released chord");
        for(int i=0;i<15;i++)scene.Stroke(new Point(160+12*Math.Sin(i*.65),104),20+i*.03);
        scene.Advance(20.55);Check(scene.Mood=="开心","stroking head");
        for(int breed=0;breed<4;breed++){
            foreach(int sign in new[]{-1,1}){
                var cat=new Scene(new Preferences{Breed=breed,DailyLife=false});cat.Restart(0);
                cat.Measure(size);cat.Arrange(new Rect(size));
                for(int frame=1;frame<=210;frame++){
                    double time=frame/60.0;
                    if(frame<109){
                        var p=cat.BodyMatrix.Transform(new Point(171+sign*(breed==3?23:39),
                            (breed==3?54:94)+6*Math.Sin(time*16)));
                        cat.Stroke(p,time);
                    }
                    cat.Advance(time);
                    if(frame==104)Check(cat.Lid.Value>.72 && sign*cat.Tilt.Value>1.7,
                        "relaxed eyes and directional cheek rub: breed "+breed+" side "+sign+" tilt "+cat.Tilt.Value+" lid "+cat.Lid.Value);
                }
                Check(cat.Lid.Value<.25,"eyes reopen after petting stops: "+breed);
            }
        }
        File.WriteAllBytes(Path.Combine(dir,"petting.png"),Data(Render(scene)));
        scene.BeginPastime(Pastime.Nap,53);scene.Advance(54);Check(scene.Mood=="打盹","idle nap");
        scene.PointerPacket(12,0,1,false,54.1);Check(scene.Mood=="刚睡醒","wake response");
        scene.Greet(55);scene.Greet(55.3);scene.Greet(55.55);scene.Advance(55.65);
        Check(scene.Mood=="生气","irritated pose");File.WriteAllBytes(Path.Combine(dir,"sulk.png"),Data(Render(scene)));
        for(int k=0;k<3;k++){
            scene.BeginPastime(Pastime.Sip,60+10*k);
            for(int i=0;i<250;i++)scene.Advance(60+10*k+i*.04);
        }
        Check(scene.DrinkLevel==0 && scene.ClickCup(new Point(237,144),90) && scene.DrinkLevel==1,"empty cup and refill");
        Check(Scene.Period(9)==0 && Scene.Period(14)==1 && Scene.Period(22)==2,"time of day");
        scene.BeginPastime(Pastime.Headphones,77);scene.Advance(78);
        File.WriteAllBytes(Path.Combine(dir,"headphones.png"),Data(Render(scene)));
        var pet=new Scene(new Preferences{DailyLife=false});pet.Restart(0);pet.Measure(size);pet.Arrange(new Rect(size));
        double side;
        Point[] spots={new Point(171,84),new Point(152,40),new Point(220,96),new Point(171,118),new Point(171,142)};
        TouchSpot[] regions={TouchSpot.Brow,TouchSpot.Ear,TouchSpot.Cheek,TouchSpot.Chin,TouchSpot.Chest};
        for(int n=0;n<spots.Length;n++){
            var where=pet.BodyMatrix.Transform(spots[n]);Check(pet.SpotAt(where,out side)==regions[n],"hit "+regions[n]);Check(pet.Tap(where,1+n),"tap "+regions[n]);
        }
        Check(pet.SpotAt(pet.Limbs[0].Rest,out side)==TouchSpot.Paw,"paw hit");
        var tailRoot=pet.BodyMatrix.Transform(new Point(138,145));
        Check(pet.SpotAt(new Point(tailRoot.X-44,115),out side)==TouchSpot.Tail,"tail hit");
        pet.Now=9;pet.PressKey(65,"A");for(int j=1;j<=14;j++)pet.Advance(9+j*.015);
        Check(pet.VerticalLook.Value>4,"eyes follow a keystroke down");
        double afterA=pet.Gaze.Value;pet.Now=9.3;pet.PressKey(13,"Enter");
        for(int j=1;j<=14;j++)pet.Advance(9.3+j*.015);
        Check(Math.Abs(pet.Gaze.Value-afterA)>4,"eyes shift across physical keys");
        pet.BeginPastime(Pastime.Peek,10);
        double deepest=0;
        for(int j=1;j<=27;j++){pet.Advance(10+j*.05);deepest=Math.Max(deepest,pet.Duck.Value);}
        Check(deepest>120,"hides below desk before peeking");
        pet.PressKey(74,"J");for(int j=1;j<=14;j++)pet.Advance(11.35+j*.04);
        Check(pet.Duck.Value<1,"resurface on keyboard input");
        Check(Scene.Toys.Length==(int)Pastime.Gift-(int)Pastime.Yarn+1,"toy catalogue coverage");
        foreach(int breed in new[]{0,3}){
            var demo=new Scene(new Preferences{Breed=breed,DailyLife=false});
            demo.Restart(0);demo.Measure(size);demo.Arrange(new Rect(size));double clock=1;
            foreach(Pastime ev in Enum.GetValues(typeof(Pastime))){
                if(ev==Pastime.None || !demo.CanPlay(ev))continue;
                demo.BeginPastime(ev,clock);Check(demo.ActionNow==ev,"start "+ev);
                for(int step=1;step<=45;step++){
                    demo.Advance(clock+step*.05);
                    if(step!=10 && step!=40)continue;
                    if(step==40 && (int)ev>=(int)Pastime.Ponder)
                        Check(demo.Mood==Scene.StickerNames[(int)ev-(int)Pastime.Ponder],"sticker mood "+ev);
                    var rendered=Render(demo);
                    if(step==40 && ((int)ev>=(int)Pastime.Ponder || ev==Pastime.Headphones || ev==Pastime.Yarn || ev==Pastime.Book || ev==Pastime.Gift || ev==Pastime.Pinwheel))
                        File.WriteAllBytes(Path.Combine(dir,"review-"+breed+"-"+ev+".png"),Data(rendered));
                }
                clock+=6;
            }
            // Verify touch zones against the distinct head geometry of both cats.
            Point[] sites=breed==0?spots:new[]{new Point(171,48),new Point(154,25),new Point(195,54),new Point(171,72),new Point(171,127)};
            demo.Restart(clock);
            for(int n=0;n<sites.Length;n++){
                Point location=demo.BodyMatrix.Transform(sites[n]);Check(demo.SpotAt(location,out side)==regions[n],"breed "+breed+" "+regions[n]);
            }
        }
        var mouser=new Scene(new Preferences{Breed=3,DailyLife=false});mouser.Restart(0);
        for(int step=1;step<=80;step++){
            double time=10+step*.025;mouser.PointerPacket(-7,1,step==80?1:0,false,time);mouser.Advance(time);
        }
        File.WriteAllBytes(Path.Combine(dir,"black-mouse-contact.png"),Data(Render(mouser)));
        Check(mouser.MouseContactError()<8,"black paw meets mouse");
        var mischief=new Scene(new Preferences{Breed=3,DailyLife=false});
        mischief.Restart(0);mischief.Measure(size);mischief.Arrange(new Rect(size));
        mischief.BeginPastime(Pastime.KickCup,0);
        mischief.Advance(.9);mischief.ActivateKey(65,"A",false);mischief.Advance(2.6);
        Check(mischief.DrinkLevel==1,"interrupt before kick leaves cup full");
        mischief.BeginPastime(Pastime.KickCup,3);
        for(int j=1;j<=190;j++)mischief.Advance(3+j/60.0);
        mischief.ActivateKey(65,"A",false);mischief.Advance(7);
        Check(mischief.DrinkLevel==0 && mischief.ClickCup(new Point(274,208),7) && mischief.DrinkLevel==1,"fallen cup survives interruption and refills at landing site");
        var blackDay=new Scene(new Preferences{Breed=3});blackDay.Restart(0);
        var blackEvents=new System.Collections.Generic.HashSet<Pastime>();
        for(int j=1;j<=900;j++){blackDay.Advance(j*.2);blackEvents.Add(blackDay.ActionNow);}
        Check(blackEvents.Contains(Pastime.KickCup) && blackEvents.Contains(Pastime.Nap) && blackEvents.Count>=4,"black cat plays, knocks cup and naps while idle");
        var day=new Scene(new Preferences());day.Restart(0);
        var observed=new System.Collections.Generic.HashSet<Pastime>();
        for(int i=0;i<36000;i++){
            day.Advance(i*.1);observed.Add(day.ActionNow);
            if(i==1400)Check(day.DrinkLevel<1 && observed.Contains(Pastime.Headphones) && observed.Contains(Pastime.FloorSit),"three autonomous breaks in first 140 seconds");
        }
        foreach(Pastime eventType in Enum.GetValues(typeof(Pastime)))Check(observed.Contains(eventType),"idle scheduler "+eventType);
        for(int breed=0;breed<4;breed++){
            VerifyHeadphones(dir,breed);
            foreach(int scale in new[]{Preferences.MinKeyboardScale,Preferences.MaxKeyboardScale}){
                var scaled=new Scene(new Preferences{Breed=breed,KeyboardScale=scale,DailyLife=false});scaled.Restart(0);
                scaled.ActivateKey(27,"Esc",true);
                for(int n=1;n<=60;n++)scaled.Advance(n/60.0);
                int paw=Array.FindIndex(scaled.Limbs,l=>l.Code==27);
                Check(paw>=0 && paw<2 && (scaled.PawContact(paw)-scaled.KeyCenter(scaled.Hit)).Length<2,"scaled keyboard contact "+scale+" breed "+breed+" paw "+paw+" error "+(paw>=0?(scaled.PawContact(paw)-scaled.KeyCenter(scaled.Hit)).Length:0)+" raw "+(paw>=0?(new Point(scaled.Limbs[paw].X.Value,scaled.Limbs[paw].Y.Value)-scaled.KeyCenter(scaled.Hit)).Length:0));
            }
            var sitting=new Scene(new Preferences{Breed=breed,DailyLife=false});sitting.Restart(0);
            sitting.BeginPastime(Pastime.FloorSit,0);
            for(int i=1;i<=120;i++)sitting.Advance(i/60.0);
            Check(sitting.BodyMatrix.Transform(new Point(171,158)).Y<(breed==3?154:148),"floor position "+breed);
            var back=sitting.KeyCenter(sitting.Keys.Find(k=>k.Code==32));
            Check(back.Y>170 && sitting.PawContact(0).Y<back.Y-7,"planted forepaws behind keyboard "+breed);
            File.WriteAllBytes(Path.Combine(dir,"floor-"+breed+".png"),Data(Render(sitting)));
            sitting.PressKey(65,"A");
            for(int i=1;i<=60;i++)sitting.Advance(2+i/60.0);
            Check(Math.Abs(sitting.BodyMatrix.Transform(new Point(171,158)).Y-158)<2,"returns to keyboard "+breed);
        }
        scene.ResetInput();Check(scene.Limbs.All(l=>!l.Down && l.Cap==null),"hidden input cleanup");
    }
    private static void VerifyHeadphones(string dir,int breed){
        var scene=new Scene(new Preferences{Breed=breed,DailyLife=false});scene.Restart(0);
        Point dock=scene.HeadphoneCup(-1),previous=dock;
        scene.BeginPastime(Pastime.Headphones,0);
        for(int frame=1;frame<=1100;frame++){
            scene.Advance(frame/60.0);
            Point cup=scene.HeadphoneCup(-1);
            Check((cup-previous).Length<5,"continuous headphone travel "+breed);
            previous=cup;
            double time=frame/60.0;
            for(int side=-1;side<=1;side+=2){
                Point pad=scene.HeadphoneCup(side);
                if(time>=.5 && time<=1.74 || time>=16.23 && time<=17.38)
                    Check((scene.PawContact(side<0?0:1)-(pad+new Vector(side*3,5))).Length<1.6,"paw grips cup "+breed+" frame "+frame);
                if(time>3 && time<7)Check((scene.EarPad(side)-pad).Length<.01 && scene.ListeningToMusic,"headset seated "+breed);
            }
            if(frame==68 || frame==210 || frame==586)
                File.WriteAllBytes(Path.Combine(dir,"headset-"+breed+"-"+frame+".png"),Data(Render(scene)));
        }
        Check((scene.HeadphoneCup(-1)-scene.StoredHeadphoneCup(-1)).Length<.01 && !scene.ListeningToMusic,"headset returned to storage");
        scene.BeginPastime(Pastime.Headphones,20);
        for(int f=0;f<60;f++)scene.Advance(20+f/60.0);
        previous=scene.HeadphoneCup(-1);scene.BeginPastime(Pastime.Knead,21);scene.Advance(21);
        Check((scene.HeadphoneCup(-1)-previous).Length<4,"interrupted transfer stays continuous");
        for(int f=1;f<=150;f++)scene.Advance(21+f/60.0);
        Check((scene.HeadphoneCup(-1)-scene.StoredHeadphoneCup(-1)).Length<.01,"interrupted headset returns");
    }
    private static void VerifyManualActions(string dir) {
        int checkedActions=0;
        for(int breed=0;breed<4;breed++)foreach(Pastime action in Enum.GetValues(typeof(Pastime))) {
            if(action==Pastime.None)continue;
            var scene=new Scene(new Preferences{Breed=breed,DailyLife=false});scene.Restart(0);
            if(!scene.CanPlay(action))continue;
            scene.BeginManualPastime(action,10);
            scene.PointerPacket(30,12,0,false,10.1);
            Check(scene.ActionNow==action,"manual action survives mouse motion: "+breed+" / "+action);
            for(int i=1;i<=120;i++) {
                double t=10+i/60.0;scene.Now=t;scene.ActivateKey(65,"A",true);scene.ReleaseKey(65);
                scene.PointerPacket(12,6,1,false,t);scene.Advance(t);
                Check(scene.ActionNow==action,"manual action remains visible during input: "+breed+" / "+action);
            }
            Check(Data(Render(scene)).Length>1000,"manual action renders: "+breed+" / "+action);
            scene.Advance(17.9);Check(scene.ActionNow==action,"extended action still playing: "+action);
            scene.Advance(30);Check(scene.ActionNow==Pastime.None,"manual action finishes: "+action);
            scene.Now=31;scene.ActivateKey(65,"A",true);Check(scene.Hit!=null,"keyboard resumes after manual action");
            checkedActions++;
        }
        var randomScene=new Scene(new Preferences{DailyLife=false});randomScene.Restart(0);
        var seen=new System.Collections.Generic.HashSet<Pastime>();
        for(int i=0;i<100;i++) {
            var before=randomScene.ActionNow;double t=20+i*12;
            randomScene.PickEvent(t,true);var selected=randomScene.ActionNow;
            Check(selected!=Pastime.None && selected!=before,"manual random action changes");
            randomScene.PointerPacket(20,5,0,false,t+.1);randomScene.Advance(t+1);
            Check(randomScene.ActionNow==selected,"double-click action survives subsequent movement");seen.Add(selected);
        }
        Check(seen.Count>=35,"manual random action diversity");
        var fresh=new Scene(new Preferences{DailyLife=false});
        fresh.BeginManualPastime(Pastime.Gift,1);fresh.Advance(1.1);
        Check(fresh.ActionNow==Pastime.Gift,"first-frame initialization preserves manual request");
        fresh.Swap=2;fresh.PickEvent(2.1,true);fresh.Advance(2.2);
        Check(fresh.ActionNow!=Pastime.None && fresh.Swap<0,"manual request supersedes handover");
        fresh.BeginManualPastime(Pastime.Book,3);fresh.BeginManualPastime(Pastime.Pinwheel,3.1);
        Check(fresh.ActionNow==Pastime.Pinwheel,"new explicit request replaces current action");
        File.WriteAllText(Path.Combine(dir,"manual-actions.txt"),"PASS: "+checkedActions+" breed/action combinations survive mouse and keyboard input, render and finish; random selections="+seen.Count);
    }
    internal static int Run(string dir) {
        Directory.CreateDirectory(dir);
        try {
            var p=new Preferences();var scene=new Scene(p){Now=2};
            byte[] idle=Data(Render(scene));File.WriteAllBytes(Path.Combine(dir,"idle.png"),idle);
            var cap=scene.Keys.Find(k=>k.Code==65);
            Check(cap!=null && scene.Keys.Count>=75,"keyboard layout");
            scene.PressKey(65,"A");Check(scene.Hit==cap && !scene.LeftPaw,"first paw and A");
            byte[] tap=Data(Render(scene));Check(!idle.SequenceEqual(tap),"tap rendered");
            scene.PressKey(13,"Enter");Check(scene.LeftPaw && scene.Hit.Code==13,"second paw and Enter");
            scene.Now+=.075;
            File.WriteAllBytes(Path.Combine(dir,"typing.png"),Data(Render(scene)));
            p.Privacy=true;scene.PressKey(65,"A");Check(scene.Hit==null && scene.Bubble=="","private tap");
            File.WriteAllBytes(Path.Combine(dir,"privacy.png"),Data(Render(scene)));p.Privacy=false;
            scene.Now+=1;scene.ForgetKey();scene.PointerPacket(16,0,1,false,scene.Now);scene.Now+=.18;
            File.WriteAllBytes(Path.Combine(dir,"mouse.png"),Data(Render(scene)));
            scene.ChangeCat(1);scene.Now+=2;Check(Scene.IsDuel(scene.Now-scene.Swap),"3 second duel");
            File.WriteAllBytes(Path.Combine(dir,"handover.png"),Data(Render(scene)));
            scene.Now+=4;scene.ChangeCat(2);scene.Now+=6;
            File.WriteAllBytes(Path.Combine(dir,"tabby.png"),Data(Render(scene)));
            scene.ChangeCat(3);scene.Now+=3.5;Check(scene.HandoverDuel(scene.Now),"Clack face-off starts after approach");
            File.WriteAllBytes(Path.Combine(dir,"clack-duel.png"),Data(Render(scene)));
            scene.Now+=7.2;Check(!scene.IsSwitching(scene.Now),"Clack completes its full handover");
            File.WriteAllBytes(Path.Combine(dir,"clack-idle.png"),Data(Render(scene)));
            scene.PressKey(13,"Enter");scene.Now+=.075;
            File.WriteAllBytes(Path.Combine(dir,"clack-type.png"),Data(Render(scene)));
            scene.MouseMoved(scene.Now+1);scene.Now+=.15;
            File.WriteAllBytes(Path.Combine(dir,"clack-mouse.png"),Data(Render(scene)));
            scene.ChangeCat(1);scene.Now+=10.8;
            File.WriteAllBytes(Path.Combine(dir,"black-bean.png"),Data(Render(scene)));
            p.Handover=false;scene.ChangeCat(0);Check(scene.Swap<0 && p.Breed==0,"instant switch");
            p.Privacy=true;p.Scale=125;p.X=745;p.KeyTone=2;p.Breed=3;
            string path=Path.Combine(dir,"test-preferences.xml");
            p.Save(path);p.Save(path);var read=Preferences.Load(path);
            Check(read.Privacy && read.Scale==125 && read.X==745 && read.KeyTone==2 && read.Breed==3,"preference round trip");
            byte[] wav=Audio.Wave(0,1,55);Check(wav.Length>44 && wav[0]==82,"wave generated");
            Check(!wav.SequenceEqual(Audio.Wave(0,2,55)) && !wav.SequenceEqual(Audio.Wave(1,1,55)),"distinct tones");
            using(var voice=typeof(Audio).Assembly.GetManifestResourceStream("handover.wav")) Check(voice!=null && voice.Length>1024,"duel speech resource");
            int h=IntPtr.Size==8?24:16;var data=Marshal.AllocHGlobal(128);
            try {
                Marshal.Copy(new byte[128],0,data,128);int code=0,buttons=0,dx=0,dy=0;
                bool pressed=false;Action<int,bool> key=(n,down)=>{code=n;pressed=down;};
                Action<int,int,int,bool> mouse=(x,y,n,abs)=>{dx=x;dy=y;buttons=n;};
                Marshal.WriteInt32(data,1);Marshal.WriteInt16(data,h+6,65);
                Input.Decode(data,h,key,mouse);Check(code==65 && pressed,"physical key down");
                code=0;Marshal.WriteInt16(data,h+2,1);Input.Decode(data,h,key,mouse);Check(code==65 && !pressed,"physical key up");
                Marshal.WriteInt32(data,0);Marshal.WriteInt16(data,h+4,4);Marshal.WriteInt32(data,h+12,7);Marshal.WriteInt32(data,h+16,-9);
                Input.Decode(data,h,key,mouse);Check(dx==7 && dy== -9 && buttons==2,"mouse move and right click");
            }finally{Marshal.FreeHGlobal(data);}
            VerifyInteraction(dir);
            VerifyManualActions(dir);
            var portrait=new Scene(new Preferences{DailyLife=false});
            int[] sizes={16,20,24,32,40,48,64,128};
            var icons=sizes.Select(size=>IconDib(portrait.TrayPortrait(size))).ToArray();
            File.WriteAllBytes(Path.Combine(dir,"tray-face.png"),Data(portrait.TrayPortrait(sizes.Last())));
            using(var f=File.Create(Path.Combine(dir,"cat.ico"))) using(var b=new BinaryWriter(f)){
                b.Write((short)0);b.Write((short)1);b.Write((short)sizes.Length);
                int offset=6+16*sizes.Length;
                for(int i=0;i<sizes.Length;i++){
                    b.Write((byte)sizes[i]);b.Write((byte)sizes[i]);b.Write((short)0);
                    b.Write((short)1);b.Write((short)32);b.Write(icons[i].Length);b.Write(offset);
                    offset+=icons[i].Length;
                }
                foreach(var icon in icons)b.Write(icon);
            }
            File.WriteAllText(Path.Combine(dir,"result.txt"),"PASS: render, paws, keyboard, privacy, mouse, four breeds, duel, sound, input decoding, persistence.");
            return 0;
        } catch(Exception e) {File.WriteAllText(Path.Combine(dir,"result.txt"),e.ToString());return 1;}
    }
}
}
