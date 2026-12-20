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
  timer.Interval=20;timer.Tick+=delegate{Tick();};timer.Start();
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
   if(w==W.Click || (tap==null && (w==W.Press || w==W.Success)))tap=f;
   if(w==W.BuzzContinuous || (hold==null && (w==W.InkContinuous || w==W.PencilContinuous || w==W.RumbleContinuous || w==W.MarkerContinuous || w==W.BrushContinuous)))hold=f;
  }
  state.Text=(hold!=null?"Continuous feedback available":tap!=null?"Pulse feedback only":"No compatible effects")+(motor.IsIntensitySupported?" • adjustable intensity":" • fixed intensity");
 }
 void Stop(){
  if(playing && motor!=null)try{motor.StopFeedback();}catch{motor=null;}
  playing=false;
 }
 void Send(SimpleHapticsControllerFeedback f,double value){
  if(f==null || motor==null || !enabled.Checked || strength.Value==0)return;
  try{
   if(motor.IsIntensitySupported)motor.SendHapticFeedback(f,value);else motor.SendHapticFeedback(f);
   playing=true;level=value;refresh=Environment.TickCount;
  }catch(Exception ex){Stop();motor=null;state.Text="Touch the pad to reconnect. Windows error "+ex.HResult.ToString("X");}
 }
 void Contact(bool pressed,double p){
  last=Environment.TickCount;pressure=Math.Min(1,p);
  if(pressed && !down){previewing=false;began=last;sustained=false;events++;Send(tap??hold,TapIntensity(strength.Value));}
  if(!pressed && down){if(last-began>=42 || tap==null)Stop();else playing=false;}
  down=pressed;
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
  for(int i=0;i<=100;i++)for(int j=0;j<=100;j++){
   if(TapIntensity(i)!=i/100.0)return false;
   double p=j/100.0,v=Scale(i,p);
   if(v>1 || (i==0 && v!=0) || (i>0 && (v<=.40 || v<=Scale(i-1,p))))return false;
   if(i==100 && v!=1)return false;
   if(i>0 && i<100 && j>0 && v<=Scale(i,(j-1)/100.0))return false;
  }
  return TapIntensity(2)==.02 && TapIntensity(5)==.05 && Scale(2,0,40)>.40 && Math.Abs(Scale(5,1)-.43)<1e-9 && Scale(5,0)>.40 && Scale(0,1,80)==0 && Scale(5,1,0)==.05 && Scale(100,1)==1;
 }
 void Tick(){
  int now=Environment.TickCount;
  if(previewing && now-previewAt>=250){previewing=false;Stop();}
  if(down && now-last>1200){down=false;Stop();}
  if(down && now-began>=42 && motor!=null){
   double v=Scale(strength.Value,pressure,floor.Value);
   if(!playing || now-refresh>=(hold==null?85:650) || (motor.IsIntensitySupported && Math.Abs(level-v)>(strength.Value<15?.003:.025) && now-refresh>=35) || !sustained){Send(hold??tap,v);sustained=true;}
  }
  string s=down?"Pressure   "+pressure.ToString("P0"):"Tap or draw here";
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
   if(valid || keys)Contact(keys?Array.IndexOf(buttons,(ushort)66,0,(int)count)>=0:p>0,valid?(double)p/maximum:.5);
  }
 }
 protected override void WndProc(ref Message m){
  try{
   if(m.Msg==255)ReadRaw(m.LParam);
   if(m.Msg==0x246 || m.Msg==0x245 || m.Msg==0x247 || m.Msg==0x249){
    uint id=(uint)(m.WParam.ToInt64()&65535);byte[] info=new byte[160];
    if(GetPointerPenInfo(id,info)){
     bool fresh=motor==null;
     if((fresh && m.Msg!=0x245) || (m.Msg==0x246 && !down))Bind(id);
     if(fresh && motor!=null && down)Send(tap??hold,TapIntensity(strength.Value));
     if(m.Msg!=0x249)Contact((BitConverter.ToInt32(info,12)&4)!=0,BitConverter.ToUInt32(info,IntPtr.Size==8?104:96)/1024.0);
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










