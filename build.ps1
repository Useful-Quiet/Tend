$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
 $compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
 if (!(Test-Path $compiler)) {$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'}
 if (!(Test-Path $compiler)) {throw 'Windows .NET Framework compiler not found.'}
 & .\make-icon.ps1
 & $compiler /nologo /target:winexe /optimize+ /out:Tend.exe /win32icon:Tend.ico /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:System.Web.Extensions.dll /r:Microsoft.CSharp.dll Tend.cs TendUI.cs FocusArtwork.cs WildCanopy.cs MineralBloom.cs TimerEngine.cs Preferences.cs TrayIcon.cs Installer.cs GitHubUpdater.cs DpiSupport.cs
 if ($LASTEXITCODE -ne 0) {throw "Compilation failed: $LASTEXITCODE"}
} finally {Pop-Location}
