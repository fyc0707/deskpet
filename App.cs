using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Forms=System.Windows.Forms;
using Gdi=System.Drawing;
using Gdi2D=System.Drawing.Drawing2D;

namespace AzukiDesk {
internal static class Program {
    [STAThread] private static int Main(string[] args) {
        if(args.Length==2 && args[0]=="--verify-drinks") return DrinkCheck.Run(args[1]);
        if(args.Length==2 && args[0]=="--still") return Verification.Still(args[1]);
        if(args.Length==2 && args[0]=="--verify") return Verification.Run(args[1]);
        if(args.Length==2 && args[0]=="--verify-ui") return UiCheck.Run(args[1]);
        if(args.Length==2 && args[0]=="--preview-pair") { Verification.Preview(args[1],false,true);return 0; }
        if(args.Length==2 && args[0]=="--preview-life") { Verification.Preview(args[1],true);return 0; }
        if(args.Length==2 && args[0]=="--preview") { Verification.Preview(args[1]);return 0; }
        bool tray=Array.IndexOf(args,"--tray")>=0, unique;
        using(var gate=new Mutex(true,@"Local\AzukiDesk.v2",out unique)) {
            if(!unique) {
                if(!tray) try { using(var s=EventWaitHandle.OpenExisting(@"Local\AzukiDesk.Show.v2")) s.Set(); } catch(WaitHandleCannotBeOpenedException) {}
                return 0;
            }
            using(var signal=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\AzukiDesk.Show.v2")) {
                var app=new Application { ShutdownMode=ShutdownMode.OnExplicitShutdown };
                var pet=new Pet(Preferences.Load(Preferences.FilePath));
                var listener=ThreadPool.RegisterWaitForSingleObject(signal,(o,t)=>pet.Dispatcher.BeginInvoke(new Action(pet.Reveal)),null,-1,false);
                if(!tray) pet.Reveal();
                try { return app.Run(); } finally { listener.Unregister(null); pet.Dispose(); }
            }
        }
    }
}
internal sealed class Pet : Window, IDisposable {
    internal static readonly string[] Breeds={"小豆泥","黑豆泥","小点子","黑猫"};
    internal static readonly int[] BreedOrder={2,0,1,3};
    internal static int OrderedIndex(int breed){int i=Array.IndexOf(BreedOrder,breed);return i<0?0:i;}
    internal readonly Preferences Pref;
    private readonly Scene scene;
    private readonly Audio audio=new Audio();
    private bool musicPlaying;
    private readonly Stopwatch clock=Stopwatch.StartNew();
    private readonly DispatcherTimer frame=new DispatcherTimer(DispatcherPriority.Background);
    private bool rendering;
    private bool wantsVisible;
    private readonly DispatcherTimer fullscreenTimer=new DispatcherTimer {Interval=TimeSpan.FromSeconds(1)};
    internal Func<bool> FullscreenQuery=Fullscreen.Active;
    private TimeSpan lastComposition=TimeSpan.MinValue;
    private readonly Forms.NotifyIcon tray=new Forms.NotifyIcon();
    private readonly Forms.ContextMenuStrip menu=new Forms.ContextMenuStrip();
    private Input input;
    private IntPtr handle;
    private Settings settings;
    private bool voiced, placed, closing;
    private int pendingCat=-1;
    private Point down;
    private readonly DispatcherTimer singleTap=new DispatcherTimer();
    private SurfaceTarget pressTarget,pendingTarget;
    private TouchSpot pressedSpot,pendingSpot;
    private double pressedSide,pendingSide;
    private bool doubleTap;
    private readonly string settingsPath;
    internal bool Listening {get {return input!=null && input.Active;}}
    internal Pet(Preferences p,string testPath=null) {
        settingsPath=testPath??Preferences.FilePath;
        Pref=p; scene=new Scene(p); Content=scene; Background=null;
        WindowStyle=WindowStyle.None; AllowsTransparency=true; ResizeMode=ResizeMode.NoResize;
        ShowInTaskbar=false; ShowActivated=false; Title="黏糊猫";
        ScalePet();
        Topmost=p.Top;
        SourceInitialized+=(s,e)=>{
            handle=new WindowInteropHelper(this).Handle;
            input=new Input(handle,KeyChange,MouseAction); Input.Styles(handle,Pref.Through);
        };
        singleTap.Interval=TimeSpan.FromMilliseconds(Forms.SystemInformation.DoubleClickTime);
        singleTap.Tick+=(s,e)=>FinishSingleTap();
        scene.MouseLeftButtonDown+=(s,e)=>{
            down=e.GetPosition(this);PressSurface(e.GetPosition(scene),e.ClickCount);
            scene.CaptureMouse();e.Handled=true;
        };
        scene.MouseMove+=(s,e)=>{
            if(!scene.IsMouseCaptured || e.LeftButton!=MouseButtonState.Pressed) {
                var hover=e.GetPosition(scene);double t=clock.Elapsed.TotalSeconds;
                if(!Pref.Paused && !scene.OverCup(hover,t) && scene.Stroke(hover,t))StartFrames();
                return;
            }
            var v=e.GetPosition(this)-down;
            if(Math.Abs(v.X)+Math.Abs(v.Y)<5) return;
            doubleTap=false;pressTarget=SurfaceTarget.Desk;scene.ReleaseMouseCapture(); DragMove(); Pref.X=Left;Pref.Y=Top; Save();
        };
        scene.MouseLeftButtonUp+=(s,e)=>{ if(scene.IsMouseCaptured) {scene.ReleaseMouseCapture();ReleaseSurface();e.Handled=true;} };
        scene.MouseRightButtonUp+=(s,e)=>menu.Show(Forms.Cursor.Position);
        fullscreenTimer.Tick+=(s,e)=>UpdateVisibility();
        if(testPath==null)fullscreenTimer.Start();
        frame.Interval=TimeSpan.FromMilliseconds(100); frame.Tick+=(s,e)=>Tick();
        tray.Text="黏糊猫";
        var iconStream=typeof(Pet).Assembly.GetManifestResourceStream("cat.ico");
        tray.Icon=iconStream==null?Gdi.SystemIcons.Application:new Gdi.Icon(iconStream,Forms.SystemInformation.SmallIconSize);
        tray.ContextMenuStrip=menu; menu.Opening+=(s,e)=>{BuildMenu();e.Cancel=false;};
        tray.DoubleClick+=(s,e)=>{if(IsVisible) Conceal();else Reveal();};
        tray.Visible=testPath==null;
        Closed+=(s,e)=>{closing=true;Application.Current.Shutdown();};
    }
    internal void PressSurface(Point local,int count){
        pressTarget=scene.SurfaceAt(local,clock.Elapsed.TotalSeconds,out pressedSpot,out pressedSide);
        // The animated cat can move between clicks; retain the first cat hit
        // when Windows reports a double click within its time/distance bounds.
        doubleTap=count%2==0 && singleTap.IsEnabled &&
            (pressTarget==SurfaceTarget.Cup?pendingTarget==SurfaceTarget.Cup:pendingTarget==SurfaceTarget.Cat);
        if(doubleTap)pressTarget=pendingTarget;
        if(doubleTap)singleTap.Stop();else if(singleTap.IsEnabled)FinishSingleTap();
    }
    internal void ReleaseSurface(){
        double t=clock.Elapsed.TotalSeconds;
        if(pressTarget==SurfaceTarget.Cup || pressTarget==SurfaceTarget.Cat){
            if(doubleTap){
                if(pressTarget==SurfaceTarget.Cup)scene.NextDrink(t);
                else{pendingCat=-1;scene.PickEvent(t,true);}
            }else{pendingTarget=pressTarget;pendingSpot=pressedSpot;pendingSide=pressedSide;singleTap.Start();}
        }
        pressTarget=SurfaceTarget.Desk;doubleTap=false;StartFrames();
    }
    internal void FinishSingleTap(){
        singleTap.Stop();double t=clock.Elapsed.TotalSeconds;
        if(pendingTarget==SurfaceTarget.Cup)scene.Refill(t);else scene.Touch(pendingSpot,pendingSide,t);
        StartFrames();
    }
    internal Forms.ContextMenuStrip BuildMenu() {
        while(menu.Items.Count>0) menu.Items[0].Dispose();
        menu.Items.Add(new DutyHeader(Breeds[Pref.Breed],Pref.Paused));
        menu.Items.Add(IsVisible?"收起到托盘":"显示",null,(s,e)=>{if(IsVisible) Conceal();else Reveal();});
        menu.Items.Add(Pref.Paused?"恢复键鼠同步":"暂停键鼠同步",null,(s,e)=>{Pref.Paused=!Pref.Paused;Apply();});
        menu.Items.Add(new Forms.ToolStripSeparator());
        var swap=new Forms.ToolStripMenuItem("换班");
        for(int i=0;i<BreedOrder.Length;i++) {int cat=BreedOrder[i];var item=new Forms.ToolStripMenuItem(Breeds[cat]);item.Checked=Pref.Breed==cat;item.Click+=(s,e)=>Switch(cat);swap.DropDownItems.Add(item);}
        menu.Items.Add(swap);
        var life=new Forms.ToolStripMenuItem("日常");
        AddPastime(life,"坐在地上",Pastime.FloorSit);
        AddPastime(life,"戴耳机听歌",Pastime.Headphones);AddPastime(life,"喝一口",Pastime.Sip);AddPastime(life,"推小球",Pastime.Push);AddPastime(life,"看它闹脾气",Pastime.Sulk);AddPastime(life,"桌下探头",Pastime.Peek);AddPastime(life,"追萤火虫",Pastime.Firefly);AddPastime(life,"踩奶",Pastime.Knead);var shelves=new[]{new Forms.ToolStripMenuItem("桌面玩具"),new Forms.ToolStripMenuItem("飘来的东西"),new Forms.ToolStripMenuItem("抛接游戏"),new Forms.ToolStripMenuItem("转一转"),new Forms.ToolStripMenuItem("拿在手里"),new Forms.ToolStripMenuItem("打开看看")};
        for(int i=0;i<Scene.Toys.Length;i++){
            Toy toy=Scene.Toys[i];AddPastime(shelves[(int)toy.Motion],toy.Name,Pastime.Yarn+i);
        }
        var feelings=new Forms.ToolStripMenuItem("表情包动作");
        for(int i=0;i<Scene.StickerNames.Length;i++)if(scene.CanPlay(Pastime.Ponder+i))AddPastime(feelings,Scene.StickerNames[i],Pastime.Ponder+i);
        life.DropDownItems.Add(feelings);
        life.DropDownItems.AddRange(shelves);menu.Items.Add(life);
        menu.Items.Add("随机日常",null,(s,e)=>{singleTap.Stop();pendingCat=-1;if(!IsVisible)Reveal();scene.PickEvent(clock.Elapsed.TotalSeconds,true);StartFrames();});
        menu.Items.Add(new Forms.ToolStripSeparator());
        var drinks=new Forms.ToolStripMenuItem("更换饮品");
        foreach(string name in Scene.DrinkNames){string choice=name;var item=new Forms.ToolStripMenuItem(choice){Checked=scene.Drink==choice};item.Click+=(s,e)=>{scene.SelectDrink(choice,clock.Elapsed.TotalSeconds);StartFrames();};drinks.DropDownItems.Add(item);}
        menu.Items.Add(drinks);
        menu.Items.Add("设置…",null,(s,e)=>OpenSettings());
        menu.Items.Add("退出",null,(s,e)=>{closing=true;Conceal();Application.Current.Shutdown();});
        MenuSkin.Apply(menu);
        return menu;
    }
    private void AddPastime(Forms.ToolStripMenuItem menuItem,string label,Pastime pastime) {
        menuItem.DropDownItems.Add(label,null,(s,e)=>{singleTap.Stop();pendingCat=-1;if(!IsVisible)Reveal();double t=clock.Elapsed.TotalSeconds;scene.BeginManualPastime(pastime,t);StartFrames();});
    }
    private void OpenSettings() {
        if(settings==null) {settings=new Settings(this);settings.Closed+=(s,e)=>settings=null;settings.Show();}
        else { settings.WindowState=WindowState.Normal;settings.Activate(); }
    }
    private void ScalePet() {
        // Clack's canvas uses 0.84 logical pixels per source unit. Our artwork uses 0.54.
        double factor=Pref.Scale/100.0*(.84/.54);
        double oldW=Width,oldH=Height;
        Width=Scene.W*factor;Height=Scene.H*factor;
        if(placed && IsVisible && !double.IsNaN(oldW)) {
            Rect area=new Rect(SystemParameters.VirtualScreenLeft,SystemParameters.VirtualScreenTop,SystemParameters.VirtualScreenWidth,SystemParameters.VirtualScreenHeight);
            Left=Math.Max(area.Left-Width*.30,Math.Min(area.Right-Width*.7,Left+(oldW-Width)*.5));
            Top=Math.Max(area.Top-Height*.08,Math.Min(area.Bottom-Height*.83,Top+(oldH-Height)*.78));
            Pref.X=Left;Pref.Y=Top;
        }
    }
    private void Place() {
        Rect area=SystemParameters.WorkArea;
        if(placed) return;
        Rect virtualArea=new Rect(SystemParameters.VirtualScreenLeft,SystemParameters.VirtualScreenTop,SystemParameters.VirtualScreenWidth,SystemParameters.VirtualScreenHeight);
        if(!double.IsNaN(Pref.X) && !double.IsNaN(Pref.Y) && virtualArea.Contains(new Point(Pref.X+Width/2,Pref.Y+Height/2))) {
            Left=Pref.X;Top=Pref.Y;
        } else { Left=area.Right-Width-12;Top=area.Bottom-Height-8; }
        placed=true;
    }
    internal void Reveal() {wantsVisible=true;UpdateVisibility();}
    internal void UpdateVisibility() {
        if(closing)return;
        bool visible=wantsVisible && !(Pref.HideFullscreen && FullscreenQuery());
        if(visible && !IsVisible) ShowPet();
        else if(!visible && IsVisible) HidePet();
    }
    private void ShowPet() {
        if(closing)return;
        Place(); if(!IsVisible) {scene.Restart(clock.Elapsed.TotalSeconds);Show();} RefreshInput(); StartFrames(); Tick();
    }
    internal void Conceal() {wantsVisible=false;HidePet();}
    private void HidePet() {
        if(input!=null) input.Enable(false);
        singleTap.Stop();scene.ResetInput(); scene.Swap=-10; audio.Dispose(); musicPlaying=false;
        StopFrames(); if(IsVisible) Hide();
        if(pendingCat>=0)Switch(pendingCat);
        tray.Text="黏糊猫 · 已收起";
    }
    internal void Switch(int cat) {
        singleTap.Stop();scene.Now=clock.Elapsed.TotalSeconds;pendingCat=-1;
        if(IsVisible && cat!=Pref.Breed && scene.ReturningHeadset){
            pendingCat=cat;scene.StowForHandover(scene.Now);StartFrames();return;
        }
        scene.ChangeCat(cat); voiced=false; Save();
        if(IsVisible) StartFrames();
    }
    internal void Apply() {
        ScalePet();Topmost=Pref.Top;
        if(handle!=IntPtr.Zero) Input.Styles(handle,Pref.Through);
        scene.ResetInput(); if(Pref.Reduced || !Pref.Handover) scene.Swap=-10;
        if(!Pref.Voice || Pref.Paused || musicPlaying && !Pref.HeadphoneSound) audio.Dispose();musicPlaying=false;
        UpdateVisibility();RefreshInput();Save(); if(IsVisible) {StartFrames();Tick();}
    }
    private void RefreshInput() {
        if(input!=null && !input.Enable(IsVisible && !Pref.Paused)) {
            tray.Text="黏糊猫 · 键鼠同步未能切换";
        }
    }
    private void Save() { try {Pref.Save(settingsPath);} catch(IOException){tray.Text="黏糊猫 · 设置保存失败";} catch(UnauthorizedAccessException){tray.Text="黏糊猫 · 设置保存失败";} }
    internal void UpdateKeyboardSize(){scene.InvalidateVisual();Save();}
    private void StartFrames() {
        if(!IsVisible)return;
        if(Pref.Reduced){
            if(rendering)StopFrames();
            if(!frame.IsEnabled)frame.Start();
        }else if(!rendering){
            frame.Stop();rendering=true;CompositionTarget.Rendering+=OnComposition;
        }
    }
    private void OnComposition(object sender,EventArgs args){
        var time=((RenderingEventArgs)args).RenderingTime;
        if(time==lastComposition)return;
        lastComposition=time;Tick();
    }
    private void StopFrames(){
        frame.Stop();
        if(rendering)CompositionTarget.Rendering-=OnComposition;
        rendering=false;lastComposition=TimeSpan.MinValue;
    }
    private void Tick() {
        if(!Pref.Paused && IsVisible && PresentationSource.FromVisual(scene)!=null){
            var cursor=Forms.Cursor.Position;
            var screen=Forms.Screen.FromPoint(cursor).Bounds;
            scene.TrackScreenCursor(new Point(cursor.X,cursor.Y),new Rect(screen.X,screen.Y,screen.Width,screen.Height));
        }
        double t=scene.Now=clock.Elapsed.TotalSeconds;
        if(!voiced && scene.HandoverDuel(t)) {voiced=true;if(Pref.Voice) audio.Play(2,0,65);}
        scene.Advance(t);scene.ForgetKey(); scene.InvalidateVisual();
        if(pendingCat>=0 && !scene.ReturningHeadset)Switch(pendingCat);
        bool music=Pref.HeadphoneSound && scene.ListeningToMusic && !Pref.Paused;
        if(music && !musicPlaying)audio.Play(3,0,30);
        if(!music && musicPlaying)audio.StopMelody();
        musicPlaying=music;
        bool moving=scene.BusyMotion || scene.IsSwitching(t) || scene.PerformingIdleGesture;
        if(Pref.Reduced)frame.Interval=TimeSpan.FromMilliseconds(moving?16:500);
        if(tray.Text!="黏糊猫 · "+scene.Mood)tray.Text="黏糊猫 · "+scene.Mood;
    }
    private void KeyChange(int vk,bool pressed) {
        scene.Now=clock.Elapsed.TotalSeconds;
        if(!pressed){scene.ReleaseKey(vk);StartFrames();return;}
        string fallback=Pref.Privacy?"":KeyInterop.KeyFromVirtualKey(vk).ToString();
        if(fallback.Length>10) fallback=fallback.Substring(0,10);
        scene.ActivateKey(vk,fallback,true);
        if(Pref.KeySound)audio.Play(0,Pref.KeyTone,Pref.KeyVolume);
        StartFrames();
    }
    private void MouseAction(int x,int y,int button,bool absolute) {
        double t=clock.Elapsed.TotalSeconds;
        bool overPet=!Pref.Through && scene.IsMouseOver;
        Point hover=overPet?Mouse.GetPosition(scene):new Point();
        if(scene.IsMouseCaptured || (overPet && scene.OverCup(hover,t)))return;
        if(button!=0 && overPet){TouchSpot spot;double side;if(scene.SurfaceAt(hover,t,out spot,out side)==SurfaceTarget.Cat)return;}
        bool onHead=overPet && scene.Stroke(hover,t);
        if(!onHead){scene.PointerPacket(x,y,button,absolute,t);if(button!=0 && Pref.MouseSound)audio.Play(1,Pref.MouseTone,Pref.MouseVolume);}
        if(onHead || scene.BusyMotion)StartFrames();
    }
    public void Dispose() {
        fullscreenTimer.Stop();singleTap.Stop();StopFrames();if(input!=null) input.Dispose();audio.Dispose();tray.Visible=false;tray.Dispose();menu.Dispose();
    }
}
internal sealed class DutyHeader : Forms.ToolStripLabel {
    private readonly bool paused;
    private static readonly Gdi.Font NameFace=new Gdi.Font("Microsoft YaHei UI",10f,Gdi.FontStyle.Bold);
    private static readonly Gdi.Font StatusFace=new Gdi.Font("Microsoft YaHei UI",8f);
    internal DutyHeader(string name,bool paused):base(name){
        this.paused=paused;AccessibleDescription=paused?"键鼠同步已暂停":"键鼠同步中";
    }
    public override Gdi.Size GetPreferredSize(Gdi.Size constraint){
        int h=Forms.TextRenderer.MeasureText("猫",NameFace).Height;
        int w=Forms.TextRenderer.MeasureText(Text,NameFace).Width;
        return new Gdi.Size(w+h*3,h*2+10);
    }
    protected override void OnPaint(Forms.PaintEventArgs e){
        var g=e.Graphics;int h=Height;int pic=(int)(h*.74);int x=h/5+pic+8;
        bool native=Forms.SystemInformation.HighContrast;
        if(MenuSkin.Portrait!=null)g.DrawImage(MenuSkin.Portrait,new Gdi.Rectangle(h/5,(h-pic)/2,pic,pic));
        var flags=Forms.TextFormatFlags.NoPadding|Forms.TextFormatFlags.VerticalCenter|Forms.TextFormatFlags.SingleLine;
        Forms.TextRenderer.DrawText(g,Text,NameFace,new Gdi.Rectangle(x,1,Width-x,h*55/100),native?Gdi.SystemColors.MenuText:Gdi.Color.FromArgb(58,48,40),flags);
        int dot=Math.Max(4,h/10),cy=h*74/100;
        using(var b=new Gdi.SolidBrush(native?Gdi.SystemColors.MenuText:paused?Gdi.Color.FromArgb(157,123,83):Gdi.Color.FromArgb(82,131,108))){
            var state=g.Save();g.SmoothingMode=Gdi2D.SmoothingMode.AntiAlias;g.FillEllipse(b,x,cy-dot/2,dot,dot);g.Restore(state);
        }
        Forms.TextRenderer.DrawText(g,AccessibleDescription,StatusFace,new Gdi.Rectangle(x+dot+5,h*52/100,Width-x-dot-5,h*44/100),native?Gdi.SystemColors.MenuText:Gdi.Color.FromArgb(88,100,89),flags);
    }
}
internal sealed class MenuSkin : Forms.ToolStripProfessionalRenderer {
    private static readonly MenuSkin InkRenderer=new MenuSkin();
    private static readonly Gdi.Color Paper=Gdi.Color.FromArgb(252,249,243),Ink=Gdi.Color.FromArgb(55,48,43),
        Accent=Gdi.Color.FromArgb(54,92,80),Wash=Gdi.Color.FromArgb(223,237,228),Rule=Gdi.Color.FromArgb(218,210,199);
    private static readonly Gdi.Font Face=new Gdi.Font("Microsoft YaHei UI",9.5f);
    private static readonly Gdi.Font Symbols=new Gdi.Font("Segoe MDL2 Assets",9f);
    internal static readonly Gdi.Bitmap Portrait=LoadPortrait();
    private static Gdi.Bitmap LoadPortrait(){
        using(var s=typeof(Pet).Assembly.GetManifestResourceStream("cat.ico")){
            if(s==null)return null;
            using(var icon=new Gdi.Icon(s,64,64))return icon.ToBitmap();
        }
    }
    internal static void Apply(Forms.ToolStripDropDown strip){
        bool native=Forms.SystemInformation.HighContrast;
        if(native)strip.RenderMode=Forms.ToolStripRenderMode.System;else strip.Renderer=InkRenderer;
        strip.Font=Face;
        int unit=Math.Max(1,strip.Font.Height/6);
        strip.Padding=new Forms.Padding(unit,unit,unit,unit);
        strip.MinimumSize=Gdi.Size.Empty;
        foreach(Forms.ToolStripItem item in strip.Items){
            bool header=item is Forms.ToolStripLabel;
            if(item is Forms.ToolStripSeparator)continue;
            item.ForeColor=native?Gdi.SystemColors.MenuText:header?Accent:Ink;
            item.Padding=new Forms.Padding(unit,header?unit*2:unit,2*unit,header?unit*2:unit);
            var branch=item as Forms.ToolStripMenuItem;
            if(branch!=null && branch.HasDropDownItems)Apply(branch.DropDown);
        }
    }
    protected override void OnRenderToolStripBackground(Forms.ToolStripRenderEventArgs e){e.Graphics.Clear(Paper);}
    protected override void OnRenderImageMargin(Forms.ToolStripRenderEventArgs e){}
    protected override void OnRenderToolStripBorder(Forms.ToolStripRenderEventArgs e){
        using(var pen=new Gdi.Pen(Rule))e.Graphics.DrawRectangle(pen,0,0,e.ToolStrip.Width-1,e.ToolStrip.Height-1);
    }
    protected override void OnRenderSeparator(Forms.ToolStripSeparatorRenderEventArgs e){
        using(var pen=new Gdi.Pen(Rule))e.Graphics.DrawLine(pen,9,e.Item.Height/2,e.Item.Width-9,e.Item.Height/2);
    }
    protected override void OnRenderMenuItemBackground(Forms.ToolStripItemRenderEventArgs e){
        if(!e.Item.Selected && !e.Item.Pressed)return;
        int w=e.Item.Width-2,h=e.Item.Height-2,r=Math.Min(h,12);
        using(var path=new Gdi2D.GraphicsPath()){
            path.AddArc(1,1,r,r,180,90);path.AddArc(w-r,1,r,r,270,90);
            path.AddArc(w-r,h-r,r,r,0,90);path.AddArc(1,h-r,r,r,90,90);path.CloseFigure();
            var state=e.Graphics.Save();
            e.Graphics.SmoothingMode=Gdi2D.SmoothingMode.AntiAlias;
            using(var fill=new Gdi.SolidBrush(Wash))e.Graphics.FillPath(fill,path);
            e.Graphics.Restore(state);
        }
    }
    protected override void OnRenderItemText(Forms.ToolStripItemTextRenderEventArgs e){
        if(e.ToolStrip is Forms.ContextMenuStrip){
            string glyph=null;
            switch(e.Item.Text){
                case "显示":case "收起到托盘":glyph="\uE7F4";break;
                case "暂停键鼠同步":glyph="\uE769";break;
                case "恢复键鼠同步":glyph="\uE768";break;
                case "换班":glyph="\uE8AB";break;
                case "日常":glyph="\uE734";break;
                case "随机日常":glyph="\uE8B1";break;
                case "设置…":glyph="\uE713";break;
                case "退出":glyph="\uE8BB";break;
            }
            if(glyph!=null){
                var label=e.TextRectangle;int inset=Math.Max(4,label.Left/5);
                Forms.TextRenderer.DrawText(e.Graphics,glyph,Symbols,new Gdi.Rectangle(inset,0,label.Left-4,e.Item.Height),Accent,Forms.TextFormatFlags.HorizontalCenter|Forms.TextFormatFlags.VerticalCenter|Forms.TextFormatFlags.NoPadding);
                label.X+=inset;label.Width-=inset;e.TextRectangle=label;
            }
        }
        base.OnRenderItemText(e);
    }
    protected override void OnRenderArrow(Forms.ToolStripArrowRenderEventArgs e){
        var r=e.ArrowRectangle;float x=r.Left+r.Width*.5f,y=r.Top+r.Height*.5f;
        float k=Math.Max(2,e.Item.Height*.07f),sign=e.Direction==Forms.ArrowDirection.Left?-1:1;
        var s=e.Graphics.Save();e.Graphics.SmoothingMode=Gdi2D.SmoothingMode.AntiAlias;
        using(var p=new Gdi.Pen(Accent,Math.Max(1f,k*.5f)))e.Graphics.DrawLines(p,new[]{new Gdi.PointF(x-sign*k*.5f,y-k),new Gdi.PointF(x+sign*k*.5f,y),new Gdi.PointF(x-sign*k*.5f,y+k)});
        e.Graphics.Restore(s);
    }
    protected override void OnRenderItemCheck(Forms.ToolStripItemImageRenderEventArgs e){
        var r=e.ImageRectangle;var state=e.Graphics.Save();e.Graphics.SmoothingMode=Gdi2D.SmoothingMode.AntiAlias;
        using(var p=new Gdi.Pen(Accent,2f))e.Graphics.DrawLines(p,new[]{new Gdi.PointF(r.X+r.Width*.18f,r.Y+r.Height*.52f),new Gdi.PointF(r.X+r.Width*.42f,r.Y+r.Height*.73f),new Gdi.PointF(r.X+r.Width*.85f,r.Y+r.Height*.26f)});
        e.Graphics.Restore(state);
    }
}
internal sealed class Settings : Window {
    private readonly Pet pet;
    private readonly Preferences p;
    private readonly StackPanel body=new StackPanel {Margin=new Thickness(22,12,22,20)};
    internal Settings(Pet owner) {
        pet=owner;p=owner.Pref;Title="设置";Width=390;Height=560;
        WindowStartupLocation=WindowStartupLocation.CenterScreen;
        Background=new SolidColorBrush(Color.FromRgb(249,245,237));
        FontFamily=new FontFamily("Microsoft YaHei UI");FontSize=14;
        Content=new ScrollViewer {Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        var duty=new string[Pet.BreedOrder.Length];
        for(int i=0;i<duty.Length;i++) duty[i]=Pet.Breeds[Pet.BreedOrder[i]];
        Heading("值班的猫");Choice(duty,Pet.OrderedIndex(p.Breed),n=>pet.Switch(Pet.BreedOrder[n]));
        Toggle("换班时入场、顶额和退场",p.Handover,v=>p.Handover=v);
        Toggle("换班时轻声喵叫",p.Voice,v=>p.Voice=v);
        Heading("键盘与鼠标");
        Toggle("暂停键鼠同步",p.Paused,v=>p.Paused=v);
        Toggle("显示键帽文字",p.Labels,v=>p.Labels=v);
        Toggle("显示按键气泡",p.Bubbles,v=>p.Bubbles=v);
        Toggle("隐私模式（隐藏键位，双爪轻拍）",p.Privacy,v=>p.Privacy=v);
        Toggle("键盘音效",p.KeySound,v=>p.KeySound=v);
        Choice(new[]{"键盘音色 · 低沉","键盘音色 · 清脆","键盘音色 · 明亮"},p.KeyTone,n=>{p.KeyTone=n;pet.Apply();});
        Slider("键盘音量",0,100,5,p.KeyVolume,n=>p.KeyVolume=n);
        Toggle("鼠标音效",p.MouseSound,v=>p.MouseSound=v);
        Choice(new[]{"鼠标音色 · 轻点","鼠标音色 · 清脆","鼠标音色 · 硬朗"},p.MouseTone,n=>{p.MouseTone=n;pet.Apply();});
        Slider("鼠标音量",0,100,5,p.MouseVolume,n=>p.MouseVolume=n);
        Heading("日常");Toggle("随机日常动作",p.DailyLife,v=>p.DailyLife=v);
        Toggle("戴耳机时播放小曲",p.HeadphoneSound,v=>p.HeadphoneSound=v);
        Heading("桌面");Slider("缩放比例",Preferences.MinScale,Preferences.MaxScale,1,p.Scale,n=>p.Scale=n);
        Slider("键盘大小",Preferences.MinKeyboardScale,Preferences.MaxKeyboardScale,5,p.KeyboardScale,n=>p.KeyboardScale=n,true);
        Toggle("始终置顶",p.Top,v=>p.Top=v);
        Toggle("全屏时自动隐藏",p.HideFullscreen,v=>p.HideFullscreen=v);
        Toggle("鼠标穿透（仍可用托盘图标打开设置）",p.Through,v=>p.Through=v);
        Toggle("减少动态效果",p.Reduced,v=>p.Reduced=v);
        var hide=new Button {Content="收起黏糊猫，回到游戏",Margin=new Thickness(0,14,0,0),Padding=new Thickness(6)};
        hide.Click+=(s,e)=>{pet.Conceal();Close();};body.Children.Add(hide);
    }
    private void Heading(string s) {body.Children.Add(new TextBlock {Text=s,FontWeight=FontWeights.Bold,FontSize=18,Margin=new Thickness(0,11,0,5)});}
    private void Toggle(string s,bool initial,Action<bool> change) {
        var check=new CheckBox {Content=s,IsChecked=initial,Margin=new Thickness(0,5,0,4)};
        check.Click+=(o,e)=>{change(check.IsChecked==true);pet.Apply();};body.Children.Add(check);
    }
    private void Choice(string[] labels,int initial,Action<int> change) {
        var box=new ComboBox {ItemsSource=labels,SelectedIndex=initial,Margin=new Thickness(0,4,0,4)};
        box.SelectionChanged+=(s,e)=>{if(box.SelectedIndex>=0)change(box.SelectedIndex);};body.Children.Add(box);
    }
    private void Slider(string name,int min,int max,int step,int value,Action<int> change,bool layoutOnly=false) {
        var text=new TextBlock {Text=name+"  "+value+"%",Margin=new Thickness(0,6,0,0)};
        var slider=new Slider {Minimum=min,Maximum=max,Value=value,TickFrequency=step,IsSnapToTickEnabled=true};
        slider.ValueChanged+=(s,e)=>{int n=(int)slider.Value;text.Text=name+"  "+n+"%";change(n);
            if(layoutOnly)pet.UpdateKeyboardSize();else pet.Apply();};
        body.Children.Add(text);body.Children.Add(slider);
    }
}
}
