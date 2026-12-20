using System;
using System.IO;
using System.Reflection;
using System.Net;
using System.Web.Script.Serialization;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

static class Support {
 public const string Releases="https://github.com/rudyawara/awara-rescue/releases/latest";
 public static string VersionText{get{return Assembly.GetExecutingAssembly().GetName().Version.ToString(3);}}
 public static string Compare(string local,string remote){
  if(!Regex.IsMatch(remote??"",@"^v?\d{1,5}\.\d{1,5}\.\d{1,5}$"))return "Version distante inconnue";
  var current=new Version(local);
  var other=new Version(remote.TrimStart('v'));
  if(current<other)return "Mise à jour disponible • "+other;
  if(current>other)return "Version locale plus récente • GitHub "+other;
  return "À jour • "+other;
 }
 public static string CheckVersion(){
  try{
   var request=(HttpWebRequest)WebRequest.Create("https://api.github.com/repos/rudyawara/awara-rescue/releases/latest");
   request.UserAgent="Nurbur-Rescue-HUD/"+VersionText;
   request.Timeout=6000;request.ReadWriteTimeout=6000;request.AllowAutoRedirect=false;
   using(var response=request.GetResponse())
   using(var reader=new StreamReader(response.GetResponseStream())){
    var release=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(reader.ReadToEnd());
    return Compare(VersionText,release["tag_name"] as string);
   }
  }catch(Exception){}
  return "Vérification indisponible • ouvrir GitHub";
 }
 // Stick to an allowlist. No paths, user data, game logs, environment or raw exception messages.
 public static string Report(SetupStatus info,string webVersion,string update){
  var s=new StringBuilder();
  s.AppendLine("Nürbur Rescue "+VersionText+" • diagnostic local");
  s.AppendLine(DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm")+" UTC");
  s.AppendLine("Windows "+Environment.OSVersion.Version+" • "+(Environment.Is64BitOperatingSystem?"64":"32")+" bits");
  s.AppendLine("WebView2 "+(Regex.IsMatch(webVersion??"",@"^[0-9.]+$")?webVersion:"détecté"));
  s.AppendLine("Mises à jour • "+update);
  Action<string,bool> row=(k,v)=>s.AppendLine(k+" • "+(v?"oui":"non"));
  row("Steam détecté",info.steam);row("ACE détecté",info.game);row("ACE ouvert",info.running);
  row("Éditeur ouvert",info.editor);
  row("Fichiers T4 détectés",info.existing);row("T4 NR04 conforme",info.installed);
  row("Erreur de préparation",info.blocked);
  row("K U I configurées",info.autoKeys);row("Sauvegarde clavier",info.restore);
  if(!info.autoKeys)s.AppendLine("Touches à vérifier • "+info.keyList);
  if(info.conflicts!="")s.AppendLine("Conflits • "+info.conflicts);
  s.AppendLine("Contrôles du lanceur uniquement. La conduite et les animations ne sont pas testées.");
  return s.ToString();
 }
}
