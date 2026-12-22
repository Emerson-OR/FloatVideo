# FloatVideo

Real-time Picture-in-Picture window transparency for Opera on Windows.

> **Development status:** Alpha — v0.1.0
>
> FloatVideo is currently under active development and is not yet
> recommended for general production use.

## Overview

FloatVideo is a browser extension designed to improve multitasking
by allowing users to control the real opacity of floating video
windows on Windows.

Unlike CSS-based transparency, FloatVideo uses native Windows APIs
to modify the floating window itself.

## Features

- Real-time floating window opacity control.
- Adjustable opacity from 10% to 100%.
- Restore original window opacity.
- Persistent transparency after closing the extension popup.
- Picture-in-Picture controls.
- Play, pause, mute and volume controls.
- Persistent user preferences.
- Spanish and English language support.

## Architecture

```mermaid
flowchart TD
    A[Opera Extension - Vue and TypeScript]
    A --> B[Extension Service Worker]
    B -->|Native Messaging| C[FloatVideo Companion - C#]
    C -->|Win32 API| D[Picture-in-Picture Window]
```

## Technologies

- Vue
- TypeScript
- Vite
- Tailwind CSS
- Pinia
- C#
- .NET 10
- Win32 API
- Native Messaging
- NSIS

## Project structure

```text
FloatVideo/
├── extension/
├── native-host/
├── prototypes/
├── installer/
├── FloatVideo.slnx
└── global.json
```

## Requirements

### Development

- Windows 11 x64 (tested environment)
- Opera Browser
- Node.js 24
- npm
- .NET 10 SDK
- Git
- NSIS for installer compilation

## Build

Clone the repository:

```bash
git clone https://github.com/Emerson-OR/FloatVideo.git
cd FloatVideo
```

Build the browser extension:

```bash
cd extension
npm ci
npm run build
cd ..
```

Load the `extension/dist` directory as an unpacked extension
in Opera's extension developer mode.

Build the native component:

```powershell
dotnet build
```

The transparency functionality requires FloatVideo Companion
and a Native Messaging registration matching the installed
extension ID.

## Current limitations

- Native transparency has only been validated on Windows x64.
- The installer is currently experimental.
- Code signing is pending.
- Installation on independent computers requires further testing.
- The project is not yet published on Opera Add-ons.

Do not disable Windows security protections to run FloatVideo.

## Local setup with AI assistants

FloatVideo can be built and executed locally without
downloading a precompiled installer.

For installation instructions, see:

- [Local Setup Guide](docs/LOCAL_SETUP.md)
- [AI Agent Instructions](AGENTS.md)

You can ask an AI coding assistant to inspect this repository
and guide you through the local setup process.

Example prompt:

> Read README.md, AGENTS.md and docs/LOCAL_SETUP.md.
> Help me build and configure FloatVideo on my Windows
> computer, following the project's security guidelines.

This development workflow does not require purchasing
a license or using the experimental installer.

Windows security protections must remain enabled.

## Roadmap

- [x] Browser extension
- [x] Native window detection
- [x] Real-time opacity control
- [x] Native Messaging integration
- [x] Experimental Windows installer
- [ ] Installation and uninstallation validation
- [ ] Code signing
- [ ] Public testing release
- [ ] Opera Add-ons publication

## Feedback

Report bugs or suggest improvements using GitHub Issues.

Please do not include personal information or credentials in
issue reports.

## License

The distribution license is pending.