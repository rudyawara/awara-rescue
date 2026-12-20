const assert=require('node:assert/strict'),fs=require('node:fs'),vm=require('node:vm');
let t=0,played=[],players=[];
const ctx=vm.createContext({window:{},setTimeout,clearTimeout,performance:{now:()=>t},
 Audio:class{
  constructor(s){played.push(s);players.push(this)}
  play(){return Promise.resolve()}
  pause(){}
 }});
function execute(text){return vm.runInContext(text,ctx)}
for(const file of ['bank','radio'])execute(fs.readFileSync('ui/'+file+'.js','utf8'));
const groups=execute('clips'),bank=execute('bank');
assert.equal(new Set(Object.values(bank)).size,94);
for(const [group,ids] of Object.entries(groups)){
 let last;
 for(let i=0;i<8;i++){
  const batch=ids.map(()=>execute("drawClip('"+group+"')"));
  assert.equal(new Set(batch).size,ids.length);
  assert.notEqual(batch[0],last);
  for(const id of batch)assert.ok(Buffer.from(bank[id],'base64').length>3000);
  last=batch.at(-1);
 }
}
function event(serial,n,cue='hit'){ctx.m={serial,events:n,hits:n,cue,net:250};execute('radio(m)')}
for(let n=1;n<25;n++){
 t+=6500;event(1,n);event(1,n);assert.equal(played.length,n);
 const val=played.at(-1).split(',')[1];
 assert.ok(groups[n<3?'scratch':n<5?'angry':'roast'].some(id=>bank[id]===val));
 players.at(-1).onended();
}
assert.equal(new Set(played.slice(4)).size,20);
t+=6500;event(2,1);event(2,2);event(2,3,'loaded');event(2,4);
assert.equal(played.length,25);
players.at(-1).onended();assert.equal(played.length,26);
assert.ok(groups.loaded.some(id=>bank[id]===played.at(-1).split(',')[1]));
players.at(-1).onended();event(3,4,'finish');assert.equal(played.length,27);
players.at(-1).onended();
assert.deepEqual(new Set(Object.keys(bank)),new Set([...Object.values(groups).flat(),...Array.from({length:8},(_,i)=>'brief'+(i+1))]));
console.log('OK: 94 clips / 8 rotations / 24 collisions / priority / new mission');

const jobs=JSON.parse(fs.readFileSync('jobs.json','utf8'));
const reverse=new Map(Object.entries(bank).map(([k,v])=>[v,k]));
const key=()=>reverse.get(played.at(-1).split(',')[1]);
const expectGroup=g=>assert.ok(groups[g].includes(key()),key()+' expected '+g);
let serial=100,m;
function push(patch={},length=240){
 Object.assign(m,patch);ctx.m=m;t+=100;
 execute('radio(m,'+length+')');
}
function done(){players.at(-1).onended()}
function begin(index=0,length=240){
 ctx.job=jobs[index];
 m={serial:serial++,events:1,index,slot:ctx.job.slot,cue:'brief',phase:'pickup',elapsed:0,front:true,tx:1200,tz:2000,radius:20,hits:0,net:250,loaded:false,
 f:{ok:true,x:10,z:2000,speed:30,dx:1,dz:0}};
 push({},length);assert.equal(key(),'brief'+(index+1));
}
function cue(c,params={}){push({events:m.events+1,cue:c,...params})}
function run(n,v,change=()=>{}){
 for(let i=0;i<n;i++){
  m.f.speed=typeof v==='function'?v(i):v;
  m.elapsed=Math.round((m.elapsed+.1)*10)/10;
  change(i);push();
 }
}
for(let i=0;i<8;i++){begin(i);done()}
begin();const during=played.length;
cue('hit',{hits:1});cue('hit',{hits:3});cue('hit',{hits:6});
assert.equal(played.length,during);done();expectGroup('roast');
cue('hit',{hits:7});cue('loaded',{phase:'return',loaded:true});cue('hit',{hits:8});done();expectGroup('loaded');
cue('hit',{hits:9});cue('finish',{phase:'done',net:-1});done();expectGroup('loss');done();
begin();cue('hit',{hits:1});t+=9000;const stale=played.length;done();assert.equal(played.length,stale);
begin();cue('hit',{hits:1});const interrupted=players.at(-1);begin(6);interrupted.onended();done();assert.equal(key(),'brief7');
begin();done();cue('hit',{hits:1});t+=1450;cue('hit',{hits:2});const short=played.length;done();
assert.equal(played.length,short+1);expectGroup('scratch');done();
cue('hit',{hits:3});push({phase:'stop'});assert.equal(execute('active'),null);
begin();done();run(125,75);const base=played.length;
run(23,125);assert.equal(played.length,base);run(4,125);expectGroup('speed');done();
run(280,125);assert.equal(played.length,base+1);run(1,80);run(28,130);assert.equal(played.length,base+2);done();
begin();done();run(135,80);run(7,i=>80-3*i);expectGroup('brake');done();
begin(1);done();cue('loaded',{phase:'return',loaded:true});done();
run(135,80);run(7,i=>80-3*i);expectGroup('brakePorsche');done();
assert.ok(!groups.brakeLoaded.includes('r075')&&!groups.brake.includes('r075'));
begin(3);done();cue('loaded',{phase:'return',loaded:true});done();
run(135,105);expectGroup('speedLoaded');done();
run(260,75);run(7,75,i=>{m.f.dx=Math.cos(.04*i);m.f.dz=Math.sin(.04*i)});expectGroup('corner');done();
begin();done();const early=played.length;
run(595,35);assert.equal(played.length,early);run(10,35);expectGroup('late');done();
begin(7,18000);done();const long=played.length;
run(620,65);assert.equal(played.length,long);
m.front=false;run(145,130);assert.equal(played.length,long);
m.front=true;run(3,10);assert.equal(played.length,long);
m.f.x=m.tx;run(40,135);assert.equal(played.length,long);
execute('sound=false;silent()');cue('hit',{hits:5});run(30,140);assert.equal(played.length,long);
execute('sound=true');
begin();done();cue('finish',{phase:'done'});expectGroup('clean');done();
begin();done();cue('finish',{phase:'done',hits:1});expectGroup('damage');done();
let spoken=null;
ctx.window.speechSynthesis={speak(v){spoken=v;v.onend()},cancel(){}};
ctx.SpeechSynthesisUtterance=class{constructor(text){this.text=text}};
begin(4);players.at(-1).onerror();assert.equal(spoken.text,jobs[4].radio);assert.equal(execute('active'),null);
console.log('OK: 8 briefings / fallback / close impacts / stale / mute / speed / braking / corner / delay / invalid frames / 3 outcomes');

// Rotation survives reopening the HUD, and invalid cached bags do not loop.
const saved=new Map();
ctx.localStorage={getItem:k=>saved.get(k),setItem:(k,v)=>saved.set(k,v)};
execute("delete bags.roast");
const draws=new Set();
for(let i=0;i<20;i++)draws.add(execute("delete bags.roast;drawClip('roast')"));
assert.equal(draws.size,20);
saved.set('awara.radio.roast',JSON.stringify({left:['r061','r061','r061']}));
assert.notEqual(execute("delete bags.roast;drawClip('roast');drawClip('roast')"),execute("drawClip('roast')"));
console.log('OK: 20 distinct roasts across restarts / corrupted cache recovery');
