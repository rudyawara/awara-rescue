using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

sealed class Hud : Form {
 [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
 [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h,int index);
 [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h,int index,int style);
 [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr h,uint key,byte alpha,uint flags);
 [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h,int id,uint mod,Keys key);
 [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h,int id);
 const int pass=0x80000|0x20|0x08000000;
 const string url="https://awara.local/index.html";
 readonly string root=AppDomain.CurrentDomain.BaseDirectory;
 readonly WebView2 web=new WebView2();
 readonly TransitFeed feed=new TransitFeed();
 readonly System.Diagnostics.Stopwatch clock=System.Diagnostics.Stopwatch.StartNew();
 Job[] jobs;
 Mission trip;
 Career career;
 int index,serial;
 Frame live=Frame.Wait("En attente d’EVO");
 bool Idle{get{return trip.phase=="home"||trip.phase=="done"||trip.phase=="stop";}}
 string saveFile;
 bool saveError;
 void SelectJob(int i){
  serial++;index=i; trip=new Mission(jobs[i]);trip.slot=jobs[i].slot;lastKeyCheck=-5000;wasK=false;
 }
 void Complete(){
  career.Finish(index,trip);
  if(!test)try{career.Save(saveFile);saveError=false;}catch(Exception){saveError=true;}
 }
 bool wasK,readyKey;
 string keyStatus="";
 long lastKeyCheck=-5000;
 string serviceMsg="";
 bool preparing=true,working;
 SetupStatus status;
 void Report(SetupStatus info){
  if(IsDisposed)return;
  status=info;
  core.PostWebMessageAsJson(json.Serialize(info));
 }
 string update="Recherche de mises à jour…";
 bool checking;
 async void CheckUpdates(){
  if(test||checking)return;
  checking=true;
  update="Recherche de mises à jour…";
  core.PostWebMessageAsJson(json.Serialize(new {kind="update",text=update,busy=true}));
  update=await Task.Run(()=>Support.CheckVersion());
  checking=false;
  if(!IsDisposed&&preparing)core.PostWebMessageAsJson(json.Serialize(new {kind="update",text=update,busy=false}));
 }
 void Export(){
  if(test||working||status==null)return;
  try{
   using(var save=new SaveFileDialog{Title="Enregistrer le diagnostic local",Filter="Rapport texte (*.txt)|*.txt",
    FileName="Nurbur-Rescue-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".txt",DefaultExt="txt",RestoreDirectory=true}){
    if(save.ShowDialog(this)!=DialogResult.OK)return;
    string data=Support.Report(status,core.Environment.BrowserVersionString,update);
    File.WriteAllText(save.FileName,data,System.Text.Encoding.UTF8);
    MessageBox.Show(this,"Rapport enregistré. Tu peux le relire et le partager avec la personne de ton choix.","Nürbur Rescue");
   }
  }catch(Exception e){MessageBox.Show(this,e.Message,"Diagnostic");}
 }
 async void Manage(string action){
  if(test||working||!preparing||status==null||status.running||status.editor)return;
  if(action=="bind"&&(!status.canBind||!status.installed)||action=="restore"&&!status.restore)return;
  if(action=="restore"&&MessageBox.Show(this,"Remettre le clavier dans son état d’avant l’ajout des touches ? Si les réglages ont changé entre-temps, la restauration sera refusée.","Restaurer le clavier",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
  working=true;
  status.busy=true;status.step="maintain";status.message="Opération en cours. Laisse ACE fermé.";Report(status);
  string message="";
  try{
   await Task.Run(()=>{
    var keys=new KeyboardSetup(Machine.Ace,Machine.InUse);
    if(action=="bind")keys.Apply();
    else if(action=="restore")keys.Restore();
   });
   message=action=="bind"?"Touches libres ajoutées. Sauvegarde disponible dans Outils.":"Clavier restauré.";
  }catch(Exception e){message=e.Message;}
  finally{working=false;}
  await Prepare(message);
 }
 async Task Prepare(string message=""){
  if(working||!preparing||test)return;
  working=true;
  var info=new SetupStatus{busy=true};
  Report(info);
  try{
   var vehicle=new LocalVehicle(Machine.Ace);
   info=await Task.Run(()=>Machine.Scan());
   await Task.Run(()=>vehicle.Inspect(info));
   if(message!="" )info.message=message;
  }catch(Exception ex){
   info.blocked=true;
   info.message="Vérification interrompue. "+ex.Message;
  }finally{
   working=false;info.busy=false;info.step="ready";Report(info);
  }
 }
 void Launch(){
  if(working||!preparing||status==null||!status.CanPlay||status.blocked)return;
  try{
   if(!test){
    if(status.running&&!Machine.Running("AssettoCorsaEVO")){RefreshSetup();return;}
    if(Machine.Running("AssettoCorsaEVOEditor")&&!Machine.Running("AssettoCorsaEVO")){RefreshSetup();return;}
    ServiceLauncher.Open();
   }
  }catch(Exception ex){
   status.message="Ouvre ACE dans Steam, puis clique sur Revérifier. "+ex.Message;Report(status);return;
  }
  preparing=false;
  core.PostWebMessageAsJson(json.Serialize(new {kind="dismissSetup"}));
  Mode(true);
  if(!test){SetupMenu();Tick();poll.Start();}
 }
 async void RefreshSetup(){await Prepare();}
 void Service(){
  if(!compact&&trip.phase=="home")Mode(true);
 }
 void Accept(bool follow){
  if(!Idle||!live.ok||!Visible)return;
  if(follow&&(trip.phase!="done"||index+1>=career.unlocked))return;
  serviceMsg="";
  SelectJob(follow?index+1:index);
  trip.SetTruck(live);CheckKey();
  trip.Begin();Mode(true);
 }
 void CheckKey(){
  bool ok=KeyboardPlan.Read(Machine.Ace).Bound(trip.slot-1);
  readyKey=ok;keyStatus=trip.Letter+(ok?" • Auto":" • Manuel");
 }
 bool SendK(){
  if(test||!live.ok||live.virtualLoad||!compact||!Visible||WindowState==FormWindowState.Minimized)return false;
  CheckKey();
  return readyKey&&EvoKey.Tap(trip.slot);
 }
 void Publish(Frame frame,bool drive){
  live=frame;var m=trip;
  core.PostWebMessageAsJson(json.Serialize(new {kind="state",serial=serial,service=serviceMsg,index=index,career=career,saveError=saveError,letter=m.Letter,slot=m.slot,gate=m.gate,f=frame,front=drive,key=keyStatus,
   phase=m.phase,note=m.note,tx=m.TargetX,tz=m.TargetZ,radius=m.Radius,ratio=m.progress,net=m.Net,
   elapsed=m.elapsed,hits=m.hits,repair=m.repair,ranked=m.ranked,issue=m.issue,loaded=m.loaded,
   events=m.events,cue=m.cue,tries=m.attempts}));
 }
 void Tick(){
  if(IsDisposed||core==null||test)return;
  long now=clock.ElapsedMilliseconds;

  Frame f=live=feed.Poll(now);
  if(f.ok)serviceMsg="";
  int old=trip.slot;trip.SetTruck(f);
  if(now-lastKeyCheck>=5000||old!=trip.slot){CheckKey();lastKeyCheck=now;}
  bool drive=compact&&Visible&&WindowState==FormWindowState.Normal&&f.ok&&EvoKey.Focus();
  bool down=drive&&EvoKey.Pressed(trip.KeyCode);
  string prev=trip.phase;
  trip.Step(f,now,drive,SendK,down&&!wasK);
  if(prev!=trip.phase&&Idle){
   if(trip.phase=="done")Complete();
   if(compact&&Visible)Mode(true);
  }
  wasK=down;
  Publish(f,drive);
 }
 readonly JavaScriptSerializer json=new JavaScriptSerializer();
 readonly Timer poll=new Timer{Interval=45};
 readonly NotifyIcon tray=new NotifyIcon();
 readonly bool test;
 bool compact,loaded;
 int corner;
 Screen screen;
 CoreWebView2 core;
 string report;
 double scale;
 [STAThread] static int Main(string[] args){
  SetProcessDPIAware();
  Application.EnableVisualStyles();
  Application.SetCompatibleTextRenderingDefault(false);
  bool testing=Array.IndexOf(args,"--selftest")>=0;
  using(var inst=new System.Threading.Mutex(false,@"Local\AwaraRecoveryHud06"+(testing?"test":""))){
   bool active=false;try{active=inst.WaitOne(0);}catch(System.Threading.AbandonedMutexException){active=true;}if(!active){MessageBox.Show("Un HUD de dépannage est déjà ouvert. Ferme-le depuis son icône près de l’horloge avant de lancer Nürbur Rescue.");return 0;}
   try{
    if(!Environment.Is64BitOperatingSystem||!Environment.Is64BitProcess)throw new PlatformNotSupportedException("Windows 64 bits est nécessaire.");
    foreach(string file in new[]{"Microsoft.Web.WebView2.Core.dll","Microsoft.Web.WebView2.WinForms.dll","WebView2Loader.dll","jobs.json","ui/setup.js","ui/setup.css","ui/index.html","ui/eifel.jpg","ui/ax.svg","ui/coupe.svg","ui/break.svg","ui/bank.js","ui/radio.js","ui/trip.js","ui/jobs.js","ui/style.css","ui/ring.js","ui/eifel.js","ui/logo.svg"})
     if(!File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,file)))throw new FileNotFoundException("Fichier absent • "+file+". Extrais le ZIP complet avant de lancer Nürbur Rescue.");
    EnsureRuntime();
    using(var app=new Hud(testing))Application.Run(app);
   }catch(Exception err){
    if(testing){File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"test-result.txt"),err.ToString());return 1;}
    MessageBox.Show(err.Message,"Nürbur Rescue • Prérequis",MessageBoxButtons.OK,MessageBoxIcon.Warning);
    return 1;
   }
  }
  return Environment.ExitCode;
 }
 [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
 static void EnsureRuntime(){
  try{if(String.IsNullOrEmpty(CoreWebView2Environment.GetAvailableBrowserVersionString(null)))throw new Exception();}
  catch(Exception){throw new InvalidOperationException("Installe ou répare Microsoft Edge WebView2 Runtime (x64) depuis le site Microsoft, puis relance Nürbur Rescue.");}
 }
 protected override bool ShowWithoutActivation {get{return compact||test;}}
 Hud(bool testing){
  test=testing;
  report=Path.Combine(root,"test-result.txt");
  Text="Nürbur Rescue";
  Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
  FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;
  BackColor=Color.FromArgb(17,24,30);
  ShowInTaskbar=!test;TopMost=!test;
  screen=Screen.FromPoint(Cursor.Position);
  using(var g=Graphics.FromHwnd(IntPtr.Zero))scale=g.DpiX/96.0;
  Place();
  web.Dock=DockStyle.Fill;
  web.DefaultBackgroundColor=BackColor;
  Controls.Add(web);
  Shown+=Boot;
  FormClosing+=(sender,e)=>{if(working&&e.CloseReason==CloseReason.UserClosing)e.Cancel=true;};
  FormClosed+=delegate{
   poll.Stop();poll.Dispose();
   tray.Visible=false;tray.Dispose();
   for(int i=1;i<=4;i++)UnregisterHotKey(Handle,i);
  };
 }
 void Place(){
  Rectangle r=screen.WorkingArea;
  double ratio=compact?Math.Min(scale,(r.Height-40)/430.0):Math.Min(scale,Math.Min((r.Width-12)/1160.0,(r.Height-12)/715.0));
  int w=Math.Min(r.Width-12,(int)((compact?386:1150)*ratio));
  int h=Math.Min(r.Height-12,(int)((compact?410:700)*ratio));
  int x=compact?(corner%2==0?r.Right-w-16:r.Left+16):r.Left+(r.Width-w)/2;
  int y=compact?(corner<2?r.Top+16:r.Bottom-h-16):r.Top+(r.Height-h)/2;
  Bounds=new Rectangle(test?-10000:x,test?-10000:y,w,h);
  if(core!=null)web.ZoomFactor=ratio/scale;
 }
 void Mode(bool toHud){
  if(!loaded||preparing)return;
  compact=toHud;
  int style=GetWindowLong(Handle,-20);
  SetWindowLong(Handle,-20,(style&~pass)|(compact?(Idle?pass&~0x20:pass):0));
  if(compact)SetLayeredWindowAttributes(Handle,0,248,2);
  if(WindowState!=FormWindowState.Normal)WindowState=FormWindowState.Normal;
  Place();
  core.PostWebMessageAsJson(json.Serialize(new {kind="mode",compact=compact}));
  if(!Visible)Show();
  if(!compact&&!test){Activate();web.Focus();}
 }
 void MoveCorner(){
  corner=(corner+1)%4;
  if(corner==0&&Screen.AllScreens.Length>1){
   var all=Screen.AllScreens;screen=all[(Array.IndexOf(all,screen)+1)%all.Length];
  }
  Mode(true);
 }
 protected override void WndProc(ref Message m){
  if(m.Msg==0x312&&loaded){
   int id=m.WParam.ToInt32();
   if(id==4&&compact&&Visible&&EvoKey.Focus())Accept(trip.phase=="done"&&index<7);
   if(id==1)Mode(Visible?!compact:false);
   if(id==2)MoveCorner();
   if(id==3){if(Visible){Hide();}else Mode(compact);}
   return;
  }
  base.WndProc(ref m);
 }
 void SetupMenu(){
  var menu=new ContextMenuStrip();
  menu.Items.Add("Nürbur Rescue   Ctrl + Alt + H",null,delegate{Mode(false);});
  menu.Items.Add("HUD de conduite",null,delegate{Mode(true);});
  menu.Items.Add("Changer de coin   Ctrl + Alt + P",null,delegate{MoveCorner();});
  menu.Items.Add("Afficher / masquer   Ctrl + Alt + J",null,delegate{if(Visible){Hide();}else Mode(compact);});
  menu.Items.Add("Quitter",null,delegate{Close();});
  tray.Text=Text;tray.Icon=Icon;tray.ContextMenuStrip=menu;
  tray.DoubleClick+=delegate{Mode(false);};tray.Visible=true;
  if(!(RegisterHotKey(Handle,1,0x4003,Keys.H)&RegisterHotKey(Handle,2,0x4003,Keys.P)&RegisterHotKey(Handle,3,0x4003,Keys.J)&RegisterHotKey(Handle,4,0x4003,Keys.Enter)))
   tray.ShowBalloonTip(4500,"Nürbur Rescue","Raccourci déjà utilisé. Les commandes restent accessibles ici.",ToolTipIcon.Info);
 }
 void Fail(Exception ex){
  if(IsDisposed)return;
  if(test){File.WriteAllText(report,ex.ToString());Environment.ExitCode=1;}
  else MessageBox.Show(this,ex.Message+"\nVérifie le dossier ui, les DLL et Microsoft Edge WebView2 Runtime.","Nürbur Rescue");
  Close();
 }
 async void Boot(object sender,EventArgs args){
  try{
   jobs=json.Deserialize<Job[]>(File.ReadAllText(Path.Combine(root,"jobs.json")));
   saveFile=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AWARA","RescueCareer","progress-v2.json");
   career=test?new Career():Career.LoadVersioned(saveFile);
   SelectJob(career.selected);
   if(!File.Exists(Path.Combine(root,"ui","index.html")))throw new FileNotFoundException("Page Nürbur Rescue introuvable. Extrais le dossier complet.");
   string profile=test?Path.Combine(root,"testProfile"):Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AwaraRecovery","RescueWeb");
   var env=await CoreWebView2Environment.CreateAsync(null,profile);
   await web.EnsureCoreWebView2Async(env);
   if(IsDisposed)return;
   core=web.CoreWebView2;
   core.Settings.AreDefaultContextMenusEnabled=false;
   core.Settings.AreDevToolsEnabled=false;
   core.Settings.AreBrowserAcceleratorKeysEnabled=false;
   core.Settings.IsZoomControlEnabled=false;
   core.Settings.AreHostObjectsAllowed=false;
   core.SetVirtualHostNameToFolderMapping("awara.local",Path.Combine(root,"ui"),CoreWebView2HostResourceAccessKind.Deny);
   core.NavigationStarting+=(s,e)=>{if(e.Uri!=url||loaded)e.Cancel=true;};
   core.NewWindowRequested+=(s,e)=>e.Handled=true;
   core.PermissionRequested+=(s,e)=>e.State=CoreWebView2PermissionState.Deny;
   core.WebMessageReceived+=(s,e)=>{
    if(e.Source!=url||!loaded)return;
    string cmd=e.WebMessageAsJson;
    if(preparing){
     if(working)return;
     if(!test){
      if(cmd=="\"bind\"")Manage("bind");
      if(cmd=="\"restore\"")Manage("restore");
      if(cmd=="\"diagnose\"")Export();
      if(cmd=="\"update\"")CheckUpdates();
      if(cmd=="\"releases\""){
       try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Support.Releases){UseShellExecute=true});}
       catch(Exception){MessageBox.Show(this,Support.Releases,"Versions GitHub");}
      }
     }
     if(cmd=="\"scan\"")RefreshSetup();
     if(cmd=="\"launch\"")Launch();
     if(cmd=="\"exit\"")BeginInvoke(new Action(Close));
     return;
    }
    if(cmd=="\"service\""){Service();return;}
    if(Idle){
     for(int i=0;i<career.unlocked;i++)if(cmd=="\"pick"+i+"\""){SelectJob(i);return;}
    }
    if(cmd=="\"start\""){Accept(false);return;}
    if(cmd=="\"follow\""){Accept(true);return;}
    if(cmd=="\"reset\""&&!compact){SelectJob(index);return;}
    if(cmd=="\"drive\"")Mode(true);
    if(cmd=="\"panel\"")Mode(false);
    if(cmd=="\"exit\"")BeginInvoke(new Action(Close));
   };
   if(test)await core.AddScriptToExecuteOnDocumentCreatedAsync("window.testErrors=[];addEventListener('error',e=>testErrors.push(e.message||'error'));addEventListener('unhandledrejection',e=>testErrors.push(String(e.reason)))");
   core.NavigationCompleted+=Loaded;
   core.Navigate(url);
  }catch(Exception ex){Fail(ex);}
 }
 async void Loaded(object sender,CoreWebView2NavigationCompletedEventArgs args){
  try{
   if(loaded)return;
   if(!args.IsSuccess||await core.ExecuteScriptAsync("window.ready660===true")!="true")
    throw new Exception("Le HUD n’a pas pu démarrer. Vérifie que WebView2 est disponible.");
   loaded=true;Place();
   if(test){await SelfTest();return;}
   poll.Tick+=delegate{Tick();};
   CheckUpdates();
   await Prepare();
  }catch(Exception ex){Fail(ex);}
 }
