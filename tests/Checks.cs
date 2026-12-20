using System;
using System.Text;
class Checks {
 static int count,keys;static long now;static bool permit=true;
 static Mission m;static Frame f;
 static void Assert(bool ok,string name){if(!ok)throw new Exception(name+" at "+now+" "+(m==null?"":m.phase));count++;Console.WriteLine("OK "+name);}
 static bool Tap(){keys++;return permit;}
 static void Run(int n,bool drive=true,bool manual=false){
  while(n-->0)m.Step(f,now+=100,drive,Tap,manual);
 }
 static void Move(bool outbound){
  for(int j=1;j<=120;j++){
   double a=outbound?j/120.0:1-j/120.0;
   f.x=jobs[0].end.x+(jobs[0].pickup.x-jobs[0].end.x)*a;
   f.z=jobs[0].end.z+(jobs[0].pickup.z-jobs[0].end.z)*a;
   f.speed=62;Run(1);
  }
  f.speed=0;
 }
 static void Setup(){
  m=new Mission(jobs[0]);keys=0;now=0;permit=true;
  f=new Frame{ok=true,x=jobs[0].end.x,z=jobs[0].end.z,session="A",dmg=new double[5]};
  f.x+=300;Run(15);Assert(m.phase=="home"&&m.events==0,"idle");
  m.Begin();Run(15,false);Assert(m.phase=="ready"&&keys==0&&m.elapsed==0&&m.events==0,"start wait");
  Run(1);Assert(m.phase=="pickup"&&m.cue=="brief"&&m.elapsed==0,"arbitrary start");
  for(int i=0;i<30;i++){f.x-=10;Run(1);}Move(true);
  Assert(m.phase=="pickup"&&keys==0,"drive through zone");
 }
 static Job[] jobs=new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<Job[]>(System.IO.File.ReadAllText("jobs.json"));
 static void Main(){
  var career=new Career();
  var file=System.IO.Path.GetFullPath("out/test-save.json");
  var profile=System.IO.Path.Combine("out","migration-tests");
  var legacy=System.IO.Path.Combine(profile,"progress.json");
  var future=System.IO.Path.Combine(profile,"new-"+Guid.NewGuid()+".json");
  new Career{unlocked=4,selected=3,clears=new bool[]{false,true,true,false,false,false,false,false},best=new int?[]{null,20,null,null,null,null,null,null}}.Save(legacy);
  var migrated=Career.LoadVersioned(future);
  Assert(migrated.unlocked==4&&migrated.selected==3&&migrated.clears[2]&&migrated.best[1]==null&&Career.Load(legacy).best[1]==20,"migration");
  Assert(career.unlocked==2,"first two accessible");
  for(int i=1;i<8;i++){
   var test=new Mission(jobs[i]);test.SetTruck(new Frame{ok=true,t2=true});
   Assert(test.slot==jobs[i].slot,"select cargo "+i);
   test.SetTruck(new Frame{ok=true,t2=false});Assert(test.slot==1,"T1 fallback "+i);
   test.phase="done";test.elapsed=150;
   career.Finish(i,test);career.Save(file);career=Career.Load(file);
   Assert(career.unlocked==Math.Min(8,i+2)&&career.clears[i]&&career.best[i]==test.Net,"progress "+i);
   test.elapsed=200;career.Finish(i,test);Assert(career.seconds[i]==150,"best "+i);
  }
  Assert(career.unlocked==8&&!career.clears[0],"last unlock");

  var s=new byte[202];var g=new byte[4900];var p=new byte[468];var feed=new TransitFeed();
  Encoding.ASCII.GetBytes("Free Roam").CopyTo(s,36);Encoding.ASCII.GetBytes("eifel").CopyTo(s,136);
  Encoding.ASCII.GetBytes("awara_transit_ax_t1_preset_mech_1").CopyTo(g,3086);
  g[4]=2;g[8]=g[24]=g[3956]=9;g[3940]=8;BitConverter.GetBytes(3054.1f).CopyTo(g,3136);BitConverter.GetBytes(5348.8f).CopyTo(g,3144);
  var v=feed.Decode(s,g,p,0);Assert(v.ok&&Math.Abs(v.x-3054)<1,"Transit slot 1");
  Assert(!feed.Decode(s,g,p,900).ok,"frozen");g[0]=p[0]=1;
  g[4]=3;Assert(!feed.Decode(s,g,p,950).ok,"pause");g[4]=2;
  g[8]=8;Assert(!feed.Decode(s,g,p,960).ok,"other driver");g[8]=9;
  g[3086]=0;Assert(!feed.Decode(s,g,p,970).ok,"wrong car");g[3086]=97;
  s[136]=0;Assert(!feed.Decode(s,g,p,980).ok,"wrong track");s[136]=101;
  s[36]=0;Assert(!feed.Decode(s,g,p,990).ok,"wrong session");s[36]=70;
  Assert(feed.Decode(s,g,p,1000).ok,"resumed");
  Encoding.ASCII.GetBytes("awara_transit_rw_t2_preset_mech_1").CopyTo(g,3086);
  var t2=feed.Decode(s,g,p,1100);Assert(t2.ok&&t2.t2,"Transit T2 recognition");
  Encoding.ASCII.GetBytes("awara_transit_rw_t3_preset_mech_1").CopyTo(g,3086);
  BitConverter.GetBytes(2100).CopyTo(p,20);
  var t3=feed.Decode(s,g,p,1200);Assert(t3.ok&&t3.t3&&!t3.t2&&t3.rpm==2100,"T3 Turbo RPM");
  foreach(Job j in jobs){var trip=new Mission(j);trip.SetTruck(t3);Assert(trip.slot==j.slot,"T3 cargo");}
  BitConverter.GetBytes(-0.586f).CopyTo(g,3136);BitConverter.GetBytes(3.3745f).CopyTo(g,3144);
  Assert(!feed.Decode(s,g,p,1250).ok,"invalid initial position blocked");
  BitConverter.GetBytes(3054.1f).CopyTo(g,3136);
  Encoding.ASCII.GetBytes("awara_transit_rw_t4_preset_mech_1").CopyTo(g,3086);
  var t4=feed.Decode(s,g,p,1260);Assert(t4.ok&&t4.t4&&!t4.virtualLoad,"Transit T4 recognition");
  Encoding.ASCII.GetBytes("ordinary_car\0").CopyTo(g,3086);
  Assert(feed.Decode(s,g,p,1270).virtualLoad,"virtual fallback");
  m=new Mission(jobs[0]);f=new Frame{ok=true,virtualLoad=true,session="virtual",dmg=new double[5],x=jobs[0].end.x,z=jobs[0].end.z};
  m.Begin();Run(1);Move(true);Run(65);Move(false);Run(65);
  Assert(m.phase=="done"&&keys==0,"virtual load no input");
  Setup();Run(30);Assert(keys==0,"no early command");
  f.speed=1;Run(1);f.speed=0;Run(30);Assert(keys==0,"moving reset");
  Run(1,false);Run(30);Assert(keys==0,"focus reset");
  f.ok=false;Run(1);f.ok=true;Run(30);Assert(keys==0,"telemetry reset");
  now+=700;Run(30);Assert(keys==0,"gap reset");
  f.x+=1;Run(30);Assert(keys==0,"drift reset");
  Run(1);Assert(keys==1&&m.phase=="loading","load once");
  Run(150);Assert(keys==1&&m.loaded&&m.phase=="return","parked after load");
  f.dmg[0]=2;Run(1);f.dmg[0]=3;Run(1);Assert(m.hits==1&&m.repair==9,"group damage and price");
  Move(false);Run(30);Assert(keys==1,"wait unloading");Run(1);Assert(keys==2&&m.phase=="unloading","unload once");
  Run(100);Assert(!m.loaded&&keys==2&&m.phase=="done"&&m.ranked&&m.Net==24100-Math.Round(m.elapsed*50),"finish net");
  Setup();permit=false;Run(100);Assert(keys==1&&m.phase=="manual"&&m.TargetX==jobs[0].pickup.x,"no auto retry");
  Run(1,true,true);Run(40);Assert(m.phase=="return"&&m.loaded,"manual recovery");
  Move(false);Run(33);Assert(m.phase=="manual"&&m.TargetX==jobs[0].end.x,"manual unload");Run(1,true,true);Run(40);Assert(m.phase=="done"&&!m.loaded,"manual done");
  Setup();Run(29);f.session="B";Run(50);Assert(m.phase=="stop"&&keys==0,"session blocked");
  m=new Mission(jobs[0]);f=new Frame{ok=true,x=jobs[0].pickup.x+50,z=jobs[0].pickup.z,speed=30,dmg=new double[5]};
  m.Begin();Run(1);f.dmg[0]=1;Run(1);
  Assert(m.cue=="hit"&&m.events==2,"impact priority at pickup");
  Run(1);Assert(m.cue=="near"&&m.events==3,"arrival radio after impact");
  Run(5);Assert(m.events==3,"arrival only once");
  Console.WriteLine(count+" assertions passed");
 }
}
