using System;
using System.Collections.Generic;
using System.IO;
using System.Media;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Input;
using System.Xml.Serialization;

namespace AzukiDesk {
public sealed class Preferences {
    internal const int MinScale=15,MaxScale=320;
    public int ScaleRevision;
    internal const int MinKeyboardScale=65,MaxKeyboardScale=125;
    public int KeyboardScale=100;
    public int Breed=0, Scale=65, KeyTone=0, MouseTone=0, KeyVolume=50, MouseVolume=50;
    public bool Handover=true, Voice=true, KeySound=false, MouseSound=false, Labels=true, Bubbles=true;
    public bool HideFullscreen=true;
    public bool DailyLife=true, HeadphoneSound=false;
    public bool Privacy=false, Paused=false, Through=false, Top=true, Reduced=false;
    public double X=double.NaN, Y=double.NaN;
    private static readonly string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AzukiDesk");
    internal static readonly string FilePath=Path.Combine(dir,"preferences.xml");
    internal static Preferences Load(string path) {
        if(File.Exists(path)) try {
            using(var stream=File.OpenRead(path)) {
                var s=(Preferences)new XmlSerializer(typeof(Preferences)).Deserialize(stream);
                s.Breed=Math.Max(0,Math.Min(Pet.Breeds.Length-1,s.Breed)); if(s.ScaleRevision==0){s.Scale=s.Scale==90?65:(int)Math.Round(s.Scale*(.54/.84));s.ScaleRevision=1;}
                s.Scale=Math.Max(MinScale,Math.Min(MaxScale,s.Scale));
                s.KeyboardScale=Math.Max(MinKeyboardScale,Math.Min(MaxKeyboardScale,s.KeyboardScale));
                s.KeyTone=Math.Max(0,Math.Min(2,s.KeyTone)); s.MouseTone=Math.Max(0,Math.Min(2,s.MouseTone));
                return s;
            }
        } catch(IOException) {} catch(InvalidOperationException) {}
        return new Preferences();
    }
    internal void Save(string path) {
        ScaleRevision=1;
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string temp=path+".tmp";
        using(var stream=File.Create(temp)) new XmlSerializer(typeof(Preferences)).Serialize(stream,this);
        if(File.Exists(path)) File.Replace(temp,path,null); else File.Move(temp,path);
    }
}
internal sealed class Audio : IDisposable {
    private readonly Dictionary<string,SoundPlayer> samples=new Dictionary<string,SoundPlayer>();
    private SoundPlayer lastPlayer;
    private int lastKind=-1;
    private long foregroundUntil;
    internal void StopMelody() {
        if(lastKind==3 && lastPlayer!=null){lastPlayer.Stop();lastKind=-1;foregroundUntil=0;}
    }
    internal static byte[] Wave(int kind,int tone,int volume) {
        int rate=22050, count=(int)(rate*(kind==3?6.4:kind==0?.075:.045));
        var noise=new Random(17+tone);
        using(var output=new MemoryStream()) using(var b=new BinaryWriter(output)) {
            b.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); b.Write(36+count*2);
            b.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); b.Write(16); b.Write((short)1); b.Write((short)1);
            b.Write(rate); b.Write(rate*2); b.Write((short)2); b.Write((short)16);
            b.Write(System.Text.Encoding.ASCII.GetBytes("data")); b.Write(count*2);
            int[] notes={0,4,7,9,7,4,2,0,4,7,11,9,7,2,4,0};
            for(int i=0;i<count;i++) {
                double t=(double)i/rate, v;
                if(kind==3) {
                    int note=Math.Min(15,(int)(t/.4));double beat=t-note*.4;
                    double f=261.63*Math.Pow(2,notes[note]/12.0);
                    v=(Math.Sin(2*Math.PI*f*t)+.22*Math.Sin(4*Math.PI*f*t))*.52*Math.Min(1,beat/.015)*Math.Exp(-beat*10);
                } else {
                    double freq=(kind==0?920:1700)*(1+tone*.45);
                    v=(Math.Sin(2*Math.PI*freq*t)*.38+(noise.NextDouble()*2-1)*.62)*Math.Exp(-t*(kind==0?70:120));
                }
                b.Write((short)(Math.Max(-1,Math.Min(1,v))*16000*Math.Max(0,Math.Min(100,volume))/100));
            }
            return output.ToArray();
        }
    }
    internal void Play(int kind,int tone,int volume) {
        if(volume<=0) return;
        long now=System.Diagnostics.Stopwatch.GetTimestamp();
        if(kind<2 && now<foregroundUntil)return;
        string id=kind+"-"+tone+"-"+volume;
        SoundPlayer p;
        if(!samples.TryGetValue(id,out p)) {
            if(samples.Count>=45) Clear();
            Stream sound=kind==2?typeof(Audio).Assembly.GetManifestResourceStream("handover.wav"):new MemoryStream(Wave(kind,tone,volume));
            p=new SoundPlayer(sound); p.Load(); samples[id]=p;
        }
        try { p.Play();lastPlayer=p;lastKind=kind;
            if(kind>=2)foregroundUntil=now+(long)((kind==2?.68:6.4)*System.Diagnostics.Stopwatch.Frequency); } catch(InvalidOperationException) {}
    }
    private void Clear() { foreach(var p in samples.Values) { p.Stop(); var stream=p.Stream; p.Dispose(); stream.Dispose(); } samples.Clear();lastPlayer=null;lastKind=-1;foregroundUntil=0; }
    public void Dispose() { Clear(); }
}

