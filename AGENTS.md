# FloatVideo — Agent instructions

## Objective

Help the user build and run FloatVideo locally on an authorized Windows computer.

## Read first

Read README.md and docs/LOCAL_SETUP.md before taking action. Inspect source code and scripts before executing them. Check the actual operating system, SDK versions and project files; do not assume the person's environment matches the author's.

## Rules

- Work in the repository root using PowerShell on Windows x64.
- Stop on a failed build or missing dependency; report the error.
- Ask the user before installing prerequisites or making system changes.
- Ask the user to load the unpacked extension in Opera and read its actual extension ID.
- Never reuse the author's development extension ID unless the user's browser actually shows it.
- Preview local registration with scripts/register-local-host.ps1 and -WhatIf.
- Ask for explicit approval before writing the native-host manifest or registry value.
- Use only the current user's approved Native Messaging registration; do not replace an existing conflicting registration.
- Never request elevated privileges unnecessarily.
- Do not disable security protections, change execution policies, bypass restrictions, or execute a blocked binary by an alternate method.
- Do not publish or distribute unsigned binaries automatically.
- Do not collect credentials or alter unrelated application files.
- Restore window opacity and close the floating window before restarting or changing an active host.
- Do not claim success from a build alone; verify the actual user-visible behavior.

## Success criteria

- The .NET project builds successfully.
- The extension builds and contains the manifest and background script.
- Opera loads the extension and the native host is registered with its real ID.
- The opacity slider works with one floating video.
- Opacity persists after closing the popup and can be restored.
- The native host releases resources after restoration and closure.
