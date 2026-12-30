param([string]$Project=(Split-Path $PSScriptRoot),[string]$OutDir=$PSScriptRoot,[switch]$Check)
$ErrorActionPreference='Stop'
$serverFile=Join-Path $Project '.local\server-ip.txt'
if(!(Test-Path -LiteralPath $serverFile)){throw "Run python tools/configure.py with the server Tailscale IPv4 first."}
if(!(Test-Path -LiteralPath "$PSScriptRoot\mgba.zip")){throw "Restore release assets using tools\restore.ps1 first."}
[IO.Directory]::CreateDirectory($OutDir)|Out-Null
$fw="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$csc=(Get-ChildItem "$env:ProgramFiles\dotnet\sdk\*\Roslyn\bincore\csc.dll" | Sort-Object LastWriteTime -Descending | Select-Object -First 1).FullName
$opt=@('/nologo','/target:winexe','/nostdlib+','/platform:x64','/codepage:65001','/optimize+','/deterministic','/langversion:latest')
$opt+="/resource:$serverFile,server-ip.txt"
foreach($lib in 'mscorlib','System','System.Core','System.Xaml','System.Xml','System.Net.Http','System.Web.Extensions','System.IO.Compression','System.IO.Compression.FileSystem','WPF\PresentationCore','WPF\PresentationFramework','WPF\WindowsBase'){$opt+="/r:$fw\$lib.dll"}
foreach($name in 'base.cfg','runtime.sha256','games.json'){$opt+="/resource:$PSScriptRoot\$name,$name"}
$opt+="$PSScriptRoot\Cloud.cs","$PSScriptRoot\Azahar.cs","$PSScriptRoot\Plus.cs"
$opt+="/resource:$PSScriptRoot\mgba.zip,mgba.zip"
foreach($g in (Get-Content "$PSScriptRoot\games.json" -Raw -Encoding UTF8 | ConvertFrom-Json)){
    $n=$g.id
    $opt+="/resource:$Project\portal\ui\cover$n.png,$n.png"
    $opt+="/resource:$PSScriptRoot\media\hero$n.png,hero$n.png"
}
foreach($name in 'ball.png','world.png','pixel25.png'){$opt+="/resource:$PSScriptRoot\media\$name,$name"}
$opt+="/resource:$PSScriptRoot\Main.xaml,Main.xaml","/win32icon:$PSScriptRoot\cloud.ico","$PSScriptRoot\Main.cs","/win32manifest:$PSScriptRoot\app.manifest"
if($Check){
    $opt+="/out:$OutDir\Check.exe","$PSScriptRoot\Check.cs","/main:Check","/define:TESTS"
}else{$opt+="/out:$OutDir\PokemonCloud.exe"}
dotnet $csc @opt
if ($LASTEXITCODE){throw "Build failed"}
