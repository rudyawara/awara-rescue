'use strict';
(function(){
 function row(id,state,text){
  const r=$(id);
  r.dataset.state=state;
  r.querySelector('b').textContent=({ok:'✓',warning:'!',bad:'×',wait:'…'})[state];
  r.querySelector('small').textContent=text;
 }
 let action='';
 function render(s){
  const locked=s.busy||s.running||s.editor;
  $('utilities').disabled=$('updateBadge').disabled=s.busy;
  $('bind').disabled=locked||!s.canBind||!s.installed;
  $('bind').hidden=s.restore||!s.installed;
  $('restore').hidden=!s.restore;
  $('restore').disabled=locked;
  $('diagnose').disabled=s.busy;
  put('keyHelp',!s.installed&&!s.restore?'Avec une voiture standard, le chargement est simulé. Aucune touche à régler.':s.running||s.editor?'Ferme le jeu et son éditeur pour modifier les commandes.':s.restore?'Clavier sauvegardé. Si tu as modifié tes touches depuis, la restauration sera bloquée.':s.autoKeys?'K, U et I sont déjà assignées.':s.canBind?'Ajoute les touches libres et sauvegarde ton clavier. '+s.keyboardNote:s.keyboardNote||'Lance le jeu et enregistre ton clavier.');
  put('result',s.message||'');
  const checking=s.step==='check'&&s.busy;
  const game=s.running?'ACE est déjà ouvert. Tu peux reprendre le jeu.':!s.steam?'Installe ou ouvre Steam, puis clique sur Revérifier.':!s.game?'Installe ACE dans Steam ou ouvre le jeu, puis revérifie.':s.editor?'Ferme l’éditeur EVO, puis clique sur Revérifier.':'Jeu installé dans ta bibliothèque Steam.';
  row('gameRow',checking?'wait':s.editor?'warning':s.CanPlay?'ok':'bad',checking?'Recherche du jeu…':game);
  row('truckRow','ok','Toutes les voitures standard sont compatibles. Aucun véhicule fourni.');
  row('keysRow',checking?'wait':s.installed&&!s.autoKeys?'warning':'ok',
    checking?'Vérification…':!s.installed?'Arrêt de 3 secondes dans la zone, sans touche à régler.':
    s.autoKeys?'Plateau local compatible détecté • commandes K, U et I.':'Plateau local détecté • vérifie les touches dans Outils.');
  put('setupInfo',s.message||(checking?'Contrôle en cours…':!s.CanPlay?game:
    'Le chrono attend que tu acceptes un appel. Les huit missions se jouent avec le plateau virtuel, sans ajouter de mod à EVO.'));
  $('setupInfo').dataset.warn=String(!s.busy&&(!s.CanPlay||!!s.message));
  action=s.CanPlay&&!s.blocked?'launch':'';
  $('go').disabled=!action;
  put('go',s.blocked?'Revérifie les prérequis':s.busy?'Vérification…':s.running?'Ouvrir le HUD  →':'Lancer ACE  →');
  $('again').disabled=s.busy;
  $('leave').disabled=s.busy;
 }
 const tools=$('toolsBox');
 // Preview never consumes a mission draw or changes the in-game mute switch.
 let demo=null,example=0;
 const samples=['speed1','brief1','brake1','late2','r075','r061','r073','brief8'];
 const slider=$('radioLevel');
 slider.value=Math.round(volume*100);
 put('radioValue',slider.value+' %');
 slider.oninput=()=>{
  volume=slider.value/100;put('radioValue',slider.value+' %');
  if(demo)demo.volume=volume;
  try{localStorage.setItem('awara.radio.volume',String(volume))}catch{}
 };
 function stopDemo(msg){
  const old=demo;demo=null;
  if(old)old.pause();
  put('listen','Écouter');put('radioNotice',msg||'94 pistes · 8 briefings inclus');
 }
 tools.addEventListener('close',()=>stopDemo());
 $('listen').onclick=()=>{
  if(demo){stopDemo();return}
  const id=samples[example++%samples.length];
  const player=demo=new Audio('data:audio/mpeg;base64,'+bank[id]);
  player.muted=!!window.test660;player.volume=volume;
  put('listen','Arrêter');put('radioNotice','Extrait '+((example-1)%samples.length+1)+' sur '+samples.length);
  player.onended=()=>{if(demo===player)stopDemo()};
  player.onerror=()=>{if(demo===player)stopDemo('Lecture impossible. Vérifie le ZIP.')};
  player.play().catch(player.onerror);
 };
 $('utilities').onclick=$('updateBadge').onclick=()=>{if(!$('utilities').disabled)tools.showModal()};
 $('closeTools').onclick=()=>tools.close();
 for(const id of ['bind','restore','diagnose','update','releases']){
  $(id).onclick=()=>send(id);
 }
 $('go').onclick=()=>{if(action){$('go').disabled=true;send(action)}};
 $('again').onclick=()=>send('scan');
 function closeGuide(){
  document.body.classList.remove('preflight','guide');
  $('leave').setAttribute('aria-label','Quitter');
  requestAnimationFrame(()=>draw(true));
 }
 $('guideBtn').onclick=()=>{
  document.body.classList.add('preflight','guide');
  $('leave').setAttribute('aria-label','Fermer le guide');
 };
 $('guideBack').onclick=closeGuide;
 $('leave').onclick=()=>document.body.classList.contains('guide')?closeGuide():send('exit');
 bridge?.addEventListener('message',e=>{
  if(e.data.kind==='mode'&&document.body.classList.contains('guide'))closeGuide();
  if(e.data.kind==='update'){
   put('updateBadge',e.data.text);put('remoteStatus',e.data.text);
   $('updateBadge').classList.toggle('new',e.data.text.startsWith('Mise à jour disponible'));
   $('update').disabled=e.data.busy;
  }
  if(e.data.kind==='setup')render(e.data);
  if(e.data.kind==='dismissSetup')document.body.classList.remove('preflight');
 });
})();
