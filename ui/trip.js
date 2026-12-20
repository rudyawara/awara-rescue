'use strict';
const $=id=>document.getElementById(id),put=(id,val)=>{if($(id).textContent!==val)$(id).textContent=val};
const bridge=window.chrome?.webview,send=s=>bridge?.postMessage(s);
const cash=c=>((c||0)/100).toLocaleString('fr-FR',{style:'currency',currency:'EUR',minimumFractionDigits:0,maximumFractionDigits:2});
const time=s=>[Math.floor(s/60),Math.floor(s%60)].map(n=>String(n).padStart(2,'0')).join(':');
let last=null,mode='home',current=null,calcAt=0,frameAt=0,routeKey='';

const labels={home:'APPEL DISPONIBLE',ready:'EN ATTENTE',entry:'ENTRÉE DU CIRCUIT',pickup:'ALLER • À VIDE',loading:'CHARGEMENT',return:'EN CHARGE',unloading:'DÉCHARGEMENT',manual:'COMMANDE MANUELLE',done:'MISSION TERMINÉE',stop:'ARRÊT'};
function distance(n){return n>999?(n/1000).toFixed(1).replace('.',',')+' km':Math.round(n)+' m'}
let idx=-1,job,D,A,E,loop,outbound,inbound,finale,menuKey='',imageKey='';
const two=n=>String(n).padStart(2,'0');
const pretty=n=>n<1000?'≈ '+distance(Math.round(n/10)*10):distance(n);
function path(points){
 let len=0;
 for(let j=1;j<points.length;j++)len+=dist(points[j-1],points[j]);
 return {len,points,from:points[0],direct:false}
}
const legs=jobs.map((j,i)=>i===7?ring.map(path):[route(j.start,j.pickup),route(j.pickup,j.end)]);
const totals=legs.map(([a,b],i)=>i===7?a.len+b.len:b.len);
function choose(i){
 idx=i;job=jobs[i];D=job.start;A=job.pickup;E=job.end;
 [outbound,inbound]=legs[i];loop={points:outbound.points.concat(inbound.points),len:totals[i]};
 finale=i===7;current=null;lastPose=null;routeKey='';
}
function target(m){return m.phase==='entry'?D:m.loaded||m.phase==='done'?E:A}
function onRing(p,k){
 const line=ring[k];let best=Infinity,at=0,q=p;
 for(let i=1;i<line.length;i++){
  const a=line[i-1],b=line[i],dx=b.x-a.x,dz=b.z-a.z;
  const u=Math.max(0,Math.min(1,((p.x-a.x)*dx+(p.z-a.z)*dz)/(dx*dx+dz*dz||1)));
  const c={x:a.x+dx*u,z:a.z+dz*u,road:a.road||'Accès Touristenfahrten'};
  const d=dist(c,p);if(d<best){at=i;q=c;best=d}
 }
 if(best>180)q.road='Rejoins la piste • sens du tour';
 return path([p,q,...line.slice(at)])
}

