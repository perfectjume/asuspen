using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using Windows.Devices.Input;
using Windows.Devices.Haptics;
using W=Windows.Devices.Haptics.KnownSimpleHapticsControllerWaveforms;

partial class Pulse:Form {
 [StructLayout(LayoutKind.Sequential)] struct Device {public ushort page,usage; public uint flags; public IntPtr target;}
 [DllImport("user32")] static extern bool RegisterRawInputDevices(Device[] d,uint count,int size);
 [DllImport("user32")] static extern uint GetRawInputData(IntPtr h,uint cmd,byte[] b,ref uint n,int header);
 [DllImport("user32")] static extern uint GetRawInputDeviceInfoW(IntPtr h,uint cmd,byte[] b,ref uint n);
 [DllImport("user32")] static extern bool GetPointerPenInfo(uint id,byte[] info);
 [DllImport("hid")] static extern int HidP_GetUsageValue(int type,ushort page,ushort link,ushort usage,out uint value,byte[] data,byte[] report,int len);
 [DllImport("hid")] static extern int HidP_GetSpecificValueCaps(int type,ushort page,ushort link,ushort usage,byte[] caps,ref ushort count,byte[] data);
 [DllImport("hid")] static extern int HidP_GetUsages(int type,ushort page,ushort link,ushort[] usages,ref uint count,byte[] data,byte[] report,int len);
 SimpleHapticsController motor;
 SimpleHapticsControllerFeedback tap,hold;
 Label state=new Label(),meter=new Pad(),input=new Label();
 Rail strength=new Rail();
 Switch enabled=new Switch(),startup=new Switch();
 NotifyIcon tray=new NotifyIcon();
 Timer timer=new Timer();
 RegistryKey settings=Registry.CurrentUser.CreateSubKey(@"Software\PenRipple");
 const string Run=@"Software\Microsoft\Windows\CurrentVersion\Run";
 bool down,playing,raw,quit;
 int began,last,refresh,events; bool sustained;
 double pressure,level;
 IntPtr device;
 byte[] data;
 uint maximum=4095;
 void Place(Control c,string title,int x,int y,int width,int height,float size){
  c.Text=title;c.SetBounds(x,y,width,height);c.Font=new Font("Segoe UI",size);Controls.Add(c);
 }
 Pulse(){
  Design();
  tray.Icon=Icon;tray.Text=Text;tray.DoubleClick+=delegate{Open();};
  tray.ContextMenu=new ContextMenu(new MenuItem[]{new MenuItem("Open PenRipple",delegate{Open();}),new MenuItem("Exit",delegate{quit=true;Close();})});
  tray.Visible=true;ConfigureUpdates();
  timer.Interval=16;timer.Tick+=delegate{Tick();};timer.Start();
 }
 void Open(){Show();WindowState=FormWindowState.Normal;Activate();}
 protected override void OnHandleCreated(EventArgs e){
  base.OnHandleCreated(e);
  raw=RegisterRawInputDevices(new[]{new Device{page=13,usage=2,flags=256,target=Handle}},1,Marshal.SizeOf(typeof(Device)));
  input.Text=raw?"Background listener ready":"Local input only";
 }
 void Bind(uint id){
  var pen=PenDevice.GetFromPointerId(id);
  motor=pen==null?null:pen.SimpleHapticsController;
  if(motor==null){state.Text="Windows did not expose pen haptics. Check pen settings and touch here again.";return;}
  tap=hold=null;
  foreach(var f in motor.SupportedFeedback){
   uint w=f.Waveform;
   if(w==W.Click || (tap==null && (w==W.Press || w==W.Success || w==W.Step || w==W.Collide || w==W.Hover)))tap=f;
   if(w==W.BuzzContinuous || (hold==null && (w==W.InkContinuous || w==W.PencilContinuous || w==W.RumbleContinuous || w==W.MarkerContinuous || w==W.BrushContinuous)))hold=f;
  }
  state.Text=(hold!=null?"Continuous feedback available":tap!=null?"Tap only - no continuous effect":"No compatible effects")+(motor.IsIntensitySupported?" • adjustable intensity":" • fixed intensity");
 }
 void Stop(){
  if(playing && motor!=null)try{motor.StopFeedback();}catch{motor=null;}
  playing=false;
 }
 void Send(SimpleHapticsControllerFeedback f,double value){
  if(f==null || motor==null || !enabled.Checked || value<=0)return;
  try{
   if(motor.IsIntensitySupported)motor.SendHapticFeedback(f,value);else motor.SendHapticFeedback(f);
   playing=true;level=value;refresh=Now;
   string status=(f==tap?"Pulse":"Continuous")+" sent  •  "+(motor.IsIntensitySupported?value.ToString("P0"):"fixed power");
   if(state.Text!=status)state.Text=status;
  }catch(Exception ex){Stop();motor=null;state.Text="Touch the pad to reconnect. Windows error "+ex.HResult.ToString("X");}
 }
 static readonly System.Diagnostics.Stopwatch clock=System.Diagnostics.Stopwatch.StartNew();
 static int Now{get{return unchecked((int)clock.ElapsedMilliseconds);}}
 bool rawDown,pointerDown,near,pendingRelease;
 int lastRawPressure;bool hasRawPressure;
 static bool PreferRaw(bool hasRaw,int elapsed){return hasRaw && elapsed>=0 && elapsed<12;}
 int rawAt,pointerAt,nearAt;
 static bool ContactSignal(bool tip,uint value,bool other,int elapsed){
  return tip || value>0 || (other && elapsed>=0 && elapsed<36);
 }
 void Report(bool hid,bool tip,uint value,double normalized,bool inRange,bool release){
  int now=Now;
  if(inRange){near=true;nearAt=now;}else near=false;
  if(release){
   hasRawPressure=rawDown=pointerDown=false;
   Contact(false,0);
   return;
  }
  bool pressed=ContactSignal(tip,value,hid?pointerDown:rawDown,now-(hid?pointerAt:rawAt));
  if(hid){rawDown=tip||value>0;rawAt=now;}
  else{pointerDown=tip||value>0;pointerAt=now;}
  pendingRelease=pressed && !tip && value==0;
  if(pendingRelease)return;
  if(!pressed)hasRawPressure=false;
  if(!hid && down && pressed && pressure>0 && PreferRaw(hasRawPressure,now-lastRawPressure))normalized=pressure;
  Contact(pressed,normalized);
 }
 void Contact(bool pressed,double p){
  last=Now;pressure=Math.Min(1,p);
  if(pressed && !down){if(previewing)Stop();previewing=false;hidPos=winPos=moved=false;began=last;sustained=false;events++;StartDrawing();}
  if(!pressed && down){
   Stop();
   if(IsTap(last-began,moved) && tap!=null){Send(tap,TapIntensity(taps.Value));playing=false;}
  }
  down=pressed;
 }
 void StartDrawing(){
  Send(hold,Scale(strength.Value,pressure,floor.Value));
  sustained=playing;
 }
 static bool IsTap(int age,bool motion){return !motion && age>=0 && age<170;}
 bool hidPos,winPos,moved;
 int hx,hy,wx,wy,motionAt;
 void Position(int x,int y,bool hid){
  if(!down)return;
  int a=hid?hx:wx,b=hid?hy:wy;
  bool known=hid?hidPos:winPos;
  if(known && Math.Abs((long)x-a)<(hid?12:3) && Math.Abs((long)y-b)<(hid?12:3))return;
  if(known){motionAt=Now;moved=true;}
  if(hid){hx=x;hy=y;hidPos=true;}else{wx=x;wy=y;winPos=true;}
 }
 static int Phase(int age,bool motion,int idle){
  if(age<170)return 1;
  if(motion && idle<170)return 1;
  return 2;
 }
 static double Output(int phase,int tapLevel,int drawLevel,int minimum,int holdLevel,double p){
  return phase==0?TapIntensity(tapLevel):phase==1?Scale(drawLevel,p,minimum):holdLevel/100.0;
 }
 static double TapIntensity(int intensity){return intensity/100.0;}
 static double Scale(int intensity,double p,int minimum=40){
  if(intensity==0)return 0;
  if(intensity==100)return 1;
  double raw=intensity/100.0*(.24+.76*Math.Sqrt(p));
  double low=minimum/100.0;
  return low+(1-low)*raw;
 }
 static bool TestCurve(){
  if(!ContactSignal(true,0,false,100) || !ContactSignal(false,1,false,100) || ContactSignal(false,0,false,0) || !ContactSignal(false,0,true,8) || ContactSignal(false,0,true,40))return false;
  if(Output(1,0,100,0,0,0)!=1 || Output(2,0,0,0,100,0)!=1)return false;
  if(!PreferRaw(true,5) || PreferRaw(true,20) || PreferRaw(false,0))return false;
  if(Phase(0,true,0)!=1 || Phase(0,false,0)!=1 || Phase(55,false,0)!=1 || Phase(170,false,0)!=2 || !IsTap(75,false) || IsTap(75,true) || IsTap(180,false) || Phase(10,true,0)!=1 || Phase(80,true,10)!=1 || Phase(220,true,180)!=2 || Phase(220,false,0)!=2)return false;
  for(int i=0;i<=100;i++)for(int j=0;j<=100;j++){
   if(Output(0,i,j,j,j,.5)!=i/100.0 || Output(2,j,j,j,i,.5)!=i/100.0 || Output(1,j,i,25,j,.5)!=Scale(i,.5,25))return false;
   if(TapIntensity(i)!=i/100.0)return false;
   double p=j/100.0,v=Scale(i,p);
   if(v>1 || (i==0 && v!=0) || (i>0 && (v<=.40 || v<=Scale(i-1,p))))return false;
   if(i==100 && v!=1)return false;
   if(i>0 && i<100 && j>0 && v<=Scale(i,(j-1)/100.0))return false;
  }
  return TapIntensity(2)==.02 && TapIntensity(5)==.05 && Scale(2,0,40)>.40 && Math.Abs(Scale(5,1)-.43)<1e-9 && Scale(5,0)>.40 && Scale(0,1,80)==0 && Scale(5,1,0)==.05 && Scale(100,1)==1;
 }
 void Tick(){
  int now=Now;
  if(previewing && now-previewAt>=250){previewing=false;Stop();}
  if(down && (now-last>1200 || (pendingRelease && now-last>=36))){down=hasRawPressure=rawDown=pointerDown=false;Stop();}
  if(down && motor!=null){
   int phase=Phase(now-began,moved,now-motionAt);
   double v=Output(phase,taps.Value,strength.Value,floor.Value,stationary.Value,pressure);
   if(v<=0){Stop();sustained=false;}
   else if(enabled.Checked){
    bool changed=motor.IsIntensitySupported && Math.Abs(level-v)>(phase==2?.001:.004) && now-refresh>=8;
    if(hold!=null && (!playing || now-refresh>=650 || changed || !sustained)){
     Send(hold,v);
     sustained=playing;
    }
   }
  }
  if(!Visible)return;
  string s=down?(pressure==0?"Contact at 0%":pressure<.01?"Pressure <1%":"Pressure "+pressure.ToString("P0")):near && now-nearAt<250?"Hover only":"Tap or draw here";
  if(meter.Text!=s){meter.Text=s;meter.Invalidate();}

 }
 void ReadRaw(IntPtr h){
  int header=8+2*IntPtr.Size;uint n=0;
  GetRawInputData(h,0x10000003,null,ref n,header);
  if(n<header+8 || n>65536)return;
  byte[] b=new byte[n];if(GetRawInputData(h,0x10000003,b,ref n,header)!=n || BitConverter.ToInt32(b,0)!=2)return;
  IntPtr d=new IntPtr(IntPtr.Size==8?BitConverter.ToInt64(b,8):BitConverter.ToInt32(b,8));
  if(d!=device || data==null){
   uint k=0;GetRawInputDeviceInfoW(d,0x20000005,null,ref k);if(k==0 || k>1048576)return;
   byte[] desc=new byte[k];if(GetRawInputDeviceInfoW(d,0x20000005,desc,ref k)==uint.MaxValue)return;
   data=desc;device=d;byte[] caps=new byte[72];ushort one=1;
   if(HidP_GetSpecificValueCaps(0,13,0,48,caps,ref one,data)>=0)maximum=Math.Max(1u,BitConverter.ToUInt32(caps,44));
  }
  int size=BitConverter.ToInt32(b,header);if(size<=0 || size>b.Length-header-8)return;
  byte[] report=new byte[size];ushort[] buttons=new ushort[64];
  for(int i=header+8;i+size<=b.Length;i+=size){
   Buffer.BlockCopy(b,i,report,0,size);uint p,count=64;
   bool valid=HidP_GetUsageValue(0,13,0,48,out p,data,report,size)>=0;
   bool keys=HidP_GetUsages(0,13,0,buttons,ref count,data,report,size)>=0;
   bool tip=keys && Array.IndexOf(buttons,(ushort)66,0,(int)count)>=0;
   bool range=keys && Array.IndexOf(buttons,(ushort)50,0,(int)count)>=0;
   if(valid || tip || range || (keys && rawDown))Report(true,tip,valid?p:0,valid?(double)p/maximum:0,range||tip||p>0,false);
   if(valid && down && (tip || p>0)){lastRawPressure=Now;hasRawPressure=true;}
   uint x,y;
   if(down && HidP_GetUsageValue(0,1,0,48,out x,data,report,size)>=0 && HidP_GetUsageValue(0,1,0,49,out y,data,report,size)>=0)Position((int)x,(int)y,true);
  }
 }
 protected override void WndProc(ref Message m){
  try{
   if(m.Msg==255){ReadRaw(m.LParam);Tick();}
   if(m.Msg==0x246 || m.Msg==0x245 || m.Msg==0x247 || m.Msg==0x249){
    uint id=(uint)(m.WParam.ToInt64()&65535);byte[] info=new byte[160];
    if(GetPointerPenInfo(id,info)){
     bool fresh=motor==null;
     if((fresh && m.Msg!=0x245) || (m.Msg==0x246 && !down))Bind(id);
     if(fresh && motor!=null && down && m.Msg!=0x247)StartDrawing();
     int flags=BitConverter.ToInt32(info,12);
     bool contact=(flags&4)!=0 || m.Msg==0x246;
     int offset=IntPtr.Size==8?104:96;
     uint force=(BitConverter.ToInt32(info,offset-4)&1)!=0?BitConverter.ToUInt32(info,offset):0;
     if(m.Msg!=0x249)Report(false,contact,force,force/1024.0,(flags&2)!=0,m.Msg==0x247 || (flags&0x8000)!=0);
     int xy=IntPtr.Size==8?32:24;
     if(m.Msg!=0x249){Position(BitConverter.ToInt32(info,xy),BitConverter.ToInt32(info,xy+4),false);Tick();}
    }
   }
  }catch(Exception ex){state.Text="Pen input error "+ex.HResult.ToString("X");}
  base.WndProc(ref m);
 }
 protected override void OnFormClosing(FormClosingEventArgs e){
  if(!quit && e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();return;}
  quit=true;if(save.Enabled)SaveLevels();save.Dispose();checks.Dispose();Stop();tray.Dispose();settings.Dispose();base.OnFormClosing(e);
 }
 [STAThread] static int Main(string[] args){
  if(args.Length==2 && args[0]=="/verify")return VerifyTest(args[1]);
  if(Array.IndexOf(args,"/test")>=0)return TestCurve()?0:1;
  bool first;using(var gate=new System.Threading.Mutex(true,"Local\\PenRippleApp",out first)){
   if(!first){MessageBox.Show("PenRipple is running. Double-click its tray icon to open it.");return 0;}
   SetProcessDPIAware();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
   var app=new Pulse();var handle=app.Handle;
   if(Array.IndexOf(args,"/install")>=0)app.startup.Checked=true;
   if(Array.IndexOf(args,"/tray")>=0){app.FormClosed+=delegate{Application.ExitThread();};Application.Run();}else Application.Run(app);
  }return 0;
 }
}

















