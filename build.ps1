$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
New-Item -ItemType Directory -Force dist | Out-Null
$fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
& "$fx\csc.exe" /nologo /target:winexe /platform:x64 /win32icon:dashboard.ico /optimize+ /resource:schedule.json /resource:Season21.xaml /resource:WinterA.png /resource:WinterB.png /resource:WinterC.png /resource:mu-buttons.png /out:dist\MuDashboard.exe "/lib:$fx\WPF,dist" /codepage:65001 /utf8output /r:WindowsBase.dll,PresentationCore.dll,PresentationFramework.dll,System.Xaml.dll,System.Web.Extensions.dll,System.Windows.Forms.dll,System.Drawing.dll *.cs
if($LASTEXITCODE){throw 'Build failed'}
Copy-Item MuDashboard.exe.config,README.md,schedule.json dist
