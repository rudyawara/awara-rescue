using System;
using System.Diagnostics;
static class ServiceLauncher {
 internal static bool EnsureGame(bool running,Action launch){
  if(running)return false;
  launch();return true;
 }
 internal static void Open(){
  var list=Process.GetProcessesByName("AssettoCorsaEVO");
  foreach(var p in list)p.Dispose();
  EnsureGame(list.Length>0,delegate{
   Process.Start(new ProcessStartInfo("steam://rungameid/3058630"){UseShellExecute=true});
  });
 }
}
