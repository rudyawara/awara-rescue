using System;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

class SetupChecks {
 static void Check(bool ok,string name){if(!ok)throw new Exception(name);Console.WriteLine("OK "+name);}
 static void Refused(Action call,string name){
  try{call();}catch(IOException){Check(true,name);return;}
  throw new Exception("Expected refusal: "+name);
 }
 static void Tools(string root){
  string folder=Path.Combine(root,"input");
  Directory.CreateDirectory(folder);
  string file=Path.Combine(folder,KeyboardPlan.FileName);
  byte[] original={10,3,16,17,18,18,8,10,4,8,1,40,1,16,40};
  Check(!KeyboardPlan.Parse(new byte[]{18,255,255}).Supported,"corrupt key file rejected");
  Check(!KeyboardPlan.Parse(original.Concat(new byte[]{160,6,9}).ToArray()).Supported,"unknown key version");
  File.WriteAllBytes(file,original);
  var kb=new KeyboardSetup(folder,()=>false);
  Refused(()=>new KeyboardSetup(folder,()=>true).Apply(),"no keyboard writes in game");
  kb.Apply();
  byte[] data=File.ReadAllBytes(file);
  Check(data.Take(original.Length).SequenceEqual(original)&&KeyboardPlan.Parse(data).Ready&&kb.HasBackup,"keyboard append and backup");
  Refused(()=>kb.Apply(),"no duplicate backup");
  File.WriteAllBytes(file,original);
  Refused(()=>kb.Restore(),"restore protects subsequent changes");
  File.WriteAllBytes(file,data);kb.Restore();
  Check(File.ReadAllBytes(file).SequenceEqual(original)&&!kb.HasBackup,"exact keyboard restoration");
  original[original.Length-1]=75;
  var conflict=KeyboardPlan.Parse(original);
  Check(conflict.Conflicts=="K"&&conflict.CanAdd,"existing shortcut detected");
  var safe=KeyboardPlan.Parse(conflict.Append(original));
  Check(!safe.Bound(0)&&safe.Bound(1)&&safe.Bound(2),"only free shortcuts assigned");
  data[original.Length+24]=76;
  Check(!KeyboardPlan.Parse(data).CanAdd&&KeyboardPlan.Parse(data).Conflicts=="K","custom slot preserved");
  var info=new SetupStatus{message=@"C:\Users\Private\ACE",step="private",keyList="I",conflicts="K"};
  var report=Support.Report(info,"1.2.3","hors ligne");
  Check(!report.ToLowerInvariant().Contains("private")&&report.Contains("Conflits")&&report.Contains("WebView2 1.2.3"),"redacted diagnostic");
  Check(Support.Compare("1.4.0","v1.10.0").Contains("disponible")&&Support.Compare("1.4.0","v1.4.0").Contains("jour")&&Support.Compare("1.4.0","v1.2.0").Contains("récente")&&Support.Compare("1.4.0","malformed").Contains("inconnue"),"release comparison");
 }
 static void Main(){
  var local=Machine.Scan();
  var real=new LocalVehicle(Machine.Ace);
  real.Inspect(local);
  Console.WriteLine("Local (read only) "+new JavaScriptSerializer().Serialize(local));
  string root=Path.GetFullPath(Path.Combine("out","setup-"+Guid.NewGuid().ToString("N")));
  Tools(root);
  string steam=Path.Combine(root,"Steam"),games=Path.Combine(root,"Steam Library","steamapps");
  string dir=Path.Combine(games,"common","Assetto Corsa EVO");
  Directory.CreateDirectory(dir);Directory.CreateDirectory(Path.Combine(steam,"steamapps"));
  File.WriteAllText(Path.Combine(steam,"steamapps","libraryfolders.vdf"),"\"path\" \""+Path.GetDirectoryName(games).Replace("\\","\\\\")+"\"");
  File.WriteAllText(Path.Combine(games,"appmanifest_3058630.acf"),"\"installdir\" \"Assetto Corsa EVO\"");
  Check(!Machine.Game(steam),"missing exe");
  File.WriteAllText(Path.Combine(dir,"AssettoCorsaEVO.exe"),"");
  Check(Machine.Game(steam),"secondary Steam library");
  Check(!KeyboardPlan.Parse(new byte[0]).Bound(0),"missing keyboard config");
  string ace=Path.Combine(root,"ACE"),mods=Path.Combine(ace,"mods");
  var installer=new LocalVehicle(ace);
  var status=new SetupStatus();
  installer.Inspect(status);
  Check(!status.existing&&!status.installed,"empty profile");
  Check(!Directory.Exists(mods),"no automatic mod installation");
  Directory.CreateDirectory(mods);
  var pkg=Path.Combine(mods,LocalVehicle.Files[0]);
  File.WriteAllText(pkg,"user mod");
  installer.Inspect(status);
  Check(status.existing&&!status.installed&&File.ReadAllText(pkg)=="user mod","existing mod left intact");
  Check(typeof(Machine).Assembly.GetManifestResourceNames().Length==0,"no bundled vehicle");
 }
}
