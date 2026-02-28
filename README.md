# Windows Recovery Kit

Windows Recovery Kit is a WinForms utility that runs common Windows repair and troubleshooting commands from one interface, with risk labeling, live terminal output, and session logging.

## What It Includes

- Command categories for system file repair, disk repair, networking, Windows Update, services, boot repair, cleanup, and security
- Embedded terminal window with live command output
- Risk badges (`Safe`, `Moderate`, `High`) and confirmation prompts for high-risk actions
- Full recovery chain runner with step-by-step progress
- Session logs written to `%LocalAppData%\\RecoveryKit\\Logs`

## Requirements

- Windows 10/11
- .NET 8 SDK (for building from source)
- Administrator privileges recommended for most repair commands

## Run From Source

```powershell
dotnet build .\RecoveryKit.sln -c Release
dotnet run --project .\RecoveryKit\RecoveryKit.csproj
```

## Build Portable Executable

```powershell
dotnet publish .\RecoveryKit\RecoveryKit.csproj -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true
```

Published output path:

`RecoveryKit\bin\Release\net8.0-windows\win-x64\publish\RecoveryKit.exe`

## Reference Commands

The full command reference used during development is in:

`windows-recovery-commands.md`
