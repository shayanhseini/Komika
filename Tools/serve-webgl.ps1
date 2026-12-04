param(
    [string]$BuildFolder = "$PSScriptRoot\..\Builds\LicensedWebGL",
    [int]$Port = 8088
)

$resolvedBuild = [System.IO.Path]::GetFullPath($BuildFolder)
if (-not (Test-Path -LiteralPath $resolvedBuild)) {
    throw "Build folder not found: $resolvedBuild"
}

Push-Location $resolvedBuild
try {
    & node "$PSScriptRoot\serve-webgl.js" $resolvedBuild $Port
}
finally {
    Pop-Location
}
