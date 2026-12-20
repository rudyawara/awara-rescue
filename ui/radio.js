'use strict';
const series=(a,b)=>Array.from({length:b-a+1},(_,i)=>'r'+String(a+i).padStart(3,'0'));
const brakes=['brake1','brake2','brake3'],speedLines=['speed1','speed2','speed3','speed4'];
const lateLines=['r014','r015','r017','r019','r020','late2','late3'];
const clips={
 speed:speedLines,speedLoaded:[...speedLines,'r079'],
 brake:brakes,brakeLoaded:[...brakes,'brake4'],brakePorsche:[...brakes,'brake4','r075'],
 corner:['r071','r073','r074','r076','r078'],
 late:[...lateLines,'r012','r016','r018','late1'],lateReturn:lateLines,
 near:series(31,34),loaded:[...series(37,40),'transport'],
 scratch:[...series(41,44),...series(46,50),'devis','franchise'],
 angry:[...series(53,58),'r060','rail','carte','furieux'],
 roast:[...series(61,70),...series(81,84),...series(86,89),'assureur','excede'],
 clean:['r092','r094','r095','prime'],damage:['r096','r097','bilan'],loss:series(98,100)
};
const bags={};
let lastDraw;
function drawClip(group){
 const options=clips[group];
 if(!bags[group]){
  let old;
  try{old=JSON.parse(localStorage.getItem('awara.radio.'+group))}catch{}
  bags[group]=Array.isArray(old?.left)&&new Set(old.left).size===old.left.length&&old.left.every(k=>options.includes(k)&&k!==old.last)?old:{left:[]};
 }
 const bag=bags[group];
 if(!bag.left.length){
  bag.left=options.slice();
  for(let i=bag.left.length-1;i>0;i--){
   const j=Math.floor(Math.random()*(i+1));
   [bag.left[i],bag.left[j]]=[bag.left[j],bag.left[i]];
  }
  if(bag.left[bag.left.length-1]===bag.last)bag.left.reverse();
 }
 if(bag.left.length>1&&bag.left.at(-1)===lastDraw)bag.left.reverse();
 lastDraw=bag.last=bag.left.pop();
 try{if(!window.test660)localStorage.setItem('awara.radio.'+group,JSON.stringify(bag))}catch{}
 return bag.last;
}
let sound=true,token='',active=null,pending=null,volume=.85;
try{
 const saved=localStorage.getItem('awara.radio.volume');
 if(saved && +saved>=.05 && +saved<=1)volume=+saved;
}catch{}
function silent(){
 pending=null;
 const old=active;active=null;
 if(old){clearTimeout(old.timer);old.player?.pause();if(old.voice)window.speechSynthesis?.cancel()}
}
const priorities={drive:0,near:1,hit:2,loaded:3,finish:4};
function announce(group,category,backup){
 if(!sound||window.test660)return;
 const now=performance.now();
 if(active){
  // One pending line, never a backlog. Replace impacts with the newest severity.
  if(group!=='drive'&&(!pending||priorities[group]>=priorities[pending.group]))
   pending={group,category,now};
  return;
 }
 const item=active={};
 function end(){
  if(active!==item)return;
  clearTimeout(item.timer);active=null;
  const next=pending;pending=null;
  if(next&&(performance.now()-next.now<=8500||priorities[next.group]>=3))
   announce(next.group,next.category);
 }
 function failed(){
  if(active!==item||item.voice)return;
  if(group==='brief'&&backup&&window.speechSynthesis){
   try{
    const voice=item.voice=new SpeechSynthesisUtterance(backup);
    voice.lang='fr-FR';voice.volume=volume;voice.onend=voice.onerror=end;
    window.speechSynthesis.speak(voice);return;
   }catch{}
  }
  end();
 }
 item.timer=setTimeout(()=>{
  if(active!==item)return;
  item.player?.pause();if(item.voice)window.speechSynthesis?.cancel();end();
 },16000);
 try{
  const id=group==='brief'?category:drawClip(category);
  if(!bank[id])return failed();
  const player=item.player=new Audio('data:audio/mpeg;base64,'+bank[id]);
  player.volume=volume;player.onended=end;player.onerror=failed;player.play().catch(failed);
 }catch{failed()}
}

// Use elapsed mission seconds and the initial route of each leg (start anywhere).
// Changes of speed and heading over half a second approximate longitudinal and lateral G.
let dispatch=null;
function driving(m,length){
 const d=dispatch,f=m.f,t=m.elapsed;
 if(!m.front||!f?.ok||!['entry','pickup','return'].includes(m.phase)||!Number.isFinite(t)){
  d.hist=[];d.fast=0;return;
 }
 if(d.phase!==m.phase){
  d.phase=m.phase;d.hist=[];d.fast=0;d.speedWarned=false;
  d.delay=t+Math.max(60,25+(Number.isFinite(length)?length:0)/12);
 }
 const prev=d.hist.at(-1),v=f.speed;
 const dt=prev?t-prev.t:0;
 if(dt<0||dt>.30||prev&&Math.hypot(f.x-prev.x,f.z-prev.z)>25){
  d.hist=[];d.fast=0;
 }
 if(dt===0&&prev)return;
 const threshold=m.loaded?100:120;
 if(v<threshold){d.fast=0;if(v<threshold-10)d.speedWarned=false}
 else if(d.hist.length)d.fast+=dt;
 d.hist.push({t,v,dx:f.dx,dz:f.dz,x:f.x,z:f.z});
 while(d.hist.length>1&&t-d.hist[1].t>=.48)d.hist.shift();
 const h=d.hist[0],span=t-h.t;
 if(span<.48||t<d.next||active||m.ratio>0||
    Math.hypot(f.x-m.tx,f.z-m.tz)<m.radius+42)return;
 const braking=(h.v-v)/(3.6*span*9.81);
 const cornering=Math.hypot(h.dx-f.dx,h.dz-f.dz)*(h.v+v)/(7.2*span*9.81);
 let category;
 if(h.v>=50&&braking>=.65&&braking<1.6){
  category=m.loaded?(m.slot===2?'brakePorsche':'brakeLoaded'):'brake';
 }else if(m.loaded&&v>=40&&cornering>=.65&&cornering<1.6&&
          Math.hypot(h.dx,h.dz)>.9&&Math.hypot(f.dx,f.dz)>.9){
  category='corner';
 }else if(!d.speedWarned&&d.fast>=2.5){
  category=m.loaded?'speedLoaded':'speed';d.speedWarned=true;
 }else if(t>=d.delay&&v<80&&d.late<2){
  category=m.loaded?'lateReturn':'late';d.delay=t+90;d.late++;
 }
 if(category){d.next=t+25;announce('drive',category)}
}
function radio(m,length){
 if(!dispatch||dispatch.serial!==m.serial){
  silent();token='';dispatch={serial:m.serial,hist:[],late:0,next:0};
 }
 if(m.phase==='stop'||!m.events){if(active||pending)silent();return}
 const id=m.serial+'/'+m.events;
 if(token!==id){
  token=id;
  dispatch.next=Math.max(dispatch.next,m.elapsed+12);
  if(m.cue==='brief')announce('brief','brief'+(m.index+1),job.radio);
  if(m.cue==='near'||m.cue==='loaded')announce(m.cue,m.cue);
  if(m.cue==='hit')announce('hit',m.hits<=2?'scratch':m.hits<=4?'angry':'roast');
  if(m.cue==='finish')announce('finish',m.net<0?'loss':m.hits?'damage':'clean');
 }
 if(pending?.group==='near'&&m.phase!=='pickup')pending=null;
 if(sound&&!window.test660)driving(m,length);
}
