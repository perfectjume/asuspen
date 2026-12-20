using System;
using System.IO;
using System.Diagnostics;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;
class Setup {
 [STAThread] static int Main(string[] args){
  try{
   bool test=Array.IndexOf(args,"/test")>=0;
   string folder=test?Path.GetTempPath():Environment.GetFolderPath(Environment.SpecialFolder.Programs);
   string file=Path.Combine(folder,test?Guid.NewGuid()+".exe":"PenRipple.exe");
   if(!test && MessageBox.Show("Install PenRipple in your Start menu and start it with Windows? You can change startup in the app.","PenRipple Setup",MessageBoxButtons.OKCancel)!=DialogResult.OK)return 0;
   if(File.Exists(file) && MessageBox.Show("Replace the existing PenRipple.exe? Exit PenRipple from the tray first.","PenRipple Setup",MessageBoxButtons.YesNo)!=DialogResult.Yes)return 0;
   string temp=file+"."+Guid.NewGuid()+".tmp";
   try{
    using(var src=Assembly.GetExecutingAssembly().GetManifestResourceStream("PenRipple.exe"))
    using(var dst=new FileStream(temp,FileMode.CreateNew,FileAccess.Write))src.CopyTo(dst);
    if(File.Exists(file))File.Replace(temp,file,null);else File.Move(temp,file);
   }finally{if(File.Exists(temp))File.Delete(temp);}
   if(test){try{using(var p=Process.Start(file,"/test")){p.WaitForExit();return p.ExitCode;}}finally{File.Delete(file);}}
   using(var k=Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))k.SetValue("PenRipple","\""+file+"\" /tray");
   Process.Start(file);return 0;
  }catch(Exception e){if(args.Length==0)MessageBox.Show(e.Message,"PenRipple Setup");return 1;}
 }
}
