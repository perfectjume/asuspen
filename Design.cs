using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Microsoft.Win32;
partial class Pulse {
 static Color Paper=Color.FromArgb(246,245,241),Black=Color.FromArgb(30,30,32),Gray=Color.FromArgb(95,96,101),Orange=Color.FromArgb(242,79,28);
 Label updateLine=new Label(),amount=new Label(),mode=new Label(),minimum=new Label();
 Button check=new Button();
 Switch autoBox=new Switch();
 Rail floor=new Rail();
 static void Round(Graphics g,Color c,int x,int y,int w,int h,int r){
  using(var b=new SolidBrush(c))using(var p=new GraphicsPath()){
   int d=2*r;p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();g.FillPath(b,p);
  }
 }
 static void Write(Graphics g,string s,Rectangle rect,int size,Color c,bool bold=false){
  using(var f=new Font(bold?"Segoe UI Semibold":"Segoe UI",size,FontStyle.Regular,GraphicsUnit.Pixel))
   TextRenderer.DrawText(g,s,f,rect,c,TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding|TextFormatFlags.SingleLine);
 }
 class Switch:CheckBox{
  public Switch(){DoubleBuffered=true;Cursor=Cursors.Hand;}
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(BackColor);
   Write(g,Text,new Rectangle(1,0,Width-48,Height),15,Black,true);
   int x=Width-43,y=Height/2-12;
   Round(g,Checked?Orange:Color.FromArgb(163,164,166),x,y,42,24,12);
   g.FillEllipse(Brushes.White,x+(Checked?21:3),y+3,18,18);
   if(Focused && ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle);
  }
 }
 class Rail:Control{
  int val;public int Maximum=100;
  public event EventHandler ValueChanged;
  public int Value{get{return val;}set{int n=Math.Max(0,Math.Min(value,Maximum));if(val==n)return;val=n;Invalidate();if(ValueChanged!=null)ValueChanged(this,EventArgs.Empty);}}
  public Rail(){DoubleBuffered=true;Cursor=Cursors.Hand;AccessibleRole=AccessibleRole.Slider;}
  void Set(int x){Value=(int)Math.Round((x-13)*Maximum/(double)(Width-26));}
  protected override void OnMouseDown(MouseEventArgs e){if(e.Button==MouseButtons.Left){Focus();Capture=true;Set(e.X);}}
  protected override void OnMouseMove(MouseEventArgs e){if(Capture && e.Button==MouseButtons.Left)Set(e.X);}
  protected override bool IsInputKey(Keys k){return k==Keys.Left||k==Keys.Right||k==Keys.Up||k==Keys.Down||base.IsInputKey(k);}
  protected override void OnKeyDown(KeyEventArgs e){
   if(e.KeyCode==Keys.Left||e.KeyCode==Keys.Down)Value--;
   if(e.KeyCode==Keys.Right||e.KeyCode==Keys.Up)Value++;
   if(e.KeyCode==Keys.Home)Value=0;if(e.KeyCode==Keys.End)Value=Maximum;
  }
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
   int x=13+(Width-26)*Value/Maximum,y=Height/2;
   Round(g,Color.FromArgb(225,224,219),5,y-4,Width-10,8,4);
   Round(g,Orange,5,y-4,x-5,8,4);
   Round(g,Black,x-12,y-12,24,24,12);g.FillEllipse(Brushes.White,x-4,y-4,8,8);
   if(Focused && ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle);
  }
 }
 class Pad:Label{
  public Pad(){DoubleBuffered=true;}
  protected override void WndProc(ref Message m){if(m.Msg==0x84){m.Result=new IntPtr(-1);return;}base.WndProc(ref m);}
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(Paper);
   Round(g,Black,0,0,Width-1,Height-1,20);
   using(var b=new SolidBrush(Color.FromArgb(65,64,65)))for(int x=249;x<Width-12;x+=13)for(int y=14;y<Height-10;y+=13)g.FillEllipse(b,x,y,2,2);
   bool live=Text.StartsWith("Pressure");
   g.TranslateTransform(352,Height/2);g.RotateTransform(-29);
   for(int i=0;i<12;i++){
    float w=16+i*13,h=9+i*7;
    using(var p=new Pen(Color.FromArgb(255,78+i*8,36+i*6),2.1f))g.DrawEllipse(p,-w/2,-h/2,w,h);
   }
   g.ResetTransform();
   Write(g,"P E N   T E S T",new Rectangle(24,19,210,22),12,Color.FromArgb(255,143,99),true);
   Write(g,Text,new Rectangle(23,43,262,42),25,Color.White,true);
   Write(g,live?"Pressure detected":"Try a light stroke",new Rectangle(25,88,230,24),15,Color.LightGray);
  }
 }
 void ShowAmount(){
  amount.Text=strength.Value+"%";minimum.Text=floor.Value+"%";
  mode.Text=strength.Value==100?"Maximum at any pressure":strength.Value==0?"Silent":"Tap output  "+Scale(strength.Value,1,floor.Value).ToString("0%");
 }
 void Put(Control c,string t,int x,int y,int w,int h,int size,bool bold=false,bool card=false){
  c.Text=t;c.SetBounds(x,y,w,h);c.Font=new Font(bold?"Segoe UI Semibold":"Segoe UI",size,FontStyle.Regular,GraphicsUnit.Pixel);
  c.BackColor=card?Color.White:Paper;c.ForeColor=bold?Black:Gray;Controls.Add(c);
  var label=c as Label;if(label!=null)label.TextAlign=ContentAlignment.MiddleLeft;
 }
 [System.Runtime.InteropServices.DllImport("user32")]static extern bool DestroyIcon(IntPtr h);
 void Design(){
  SuspendLayout();DoubleBuffered=true;
  Text="PenRipple  v"+Current.ToString(3);BackColor=Paper;ForeColor=Black;
  ClientSize=new Size(490,638);FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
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
  Put(new Label(),"Intensity",42,267,148,36,19,true,true);
  Put(mode,"",176,270,196,32,14,false,true);
  Put(amount,"",372,261,76,44,25,true,true);amount.TextAlign=ContentAlignment.MiddleRight;
  Put(strength,"",37,305,416,38,14,false,true);
  Put(new Label(),"Minimum vibration",42,355,305,32,17,true,true);
  Put(minimum,"",369,352,79,37,19,true,true);minimum.TextAlign=ContentAlignment.MiddleRight;
  Put(floor,"",37,387,416,36,14,false,true);
  Put(new Label(),"Boosts light strokes and taps. Zero intensity stays silent.",42,426,405,25,14,false,true);
  strength.AccessibleName="Intensity";floor.AccessibleName="Minimum vibration";floor.Maximum=80;
  strength.Value=(int)settings.GetValue("Strength",75);floor.Value=(int)settings.GetValue("Floor",40);
  strength.ValueChanged+=delegate{settings.SetValue("Strength",strength.Value);ShowAmount();if(strength.Value==0)Stop();};
  floor.ValueChanged+=delegate{settings.SetValue("Floor",floor.Value);ShowAmount();};ShowAmount();
  Put(startup,"Start with Windows",29,477,434,40,15);
  Put(autoBox,"Automatic updates",29,520,434,40,15);
  using(var key=Registry.CurrentUser.OpenSubKey(Run))startup.Checked=key!=null && key.GetValue("PenRipple")!=null;
  startup.CheckedChanged+=delegate{try{using(var key=Registry.CurrentUser.CreateSubKey(Run)){
   if(startup.Checked)key.SetValue("PenRipple","\""+Application.ExecutablePath+"\" /tray");else key.DeleteValue("PenRipple",false);
  }}catch(Exception ex){state.Text=ex.Message;}};
  Put(updateLine,"Not checked yet",26,574,274,46,14);
  Put(check,"Check for updates",303,578,160,38,14,true);check.FlatStyle=FlatStyle.Flat;check.FlatAppearance.BorderColor=Color.FromArgb(196,195,190);check.Cursor=Cursors.Hand;
  check.Click+=delegate{CheckUpdates(true);};
  ResumeLayout();
 }
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
  g.DrawIcon(Icon,new Rectangle(25,20,34,34));Round(g,Color.White,24,253,442,211,20);
  using(var p=new Pen(Color.FromArgb(224,223,218))){g.DrawLine(p,43,348,447,348);g.DrawLine(p,28,567,462,567);}
 }
}
