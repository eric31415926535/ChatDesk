param([string]$Package,[switch]$Test)
$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
 $version='1.0.4402.50'
 $hash='CE932A5FC2E49A050839434EEC3D31F8FF0B7CB8E2FFCC79CB541B256F4B1F2B'
 if(!$Package){
  New-Item -ItemType Directory -Force .cache | Out-Null
  $Package=".cache/webview-$version.nupkg"
  if(!(Test-Path $Package)){
   Invoke-WebRequest -UseBasicParsing "https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/$version/microsoft.web.webview2.$version.nupkg" -OutFile $Package
  }
 }
 if((Get-FileHash -LiteralPath $Package -Algorithm SHA256).Hash -ne $hash){throw 'WebView2 package digest mismatch'}
 Add-Type -AssemblyName System.IO.Compression.FileSystem
 $out=Join-Path $PSScriptRoot 'bin'
 New-Item -ItemType Directory -Force $out | Out-Null
 $zip=[IO.Compression.ZipFile]::OpenRead((Resolve-Path -LiteralPath $Package).Path)
 try{
  foreach($entry in 'lib/net462/Microsoft.Web.WebView2.Core.dll','lib/net462/Microsoft.Web.WebView2.WinForms.dll','runtimes/win-x64/native/WebView2Loader.dll','LICENSE.txt','NOTICE.txt'){
   $name=[IO.Path]::GetFileName($entry)
   if($name.EndsWith('.txt')){$name="WebView2-$name"}
   [IO.Compression.ZipFileExtensions]::ExtractToFile($zip.GetEntry($entry),(Join-Path $out $name),$true)
  }
 }finally{$zip.Dispose()}
 $cc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
 $opts=@('/nologo','/platform:x64','/win32icon:assets\ChatDesk.ico','/resource:assets\logo.svg,logo.svg','/codepage:65001','/win32manifest:src\dpi.manifest','/r:System.Web.Extensions.dll','/r:bin\Microsoft.Web.WebView2.Core.dll','/r:bin\Microsoft.Web.WebView2.WinForms.dll','/resource:src\ui.html,ui.html','/resource:src\actions.js,actions.js','/resource:src\inject.js,inject.js')
 & $cc @opts /target:winexe /out:bin\ChatDesk.exe src\ChatDesk.cs
 if($LASTEXITCODE){throw 'Build failed'}
 if($Test){
  & $cc @opts /target:exe /main:BatchTest /out:bin\Tests.exe src\ChatDesk.cs tests\BatchTest.cs tests\Safety.cs
  if($LASTEXITCODE){throw 'Test build failed'}
  & "$out\Tests.exe"
  if($LASTEXITCODE){throw 'Tests failed'}
  foreach($t in Get-ChildItem tests -Filter *.js){& node $t.FullName; if($LASTEXITCODE){throw $t.Name}}
 }
}finally{Pop-Location}

