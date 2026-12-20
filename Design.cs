using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Microsoft.Win32;
partial class Pulse {
 [System.Runtime.InteropServices.DllImport("user32")] static extern bool SetProcessDPIAware();
 [System.Runtime.InteropServices.DllImport("user32")] static extern uint GetDpiForSystem();
 static float zoom=1;
 static int Px(int n){return (int)Math.Round(n*zoom);}
 static void Prepare(Graphics g){g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;g.ScaleTransform(zoom,zoom);g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;}
 static int Logical(int x){return (int)Math.Round(x/zoom);}
 Label hint=new Label();
 Timer save=new Timer{Interval=300};
 void SaveLevels(){save.Stop();settings.SetValue("Strength",strength.Value);settings.SetValue("Floor",floor.Value);settings.SetValue("TapLevel",taps.Value);settings.SetValue("HoldLevel",stationary.Value);}
 void Changed(){save.Stop();save.Start();ShowAmount();}
 bool previewing;int previewAt;
 void PreviewMinimum(){
  if(!enabled.Checked || strength.Value==0 || floor.Value==0){state.Text="Turn on haptics and raise both drawing levels above zero.";return;}
  if(motor==null){state.Text="Touch the test pad with your pen first.";return;}
  if(hold==null && tap==null){state.Text="No compatible pen effect available.";return;}
  Stop();Send(hold??tap,floor.Value/100.0);
  if(playing){previewing=true;previewAt=Environment.TickCount;state.Text=motor.IsIntensitySupported?"Test sent at "+floor.Value+"%. Raise the minimum if too faint.":"This pen reports fixed intensity.";}
 }
 static Color Paper=Color.FromArgb(246,245,241),Black=Color.FromArgb(30,30,32),Gray=Color.FromArgb(95,96,101),Orange=Color.FromArgb(242,79,28);
 Label updateLine=new Label(),amount=new Label(),mode=new Label(),minimum=new Label();
 Button check=new Button();
 Switch autoBox=new Switch();
 Rail floor=new Rail(),taps=new Rail(),stationary=new Rail();
 Label tapAmount=new Label(),holdAmount=new Label();
 static void Round(Graphics g,Color c,int x,int y,int w,int h,int r){
  using(var b=new SolidBrush(c))using(var p=new GraphicsPath()){
   int d=2*r;p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();g.FillPath(b,p);
  }
 }
 static void Write(Graphics g,string s,Rectangle rect,int size,Color c,bool bold=false){
  using(var f=new Font(bold?"Segoe UI Semibold":"Segoe UI",size,FontStyle.Regular,GraphicsUnit.Pixel))
   using(var b=new SolidBrush(c))using(var fmt=new StringFormat{LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap})g.DrawString(s,f,b,rect,fmt);
 }
 class Switch:CheckBox{
  public Switch(){DoubleBuffered=true;Cursor=Cursors.Hand;}
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;Prepare(g);g.Clear(BackColor);int w=Logical(Width),h=Logical(Height);
   Write(g,Text,new Rectangle(1,0,w-48,h),15,Black,true);
   int x=w-43,y=h/2-12;
   Round(g,Checked?Orange:Color.FromArgb(163,164,166),x,y,42,24,12);
   g.FillEllipse(Brushes.White,x+(Checked?21:3),y+3,18,18);
   if(Focused && ShowFocusCues){g.ResetTransform();ControlPaint.DrawFocusRectangle(g,ClientRectangle);}
  }
 }
 class Rail:Control{
  int val;public int Maximum=100;
  public event EventHandler ValueChanged;
  public int Value{get{return val;}set{int n=Math.Max(0,Math.Min(value,Maximum));if(val==n)return;val=n;Invalidate();if(ValueChanged!=null)ValueChanged(this,EventArgs.Empty);}}
  public Rail(){DoubleBuffered=true;Cursor=Cursors.Hand;AccessibleRole=AccessibleRole.Slider;}
  void Set(int x){Value=(int)Math.Round((x-13*zoom)*Maximum/(double)(Width-26*zoom));}
  protected override void OnMouseDown(MouseEventArgs e){if(e.Button==MouseButtons.Left){Focus();Capture=true;Set(e.X);}}
  protected override void OnMouseMove(MouseEventArgs e){if(Capture && e.Button==MouseButtons.Left)Set(e.X);}
  protected override bool IsInputKey(Keys k){return k==Keys.Left||k==Keys.Right||k==Keys.Up||k==Keys.Down||base.IsInputKey(k);}
  protected override void OnKeyDown(KeyEventArgs e){
   if(e.KeyCode==Keys.Left||e.KeyCode==Keys.Down)Value--;
   if(e.KeyCode==Keys.Right||e.KeyCode==Keys.Up)Value++;
   if(e.KeyCode==Keys.Home)Value=0;if(e.KeyCode==Keys.End)Value=Maximum;
  }
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;Prepare(g);
   int w=Logical(Width),x=13+(int)Math.Round((w-26)*Value/(double)Maximum),y=Logical(Height)/2;
   Round(g,Color.FromArgb(225,224,219),5,y-4,w-10,8,4);
   Round(g,Orange,5,y-4,x-5,8,4);
   Round(g,Black,x-12,y-12,24,24,12);g.FillEllipse(Brushes.White,x-4,y-4,8,8);
   if(Focused && ShowFocusCues){g.ResetTransform();ControlPaint.DrawFocusRectangle(g,ClientRectangle);}
  }
 }
 class Pad:Label{
  public Pad(){DoubleBuffered=true;}
  protected override void WndProc(ref Message m){if(m.Msg==0x84){m.Result=new IntPtr(-1);return;}base.WndProc(ref m);}
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;Prepare(g);g.Clear(Paper);
   Round(g,Black,0,0,441,133,20);
   using(var b=new SolidBrush(Color.FromArgb(65,64,65)))for(int x=249;x<430;x+=13)for(int y=14;y<124;y+=13)g.FillEllipse(b,x,y,2,2);
   bool live=Text.StartsWith("Pressure") || Text.StartsWith("Contact");
   g.TranslateTransform(352,67);g.RotateTransform(-29);
   for(int i=0;i<12;i++){
    float w=16+i*13,h=9+i*7;
    using(var p=new Pen(Color.FromArgb(255,78+i*8,36+i*6),2.1f))g.DrawEllipse(p,-w/2,-h/2,w,h);
   }
   g.ResetTransform();g.ScaleTransform(zoom,zoom);
   Write(g,"P E N   T E S T",new Rectangle(24,19,210,22),12,Color.FromArgb(255,143,99),true);
   Write(g,Text,new Rectangle(23,43,262,42),25,Color.White,true);
   Write(g,live?"Tip contact detected":Text=="Hover only"?"No tip contact reported":"Try a light stroke",new Rectangle(25,88,230,24),15,Color.LightGray);
  }
 }
 void ShowAmount(){
  hint.Text=strength.Value==100?"Full power overrides this minimum.":strength.Value==0?"Drawing is muted.":"Boosts light strokes only.";
  tapAmount.Text=taps.Value+"%";holdAmount.Text=stationary.Value+"%";
  amount.Text=strength.Value+"%";minimum.Text=floor.Value+"%";
 }
 void Row(string title,string note,Rail rail,Label number,int y){
  Put(new Label(),title,41,y,190,29,17,true,true);
  Put(number,"",370,y,78,29,18,true,true);number.TextAlign=ContentAlignment.MiddleRight;
  Put(rail,"",37,y+29,416,33,14,false,true);rail.AccessibleName=title;
  if(note!=null)Put(new Label(),note,42,y+61,405,21,13,false,true);
 }
 void Put(Control c,string t,int x,int y,int w,int h,int size,bool bold=false,bool card=false){
  c.Text=t;c.SetBounds(Px(x),Px(y),Px(w),Px(h));c.Font=new Font(bold?"Segoe UI Semibold":"Segoe UI",size*zoom,FontStyle.Regular,GraphicsUnit.Pixel);
  c.BackColor=card?Color.White:Paper;c.ForeColor=bold?Black:Gray;Controls.Add(c);
  var label=c as Label;if(label!=null)label.TextAlign=ContentAlignment.MiddleLeft;
 }
 [System.Runtime.InteropServices.DllImport("user32")]static extern bool DestroyIcon(IntPtr h);
 void Design(){
  SuspendLayout();DoubleBuffered=true;
  Text="PenRipple  v"+Current.ToString(3);BackColor=Paper;ForeColor=Black;
  zoom=Math.Min(GetDpiForSystem()/96f,Math.Min((Screen.PrimaryScreen.WorkingArea.Height-100)/810f,(Screen.PrimaryScreen.WorkingArea.Width-30)/490f));
  ClientSize=new Size(Px(490),Px(810));FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
  StartPosition=FormStartPosition.CenterScreen;AutoScaleMode=AutoScaleMode.None;
  using(var bmp=new Bitmap(48,48)){
   using(var g=Graphics.FromImage(bmp)){
    g.SmoothingMode=SmoothingMode.AntiAlias;Round(g,Orange,0,0,47,47,13);
    using(var pen=new Pen(Color.White,3))for(int i=0;i<3;i++)g.DrawEllipse(pen,9+i*5,9+i*5,30-i*10,30-i*10);
   }
   IntPtr h=bmp.GetHicon();Icon=(Icon)Icon.FromHandle(h).Clone();DestroyIcon(h);
  }
  Put(new Label(),"PenRipple",67,14,134,46,26,true);
  Put(new Label(),"v"+Current.ToString(3),202,19,84,40,14);
  Put(enabled,"Haptics",344,17,121,42,15);
  enabled.Checked=(int)settings.GetValue("On",1)!=0;
  enabled.CheckedChanged+=delegate{settings.SetValue("On",enabled.Checked?1:0);Stop();};
  Put(meter,"Tap or draw here",24,74,442,134,16);
  Put(state,"Touch the pad with your pen to connect.",25,210,442,40,14);
  Row("Tap vibration","First contact only. Set to 0% for silent taps.",taps,tapAmount,260);
  Row("Drawing intensity","Moving strokes respond to pressure. 100% stays at full power.",strength,amount,350);
  Row("Drawing minimum",null,floor,minimum,440);
  Put(hint,"",42,501,295,29,13,false,true);
  var test=new Button();Put(test,"Test min",348,500,98,31,14,true,true);
  Row("Hold vibration","Steady vibration when the pen rests in place.",stationary,holdAmount,542);
  test.FlatStyle=FlatStyle.Flat;test.FlatAppearance.BorderColor=Color.LightGray;test.Cursor=Cursors.Hand;
  test.Click+=delegate{PreviewMinimum();};
  save.Tick+=delegate{SaveLevels();};
  floor.AccessibleName="Drawing minimum";floor.Maximum=80;
  strength.Value=(int)settings.GetValue("Strength",75);floor.Value=(int)settings.GetValue("Floor",40);
  taps.Value=(int)settings.GetValue("TapLevel",strength.Value);stationary.Value=(int)settings.GetValue("HoldLevel",strength.Value);
  taps.ValueChanged+=delegate{Changed();};stationary.ValueChanged+=delegate{Changed();};
  strength.ValueChanged+=delegate{Changed();};
  floor.ValueChanged+=delegate{Changed();};ShowAmount();
  Put(startup,"Start with Windows",29,641,434,40,15);
  Put(autoBox,"Automatic updates",29,682,434,40,15);
  using(var key=Registry.CurrentUser.OpenSubKey(Run))startup.Checked=key!=null && key.GetValue("PenRipple")!=null;
  startup.CheckedChanged+=delegate{try{using(var key=Registry.CurrentUser.CreateSubKey(Run)){
   if(startup.Checked)key.SetValue("PenRipple","\""+Application.ExecutablePath+"\" /tray");else key.DeleteValue("PenRipple",false);
  }}catch(Exception ex){state.Text=ex.Message;}};
  Put(updateLine,"Not checked yet",26,742,274,46,14);
  Put(check,"Check for updates",303,746,160,38,14,true);check.FlatStyle=FlatStyle.Flat;check.FlatAppearance.BorderColor=Color.FromArgb(196,195,190);check.Cursor=Cursors.Hand;
  check.Click+=delegate{CheckUpdates(true);};
  ResumeLayout();
 }
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);var g=e.Graphics;Prepare(g);
  Round(g,Orange,25,20,34,34,9);using(var pen=new Pen(Color.White,1.8f))for(int i=0;i<3;i++)g.DrawEllipse(pen,31+i*4,26+i*4,22-i*8,22-i*8);Round(g,Color.White,24,253,442,380,20);
  using(var p=new Pen(Color.FromArgb(224,223,218))){foreach(int y in new[]{346,436,538})g.DrawLine(p,43,y,447,y);g.DrawLine(p,28,734,462,734);}
 }
}





