[CmdletBinding(SupportsShouldProcess = $true, ConfirmImpact = 'Medium')]
param(
    [Parameter(Mandatory)]
    [ValidatePattern('^[a-p]{32}$')]
    [string]$ExtensionId
)

$ErrorActionPreference = 'Stop'

if ($env:OS -ne 'Windows_NT' -or -not [Environment]::Is64BitOperatingSystem) {
    throw '64-bit Windows is required.'
}

if ($ExtensionId -cnotmatch '^[a-p]{32}$') {
    throw 'Use the exact lowercase extension ID displayed in Opera.'
}

$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$hostName = 'com.floatvideo.native_host'
$exePath = Join-Path $root 'native-host\FloatVideo.NativeHost\bin\Debug\net10.0\FloatVideo.NativeHost.exe'

if (-not (Test-Path -LiteralPath $exePath -PathType Leaf)) {
    throw 'Native Host not found. Run dotnet build first.'
}

$manifestDir = Join-Path $env:LOCALAPPDATA 'FloatVideo\NativeMessaging'
$manifestPath = Join-Path $manifestDir "$hostName.json"
$registrySubKey = "Software\Google\Chrome\NativeMessagingHosts\$hostName"
$origin = "chrome-extension://$ExtensionId/"

$manifest = @{
    name = $hostName
    description = 'FloatVideo Native Host'
    path = $exePath
    type = 'stdio'
    allowed_origins = @($origin)
}

# Read both registry views and both scopes. Only HKCU is writable below.
$registrations = @(
    foreach ($hive in @(
        [Microsoft.Win32.RegistryHive]::CurrentUser,
        [Microsoft.Win32.RegistryHive]::LocalMachine
    )) {
        foreach ($view in @(
            [Microsoft.Win32.RegistryView]::Registry32,
            [Microsoft.Win32.RegistryView]::Registry64
        )) {
            $base = [Microsoft.Win32.RegistryKey]::OpenBaseKey($hive, $view)
            try {
                $key = $base.OpenSubKey($registrySubKey)
                if ($null -ne $key) {
                    try {
                        $value = $key.GetValue('', $null)
                        if ($null -ne $value) {
                            [PSCustomObject]@{
                                Hive = $hive
                                View = $view
                                Path = $value
                            }
                        }
                    }
                    finally {
                        $key.Dispose()
                    }
                }
            }
            finally {
                $base.Dispose()
            }
        }
    }
)

foreach ($entry in $registrations) {
    if ($entry.Hive -ne [Microsoft.Win32.RegistryHive]::CurrentUser -or
        $entry.Path -isnot [string] -or
        $entry.Path -ne $manifestPath) {
        throw 'A conflicting Native Host registration exists. Review it manually.'
    }
}

$manifestExists = Test-Path -LiteralPath $manifestPath -PathType Leaf

if ($manifestExists) {
    $existing = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
    if ($existing.name -ne $hostName -or
        $existing.type -ne 'stdio' -or
        $existing.path -ne $exePath -or
        @($existing.allowed_origins).Count -ne 1 -or
        $existing.allowed_origins[0] -cne $origin) {
        throw 'An existing manifest differs. Review it manually; it will not be overwritten.'
    }
}

if ($registrations.Count -gt 0) {
    if ($manifestExists) {
        Write-Host 'FloatVideo is already registered.'
        return
    }

    throw 'A registration points to a missing manifest. Review the existing registration manually.'
}

if (Get-Process -Name FloatVideo.NativeHost -ErrorAction SilentlyContinue) {
    throw 'Restore opacity and close the running host before registration.'
}

if (-not $PSCmdlet.ShouldProcess(
    $manifestPath,
    "Register FloatVideo Native Messaging in HKCU for $origin"
)) {
    return
}

if (-not $manifestExists) {
    New-Item -ItemType Directory -Force -Path $manifestDir -Confirm:$false | Out-Null

    # CreateNew prevents replacing a manifest created after the preceding checks.
    $json = $manifest | ConvertTo-Json -Depth 4
    $bytes = [System.Text.UTF8Encoding]::new($false).GetBytes($json)
    $stream = [System.IO.File]::Open(
        $manifestPath,
        [System.IO.FileMode]::CreateNew,
        [System.IO.FileAccess]::Write,
        [System.IO.FileShare]::None
    )
    try {
        $stream.Write($bytes, 0, $bytes.Length)
    }
    finally {
        $stream.Dispose()
    }
}

# Do not use /f: an unexpected existing value must not be silently replaced.
reg.exe add "HKCU\$registrySubKey" /ve /t REG_SZ /d "$manifestPath" /reg:64

if ($LASTEXITCODE -ne 0) {
    throw 'Native Host registration failed. Review the manifest and registry before retrying.'
}

Write-Host ''
Write-Host 'FloatVideo Native Host registered.'
Write-Host "Extension ID: $ExtensionId"
Write-Host "Manifest: $manifestPath"
