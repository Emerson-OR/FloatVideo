$ErrorActionPreference = "Stop"

$root = (Resolve-Path (
    Join-Path $PSScriptRoot "..\.."
)).Path

$publishPath = Join-Path $root `
    "native-host\FloatVideo.NativeHost\bin\Release\net10.0\win-x64\publish"

$outputPath = Join-Path $root `
    "native-host\FloatVideo.NativeHost\bin\Release\installer"

$manifestPath = Join-Path $PSScriptRoot `
    "native-host-manifest.json"

$nsisScript = Join-Path $PSScriptRoot `
    "FloatVideo.Companion.nsi"

if (-not (Test-Path $publishPath)) {
    throw "Primero debes publicar el Native Host."
}

if (-not (Test-Path $manifestPath)) {
    throw "No se encontro el manifiesto."
}

if (-not (Test-Path $nsisScript)) {
    throw "No se encontro el script NSIS."
}

$manifest = Get-Content $manifestPath -Raw |
    ConvertFrom-Json

if (
    $manifest.name -ne "com.floatvideo.native_host" -or
    $manifest.type -ne "stdio" -or
    $manifest.path -ne "FloatVideo.NativeHost.exe" -or
    @($manifest.allowed_origins).Count -ne 1 -or
    $manifest.allowed_origins[0] -notmatch '^chrome-extension://[a-p]{32}/$'
) {
    throw "El manifiesto del Native Host no es valido."
}

$nsis = @(
    "${env:ProgramFiles(x86)}\NSIS\makensis.exe",
    "$env:ProgramFiles\NSIS\makensis.exe"
) | Where-Object {
    Test-Path $_
} | Select-Object -First 1

if (-not $nsis) {
    throw "No se encontro MakeNSIS."
}

New-Item `
    -ItemType Directory `
    -Force `
    -Path $outputPath | Out-Null

$directories = @(
    Get-ChildItem $publishPath -Directory
)

if ($directories.Count -gt 0) {
    throw "La estructura del paquete cambio. Revisar antes de construir."
}

$files = @(
    Get-ChildItem $publishPath -File |
        Where-Object {
            $_.Extension -ne ".pdb"
        }
)

if ($files.Count -eq 0) {
    throw "No existen archivos para empaquetar."
}

if (-not (Test-Path (
    Join-Path $publishPath "FloatVideo.NativeHost.exe"
))) {
    throw "No se encontro el ejecutable nativo."
}

foreach ($file in $files) {

    if ($file.Name -notmatch '^[A-Za-z0-9_.-]+$') {
        throw "Nombre de archivo inesperado: $($file.Name)"
    }

}

$relativePublish = `
    "..\..\native-host\FloatVideo.NativeHost\bin\Release\net10.0\win-x64\publish"

$lines = @()

$lines += '!macro InstallPayload'

foreach ($file in $files) {

    $lines += ('    File "{0}\{1}"' -f `
        $relativePublish,
        $file.Name)

}

$lines += '!macroend'
$lines += ''

$lines += '!macro RemovePayload'

foreach ($file in $files) {

    $lines += ('    Delete "$INSTDIR\app\{0}"' -f `
        $file.Name)

}

$lines += '!macroend'

$payloadPath = Join-Path $outputPath "payload.nsh"

[System.IO.File]::WriteAllLines(
    $payloadPath,
    [string[]]$lines,
    [System.Text.UTF8Encoding]::new($false)
)

Write-Host ""
Write-Host "Construyendo FloatVideo Companion..."
Write-Host "Archivos incluidos: $($files.Count)"

Push-Location $PSScriptRoot

try {

    & $nsis "FloatVideo.Companion.nsi"

    if ($LASTEXITCODE -ne 0) {
        throw "MakeNSIS termino con errores."
    }

} finally {

    Pop-Location

}

$installerPath = Join-Path $outputPath `
    "FloatVideo-Companion-Setup-0.1.0-win-x64.exe"

if (-not (Test-Path $installerPath)) {
    throw "No se genero el instalador."
}

Write-Host ""
Write-Host "Instalador generado correctamente."
Write-Host ""

Get-Item $installerPath |
    Select-Object Name,
        @{
            Name = "Size_MB"
            Expression = {
                [math]::Round($_.Length / 1MB, 2)
            }
        }

Get-FileHash $installerPath -Algorithm SHA256