function draw(force=false){
 const m=last,now=performance.now();if(!m||(!force&&now-frameAt<95))return;frameAt=now;
 const c=$('gps'),ctx=c.getContext('2d'),W=c.clientWidth,H=c.clientHeight,ratio=Math.min(2,devicePixelRatio);
 if(!W||!H)return;
 if(c.width!==Math.round(W*ratio)||c.height!==Math.round(H*ratio)){c.width=Math.round(W*ratio);c.height=Math.round(H*ratio)}
 ctx.setTransform(ratio,0,0,ratio,0,0);
 const done=m.phase==='done',preview=['home','done','stop'].includes(m.phase);
 const goal=target(m);
 if(m.f.ok)lastPose=m.f;
 const p=lastPose||D,here=dist(p,goal);
 if(preview){
  if(routeKey!==m.phase||!current||force||(!current.approach&&lastPose&&m.phase!=='done')||now-calcAt>800&&dist(p,current.from)>20){
   const approach=lastPose&&m.phase!=='done'?route(p,finale?D:A):null;
   const delivery=finale?loop:inbound;
   current={points:[...(approach?.points||[]),...delivery.points],from:p,len:(approach?.len||0)+delivery.len,approach};
   calcAt=now;
  }
 }
 else if(!current||routeKey!==m.phase||force||now-calcAt>450&&dist(p,current.from)>5){
   current=finale&&!['entry','ready'].includes(m.phase)?onRing(p,goal===A?0:1):route(p,goal);
   calcAt=now
 }
 routeKey=m.phase;
 let pts=preview?current.points.slice():[p,...current.points.slice(1)];
 const close=!preview&&here<goal.r+18;
 if(close)pts=[p,goal];
 const t=preview?A:goal;
 const xs=pts.map(n=>n.x),zs=pts.map(n=>n.z);
 let cx=(Math.min(...xs)+Math.max(...xs))/2,cz=(Math.min(...zs)+Math.max(...zs))/2;
 let k=Math.min(1.7,(W-86)/Math.max(1,Math.max(...xs)-Math.min(...xs)),(H-85)/Math.max(1,Math.max(...zs)-Math.min(...zs)));
 const mini=document.body.classList.contains('mini');
 let local=!preview&&k<(mini?.42:.55);
 if(local){cx=p.x;cz=p.z;k=mini?.45:.60}
 if(close){cx=goal.x;cz=goal.z;k=Math.min(2.4,(H-36)/(2*(goal.r+19)))}
 const xy=n=>[W/2+(n.x-cx)*k,H/2+(n.z-cz)*k];
 ctx.fillStyle='#0d1b23';ctx.fillRect(0,0,W,H);
 ctx.lineCap=ctx.lineJoin='round';
 const lines=[0,1,2,3].map(()=>new Path2D());
 if(finale)for(let arr of ring){arr.forEach((v,i)=>{const a=xy(v);i?lines[3].lineTo(...a):lines[3].moveTo(...a)})}
 for(const [rank,,,indices] of geo.roads){
  let moving=false;
  for(let i=0;i<indices.length;i++){
   const [x,y]=xy(gnodes[indices[i]]);
   if(x<-250||y<-250||x>W+250||y>H+250){moving=false;continue}
   if(!moving)lines[rank].moveTo(x,y);else lines[rank].lineTo(x,y);moving=true
  }
 }
 for(let r=0;r<4;r++){ctx.lineWidth=[1.6,2.7,4.4,6][r]*Math.min(1.65,Math.max(.7,k));ctx.strokeStyle=['#243742','#40505c','#526771','#60747e'][r];ctx.stroke(lines[r])}
 if(preview){
  ctx.beginPath();inbound.points.forEach((v,i)=>{const a=xy(v);i?ctx.lineTo(...a):ctx.moveTo(...a)});
  ctx.lineWidth=7;ctx.strokeStyle='#73e8bd';ctx.stroke();pts=[...(current.approach?.points||[]),...(finale?outbound.points:[])]
 }
 const color=t===A?'#ffbd19':'#70e1b5';
 ctx.beginPath();pts.forEach((v,i)=>{const a=xy(v);i?ctx.lineTo(...a):ctx.moveTo(...a)});
 ctx.setLineDash(current.direct||close?[5,6]:[]);ctx.lineWidth=8;ctx.strokeStyle='#0c161c';ctx.stroke();ctx.lineWidth=4;ctx.strokeStyle=color;ctx.stroke();ctx.setLineDash([]);
 function dot(x,y,r,fill,stroke){ctx.beginPath();ctx.arc(x,y,r,0,Math.PI*2);ctx.fillStyle=fill;ctx.fill();ctx.strokeStyle=stroke;ctx.lineWidth=1.8;ctx.stroke()}
 for(const pt of preview?[E,A]:[t]){
  const [x,y]=xy(pt),col=pt===A?'#ffbd19':'#73e8bd';
  dot(x,y,Math.max(5,pt.r*k),col+'22',col);
  const ax=Math.min(W-24,Math.max(22,x)),ay=Math.min(H-29,Math.max(25,y<65?y+24:y-22));
  dot(ax,ay,12,col,'#0e1e25');ctx.font='bold 14px Segoe UI';ctx.textAlign='center';ctx.textBaseline='middle';ctx.fillStyle='#111f28';ctx.fillText(pt===A?'A':pt===E?'B':'D',ax,ay)
 }
 if(lastPose&&!done){
  const [x,y]=xy(p);dot(x,y,9,'#41abff','#e1f3ff');
  if(Math.hypot(p.dx,p.dz)>.9){
   ctx.save();ctx.translate(x,y);ctx.rotate(Math.atan2(p.dz,p.dx));
   ctx.fillStyle='#eef7fe';ctx.beginPath();ctx.moveTo(20,0);ctx.lineTo(5,-6);ctx.lineTo(5,6);ctx.fill();ctx.restore()
  }
 }
 put('distance',done?'Bilan':preview?pretty(current.len):lastPose?distance(close?here:current.len):'—');
 let street=current.points.find(q=>q.road)?.road;
 put('road',preview?(current.approach&&!done?'Approche '+distance(current.approach.len)+'  ·  ':'')+(finale?'Tour ':'Livraison ')+distance(totals[idx]):!lastPose?'En attente du GPS':here<t.r?'Dans la zone • '+t.r+' m':close||current.direct?'Direction directe':street||'Vers le repère')
}
let lastPose=null;
function update(m){
 const switched=idx!==m.index||last?.serial!==m.serial;
 if(switched){silent();choose(m.index)}
 last=m;const changed=switched||mode!==m.phase;mode=m.phase;
 const home=mode==='home',done=mode==='done',stop=mode==='stop',preview=home||done||stop;
 const c=m.career,goal=target(m),key=m.letter;
 const virtual=!m.f.ok||m.f.virtualLoad,t1=m.f.ok&&!m.f.t2&&!m.f.t3&&!m.f.t4&&!virtual;
 const model=['','AX GTI','Coupé bleu','Break rouge'][m.slot];
 const pic=['','ax','coupe','break'][job.slot];
 if(pic!==imageKey){$('photo').src=pic+'.svg';imageKey=pic}
 put('model',virtual?'Plateau virtuel':model+'  ·  '+key+(t1&&job.slot!==1?'  ·  T1 de secours':''));
 const sig=JSON.stringify([idx,c,preview,m.saveError]);
 if(sig!==menuKey){
  menuKey=sig;
  put('career',c.clears.filter(Boolean).length+' / 8 livraisons   ·   '+c.clean.filter(Boolean).length+' sans choc');
  put('save',m.saveError?'Échec de sauvegarde • session locale':'Progression locale  ·  '+c.unlocked+' / 8 ouvertes');
  $('stages').replaceChildren();
  jobs.forEach((j,i)=>{
   let b=document.createElement('button');const locked=i>=c.unlocked;
   b.disabled=locked||!preview;b.className=c.clears[i]?'won':'';
   b.setAttribute('aria-current',i===idx?'true':'false');
   b.innerHTML='<b>'+(c.clears[i]?'✓':two(i+1))+'</b><span>'+j.title+'<small>'+pretty(totals[i])+'  ·  '+(locked?'Verrouillée':c.best[i]!=null?'Record '+cash(c.best[i]):cash(j.fee*100))+'</small></span>';
   b.onclick=()=>send('pick'+i);$('stages').append(b)
  })
 }
 put('number','MISSION '+two(idx+1)+'   /   08    ·    '+(done?'BILAN':cash(job.fee*100)));
 put('leg',home?'MISSION '+two(idx+1):labels[mode]);put('phase',home&&!m.f.ok?two(idx+1)+'  ·  AVANT DÉPART':two(idx+1)+'  ·  '+labels[mode]);
 put('target',home?job.car:done?job.car:stop?'Session interrompue':goal.name);
 put('title',job.title);
 put('clock',time(m.elapsed));put('impacts',m.hits+' choc'+(m.hits>1?'s':'')+(!m.ranked?' · hors classement':''));
 put('net',cash(m.net));put('key',virtual?'Virtuel':m.key);
 const rpm=m.f.ok&&(m.f.t3||m.f.t4)&&m.f.rpm>0&&m.f.rpm<7000?m.f.rpm:0;
 $('signal').dataset.band=rpm>=4150?'shift':rpm>=1800&&rpm<=2250?'kick':'';
 put('signal',m.f.ok?(virtual?'Libre':m.f.t4?'T4':m.f.t3?'T3':t1?'Transit T1':'Transit T2')+' • '+Math.round(m.f.speed)+' km/h'+(rpm?' · '+Math.round(rpm/10)*10+' tr/min':''):'EVO • en attente');
 let note=m.note;
 if(!preview&&!m.f.ok)note=m.f.reason;
 if(home)note=m.f.ok?(t1?'Transit T1 • seule l’AX sera visible.':(virtual?'Virtuel · ':'')+job.pickup.name+' → '+job.end.name):m.f.reason;
 if(done)note=idx===7?'Tour terminé • défi relevé !':'Livraison terminée • mission '+two(idx+2)+' accessible';
 if(stop)note='Session modifiée • Ctrl + Alt + H';
 if(finale&&m.front&&['pickup','return'].includes(mode)&&dist(m.f,goal)>goal.r+25){
  note=mode==='pickup'?'Sens du tour • '+(m.gate===0?'passe Hocheichen':m.gate===1?'passe Breidscheid':'arrêt à Brünnchen'):'Poursuis vers Galgenkopf et la sortie touristique'
 }
 if(m.saveError&&done)note='Bilan disponible • échec de sauvegarde locale';
 $('service').hidden=!home;

 document.body.classList.toggle('idle',preview);
 document.body.classList.toggle('waiting',home&&!m.f.ok);
 const follow=done&&idx+1<c.unlocked;
 const canStart=m.f.ok&&preview;
 $('start').disabled=$('accept').disabled=!canStart;
 put('accept',follow?'Enchaîner • '+jobs[idx+1].title:home?'Prendre l’appel  ·  '+two(idx+1):stop?'Recommencer':'Rejouer');
 $('prevCall').disabled=idx===0;$('nextCall').disabled=idx+1>=c.unlocked;
 if(home&&!m.f.ok&&m.f.reason.startsWith('En attente d’EVO'))note='Choisis le Free Roam de l’Eifel, puis prends le volant.';
 if(home&&!m.f.ok&&m.service)note=m.service;
 if(preview&&m.f.ok&&document.body.classList.contains('mini'))put('hot','Ctrl Alt Entrée');
 else put('hot','Ctrl Alt H');
 put('prompt',note);$('progress').style.width=(m.ratio*100)+'%';
 $('start').hidden=!preview;put('start',home?'Prendre l’appel  →':'Rejouer');
 $('resume').hidden=preview;$('reset').hidden=home||done;$('next').hidden=!done||idx===7;
 put('reset',stop?'Accueil':'Annuler');
 $('bill').hidden=!done;$('list').hidden=done;
 put('story',done?(m.ranked?'Meilleur temps '+time(c.seconds[idx])+'   ·   Meilleur gain '+cash(c.best[idx]):'Hors classement • '+m.issue):stop?'Vérifie ta position avant de repartir.':job.story);
 put('notice',virtual?'Plateau virtuel • arrête-toi trois secondes en A puis en B. Aucune commande ne sera envoyée au véhicule.':done?'Vérifie que le plateau est vide. En cas de raté, corrige avec '+key+' à l’arrêt.':mode==='manual'?'Appuie une fois sur '+key+' à l’arrêt dans le cercle.':home?'Accepte où tu veux, plateau vide. Le chrono démarre dès ta reprise du volant. Les distances indiquées excluent l’approche.':'Reprends le volant pour continuer. Annuler laisse le plateau dans son état actuel.');
 if(changed){
  $('list').innerHTML=[['D',finale?'Via '+D.name:'Ta position','Départ libre • plateau vide'],['A',A.name,'Chargement automatique • arrêt 3 s'],['B',E.name,'Déchargement automatique • arrêt 3 s']].map(([l,n,d])=>'<div><i>'+l+'</i><section><strong>'+n+'</strong><small>'+d+'</small></section></div>').join('');
  if(done){
   const arr=[['Prime',cash(job.fee*100)],['Temps • '+time(m.elapsed),cash(-Math.round(m.elapsed*50))],['Chocs • '+m.hits,cash(-m.hits*10000)],['Réparations',cash(-Math.round(m.repair*100))],['Bénéfice',cash(m.net)]];
   $('bill').innerHTML=arr.map(([k,v])=>'<div><span>'+k+'</span><b>'+v+'</b></div>').join('')
  }
 }
 draw(changed);radio(m,current?.len)
}

$('start').onclick=()=>send('start');$('exit').onclick=()=>send('exit');
$('resume').onclick=()=>send('drive');$('reset').onclick=()=>{silent();send('reset')};
$('voice').onclick=()=>{sound=!sound;if(!sound)silent();put('voice','Radio '+(sound?'ON':'OFF'))};
bridge?.addEventListener('message',e=>{
 const m=e.data;
 if(m.kind==='state')update(m);
 if(m.kind==='mode'){document.body.classList.toggle('mini',m.compact);requestAnimationFrame(()=>draw(true))}
});
addEventListener('resize',()=>draw(true));
$('prevCall').onclick=()=>send('pick'+(idx-1));
$('nextCall').onclick=()=>send('pick'+(idx+1));
$('accept').onclick=()=>send(mode==='done'&&idx+1<last.career.unlocked?'follow':'start');
$('next').onclick=()=>send('pick'+(idx+1));
window.ready660=legs.length===8&&legs.every(([a,b],i)=>!a.direct&&!b.direct&&(i===0||totals[i]>totals[i-1]));

$('service').onclick=()=>send('service');
