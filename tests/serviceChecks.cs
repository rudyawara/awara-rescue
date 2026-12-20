using System;
class ServiceChecks {
 static void Main(){
  int count=0;Action start=delegate{count++;};
  if(ServiceLauncher.EnsureGame(true,start)||count!=0)throw new Exception("Duplicate launch");
  if(!ServiceLauncher.EnsureGame(false,start)||count!=1)throw new Exception("Steam launch");
  Console.WriteLine("OK • skip if open, single launch if closed");
 }
}
