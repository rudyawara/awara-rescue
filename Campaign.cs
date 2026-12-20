using System;
using System.IO;
using System.Web.Script.Serialization;
#pragma warning disable 0649
sealed class PointGPS {
 public double x,z;
 public int r;
 public string name;
}
sealed class Job {
 public string title,car,story,radio;
 public PointGPS start,pickup,end;
 public int slot,fee;
}
#pragma warning restore 0649
sealed class Career {
 public int unlocked=2;
 public int selected=0;
 public bool[] clears=new bool[8];
 public int?[] best=new int?[8];
 public double[] seconds=new double[8];
 public int[] clean=new int[8];
 public static Career LoadVersioned(string file){
  if(File.Exists(file))return Load(file);
  var old=Load(Path.Combine(Path.GetDirectoryName(file),"progress.json"));
  // New start rules and routes make v1 scores incomparable.
  return new Career{unlocked=old.unlocked,selected=old.selected,clears=old.clears};
 }
 public static Career Load(string file){
  if(File.Exists(file)){
   var c=new JavaScriptSerializer().Deserialize<Career>(File.ReadAllText(file));
   if(c==null||c.unlocked<1||c.unlocked>8||c.selected<0||c.selected>=c.unlocked||c.best.Length!=8||c.clears.Length!=8||c.seconds.Length!=8||c.clean.Length!=8)throw new InvalidDataException("Sauvegarde de campagne invalide");
   return c;
  }
  return new Career();
 }
 public void Finish(int index,Mission m){
  if(m.phase!="done"||index>=unlocked)return;
  clears[index]=true;
  unlocked=Math.Max(unlocked,Math.Min(8,index+2));
  selected=Math.Min(index+1,7);
  if(!m.ranked)return;
  if(!best[index].HasValue||m.Net>best[index].Value)best[index]=m.Net;
  if(seconds[index]==0||seconds[index]>m.elapsed)seconds[index]=m.elapsed;
  if(m.hits==0)clean[index]=1;
 }
 public void Save(string file){
  Directory.CreateDirectory(Path.GetDirectoryName(file));
  var tmp=file+".new";
  File.WriteAllText(tmp,new JavaScriptSerializer().Serialize(this));
  if(File.Exists(file))File.Replace(tmp,file,file+".bak");else File.Move(tmp,file);
 }
}
