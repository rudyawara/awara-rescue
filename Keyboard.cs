using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;

// Only append new KeyboardCommand records. Preserve the player's original bytes,
// including unknown fields, order, modifiers and settings.
sealed class KeyboardPlan {
 internal const string FileName="input_keyboard.keyboardinputconfiguration";
 internal const string Keys="KUI";
 readonly List<int> free=new List<int>();
 readonly List<int> conflicts=new List<int>();
 readonly bool[] bound=new bool[3];
 internal bool Supported{get;private set;}
 internal bool Ready{get{return bound.All(b=>b);}}
 internal bool CanAdd{get{return Supported&&free.Count!=0;}}
 internal string Conflicts{get{return string.Join(", ",conflicts.Select(i=>Keys[i].ToString()).ToArray());}}
 internal string Missing{get{return string.Join(", ",Enumerable.Range(0,3).Where(i=>!bound[i]).Select(i=>Keys[i].ToString()).ToArray());}}
 internal bool Bound(int index){return index>=0&&index<3&&bound[index];}
 sealed class Field {public int Number,Wire;public ulong Value;public byte[] Data;}
 static ulong Var(byte[] data,ref int at){
  ulong result=0;
  for(int n=0;n<10&&at<data.Length;n++){
   byte b=data[at++];
   if(n==9&&b>1)throw new InvalidDataException();
   result|=(ulong)(b&127)<<(n*7);
   if(b<128)return result;
  }
  throw new InvalidDataException();
 }
 static List<Field> Decode(byte[] data){
  var result=new List<Field>();
  for(int at=0;at<data.Length;){
   ulong id=Var(data,ref at);
   if(id<8||id>uint.MaxValue||result.Count>4096)throw new InvalidDataException();
   var f=new Field{Number=(int)(id>>3),Wire=(int)(id&7)};
   if(f.Wire==0)f.Value=Var(data,ref at);
   else{
    if(f.Wire!=1&&f.Wire!=2&&f.Wire!=5)throw new InvalidDataException();
    ulong size=f.Wire==2?Var(data,ref at):f.Wire==1?8UL:4UL;
    if(size>(ulong)(data.Length-at))throw new InvalidDataException();
    f.Data=new byte[(int)size];Array.Copy(data,at,f.Data,0,(int)size);at+=(int)size;
   }
   result.Add(f);
  }
  return result;
 }
 static ulong Scalar(List<Field> fields,int id){
  var list=fields.Where(f=>f.Number==id).ToArray();
  if(list.Length==0)return 0;
  if(list.Length!=1||list[0].Wire!=0)throw new InvalidDataException();
  return list[0].Value;
 }
 internal static KeyboardPlan Read(string folder){
  try{return Parse(File.ReadAllBytes(Path.Combine(folder,FileName)));}
  catch(IOException){return new KeyboardPlan();}
  catch(UnauthorizedAccessException){return new KeyboardPlan();}
 }
 internal static KeyboardPlan Parse(byte[] data){
  var plan=new KeyboardPlan();
  if(data.Length==0||data.Length>1024*1024)return plan;
  try{
   var top=Decode(data);
   if(Scalar(top,100)!=0)return plan;
   var keyUsed=new int[3];var actionUsed=new int[3];
   bool recognized=false;
   foreach(var f in top.Where(v=>v.Number==2)){
    if(f.Wire!=2)throw new InvalidDataException();
    var cmd=Decode(f.Data);
    var actions=cmd.Where(v=>v.Number==1).ToArray();
    if(actions.Length!=1||actions[0].Wire!=2)throw new InvalidDataException();
    var action=Decode(actions[0].Data);
    ulong input=Scalar(action,1),slot=Scalar(action,3),key=Scalar(cmd,2);
    if(input>0&&input==Scalar(action,5)&&key!=0)recognized=true;
    for(int i=0;i<3;i++){
     bool target=input==913&&slot==(ulong)i+1;
     bool match=key==Keys[i];
     if(target)actionUsed[i]++;
     if(match)keyUsed[i]++;
     if(match&&target&&!cmd.Any(v=>v.Number==3)&&Scalar(action,2)==0)plan.bound[i]=true;
    }
   }
   if(!recognized)return new KeyboardPlan();
   plan.Supported=true;
   for(int i=0;i<3;i++){
    if(plan.bound[i]&&actionUsed[i]==1&&keyUsed[i]==1)continue;
    plan.bound[i]=false;
    if(actionUsed[i]+keyUsed[i]==0)plan.free.Add(i);
    else plan.conflicts.Add(i);
   }
   return plan;
  }catch(InvalidDataException){return new KeyboardPlan();}
 }
 internal byte[] Append(byte[] original){
  if(!CanAdd)throw new InvalidDataException("Aucune commande libre à ajouter.");
  using(var output=new MemoryStream()){
   output.Write(original,0,original.Length);
   foreach(int i in free){
    // Command 913, payload 1..3, repeat_time_ms -1, action number 913.
    byte[] record={0x12,0x17,0x0a,0x13,8,0x91,7,0x18,(byte)(i+1),0x20,
     255,255,255,255,255,255,255,255,255,1,0x28,0x91,7,0x10,(byte)Keys[i]};
    output.Write(record,0,record.Length);
   }
   byte[] result=output.ToArray();
   var check=Parse(result);
   if(!free.All(check.Bound))throw new InvalidDataException("Commandes non reconnues.");
   return result;
  }
 }
}
sealed class KeyboardSetup {
 readonly string file,cache;
 readonly Func<bool> busy;
 public KeyboardSetup(string ace,Func<bool> inUse){
  file=Path.Combine(ace,KeyboardPlan.FileName);
  cache=Path.Combine(ace,"NurburRescue","Keyboard");
  busy=inUse;
 }
 public bool HasBackup{get{return File.Exists(Path.Combine(cache,"before.bak"));}}
 void CheckClosed(){
  if(busy())throw new IOException("Ferme ACE et son éditeur avant de modifier les touches.");
 }
 public void Apply(){
  CheckClosed();
  if(HasBackup)throw new IOException("Sauvegarde clavier existante. Restaure-la avant de recommencer.");
  byte[] before=File.ReadAllBytes(file);
  var plan=KeyboardPlan.Parse(before);
  byte[] after=plan.Append(before);
  Directory.CreateDirectory(cache);
  string stage=Path.Combine(cache,Guid.NewGuid().ToString("N")+".new");
  try{
   File.WriteAllBytes(stage,after);
   File.WriteAllText(Path.Combine(cache,"applied.sha"),LocalVehicle.Hash(stage));
   CheckClosed();
   if(!File.ReadAllBytes(file).SequenceEqual(before))throw new IOException("Le clavier a changé. Relance la vérification.");
   File.Replace(stage,file,Path.Combine(cache,"before.bak"));
  }finally{if(File.Exists(stage))File.Delete(stage);}
 }
 public void Restore(){
  CheckClosed();
  string saved=Path.Combine(cache,"before.bak");
  if(!HasBackup||!File.Exists(file)||!File.Exists(Path.Combine(cache,"applied.sha"))||
     File.ReadAllText(Path.Combine(cache,"applied.sha"))!=LocalVehicle.Hash(file))
   throw new IOException("Clavier modifié depuis la sauvegarde. Tes réglages sont conservés.");
  byte[] before=File.ReadAllBytes(saved);
  if(!KeyboardPlan.Parse(before).Append(before).SequenceEqual(File.ReadAllBytes(file)))
   throw new IOException("Sauvegarde clavier incompatible.");
  CheckClosed();
  File.Replace(saved,file,Path.Combine(cache,Guid.NewGuid().ToString("N")+".bak"));
 }
}
