using System;
using System.IO;
using System.Diagnostics;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

static class Installer {
 public static string Dir {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","Tend");}}
 public static string Exe {get{return Path.Combine(Dir,"Tend.exe");}}
 const string Key=@"Software\Microsoft\Windows\CurrentVersion\Uninstall\Tend";
 const string Run=@"Software\Microsoft\Windows\CurrentVersion\Run";
 public static bool IsInstalled {get{return File.Exists(Exe);}}
 public static bool RunningInstalled {get{return string.Equals(Application.ExecutablePath,Exe,StringComparison.OrdinalIgnoreCase);}}
 static string Quote(string s){return "\""+s+"\"";}
 static void Start(string exe,string args){Process.Start(new ProcessStartInfo(exe,args){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(exe)});}
 static void WaitFor(int pid){if(pid<=0)return;try{using(var p=Process.GetProcessById(pid)){if(!p.WaitForExit(20000))throw new IOException("Tend is still running. Exit it and try again.");}}catch(ArgumentException){}}
 public static void Install(bool quiet,int parent){
  WaitFor(parent);
  Directory.CreateDirectory(Dir);
  if(!RunningInstalled){
   string stage=Exe+".new",backup=Exe+".previous";
   File.Copy(Application.ExecutablePath,stage,true);
   if(File.Exists(Exe)){if(File.Exists(backup))File.Delete(backup);File.Replace(stage,Exe,backup);}else File.Move(stage,Exe);
  }
  using(var k=Registry.CurrentUser.CreateSubKey(Key)){
   k.SetValue("DisplayName","Tend");k.SetValue("DisplayVersion",Assembly.GetExecutingAssembly().GetName().Version.ToString(3));k.SetValue("Publisher","Useful Quiet");k.SetValue("InstallLocation",Dir);k.SetValue("DisplayIcon",Exe);k.SetValue("UninstallString",Quote(Exe)+" --uninstall");k.SetValue("NoModify",1);k.SetValue("NoRepair",1);
  }
  string menu=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs),"Tend");
  Directory.CreateDirectory(menu);
  var shellType=Type.GetTypeFromProgID("WScript.Shell");
  dynamic shell=Activator.CreateInstance(shellType);
  dynamic shortcut=shell.CreateShortcut(Path.Combine(menu,"Tend.lnk"));
  shortcut.TargetPath=Exe;shortcut.WorkingDirectory=Dir;shortcut.IconLocation=Exe+",0";shortcut.Save();
  string old=Path.Combine(menu,"Tend.url");if(File.Exists(old))File.Delete(old);
  using(var k=Registry.CurrentUser.OpenSubKey(Run,true)){if(k!=null&&k.GetValue("Tend")!=null)k.SetValue("Tend",Quote(Exe));}
  if(!quiet)MessageBox.Show("Tend is installed. Your existing preferences are preserved.","Tend",MessageBoxButtons.OK,MessageBoxIcon.Information);
  if(!RunningInstalled){try{Start(Exe,"--run");}catch{string backup=Exe+".previous";if(File.Exists(backup))File.Replace(backup,Exe,null);throw;}}
 }
 public static bool Startup {get{using(var k=Registry.CurrentUser.OpenSubKey(Run))return k!=null&&k.GetValue("Tend")!=null;}}
 public static void ToggleStartup(){using(var k=Registry.CurrentUser.CreateSubKey(Run)){if(Startup)k.DeleteValue("Tend",false);else k.SetValue("Tend",Quote(Exe));}}
 public static void BeginUninstall(){
  if(MessageBox.Show("Uninstall Tend? Your timer preferences will be kept.","Tend",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
  string folder=Path.Combine(Path.GetTempPath(),"UsefulQuiet-TendUninstall",Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);
  string helper=Path.Combine(folder,"Tend.exe");File.Copy(Application.ExecutablePath,helper);
  Start(helper,"--remove "+Process.GetCurrentProcess().Id);
 }
 public static void Remove(int parent){
  WaitFor(parent);
  foreach(var p in Process.GetProcessesByName("Tend")){using(p){if(p.Id==Process.GetCurrentProcess().Id)continue;try{if(string.Equals(p.MainModule.FileName,Exe,StringComparison.OrdinalIgnoreCase))throw new IOException("Exit Tend from its system tray menu before uninstalling.");}catch(System.ComponentModel.Win32Exception){}}}
  foreach(string file in new[]{Exe,Exe+".previous",Exe+".new"})if(File.Exists(file))File.Delete(file);
  using(var k=Registry.CurrentUser.OpenSubKey(Run,true))if(k!=null)k.DeleteValue("Tend",false);
  Registry.CurrentUser.DeleteSubKeyTree(Key,false);
  string menu=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs),"Tend");foreach(string name in new[]{"Tend.url","Tend.lnk"}){string file=Path.Combine(menu,name);if(File.Exists(file))File.Delete(file);}if(Directory.Exists(menu)&&Directory.GetFileSystemEntries(menu).Length==0)Directory.Delete(menu);
  if(Directory.Exists(Dir)&&Directory.GetFileSystemEntries(Dir).Length==0)Directory.Delete(Dir);
  MessageBox.Show("Tend has been uninstalled. Your preferences have been kept.","Tend");
 }
}
