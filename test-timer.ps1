$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
 $compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
 if (!(Test-Path $compiler)) {$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'}
 $out=Join-Path ([IO.Path]::GetTempPath()) ("TendTimerTests-"+[Guid]::NewGuid().ToString("N")+".exe")
 try {
 & $compiler /nologo /target:exe /main:TimerRegression "/out:$out" /r:System.dll /r:System.Core.dll /r:System.Web.Extensions.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:Microsoft.CSharp.dll Tend.cs TendUI.cs FocusArtwork.cs WildCanopy.cs MineralBloom.cs TimerEngine.cs Preferences.cs TrayIcon.cs Installer.cs GitHubUpdater.cs DpiSupport.cs tests\TimerRegression.cs
 if ($LASTEXITCODE -ne 0) {throw 'Timer regression compilation failed'}
 & $out
 if ($LASTEXITCODE -ne 0) {throw 'Timer regression checks failed'}
 } finally {if(Test-Path $out){Remove-Item $out -Force}}
} finally {Pop-Location}
