Set-Location $PSScriptRoot
$fw='C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$compiler="$fw\csc.exe"
$refs="/r:$fw\WPF\UIAutomationClient.dll,$fw\WPF\UIAutomationTypes.dll,$fw\WPF\WindowsBase.dll"
& $compiler $refs /r:System.Security.dll /r:System.Web.Extensions.dll /nologo /win32icon:WindSmart-App.ico /target:winexe /out:WindSmart-9.0.exe WindSmart.cs
if($LASTEXITCODE -ne 0){exit 1}









