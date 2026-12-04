param(
    [string]$PocketBasePath = "$PSScriptRoot\..\LocalServer\PocketBase\pocketbase.exe",
    [string]$Address = "127.0.0.1:8090"
)

$resolvedPocketBase = [System.IO.Path]::GetFullPath($PocketBasePath)
if (-not (Test-Path -LiteralPath $resolvedPocketBase)) {
    throw "PocketBase executable not found: $resolvedPocketBase"
}

$serverDirectory = Split-Path -Parent $resolvedPocketBase
Push-Location $serverDirectory
try {
    & $resolvedPocketBase serve --http=$Address
}
finally {
    Pop-Location
}