async Task Shot(string name){
  await Task.Delay(180);
  using(var png=File.Create(Path.Combine(root,"test-"+name+".png")))await core.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,png);
 }
 async Task SelfTest(){
  string boot=await core.ExecuteScriptAsync("window.test660=true; JSON.stringify(totals.map(Math.round))");
  // Check each actual compressed clip in the embedded browser, in silence.
  await core.ExecuteScriptAsync(@"window.decoded=0;
   (async()=>{
    const ctx=new OfflineAudioContext(1,24000,24000);
    for(const [id,b64] of Object.entries(bank)){
     const clip=await ctx.decodeAudioData(Uint8Array.from(atob(b64),c=>c.charCodeAt(0)).buffer);
     if(clip.duration<1||clip.duration>15||!clip.getChannelData(0).some(x=>Math.abs(x)>.02))throw Error(id);
     decoded++;
    }
   })().catch(e=>{testErrors.push(String(e));decoded=-1})");
  for(int n=0;n<150;n++){
   if(await core.ExecuteScriptAsync("decoded===94 || decoded<0")=="true")break;
   await Task.Delay(100);
  }
  if(await core.ExecuteScriptAsync("decoded===94")!="true")throw new Exception("Radio "+await core.ExecuteScriptAsync("JSON.stringify([decoded,testErrors])"));
  var sample=new SetupStatus{steam=true,game=true,autoKeys=true,installed=true,step="ready"};
  sample.busy=true;Report(sample);Launch();
  if(!preparing||compact)throw new Exception("Premature launch");
  sample.busy=false;sample.game=false;Report(sample);Launch();
  if(!preparing)throw new Exception("Missing game");
  sample.game=true;sample.installed=false;sample.existing=false;sample.autoKeys=false;
  Report(sample);await Shot("launcher");
  if(await core.ExecuteScriptAsync("$('go').disabled||!$('truckRow').textContent.includes('virtuel')")!="false")throw new Exception("HUD sans véhicule");
  await core.ExecuteScriptAsync("$('utilities').click()");await Shot("tools");
  if(await core.ExecuteScriptAsync("$('toolsBox').open && !$('diagnose').disabled && $('bind').hidden && $('restore').hidden")!="true")throw new Exception("Outils");
  await core.ExecuteScriptAsync("$('radioLevel').value=54;$('radioLevel').dispatchEvent(new Event('input'));$('listen').click()");
  await Task.Delay(400);
  if(await core.ExecuteScriptAsync("volume===.54&&$('radioValue').textContent==='54 %'&&$('listen').textContent==='Arrêter'")!="true")throw new Exception("Aperçu de la radio");
  await core.ExecuteScriptAsync("$('closeTools').click()");
  await Task.Delay(100);
  if(await core.ExecuteScriptAsync("$('listen').textContent==='Écouter'")!="true")throw new Exception("Arrêt radio");
  if(await core.ExecuteScriptAsync("!$('go').disabled && $('go').textContent.includes('Lancer ACE') && document.querySelector('.inspect').scrollHeight<=document.querySelector('.inspect').clientHeight+1 && document.querySelector('.playbook').scrollHeight<=document.querySelector('.playbook').clientHeight+1")!="true")throw new Exception("Launcher layout");
  await core.ExecuteScriptAsync("$('go').click()");await Task.Delay(150);
  if(preparing||!compact||trip.phase!="home"||trip.events!=0)throw new Exception("Launcher transition");
  Mode(false);
  CheckKey();
  Frame wait=Frame.Wait("En attente d’EVO • Free Roam de l’Eifel");
  Publish(wait,false);await Shot("home");
  await core.ExecuteScriptAsync("$('guideBtn').click()");
  await Shot("guide");
  if(await core.ExecuteScriptAsync("document.body.classList.contains('guide')&&$('guideBack').getBoundingClientRect().bottom<=document.querySelector('.launchFoot').getBoundingClientRect().top")!="true")throw new Exception("Guide");
  await core.ExecuteScriptAsync("$('guideBack').click()");
  if(await core.ExecuteScriptAsync("idx===0 && document.querySelectorAll('#stages button:disabled').length===6")!="true")throw new Exception("Verrouillage");
  int sends=0;string history="";
  for(int i=0;i<8;i++){
   await core.ExecuteScriptAsync("document.querySelectorAll('#stages button')["+i+"].click()");
   await Task.Delay(120);
   if(index!=i||trip.phase!="home")throw new Exception("Sélection "+i);
   CheckKey();Publish(wait,false);await Task.Delay(150);
   if(i==7)await Shot("finale");
   await core.ExecuteScriptAsync("document.querySelector('#service').click()");
   await Task.Delay(150);
   if(i==0){Publish(wait,false);await Shot("waiting");}
   Accept(false);
   if(!compact||trip.phase!="home"||trip.events!=0)throw new Exception("Premature dispatch");
   Frame f=new Frame{ok=true,virtualLoad=true,rpm=2025,x=jobs[i].start.x,z=jobs[i].start.z,session="sim",dmg=new double[5]};
   trip.SetTruck(f);Publish(f,true);await Task.Delay(110);
   if(i==0){
    await Shot("idle");
    if(await core.ExecuteScriptAsync("document.querySelector('#distance').textContent.includes('m') && document.querySelector('#road').textContent.includes('Approche')")!="true")throw new Exception("Distance "+await core.ExecuteScriptAsync("testErrors"));
    if((GetWindowLong(Handle,-20)&0x20)!=0)throw new Exception("Mouse disabled");
    await core.ExecuteScriptAsync("document.querySelector('#nextCall').click()");
    await Task.Delay(130);Publish(f,true);await Task.Delay(90);
    if(index!=1)throw new Exception("Next call");
    await core.ExecuteScriptAsync("document.querySelector('#prevCall').click()");
    await Task.Delay(130);Publish(f,true);await Task.Delay(90);
    if(index!=0)throw new Exception("Previous call");
   }
   await core.ExecuteScriptAsync("document.querySelector('#accept').click()");
   await Task.Delay(170);
   if(!compact||trip.phase!="ready"||index!=i||(GetWindowLong(Handle,-20)&0x20)==0)throw new Exception("Ouverture du HUD impossible");
   long ms=0;
   Func<bool> press=delegate{sends++;return true;};
   if(i==1){
    f.x=3965;f.z=4851;
    for(int k=0;k<40;k++)trip.Step(f,ms+=100,true,press,false);
    Publish(f,true);await Shot("depart");
    if(trip.phase!="pickup"||trip.elapsed<=0||trip.attempts!=0)throw new Exception("Approche");
   }
   for(int k=0;k<19;k++)trip.Step(f,ms+=100,true,press,false);
   for(int leg=0;leg<2;leg++){
    string coords=await core.ExecuteScriptAsync("legs["+i+"]["+leg+"].points.map(q=>[q.x,q.z])");
    double[][] pts=json.Deserialize<double[][]>(coords);
    f.speed=72;
    foreach(var pt in pts){
     double dx=pt[0]-f.x,dz=pt[1]-f.z;
     int count=Math.Max(1,(int)Math.Ceiling(Math.Sqrt(dx*dx+dz*dz)/2));
     for(int k=0;k<count;k++){f.x+=dx/count;f.z+=dz/count;trip.Step(f,ms+=100,true,press,false);}
     if(i==7&&leg==0&&pt==pts[pts.Length/2]){Publish(f,true);await Shot("lap");}
    }
    f.speed=0;
    for(int k=0;k<60;k++){
     trip.Step(f,ms+=100,true,press,false);
     if(k==21&&i==1&&leg==0){Publish(f,true);await Shot("hold");}
    }
    if(trip.phase!=(leg==0?"return":"done"))throw new Exception("Étape "+i+" "+trip.phase);
   }
   if(!trip.ranked||trip.slot!=jobs[i].slot||sends!=0)throw new Exception("Échec "+i+" "+trip.issue);
   Complete();Mode(true);Publish(f,true);
   if(i==0){
    await Shot("chain");
    if((GetWindowLong(Handle,-20)&0x20)!=0)throw new Exception("Chain disabled");
    await core.ExecuteScriptAsync("document.querySelector('#accept').click()");
    await Task.Delay(120);
    if(index!=1||trip.phase!="ready")throw new Exception("Chain");
    SelectJob(0);trip.phase="done";Publish(f,true);
   }
   Mode(false);await Task.Delay(150);
   if(i==0||i==2||i==7)await Shot("bill"+i);
   if(await core.ExecuteScriptAsync("last.phase==='done' && !document.body.classList.contains('mini') && !document.querySelector('#start').hidden && document.querySelector('#actions').getBoundingClientRect().bottom<=document.querySelector('footer').getBoundingClientRect().top")!="true")throw new Exception("Bilan "+i);
   history+="virtual:"+trip.gate+" ";
  }
  if(await core.ExecuteScriptAsync("Array.from(document.querySelectorAll('img')).every(im=>im.complete&&im.naturalWidth>0)")!="true")throw new Exception("Images manquantes");
  string errors=await core.ExecuteScriptAsync("testErrors");
  if(errors!="[]")throw new Exception(errors);
  File.WriteAllText(report,"OK "+boot+" "+history+" WebView2 decoded=94 simulated taps="+sends+" unlocked="+career.unlocked);
  Close();
 }
}
