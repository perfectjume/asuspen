using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Microsoft.Win32;

partial class Pulse {
 static Color Mint=Color.FromArgb(107,239,204),Muted=Color.FromArgb(173,187,210),Ink=Color.FromArgb(16,23,39);
 Label updateLine=new Label(),amount=new Label(),mode=new Label();
 Button check=new Button();
 CheckBox autoBox=new CheckBox();
 class Pad:Label {
  public Pad(){DoubleBuffered=true;}
  protected override void WndProc(ref Message m){
   if(m.Msg==0x84){m.Result=new IntPtr(-1);return;}
   base.WndProc(ref m);
  }
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
   using(var bg=new LinearGradientBrush(ClientRectangle,Color.FromArgb(24,74,96),Color.FromArgb(49,43,111),20f))g.FillRectangle(bg,ClientRectangle);
   for(int i=0;i<14;i++){
    PointF[] pts=new PointF[Width+1];
    for(int x=0;x<=Width;x++){
     double u=(double)x/Width;
     pts[x]=new PointF(x,(float)(Height*(.75+.011*i+.12*Math.Sin(u*8+i*.16)+.07*Math.Sin(u*15-i*.13))));
    }
    using(var pen=new Pen(Color.FromArgb(65+i*10,119,235,226),1.1f))g.DrawLines(pen,pts);
   }
   TextRenderer.DrawText(g,Text,Font,new Rectangle(0,8,Width,Height/2),Color.White,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
  }
 }
 void Style(ButtonBase b){
  b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=0;b.BackColor=Color.FromArgb(42,56,79);b.ForeColor=Color.White;
 }
 void ShowAmount(){
  amount.Text=strength.Value+"%";
  mode.Text=strength.Value==100?"Constant maximum":strength.Value==0?"Silent":"Pressure sensitive";
 }
 void Design(){
  SuspendLayout();
  Text="PenRipple  v"+Current.ToString(3);BackColor=Ink;ForeColor=Color.White;
  ClientSize=new Size(490,568);FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
  StartPosition=FormStartPosition.CenterScreen;AutoScaleMode=AutoScaleMode.None;
  var title=new Label();Place(title,"PenRipple",22,16,178,46,23);
  title.Font=new Font("Segoe UI Semibold",22);
  var version=new Label();Place(version,"v"+Current.ToString(3),201,30,92,26,11);version.ForeColor=Mint;
  Place(enabled,"Haptics",324,21,140,38,11);enabled.Appearance=Appearance.Button;enabled.TextAlign=ContentAlignment.MiddleCenter;Style(enabled);
  enabled.FlatAppearance.CheckedBackColor=Mint;
  enabled.CheckedChanged+=delegate{enabled.FlatAppearance.MouseOverBackColor=enabled.Checked?Color.Aquamarine:Color.SlateGray;enabled.FlatAppearance.MouseDownBackColor=Color.DarkCyan;enabled.Text=enabled.Checked?"Haptics on":"Haptics off";enabled.ForeColor=enabled.Checked?Ink:Color.White;settings.SetValue("On",enabled.Checked?1:0);Stop();};
  enabled.Text="Haptics off";enabled.Checked=(int)settings.GetValue("On",1)!=0;
  Place(state,"Touch the pad with your pen to connect.",24,76,444,44,10.5f);state.ForeColor=Muted;
  Place(meter,"Tap or draw here",26,122,438,122,16);
  Place(input,"Waiting for pen input",24,254,444,26,10);input.ForeColor=Muted;
  Place(new Label(),"Vibration intensity",23,298,245,32,14);
  Place(amount,"",317,289,150,46,22);amount.TextAlign=ContentAlignment.MiddleRight;amount.ForeColor=Mint;
  Place(mode,"",25,332,420,24,10);mode.ForeColor=Muted;
  strength.Maximum=100;strength.TickStyle=TickStyle.None;strength.Value=(int)settings.GetValue("Strength",75);
  strength.AccessibleName="Vibration intensity";strength.BackColor=Ink;
  Place(strength,"",18,363,454,36,10);
  strength.ValueChanged+=delegate{settings.SetValue("Strength",strength.Value);ShowAmount();if(strength.Value==0)Stop();};ShowAmount();
  Place(startup,"Start with Windows",26,405,215,34,11);
  Place(autoBox,"Automatic updates",262,405,205,34,11);
  using(var key=Registry.CurrentUser.OpenSubKey(Run))startup.Checked=key!=null && key.GetValue("PenRipple")!=null;
  startup.CheckedChanged+=delegate{try{using(var key=Registry.CurrentUser.CreateSubKey(Run)){
   if(startup.Checked)key.SetValue("PenRipple","\""+Application.ExecutablePath+"\" /tray");else key.DeleteValue("PenRipple",false);
  }}catch(Exception ex){state.Text=ex.Message;}};
  Place(updateLine,"Not checked yet",24,455,268,48,10);updateLine.TextAlign=ContentAlignment.MiddleLeft;updateLine.ForeColor=Mint;
  Place(check,"Check for updates",293,460,171,39,10.5f);Style(check);
  check.Click+=delegate{CheckUpdates(true);};
  Place(new Label(),"Close to keep running. Right-click the tray icon to exit.",24,526,444,26,9.5f);
  ResumeLayout();
 }
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);
  using(var p=new Pen(Color.FromArgb(49,62,83)))foreach(int y in new[]{285,447,514})e.Graphics.DrawLine(p,26,y,464,y);
 }
}

