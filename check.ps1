$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
$server = ("http://{0}:18981" -f (Get-Content -LiteralPath "$PSScriptRoot\.local\server-ip.txt" -Raw).Trim())
$client = [System.Net.Http.HttpClient]::new()
$client.Timeout = [TimeSpan]::FromSeconds(12)
try {
    $info = $client.GetStringAsync("$server/api/heartbeat").GetAwaiter().GetResult() | ConvertFrom-Json
    Write-Host "RomM $($info.SYSTEM.VERSION)    $server"
    Write-Host "First setup: $($info.SYSTEM.SHOW_SETUP_WIZARD)"
    Write-Host "Save snapshots: $($info.SAVE_SYNC.SNAPSHOT_RETENTION)"
    foreach ($platform in 'gb','gbc','gba','nds','3ds') {
        if ($platform -notin $info.FILESYSTEM.FS_PLATFORMS) {throw "Missing $platform"}
    }
    foreach ($path in '/', '/api/roms', '/api/saves','/api/users/me') {
        $response = $client.GetAsync("$server$path").GetAwaiter().GetResult()
        $status = [int]$response.StatusCode
        $response.Dispose()
        Write-Host "$path HTTP $status"
        if ($path -eq '/' -and $status -ne 200) {throw 'Web UI unavailable'}
        if ($path -ne '/' -and $status -notin 401,403) {throw "Unexpected authentication response for $path"}
    }
    Write-Host 'OK - web, five game folders and authentication.'
} finally {
    $client.Dispose()
}
