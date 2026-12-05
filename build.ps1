param(
    [string]$GameDir = $env:PENTIMENT_DIR
)

if (-not $GameDir) {
    $GameDir = "C:\Program Files (x86)\Steam\steamapps\common\Pentiment"
}

$assemblies = Join-Path $GameDir "MelonLoader\Il2CppAssemblies\Assembly-CSharp.dll"
if (-not (Test-Path $assemblies)) {
    Write-Error "MelonLoader assemblies were not found under '$GameDir'. Install MelonLoader and launch the game once before building."
    exit 1
}

dotnet build (Join-Path $PSScriptRoot "src\PentimentSkipTypewriter.csproj") -c Release -p:GameDir="$GameDir"
