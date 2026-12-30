using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.Win32;

class Setup {
 const string title="A=B Autoplayer 0.6.1";
 const string plugin=@"BepInEx\plugins\Autoplayer.dll";
 static bool Game(string d){
  return File.Exists(Path.Combine(d,"A2B.exe")) && File.Exists(Path.Combine(d,@"A2B_Data\Managed\Assembly-CSharp.dll"));
 }
 static string Find(string root){
  var roots=new List<string>{root};
  string v=Path.Combine(root,@"steamapps\libraryfolders.vdf");
  if(File.Exists(v))foreach(Match m in Regex.Matches(File.ReadAllText(v),"\"path\"\\s+\"([^\"]+)\""))
   roots.Add(m.Groups[1].Value.Replace(@"\\",@"\"));
  foreach(string r in roots){
   var apps=Path.Combine(r,"steamapps");
   string manifest=Path.Combine(apps,"appmanifest_1720850.acf");
   string name=File.Exists(manifest)?Regex.Match(File.ReadAllText(manifest),"\"installdir\"\\s+\"([^\"]+)\"").Groups[1].Value:"A2B";
   if(name==""||name==".."||Path.GetFileName(name)!=name)continue;
   string d=Path.GetFullPath(Path.Combine(apps,"common",name));
   if(Game(d))return d;
  }
  return null;
 }
 static string Detect(){
  foreach(string key in new[]{@"HKEY_CURRENT_USER\Software\Valve\Steam",@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam",@"HKEY_LOCAL_MACHINE\SOFTWARE\Valve\Steam"}){
   try{
    var root=Registry.GetValue(key,key.Contains("CURRENT_USER")?"SteamPath":"InstallPath",null) as string;
    if(!String.IsNullOrEmpty(root)){var d=Find(root);if(d!=null)return d;}
   }catch(Exception){}
  }
  return null;
 }
 static bool Existing(string d){
  var core=Path.Combine(d,@"BepInEx\core\BepInEx.dll");
  if(File.Exists(core)&&File.Exists(Path.Combine(d,"winhttp.dll"))&&File.Exists(Path.Combine(d,"doorstop_config.ini"))&&AssemblyName.GetAssemblyName(core).Version.Major==5)return true;
  if(Directory.Exists(Path.Combine(d,"BepInEx"))||new[]{"winhttp.dll","doorstop_config.ini",".doorstop_version"}.Any(x=>File.Exists(Path.Combine(d,x))))
   throw new IOException("检测到其他加载器或不完整的 BepInEx。为避免冲突已停止。请查看 GitHub 手动安装说明。");
  return false;
 }
 static string Apply(string d,bool remove){
  if(!Game(d))throw new IOException("请选择 A=B 游戏目录中的 A2B.exe。");
  if(Process.GetProcessesByName("A2B").Length!=0)throw new IOException("请先关闭 A=B，再重新运行安装器。");
  string dst=Path.Combine(d,plugin),backup=null;
  bool upgrade=remove||Existing(d);
  var created=new List<string>();
  try{
   if(File.Exists(dst)){
    backup=dst+"."+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".bak";
    File.Move(dst,backup);
   }
   if(!remove){
    using(var zip=new ZipArchive(Assembly.GetExecutingAssembly().GetManifestResourceStream("payload"))){
     foreach(var entry in zip.Entries){
      string n=entry.FullName.Replace('/','\\');
      if(n.EndsWith(@"\")||n.Contains("..")||Path.IsPathRooted(n))continue;
      if(n!=plugin&&(upgrade||(!n.StartsWith(@"BepInEx\core\")&&!new[]{"winhttp.dll","doorstop_config.ini",".doorstop_version"}.Contains(n))))continue;
      string path=Path.Combine(d,n);
      Directory.CreateDirectory(Path.GetDirectoryName(path));
      using(var input=entry.Open())using(var output=new FileStream(path,FileMode.CreateNew,FileAccess.Write)){
       created.Add(path);input.CopyTo(output);
       if(output.Length!=entry.Length)throw new IOException("文件不完整。");
      }
     }
    }
    if(!File.Exists(dst)||!Existing(d))throw new IOException("安装校验失败。");
   }
  }catch{
   created.Reverse();foreach(var path in created)File.Delete(path);
   if(backup!=null&&File.Exists(backup)&&!File.Exists(dst))File.Move(backup,dst);
   throw;
  }
  return (remove?"已移除插件，保留加载器、设置和存档。":"安装完成！请从 Steam 启动 A=B。\n按 F8 显示或隐藏面板，点击「主线 · 从头开始」。")+(backup==null?"":"\n\n原插件备份在\n"+backup);
 }
#if TEST
 static void Main(string[] args){
  if(args.Length==0){Console.WriteLine(Detect());return;}
  var d=Find(args[0]);if(d==null||File.ReadAllText(Path.Combine(d,"A2B.exe")) .Trim()!="mock")throw new Exception("Expected a mock library");
  string hook=Path.Combine(d,"winhttp.dll");
  if(!File.Exists(hook)){
   File.WriteAllText(hook,"other");
   bool rejected=false;try{Apply(d,false);}catch(IOException){rejected=true;}
   if(!rejected||File.ReadAllText(hook)!="other")throw new Exception("conflict");
   File.Delete(hook);Console.WriteLine("PASS conflict");
  }
  Apply(d,false);Apply(d,false);Apply(d,true);
  if(File.Exists(Path.Combine(d,plugin)))throw new Exception("remove");
  Apply(d,false);
  Console.WriteLine("PASS "+d);
 }
#else
 [STAThread] static void Main(){
  Application.EnableVisualStyles();
  try{
   string d=Detect();
   if(d!=null){
    var ans=MessageBox.Show("找到游戏目录\n"+d+"\n\n使用此目录吗？选择「否」可手动指定 A2B.exe。",title,MessageBoxButtons.YesNoCancel);
    if(ans==DialogResult.Cancel)return;
    if(ans==DialogResult.No)d=null;
   }
   if(d==null)using(var pick=new OpenFileDialog{Title="请选择游戏目录中的 A2B.exe",Filter="A=B|A2B.exe"}){
    if(pick.ShowDialog()!=DialogResult.OK)return;
    d=Path.GetDirectoryName(pick.FileName);
   }
   bool remove=false;
   if(File.Exists(Path.Combine(d,plugin))){
    var ans=MessageBox.Show("已安装 Autoplayer。\n\n是 — 更新或重新安装\n否 — 卸载并备份插件\n取消 — 不做更改",title,MessageBoxButtons.YesNoCancel,MessageBoxIcon.Question,MessageBoxDefaultButton.Button3);
    if(ans==DialogResult.Cancel)return;
    remove=ans==DialogResult.No;
   }
   string tip=remove?"确认卸载 Autoplayer？":(Existing(d)?"仅安装 Autoplayer 插件。":"安装 BepInEx 5.4.23.6 和 Autoplayer 插件。")+"\n运行自动解题会保存进度，可能解锁 Steam 成就。建议先备份 A2B_Data\\save。";
   if(MessageBox.Show(tip+"\n\n"+d,title,MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
   MessageBox.Show(Apply(d,remove),title);
  }catch(Exception ex){MessageBox.Show(ex.Message,title,MessageBoxButtons.OK,MessageBoxIcon.Warning);}
 }
#endif
}


