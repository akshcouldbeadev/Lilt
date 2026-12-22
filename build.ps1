Push-Location $PSScriptRoot
try {
$f="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$m="$env:WINDIR\System32\WinMetadata"
& "$f\csc.exe" /nologo /r:$f\System.Runtime.dll /r:$f\System.Runtime.InteropServices.WindowsRuntime.dll /target:winexe /out:Lilt.exe /r:$f\System.Runtime.WindowsRuntime.dll /r:$m\Windows.Media.winmd /r:$m\Windows.Foundation.winmd /r:$m\Windows.Storage.winmd /r:$f\WPF\PresentationCore.dll /r:$f\WPF\PresentationFramework.dll /r:$f\WPF\WindowsBase.dll /r:System.Xaml.dll /r:System.Web.Extensions.dll /r:System.Net.Http.dll Lilt.cs


if ($LASTEXITCODE -ne 0) { throw "Compilation failed" }
} finally { Pop-Location }
