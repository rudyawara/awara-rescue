using System;
using System.IO;
using System.Diagnostics;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Microsoft.Win32;

sealed class SetupStatus {
 public string kind="setup",message="",keyList="",step="check";
 public bool steam,game,running,editor,installed,existing,autoKeys,busy=false,blocked=false;
 public string conflicts="",keyboardNote="";
 public bool canBind,restore;
 public bool CanPlay { get {return !busy && (running || steam && game && !editor);} }
}
static class Machine {
 [DllImport("shell32.dll")]
 static extern int SHGetKnownFolderPath(ref Guid folder,uint flags,IntPtr token,out IntPtr path);
 public static readonly string Ace=FindAce();
 static string FindAce(){
  Guid id=new Guid("4C5C32FF-BB9D-43B0-B5B4-2D72E54EAAA4");
  IntPtr ptr=IntPtr.Zero;
  try {
   if(SHGetKnownFolderPath(ref id,0,IntPtr.Zero,out ptr)==0)
    return Path.Combine(Marshal.PtrToStringUni(ptr),"ACE");
  }finally{if(ptr!=IntPtr.Zero)Marshal.FreeCoTaskMem(ptr);}
  return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Saved Games","ACE");
 }
 public static bool Running(string name){
  Process[] processes=Process.GetProcessesByName(name);
  foreach(var p in processes)p.Dispose();
  return processes.Length!=0;
 }
 public static bool InUse(){return Running("AssettoCorsaEVO")||Running("AssettoCorsaEVOEditor");}
 public static void Keys(SetupStatus info,string dir){
  var keys=KeyboardPlan.Read(dir);
  info.autoKeys=keys.Ready;info.keyList=keys.Missing;
  info.conflicts=keys.Conflicts;
  info.restore=new KeyboardSetup(dir,InUse).HasBackup;
  info.canBind=keys.CanAdd&&!info.restore;
  if(!File.Exists(Path.Combine(dir,KeyboardPlan.FileName)))info.keyboardNote="Lance ACE une fois et enregistre tes réglages clavier.";
  else if(!keys.Supported)info.keyboardNote="Format inconnu. Configure les touches dans ACE.";
  else if(keys.Conflicts!="")info.keyboardNote="Raccourcis déjà utilisés • "+keys.Conflicts+". Modifie-les dans ACE.";
  else info.keyboardNote="";
 }
 static string Reg(string key,string name){
  try{return Registry.GetValue(key,name,null) as string;}catch(Exception){return null;}
 }
 public static string Steam(){
  foreach(string path in new[]{Reg(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath"),
   Reg(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam","InstallPath"),
   Reg(@"HKEY_LOCAL_MACHINE\SOFTWARE\Valve\Steam","InstallPath"),
   Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"Steam")}){
   if(!string.IsNullOrEmpty(path)&&File.Exists(Path.Combine(path,"steam.exe")))return path;
  }
  return null;
 }
 public static bool Game(string root){
  if(string.IsNullOrEmpty(root))return false;
  var libs=new HashSet<string>(StringComparer.OrdinalIgnoreCase){root};
  foreach(string file in new[]{@"steamapps\libraryfolders.vdf",@"config\libraryfolders.vdf"}){
   try{
    foreach(Match m in Regex.Matches(File.ReadAllText(Path.Combine(root,file)),@"""path""\s+""([^""]+)""",RegexOptions.IgnoreCase)){
     string value=m.Groups[1].Value.Replace(@"\\",@"\");
     if(Regex.IsMatch(value,@"^[A-Za-z]:[\\/]"))libs.Add(value);
    }
   }catch(IOException){}catch(UnauthorizedAccessException){}
  }
  foreach(string folder in libs){
   string apps=Path.Combine(folder,"steamapps");
   try{
    string manifest=File.ReadAllText(Path.Combine(apps,"appmanifest_3058630.acf"));
    var name=Regex.Match(manifest,@"""installdir""\s+""([^""/\\]+)""",RegexOptions.IgnoreCase);
    if(name.Success&&File.Exists(Path.Combine(apps,"common",name.Groups[1].Value,"AssettoCorsaEVO.exe")))return true;
   }catch(IOException){}catch(UnauthorizedAccessException){}
  }
  return false;
 }
 public static SetupStatus Scan(){
  string steam=Steam();
  bool running=Running("AssettoCorsaEVO");
  var s=new SetupStatus{running=running,editor=Running("AssettoCorsaEVOEditor"),
    steam=steam!=null,game=running||Game(steam)};
  Keys(s,Ace);
  return s;
 }
}
sealed class LocalVehicle {
 public const string Id="awara_transit_rw_t4";
 public static readonly string[] Files={Id+".kspkg",Id+".json"};
 static readonly string[] Expected={
  "82D897B3D0E101F761D24D277CF18149EC7869EC296E5D2CE828FEC1358A78DA",
  "05036AB6B7E80EE1F8363305F96F07906A1A446234ACDF0BE5117C1510F6E532"};
 readonly string mods;
 public LocalVehicle(string folder){mods=Path.Combine(folder,"mods");}
 public static string Hash(string path){
  using(var h=SHA256.Create())
  using(var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read,1024*1024,FileOptions.SequentialScan))
   return BitConverter.ToString(h.ComputeHash(f)).Replace("-","");
 }
 static string Target(string folder,int i){return Path.Combine(folder,Files[i]);}
 public void Inspect(SetupStatus s){
  s.existing=false;s.installed=true;
  for(int i=0;i<2;i++){
   string path=Target(mods,i);
   if(!File.Exists(path)){s.installed=false;continue;}
   s.existing=true;
   if(Hash(path)!=Expected[i])s.installed=false;
  }
 }
}
