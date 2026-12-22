# FloatVideo — Local development setup

This guide is for authorized local development and evaluation on Windows x64. The installer and digital signature are not required to compile the project, but Windows security policies may prevent an unsigned local executable from running. Do not bypass those policies.

## 1. Verify prerequisites

Use PowerShell:

```powershell
git --version
node --version
npm --version
dotnet --version
dotnet --list-sdks
```

Use Node.js 24 and the .NET 10 SDK specified in global.json. Install missing prerequisites only from trusted official sources, with the computer owner's authorization. No administrator privileges are intended for the project's per-user registration.

## 2. Clone the project

```powershell
git clone --branch dev https://github.com/Emerson-OR/FloatVideo.git
cd FloatVideo
```

If already cloned, use the existing repository rather than creating a second copy. Run subsequent commands from the root unless specified.

## 3. Build the native host

```powershell
dotnet build
if ($LASTEXITCODE -ne 0) { throw "Native build failed." }

Test-Path ".\native-host\FloatVideo.NativeHost\bin\Debug\net10.0\FloatVideo.NativeHost.exe"
```

Expected result: True.

## 4. Build the extension

```powershell
Push-Location extension
try {
    npm ci
    if ($LASTEXITCODE -ne 0) { throw "Dependency installation failed." }

    npm run build
    if ($LASTEXITCODE -ne 0) { throw "Extension build failed." }
} finally {
    Pop-Location
}

Test-Path ".\extension\dist\manifest.json"
Test-Path ".\extension\dist\background.js"
```

Both checks should return True.

## 5. Load in Opera

1. Open opera://extensions.
2. Enable developer mode if authorized.
3. Choose Load unpacked extension.
4. Select the repository's extension/dist folder (not dist/assets).
5. Open the extension's details and copy the ID displayed there.

The extension ID may differ across machines. Always use the actual ID on the target computer.

## 6. Register the local native host

From the repository root:

```powershell
$extensionId = (Read-Host "Enter your FloatVideo extension ID").Trim()

.\scripts\register-local-host.ps1 -ExtensionId $extensionId -WhatIf
```

Review the preview. If it reports an existing, conflicting host or manifest, stop rather than overwriting it.

With the user's explicit permission:

```powershell
.\scripts\register-local-host.ps1 -ExtensionId $extensionId -Confirm
```

For a fresh registration, this creates a manifest under the current user's LocalAppData directory and registers its path in the documented Native Messaging key under HKCU. It does not change system security policies.

Restart Opera normally after saving your work.

## 7. Functional test

- Open a video and activate one floating Picture-in-Picture window using FloatVideo.
- Open the extension popup and change opacity to 75% and 50%.
- Close the popup and confirm opacity persists.
- Reopen the popup and click Restore opacity.
- Close the popup and floating window.
- Wait 25 seconds and check that the native host has released its session:

```powershell
Get-Process -Name FloatVideo.NativeHost -ErrorAction SilentlyContinue
```

With no other FloatVideo sessions active, no process is expected.

## Troubleshooting

| Symptom | Action |
|---|---|
| Build error | Stop and inspect the reported errors. Check SDK and Node versions. |
| Host not found | Verify the registration, manifest and absolute executable path. |
| Access forbidden | Verify the actual extension ID and authorization. Do not relax security policy. |
| Host failed to start | Stop and inspect the error. If blocked by Windows, consult the authorized administrator. |
| More than one PiP | Close extra floating windows and try again. |
| Lost connection while transparent | Restore if available; otherwise close and reopen the PiP window. |

An existing registration or manifest is not automatically replaced. If a previous installation needs to be migrated or removed, restore opacity, close Opera and obtain the user's approval before changing only the confirmed FloatVideo registration. Do not delete unrelated registry keys, files or folders.

## References

- [Opera extension testing](https://help.opera.com/en/extensions/testing/)
- [Opera Native Messaging](https://help.opera.com/en/extensions/message-passing/)
- [Chromium extension Native Messaging](https://developer.chrome.com/docs/extensions/develop/concepts/native-messaging)

This setup has been assembled from the working development workflow. Fresh-install verification on independent computers is still pending.
