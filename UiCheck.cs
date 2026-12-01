using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Linq;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Forms;

namespace AzukiDesk {
internal static class UiCheck {
    [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)] private static extern IntPtr CreateDesktop(string name,IntPtr device,IntPtr mode,int flags,uint access,IntPtr security);
    [DllImport("user32.dll",SetLastError=true)] private static extern bool SetThreadDesktop(IntPtr desktop);
    [DllImport("user32.dll")] private static extern bool CloseDesktop(IntPtr desktop);
    [DllImport("user32.dll")] private static extern uint GetRegisteredRawInputDevices(IntPtr buffer,ref uint count,uint size);
    [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr handle,int index);
    private static void Assert(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
    private static uint Count() {
        uint count=0;
        if(GetRegisteredRawInputDevices(IntPtr.Zero,ref count,(uint)(IntPtr.Size+8))==uint.MaxValue)throw new InvalidOperationException("raw input enumeration");
        return count;
    }
    internal static int Run(string folder) {
        string report=Path.Combine(folder,"ui-check.txt");int result=1;
        // This test desktop is never switched to. No input is generated on the user's desktop.
        IntPtr desk=CreateDesktop("AzukiDeskTest"+Guid.NewGuid().ToString("N"),IntPtr.Zero,IntPtr.Zero,0,0x01ff,IntPtr.Zero);
        if(desk==IntPtr.Zero) {File.WriteAllText(report,"CreateDesktop failed "+Marshal.GetLastWin32Error());return 1;}
        var thread=new Thread(()=>{
            try {
                Assert(SetThreadDesktop(desk),"isolated desktop");
                var app=new System.Windows.Application {ShutdownMode=ShutdownMode.OnExplicitShutdown};
                var p=new Preferences();string path=Path.Combine(folder,"ui-test-preferences.xml");
                using(var pet=new Pet(p,path)) {
                    Assert(!pet.IsVisible && !pet.Listening && Count()==0,"tray-only startup");
                    var menu=pet.BuildMenu();
                    menu.Show(new System.Drawing.Point(25,25));
                    System.Windows.Forms.Application.DoEvents();
                    Assert(menu.Visible && menu.Items[0].Text.Contains(Pet.Breeds[0]),"visible menu with current cat");
                    var commands=menu.Items.OfType<ToolStripMenuItem>().ToArray();
                    var activities=commands.Single(item=>item.Text=="日常");
                    var shifts=commands.Single(item=>item.Text=="换班");
                    shifts.Select();
                    using(var bitmap=new System.Drawing.Bitmap(menu.Width,menu.Height)){
                        menu.DrawToBitmap(bitmap,menu.ClientRectangle);
                        bitmap.Save(Path.Combine(folder,"pet-menu.png"));
                    }
                    shifts.ShowDropDown();
                    Assert(shifts.DropDown.Visible && ((ToolStripMenuItem)shifts.DropDownItems[Pet.OrderedIndex(p.Breed)]).Checked,"active breed in submenu");
                    menu.Close();
                    commands.Single(item=>item.Text=="随机日常").PerformClick();
                    Assert(pet.IsVisible && ((Scene)pet.Content).ActionNow!=Pastime.None,"random event from tray");
                    pet.Conceal();
                    var shelf=(ToolStripMenuItem)activities.DropDownItems[activities.DropDownItems.Count-1];
                    Assert(shelf.DropDownItems.Count==3,"toy submenu populated");
                    shelf.DropDownItems[2].PerformClick();
                    Assert(pet.IsVisible,"tray toy starts while pet is hidden");
                    pet.Conceal();
                    pet.Reveal();Assert(pet.IsVisible && pet.Listening && Count()==2,"show and register keyboard and mouse");
                    using(var video=new Form()) {
                        video.FormBorderStyle=FormBorderStyle.None;video.StartPosition=FormStartPosition.Manual;
                        video.Bounds=Screen.PrimaryScreen.Bounds;video.Show();
                        Assert(Fullscreen.WindowIsFullscreen(video.Handle),"native fullscreen window detection");
                        video.Bounds=new System.Drawing.Rectangle(20,20,640,480);
                        Assert(!Fullscreen.WindowIsFullscreen(video.Handle),"native ordinary window excluded");
                        video.FormBorderStyle=FormBorderStyle.Sizable;video.WindowState=FormWindowState.Maximized;
                        Assert(!Fullscreen.WindowIsFullscreen(video.Handle),"native decorated maximized window excluded");
                        video.Close();
                    }
                    bool fullscreen=false;pet.FullscreenQuery=()=>fullscreen;
                    fullscreen=true;pet.UpdateVisibility();Assert(!pet.IsVisible&&!pet.Listening&&Count()==0,"fullscreen hides and releases input");
                    fullscreen=false;pet.UpdateVisibility();Assert(pet.IsVisible&&pet.Listening,"fullscreen exit restores");
                    pet.Conceal();fullscreen=true;pet.UpdateVisibility();fullscreen=false;pet.UpdateVisibility();Assert(!pet.IsVisible,"manual conceal remains hidden");
                    fullscreen=true;pet.Reveal();Assert(!pet.IsVisible,"startup/reveal during fullscreen stays hidden");
                    p.HideFullscreen=false;pet.Apply();Assert(pet.IsVisible,"toggle off restores during fullscreen");
                    Assert(!Preferences.Load(path).HideFullscreen,"fullscreen preference persists off");
                    p.HideFullscreen=true;pet.Apply();Assert(!pet.IsVisible,"toggle on hides immediately");
                    Assert(Preferences.Load(path).HideFullscreen,"fullscreen preference persists on");
                    fullscreen=false;pet.UpdateVisibility();
                    Assert(Fullscreen.Covers(-1920,0,1920,1080,-1920,0,1920,1080),"secondary monitor fullscreen bounds");
                    Assert(!Fullscreen.Covers(0,0,1920,1040,0,0,1920,1080),"ordinary maximized work area excluded");
                    File.WriteAllText(Path.Combine(folder,"fullscreen-check.txt"),"PASS: native fullscreen/ordinary/maximized window detection; hide + input suspension; restore; manual conceal; fullscreen startup; live toggle; persistence; secondary screen bounds; maximized exclusion");
                    pet.UpdateLayout();var scene=(Scene)pet.Content;
                    var cat=scene.BodyMatrix.Transform(new System.Windows.Point(171,83));
                    cat=new System.Windows.Point(cat.X*scene.ActualWidth/Scene.W,cat.Y*scene.ActualHeight/Scene.H);
                    var rim=new System.Windows.Point(259*scene.ActualWidth/Scene.W,141*scene.ActualHeight/Scene.H);
                    for(int i=0;i<65;i++){
                        var before=scene.ActionNow;
                        pet.PressSurface(cat,1);pet.ReleaseSurface();pet.PressSurface(cat,2);pet.ReleaseSurface();
                        Assert(scene.ActionNow!=Pastime.None && scene.ActionNow!=before,"double tap selects a different action");
                    }
                    scene.BeginPastime(Pastime.Pinwheel,scene.Now);
                    string drink=scene.Drink;pet.PressSurface(rim,1);pet.ReleaseSurface();
                    pet.FinishSingleTap();
                    Assert(scene.Drink==drink && scene.DrinkLevel==1 && scene.ActionNow==Pastime.Pinwheel,"single cup click only refills");
                    pet.PressSurface(rim,1);pet.ReleaseSurface();pet.PressSurface(rim,2);pet.ReleaseSurface();
                    Assert(scene.Drink!=drink && scene.DrinkLevel==1 && scene.ActionNow==Pastime.Pinwheel,"double cup click changes drink without triggering a cat action");
                    p.Paused=true;pet.Apply();Assert(!pet.Listening && Count()==0,"pause unregisters both devices");
                    p.Paused=false;p.Through=true;pet.Apply();
                    Assert((GetWindowLong(new WindowInteropHelper(pet).Handle,-20)&0x20)!=0,"window click-through style");
                    Assert(Count()==2,"resume");
                    var panel=new Settings(pet);panel.Show();panel.UpdateLayout();Assert(panel.IsVisible,"settings window opens");
                    double windowWidth=pet.Width;
                    var scroll=(System.Windows.Controls.ScrollViewer)panel.Content;
                    var body=(System.Windows.Controls.StackPanel)scroll.Content;
                    foreach(var child in body.Children){
                        var slider=child as System.Windows.Controls.Slider;
                        if(slider!=null && slider.Minimum==Preferences.MinKeyboardScale && slider.Maximum==Preferences.MaxKeyboardScale)
                            slider.Value=Preferences.MinKeyboardScale;
                    }
                    Assert(Preferences.Load(path).KeyboardScale==Preferences.MinKeyboardScale && pet.Width==windowWidth,"keyboard slider persists independently");
                    panel.Close();
                    pet.Switch(1);Assert(Preferences.Load(path).Breed==1,"bean black selection");
                    pet.Switch(3);Assert(Preferences.Load(path).Breed==3,"original black selection");
                    p.Scale=Preferences.MinScale;pet.Apply();double small=pet.Width;
                    p.Scale=Preferences.MaxScale;pet.Apply();
                    double expectedSmall=Scene.W*(.84/.54)*Preferences.MinScale/100;
                    double expectedLarge=Scene.W*(.84/.54)*Preferences.MaxScale/100;
                    Assert(Math.Abs(small-expectedSmall)<=1 && Math.Abs(pet.Width-expectedLarge)<=1,"full size range "+small+" / "+pet.Width);
                    Assert(Preferences.Load(path).Scale==Preferences.MaxScale,"size persistence");
                    pet.Conceal();Assert(!pet.IsVisible && !pet.Listening && Count()==0,"conceal unregisters both devices");
                }
                app.Shutdown();result=0;
                File.WriteAllText(report,"PASS: isolated Windows desktop, tray-only launch, show, real Windows Raw Input registration, pause/resume, click-through style, settings window, breed persistence, hide and unregister.");
            } catch(Exception e) {File.WriteAllText(report,e.ToString());}
        });
        thread.SetApartmentState(ApartmentState.STA);thread.Start();thread.Join();CloseDesktop(desk);return result;
    }
}
}
