param([switch]$Test)
$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
$compiler="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
function Invoke-CheckedProgram($file, [string[]]$parameters){
    & $file @parameters
    if($LASTEXITCODE -ne 0){throw "$file exited with $LASTEXITCODE"}
}
$name='Nurbur-Rescue-1.5.1-HUD'
$out="out\$name"
New-Item -Path "$out\ui" -ItemType Directory -Force | Out-Null
$flags=@('/nologo','/platform:x64','/optimize+','/codepage:65001','/reference:System.Web.Extensions.dll')
Invoke-CheckedProgram $compiler ($flags+@('/target:winexe','/win32icon:brand\Nurbur-Rescue.ico',"/out:$out\Nurbur-Rescue.exe",'/reference:System.Drawing.dll','/reference:System.Windows.Forms.dll','/reference:lib\Microsoft.Web.WebView2.Core.dll','/reference:lib\Microsoft.Web.WebView2.WinForms.dll','Keyboard.cs','Support.cs','Setup.cs','Product.cs','Hud.cs','Transit.cs','Campaign.cs','Service.cs'))
$ui='setup.js','setup.css','logo.svg','eifel.jpg','cover.jpg','ax.svg','coupe.svg','break.svg','index.html','trip.js','style.css','bank.js','radio.js','ring.js','eifel.js'
$files='jobs.json','WebView2-LICENSE.txt','WebView2-NOTICE.txt','EifelRP-LICENSE.txt','README.md','lib\WebView2Loader.dll','lib\Microsoft.Web.WebView2.Core.dll','lib\Microsoft.Web.WebView2.WinForms.dll'
foreach($f in $files){Copy-Item -LiteralPath $f -Destination $out}
foreach($f in $ui){Copy-Item -LiteralPath "ui\$f" -Destination "$out\ui"}
$jobs=Get-Content -LiteralPath jobs.json -Raw -Encoding UTF8
[IO.File]::WriteAllText("$PSScriptRoot\$out\ui\jobs.js","const jobs=$jobs;")
if($Test){
    Invoke-CheckedProgram $compiler ($flags+@('/out:out\Checks.exe','Transit.cs','Campaign.cs','tests\Checks.cs'))
    Invoke-CheckedProgram .\out\Checks.exe @()
    Invoke-CheckedProgram $compiler ($flags+@('/out:out\ServiceChecks.exe','Service.cs','tests\serviceChecks.cs'))
    Invoke-CheckedProgram .\out\ServiceChecks.exe @()
    Invoke-CheckedProgram $compiler ($flags+@('/out:out\SetupChecks.exe','Keyboard.cs','Support.cs','Setup.cs','tests\SetupChecks.cs'))
    Invoke-CheckedProgram .\out\SetupChecks.exe @()
    Invoke-CheckedProgram node @('tests/radio.cjs')
}
Add-Type -AssemblyName System.IO.Compression.FileSystem
Add-Type -AssemblyName System.IO.Compression
$path="$PSScriptRoot\out\$name.zip"
$stream=[IO.File]::Open($path,[IO.FileMode]::Create)
try{
 $zip=New-Object IO.Compression.ZipArchive($stream,[IO.Compression.ZipArchiveMode]::Create)
 try{
  $entries=@('Nurbur-Rescue.exe','ui/jobs.js')+@($files | ForEach-Object {Split-Path $_ -Leaf})+@($ui | ForEach-Object {"ui/$_"})
  foreach($entry in $entries){
    [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,"$PSScriptRoot\$out\$entry","$name/$entry") | Out-Null
  }
 }finally{$zip.Dispose()}
}finally{$stream.Dispose()}
Get-FileHash -LiteralPath $path | Format-List
