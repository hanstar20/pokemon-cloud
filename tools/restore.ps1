# Windows PowerShell 5.1. Read only manifest resources; do not execute an installer.
param([Parameter(Mandatory=$true)][string]$Launcher)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$expected='95754E030F9AB90AEFB031E7FC24D02C92AF4C8DF041110AA4B7AF629A778132'
if($PSVersionTable.PSEdition -ne 'Desktop'){throw 'Use Windows PowerShell (powershell.exe) 5.1.'}
if((Get-FileHash -LiteralPath $Launcher -Algorithm SHA256).Hash -ne $expected){
    throw 'Expected the original v1.7 release. Review the release hash before updating it.'
}
$assembly=[Reflection.Assembly]::ReflectionOnlyLoad([IO.File]::ReadAllBytes((Resolve-Path -LiteralPath $Launcher).Path))
$resources=@{'games.json'='launcher\games.json';'mgba.zip'='launcher\mgba.zip'}
foreach($n in 1..20){
    $resources["$n.png"]="portal\ui\cover$n.png"
    $resources["hero$n.png"]="launcher\media\hero$n.png"
}
$pending=@{}
$sha=[Security.Cryptography.SHA256]::Create()
foreach($key in $resources.Keys){
    $stream=$assembly.GetManifestResourceStream($key)
    if(!$stream){throw "Missing resource $key"}
    $memory=New-Object IO.MemoryStream
    $stream.CopyTo($memory)
    $bytes=$memory.ToArray()
    $memory.Dispose()
    $stream.Dispose()
    $dest=Join-Path $root $resources[$key]
    if(Test-Path -LiteralPath $dest){
        if((Get-FileHash -LiteralPath $dest).Hash -ne [BitConverter]::ToString($sha.ComputeHash($bytes)).Replace('-','')){
            throw "Local file differs. Kept $dest unchanged."
        }
    }else{$pending[$dest]=$bytes}
}
foreach($path in $pending.Keys){
    [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($path))|Out-Null
    [IO.File]::WriteAllBytes($path,$pending[$path])
}
Write-Output "Verified $($resources.Count) resources. Restored $($pending.Count)."
