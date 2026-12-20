using System;
using System.IO;
using System.Diagnostics;
using System.IO.MemoryMappedFiles;
using System.Text;
using System.Text.RegularExpressions;
using System.Runtime.InteropServices;
using System.Threading;

sealed class Frame {
 public bool ok,t2,t3,t4,virtualLoad; public int rpm;
 public double x,z,speed,dx,dz;
 public double[] dmg;
 public string reason="",car="",route="",session="";
 public static Frame Wait(string message){return new Frame{reason=message};}
}
sealed class TransitFeed {
 static byte[] Read(string page,int n){
  using(var file=MemoryMappedFile.OpenExisting(@"Local\acevo_pmf_"+page,MemoryMappedFileRights.Read))
  using(var view=file.CreateViewAccessor(0,n,MemoryMappedFileAccess.Read)){
   var v=new byte[n];
   for(int i=0;i<5;i++){
    uint id=view.ReadUInt32(0);view.ReadArray(0,v,0,n);
    if(id==view.ReadUInt32(0)&&id==BitConverter.ToUInt32(v,0))return v;
   }
   return null;
  }
 }
 static string Name(byte[] d,int pos,int n){
  return Regex.Replace(Encoding.ASCII.GetString(d,pos,n).Split('\0')[0].ToLowerInvariant(),"[^a-z0-9]","");
 }
 static double F(byte[] b,int at){return BitConverter.ToSingle(b,at);}
 static double Len(double x,double z){return Math.Sqrt(x*x+z*z);}
 static bool Same(byte[] g,int i,int j){return BitConverter.ToUInt64(g,i)==BitConverter.ToUInt64(g,j)&&BitConverter.ToUInt64(g,i+8)==BitConverter.ToUInt64(g,j+8);}
 long physAt=-1,gfxAt=-1;uint phys,gfx;
 public Frame Poll(long now){
  try{
   var s=Read("static",202);var p=Read("physics",468);byte[] g;
   try{g=Read("graphics",4900);}
   catch(ArgumentException){g=Read("graphics",3956);}
   catch(IOException){g=Read("graphics",3956);}
   if(s==null||g==null||p==null)return Frame.Wait("Télémétrie en cours de lecture");
   return Decode(s,g,p,now);
  }catch(FileNotFoundException){return Frame.Wait("En attente d’EVO • Free Roam de l’Eifel");}
  catch(UnauthorizedAccessException){return Frame.Wait("Accès à la télémétrie refusé");}
  catch(IOException){return Frame.Wait("Signal EVO indisponible");}
  catch(ArgumentException){return Frame.Wait("Format de télémétrie incompatible");}
 }
 public Frame Decode(byte[] s,byte[] g,byte[] p,long now){
  string mode=Name(s,36,48),route=Name(s,136,33)+"-"+Name(s,169,33);
  if(!mode.Contains("freeroam")||!(route.Contains("eifel")||route.Contains("freeroam")))return Frame.Wait("Choisis Free Roam • Eifel ("+mode+" "+route+")");
  if(BitConverter.ToInt32(g,4)!=2)return Frame.Wait("Reprends la conduite dans EVO");
  string id=Name(g,3086,33);
  bool t2=id=="awaratransitrwt2"||id.StartsWith("awaratransitrwt2preset")||id=="fordtransitrescuet2";
  bool t3=id=="awaratransitrwt3"||id.StartsWith("awaratransitrwt3preset")||id=="fordtransitrescuet3turbo"||id=="fordtransitrescuet3";
  if(id=="")return Frame.Wait("Véhicule en attente");
  bool t4=id=="awaratransitrwt4"||id.StartsWith("awaratransitrwt4preset")||id=="fordtransitrescuet4turbo"||id=="fordtransitrescuet4";
  bool t1=id=="awaratransitaxt1"||id.StartsWith("awaratransitaxt1preset")||id=="fordtransitrescuet1";
  if(!Same(g,8,24))return Frame.Wait("Reprends la vue de ton véhicule");
  int slot=-1;bool any=false;
  bool player=BitConverter.ToUInt64(g,24)!=0||BitConverter.ToUInt64(g,32)!=0;
  for(int j=0;j<60&&3940+16*(j+1)<=g.Length;j++){
   int at=3940+16*j;
   if(BitConverter.ToUInt64(g,at)==0&&BitConverter.ToUInt64(g,at+8)==0)continue;
   any=true;if(player&&Same(g,at,24)){if(slot!=-1)return Frame.Wait("Position joueur ambiguë");slot=j;}
  }
  if(slot==-1){if(any)return Frame.Wait("Position du véhicule en attente");slot=0;}
  uint seq=BitConverter.ToUInt32(p,0),gid=BitConverter.ToUInt32(g,0);
  if(physAt<0||seq!=phys){phys=seq;physAt=now;}
  if(gfxAt<0||gid!=gfx){gfx=gid;gfxAt=now;}
  if(now-physAt>450||now-gfxAt>750)return Frame.Wait("Données figées • reprends le jeu");
  double x=F(g,3124+12*slot),z=F(g,3132+12*slot),v=Math.Abs(F(p,28));
  if(!(v<500&&Math.Abs(x)<100000&&Math.Abs(z)<100000&&Math.Abs(x)+Math.Abs(z)>.01))return Frame.Wait("Position EVO invalide");
  if(Math.Abs(x)<10&&Math.Abs(z)<10)return Frame.Wait("Position de départ absente • M puis voyage rapide");
  double dx=(F(p,420)+F(p,432)-F(p,444)-F(p,456))/2;
  double dz=(F(p,428)+F(p,440)-F(p,452)-F(p,464))/2;
  double wb=Len(dx,dz);
  if(!(wb>1.6&&wb<4.2)){dx=dz=0;}else{dx/=wb;dz/=wb;}
  double[] damage=new double[5];
  for(int i=0;i<5;i++){damage[i]=F(p,224+i*4);if(!(damage[i]>=0&&damage[i]<100000)){damage=null;break;}}
  return new Frame{ok=true,t2=t2,t3=t3,t4=t4,virtualLoad=!(t1||t2||t3||t4),rpm=BitConverter.ToInt32(p,20),x=x,z=z,speed=v,dx=dx,dz=dz,dmg=damage,car=id,route=route,session=id+"-"+route+"-"+BitConverter.ToString(g,24,16)};
 }
}
static class EvoKey {
 [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out uint id);
 [DllImport("user32.dll")]static extern short GetAsyncKeyState(int k);
 [DllImport("user32.dll",SetLastError=true)]static extern uint SendInput(uint count,INPUT[] strokes,int size);
 // Explicit padding for a single Win64 INPUT union.
 [StructLayout(LayoutKind.Explicit,Size=40)]
 struct INPUT{
  [FieldOffset(0)]public uint type;
  [FieldOffset(8)]public ushort vk;
  [FieldOffset(10)]public ushort scan;
  [FieldOffset(12)]public uint flags;
 }
 public static bool Focus(){
  try{
   uint pid;var w=GetForegroundWindow();GetWindowThreadProcessId(w,out pid);
   if(pid==0)return false;
   using(var p=Process.GetProcessById((int)pid))
    return p.ProcessName.Equals("AssettoCorsaEVO",StringComparison.OrdinalIgnoreCase)&&p.MainWindowHandle==w;
  }catch(Exception){return false;}
 }
 public static bool Pressed(int key){return GetAsyncKeyState(key)<0;}
 public static bool Clear(){return !Pressed(16)&&!Pressed(17)&&!Pressed(18)&&!Pressed(91)&&!Pressed(92)&&!Pressed(75)&&!Pressed(85)&&!Pressed(73);}
 static bool Key(bool up,ushort code){
  var input=new INPUT{type=1,scan=code,flags=(uint)(up?10:8)};
  return SendInput(1,new[]{input},40)==1;
 }
 public static bool Tap(int slot){
  if(slot<1||slot>3)return false;
  ushort code=(ushort)(slot==1?0x25:slot==2?0x16:0x17);
  if(!Environment.Is64BitProcess||!Clear()||!Focus())return false;
  if(!Key(false,code))return false;
  bool released=false;
  try{Thread.Sleep(130);}finally{released=Key(true,code);if(!released)Key(true,code);}
  return released;
 }
}
sealed class Mission {
 bool near,virtualLoad;
 public string phase="home",note="",issue="";
 public double progress,dist,elapsed,repair;public int hits,attempts;
 public bool loaded,ranked=true;public int events;public string cue="";
 long hold=-1,previous=-1,lastHit=-9999,start=-1,anim=0;
 double ox,oz;double[] priorDamage;Frame prev;string session="";
 public readonly Job job;
 public Mission(Job selected){job=selected;}
 public int slot=1;
 public int KeyCode{get{return slot==1?75:slot==2?85:73;}}
 public string Letter{get{return ((char)KeyCode).ToString();}}
 public void SetTruck(Frame f){if(f.ok&&(phase=="ready"||phase=="home")){
  virtualLoad=f.virtualLoad;
  slot=(f.t2||f.t3||f.t4||virtualLoad)?job.slot:1;
 }}
 public bool AtPickup{get{return phase=="pickup"||phase=="loading"||phase=="manual"&&!loaded;}}
 public PointGPS Target{get{return AtPickup?job.pickup:loaded||phase=="done"?job.end:job.start;}}
 public double TargetX{get{return Target.x;}}
 public double TargetZ{get{return Target.z;}}
 public int Radius{get{return Target.r;}}
 public int gate;
 public int Net{get{return job.fee*100-(int)Math.Round(elapsed*50)-hits*10000-(int)Math.Round(repair*100);}}
 public void Begin(){if(phase=="home"||phase=="done"){phase="ready";note="Reprends le volant pour démarrer";}}
 void Signal(string what){cue=what;events++;}
 void ClearHold(){hold=-1;progress=0;}
 void Unrank(string s){if(ranked)issue=s;ranked=false;}
 void Dmg(Frame f,long now){
  if(f.dmg==null){Unrank("Dégâts indisponibles");priorDamage=null;return;}
  if(priorDamage!=null){
   double d=0;
   for(int i=0;i<5;i++){if(f.dmg[i]<priorDamage[i]-.05)Unrank("Dégâts remis à zéro");d=Math.Max(d,f.dmg[i]-priorDamage[i]);}
   if(d>.001){if(now-lastHit>=1200){hits++;Signal("hit");}lastHit=now;repair+=d*(loaded?3:2);}
  }
  priorDamage=(double[])f.dmg.Clone();
 }
 public void Step(Frame f,long now,bool driving,Func<bool> tap,bool manual){
  long gap=previous<0?0:now-previous;previous=now;
  if(phase=="home"||phase=="done"||phase=="stop")return;
  if(start>=0)elapsed=(now-start)/1000.0;
  bool valid=f.ok&&driving;
  if(gap>300||!valid){ClearHold();gap=0;}
  if(!valid){
   note=!f.ok?f.reason:"Reviens dans EVO • automatisme suspendu";
   if(lastLive>=0&&now-lastLive>3000&&start>=0)Unrank("Session interrompue");
   return;
  }
  if(phase=="ready"){
   SetTruck(f);start=now;session=f.session;Dmg(f,now);prev=f;lastLive=now;
   phase=job.pickup.name=="Brünnchen"?"entry":"pickup";
   note="Départ • "+Target.name;Signal("brief");return;
  }
  if(start>=0&&session!=f.session){phase="stop";note="Session modifiée • vérifie le plateau";return;}
  int eventsBefore=events;
  if(start>=0&&prev!=null){
   double jump=Distance(f.x,f.z,prev.x,prev.z);
   if(jump>Math.Max(25,(now-lastLive)*.001*(12+Math.Max(f.speed,prev.speed)/3.6)*1.6)){
    Unrank("Saut de position");ClearHold();
   }
   if(now-lastLive>3000)Unrank("Signal interrompu");
   Dmg(f,now);
  }
  if(job.pickup.name=="Brünnchen"){
   if(phase=="pickup"&&gate==0&&Distance(f.x,f.z,1675,5489)<105)gate++;
   if(phase=="pickup"&&gate==1&&Distance(f.x,f.z,2780,1488)<105)gate++;
   if(phase=="return"&&gate==2&&Distance(f.x,f.z,5427,3918)<110)gate++;
  }
  prev=f;lastLive=now;
  dist=Distance(f.x,f.z,TargetX,TargetZ);
  if(phase=="entry"){
   note="Passe par l’entrée Touristenfahrten";
   if(dist<85){phase="pickup";note="Entre sur la Nordschleife";}
   return;
  }
  if(!near&&phase=="pickup"&&dist<Radius+36&&f.speed>3&&events==eventsBefore){
   near=true;Signal("near");
  }
  if(phase=="loading"||phase=="unloading"){
   anim+=gap;progress=Math.Min(1,anim/2600.0);
   note=phase=="loading"?"Plateau en mouvement • chargement":"Plateau en mouvement • déchargement";
   if(anim>=2600){
    loaded=phase=="loading";phase=loaded?"return":"done";ClearHold();
    note=loaded?"Direction "+job.end.name:"Mission terminée";
    Signal(loaded?"loaded":"finish");
   }
   return;
  }
  if(phase=="manual"){
   note="Commande indisponible • à l’arrêt, appuie sur "+Letter;
   if(dist>Radius||f.speed>=1){note="Reviens dans la zone et immobilise le Transit";return;}
   if(manual)Animate();
   return;
  }
  if(dist>Radius||f.speed>=1){
   ClearHold();note=dist>Radius?(phase=="pickup"?"Récupère la "+job.car:"Livraison • "+job.end.name):"Gare-toi dans le cercle";return;
  }
  if(hold<0||Distance(ox,oz,f.x,f.z)>.55){hold=now;ox=f.x;oz=f.z;}
  long dwell=3000;
  progress=Math.Min(1,(now-hold)/(double)dwell);
  note= "Ne bouge plus • ";
  note+=Math.Ceiling((dwell-(now-hold))/1000.0).ToString("0")+" s";
  if(progress<1)return;
  ClearHold();
  if(job.pickup.name=="Brünnchen"&&gate!=(loaded?3:2))Unrank("Tour incomplet");
  if(virtualLoad||f.virtualLoad){Animate();return;}
  attempts++;
  if(!tap()){phase="manual";note="À l’arrêt, appuie sur "+Letter;return;}
  Animate();
 }
 long lastLive=-1;
 void Animate(){phase=loaded?"unloading":"loading";anim=0;progress=0;note=loaded?"Déchargement en cours":"Chargement en cours";}
 static double Distance(double x,double z,double X,double Z){return Math.Sqrt((x-X)*(x-X)+(z-Z)*(z-Z));}
}