// Windows Raw Input is registered only while the pet is visible and sync is enabled.
// The display uses physical key identifiers. No text conversion, history, or disk logging.
internal sealed class Input : IDisposable {
    [StructLayout(LayoutKind.Sequential)] private struct Device { internal ushort Page, Usage; internal uint Flags; internal IntPtr Target; }
    [DllImport("user32.dll",SetLastError=true)] private static extern bool RegisterRawInputDevices(Device[] devices,uint count,uint size);
    [DllImport("user32.dll")] private static extern uint GetRawInputData(IntPtr handle,uint command,IntPtr data,ref uint size,uint header);
    [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr handle,int index);
    [DllImport("user32.dll")] private static extern int SetWindowLong(IntPtr handle,int index,int value);
    private readonly HwndSource source;
    private readonly Action<int,bool> key;
    private readonly Action<int,int,int,bool> mouse;
    private readonly int header=IntPtr.Size==8?24:16;
    private IntPtr buffer=Marshal.AllocHGlobal(128);
    internal bool Active {get;private set;}
    internal Input(IntPtr handle,Action<int,bool> keyAction,Action<int,int,int,bool> mouseAction) {
        source=HwndSource.FromHwnd(handle); key=keyAction; mouse=mouseAction; source.AddHook(Message);
    }
    internal static void Styles(IntPtr handle,bool through) {
        int style=GetWindowLong(handle,-20) | 0x08000000 | 0x80;
        SetWindowLong(handle,-20,through?style|0x20:style&~0x20);
    }
    internal bool Enable(bool enable) {
        if(enable==Active) return true;
        var devices=new Device[2];
        for(int i=0;i<2;i++) devices[i]=new Device {Page=1,Usage=(ushort)(i==0?6:2),Flags=enable?0x100u:1u,Target=enable?source.Handle:IntPtr.Zero};
        if(!RegisterRawInputDevices(devices,2,(uint)Marshal.SizeOf(typeof(Device)))) return false;
        Active=enable; return true;
    }
    internal static void Decode(IntPtr data,int headerSize,Action<int,bool> keyAction,Action<int,int,int,bool> mouseAction) {
        int type=Marshal.ReadInt32(data);
        var payload=IntPtr.Add(data,headerSize);
        if(type==1) {
            int flags=(ushort)Marshal.ReadInt16(payload,2), code=(ushort)Marshal.ReadInt16(payload,6);
            if(code==255 || code==0) return;
            if(code==16 && Marshal.ReadInt16(payload)==54) code=161;
            if((flags&2)!=0 && code==17) code=163;
            if((flags&2)!=0 && code==18) code=165;
            keyAction(code,(flags&1)==0);
        } else if(type==0) {
            int flags=(ushort)Marshal.ReadInt16(payload,4);
            int click=(flags&1)!=0?1:(flags&4)!=0?2:(flags&16)!=0?3:(flags&0x400)!=0?(Marshal.ReadInt16(payload,6)>0?4:5):0;
            int x=Marshal.ReadInt32(payload,12), y=Marshal.ReadInt32(payload,16);
            if(x!=0 || y!=0 || click!=0) mouseAction(x,y,click,(Marshal.ReadInt16(payload,0)&1)!=0);
        }
    }
    private IntPtr Message(IntPtr hwnd,int msg,IntPtr wp,IntPtr lp,ref bool handled) {
        if(msg==0x00FF && Active) {
            uint size=128;
            uint n=GetRawInputData(lp,0x10000003,buffer,ref size,(uint)header);
            if(n!=uint.MaxValue && n>=header+16 && (Marshal.ReadInt32(buffer)!=0 || n>=header+24))
                Decode(buffer,header,key,mouse);
        }
        return IntPtr.Zero;
    }
    public void Dispose() { Enable(false); source.RemoveHook(Message); Marshal.FreeHGlobal(buffer); }
}
}
