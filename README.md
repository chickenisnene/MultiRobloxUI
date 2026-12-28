# MultiRobloxUI

A small Windows app that lets you keep several Roblox windows open at once.

![MultiRobloxUI window](screenshot.png)

## Download

**[Download MultiRobloxUI.exe](https://github.com/chickenisnene/MultiRobloxUI/releases/latest/download/MultiRobloxUI.exe)**

One file, no installation, for Windows 10 and 11. The exe is unsigned, so Windows may show a warning the first time you run it.

## Build it yourself

Nothing to install: it uses the C# compiler that ships with Windows (.NET Framework 4). In PowerShell, from this folder:

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

This creates `MultiRobloxUI.exe`.

## Use

1. Start `MultiRobloxUI.exe`.
2. If it says **Not active yet**, Roblox was already running, possibly in the background. Click **Close all Roblox**. This force-closes games in progress.
3. When it says **Multi-instance is ON**, click **Open new Roblox window**, or press Play on the Roblox website.
4. Keep the app open. If you exit it, all Roblox windows except one may close.

**Arrange windows** lays out every open Roblox window in a grid. Roblox has a minimum window size, so many windows on a small screen will overlap.

To use different accounts, sign in with a separate browser profile for each one and press Play on the website.

## How it works

Roblox uses a named Windows mutex, `ROBLOX_singletonMutex`, to keep a single instance running. This app takes ownership of that mutex before Roblox does. It does not modify Roblox files or memory, and makes no network requests of its own.

## Test

```powershell
powershell -ExecutionPolicy Bypass -File test.ps1
```

The test uses a random mutex name and does not touch Roblox.

## Limits

- Roblox can change or block this at any time.
- Not affiliated with Roblox. Using several clients may carry a risk to your account; check Roblox's rules first.
