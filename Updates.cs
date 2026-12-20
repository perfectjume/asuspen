using System;
using System.IO;
using System.Net;
using System.Text;
using System.Windows.Forms;
using System.Security.Cryptography;
using System.Reflection;
[assembly: AssemblyVersion("1.5.4.0")]
partial class Pulse {
 const string Key="<RSAKeyValue><Modulus>6vt0v9ulffSyFOy0+kOGyTOiaNng0xjYAraudHY+ZEWuF7EFJ3TfuS1DkxsnrBfKz/QnQ6DAjlH2Pv9lK5ugLENvq0uDmmomtDJUL7dYwDl6gldqCkUCx5NBwHNEyjGICfIP3pWk/LI5ljtSwydr/fG+6ttlkFU6wdMbO0xwWweP1KGtTdbOlxn/SrrjxDtWIeHpfEaAD9uG3YYx1LQCQMG5iuQ1pcN82++zWWuEHgtosT7FGQaflaBbf080Ww8G96Ibar2wiSQwX7HimhuXk9bgDckJtzbgvJ5ERrr1R7KEcZOssOwe7I6QcJ2oEUA8SfgzGR21YWQJji/hSdO32VhtoamMhlMZ/dnpFdvSsKTgJ3G4FEQ1+cyrCwocIUTcVb+xdK80cwK+Y3XT3exMEV4wH2sKIssPx+UK1hbK0hpBvBjZFEghjImq+GbkJMqJNFiCaByvYp2QYhaeI/mL6Zu5GDlu9UnFEpsdGiXlpGvSShoHk05+0tbdKyTxTYn9</Modulus><Exponent>AQAB</Exponent></RSAKeyValue>";
 const string Feed="https://raw.githubusercontent.com/perfectjume/asuspen/main/update.txt";
 static readonly Version Current=Assembly.GetExecutingAssembly().GetName().Version;
 readonly Timer checks=new Timer();
 bool busy,updated;
 MenuItem automatic;
 static byte[] Verify(string package,out Version version){
  string[] lines=package.Trim().Split('|');
  if(lines.Length!=3)throw new InvalidDataException();
  using(var rsa=new RSACryptoServiceProvider()){
   rsa.PersistKeyInCsp=false;
   rsa.FromXmlString(Key);
   if(!rsa.VerifyData(Encoding.ASCII.GetBytes(lines[0]+"|"+lines[1]),"SHA256",Convert.FromBase64String(lines[2])))throw new InvalidDataException();
  }
  version=new Version(lines[0]);
  return Convert.FromBase64String(lines[1]);
 }
 static string Fetch(){
  ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
  var request=(HttpWebRequest)WebRequest.Create(Feed);
  request.Timeout=request.ReadWriteTimeout=15000;
  request.AllowAutoRedirect=false;
  request.UserAgent="PenRipple/"+Current;
  using(var response=(HttpWebResponse)request.GetResponse())
  using(var stream=response.GetResponseStream())
  using(var buf=new MemoryStream()){
   byte[] block=new byte[8192];int n;
   while((n=stream.Read(block,0,block.Length))>0){
    if(buf.Length+n>4194304)throw new InvalidDataException();
    buf.Write(block,0,n);
   }
   return Encoding.ASCII.GetString(buf.ToArray());
  }
 }
 static void ReplaceApp(string path,byte[] bytes,Version version){
  string tmp=path+"."+Guid.NewGuid()+".tmp",old=path+".previous";
  try{
   using(var file=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write))file.Write(bytes,0,bytes.Length);
   if(AssemblyName.GetAssemblyName(tmp).Version!=version)throw new InvalidDataException();
   File.Move(path,old);
   try{File.Move(tmp,path);}catch{File.Move(old,path);throw;}
  }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 static int VerifyTest(string file){
  string dir=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());
  Directory.CreateDirectory(dir);
  string path=Path.Combine(dir,"PenRipple.exe");
  try{
   Version v;string package=file=="online"?Fetch():File.ReadAllText(file);
   var bytes=Verify(package,out v);
   if(v!=Current || Convert.ToBase64String(bytes)!=Convert.ToBase64String(File.ReadAllBytes(Application.ExecutablePath)))return 2;
   try{Verify("9"+package,out v);return 3;}catch(InvalidDataException){}
   File.Copy(Application.ExecutablePath,path);
   ReplaceApp(path,bytes,Current);
   return File.Exists(path+".previous") && File.Exists(path)?0:4;
  }catch{return 5;}
  finally{File.Delete(path);File.Delete(path+".previous");Directory.Delete(dir);}
 }
 async void CheckUpdates(bool manual){
  if(busy || quit || (!manual && !automatic.Checked))return;
  busy=true;check.Enabled=false;updateLine.Text="Checking GitHub...";
  try{
   string message="Update installed. Restart PenRipple to use it.";
   if(!updated){
    var package=await System.Threading.Tasks.Task.Run<string>(new Func<string>(Fetch));
    if(quit || IsDisposed || (!manual && !automatic.Checked))return;
    Version v;var bytes=Verify(package,out v);
    if(v>Current){
     ReplaceApp(Application.ExecutablePath,bytes,v);
     updated=true;message="v"+v.ToString(3)+" ready. Restart PenRipple.";
    }else message="You're up to date. Version "+Current;
   }
   updateLine.Text=updated?message:"Up to date   •   "+DateTime.Now.ToShortTimeString();
   if(manual || updated)tray.ShowBalloonTip(6000,"PenRipple",message,ToolTipIcon.Info);
  }catch(Exception){if(!IsDisposed)updateLine.Text="Update failed. Try again later.";if(manual && !IsDisposed)tray.ShowBalloonTip(6000,"PenRipple","Could not download, verify or install the update. Try again later.",ToolTipIcon.Warning);}
  finally{busy=false;if(!IsDisposed)check.Enabled=true;}
 }
 void ConfigureUpdates(){
  string old=Application.ExecutablePath+".previous";
  try{if(File.Exists(old) && AssemblyName.GetAssemblyName(old).Name=="PenRipple" && AssemblyName.GetAssemblyName(old).Version<Current)File.Delete(old);}catch{}
  automatic=new MenuItem("Automatic updates",delegate{
   automatic.Checked=!automatic.Checked;
   settings.SetValue("AutoUpdate",automatic.Checked?1:0);
   autoBox.Checked=automatic.Checked;
   if(automatic.Checked)CheckUpdates(false);else updateLine.Text="Automatic checks off";
  });
  automatic.Checked=(int)settings.GetValue("AutoUpdate",1)!=0;
  autoBox.Checked=automatic.Checked;
  if(!automatic.Checked)updateLine.Text="Automatic checks off";
  autoBox.CheckedChanged+=delegate{if(autoBox.Checked!=automatic.Checked)automatic.PerformClick();};
  tray.ContextMenu.MenuItems.Add(1,new MenuItem("Check for updates ("+Current.ToString(3)+")",delegate{CheckUpdates(true);}));
  tray.ContextMenu.MenuItems.Add(2,automatic);
  checks.Interval=5000;
  checks.Tick+=delegate{checks.Interval=43200000;CheckUpdates(false);};
  checks.Start();
 }
}












