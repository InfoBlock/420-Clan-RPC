# 420 Clan Rich Presence

[![GitHub Release](https://img.shields.io/github/v/release/InfoBlock/420-discord-rpc?display_name=tag&sort=semver)](https://github.com/InfoBlock/420-discord-rpc/releases/latest)
[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/download/dotnet/10.0)
[![Platform](https://img.shields.io/badge/platform-Windows%20x64-0078D6?logo=windows&logoColor=white)](#installation)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)

A lightweight, single-instance Windows system tray utility built with **.NET 10** and **Windows Forms** that displays custom **420 Clan** Discord Rich Presence (`420-clan-rpc.exe`).

---

## Features

- **Custom Discord Rich Presence:** Displays `💚 One Clan. One Family. 420.` and `🌿 Stay High. Stay Loyal.` with the `420_clan` artwork, active client version tooltip, and an optional **Join 420 Clan** invite button.
- **Flexible Elapsed Timer:** Switch between **Clan Age** (counting up from the server's founding on August 24, 2026) and **Session Elapsed Time** (counting from app launch).
- **Single-Instance & Auto-Reconnect:** Uses a named Windows `Mutex` to prevent duplicate instances and automatically re-establishes IPC connections when Discord restarts.
- **System Tray Controls:** Manage everything from the notification area—toggle Rich Presence, refresh the connection on demand, toggle the Discord invite button, toggle automatic updates, switch elapsed timer modes, open the Discord invite or config folder, and enable **Start with Windows**.
- **Configurable GitHub Release Updates:** Checks `InfoBlock/420-discord-rpc` on launch and every hour, sending a single tray notification per available version and downloading/replacing `420 Clan.exe` automatically when **Auto Updates** is enabled.
- **Self-Healing Startup Path:** Automatically keeps the `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` (`420ClanRpc`) registry entry synced with the executable's current path.

---

## Installation

1. Go to the [**Releases**](https://github.com/InfoBlock/420-discord-rpc/releases/latest) page.
2. Download **`420 Clan.exe`**.
3. Move `420 Clan.exe` to a permanent folder (for example, `C:\Users\<YourName>\Apps\420-clan-rpc\`).
4. Double-click `420 Clan.exe` to launch it in your Windows system tray.
5. *(Optional)* Right-click the tray icon and enable **Start with Windows**.

> **Note:** `420 Clan.exe` is published as a self-contained single-file Windows x64 executable—no separate .NET runtime installation is required.

---

## System Tray Menu

Right-click the **420 Clan Rich Presence** icon in the Windows system tray to access:

| Menu Item | Description |
| :--- | :--- |
| **Version: vX.Y.Z** | Displays the currently running executable version. |
| **Status: ...** | Shows live connection state (`Connected`, `Disconnected`, `Disabled`, or `Updating...`). |
| **Coded by InfoBlock** | Opens [github.com/InfoBlock](https://github.com/InfoBlock) in your default browser. |
| **Open 420 Clan Discord** | Opens the official **420 Clan** Discord invite link. |
| **Enable / Disable Rich Presence** | Toggles Discord Rich Presence on or off and saves your choice. |
| **Refresh Presence** | Forces a fresh Discord IPC handshake and pushes your presence immediately. |
| **Join Discord Button** | Shows or hides the **Join 420 Clan** button on your Discord profile card. |
| **Session Elapsed Time** | Switches the elapsed timer between **Session Start** (`true`) and **Clan Founding Date** (`false`). |
| **Auto Updates** | Enables or pauses automatic downloading and installation of newer GitHub Releases. |
| **Start with Windows** | Adds or removes the `420ClanRpc` startup entry in `HKCU\...\Run`. |
| **Open Config Folder** | Opens `%LocalAppData%\420-clan-rpc` in Windows Explorer. |
| **Check for Updates** | Manually checks GitHub Releases for a newer version with tray balloon feedback. |
| **Close** | Clears Rich Presence, disposes the IPC client, and exits cleanly. |

---

## Configuration

User preferences are saved automatically in:

```text
%LocalAppData%\420-clan-rpc\config.json
```

Default Configuration
```json
{
  "JoinDiscordButton": true,
  "RichPresenceEnabled": true,
  "UseSessionTimestamp": false,
  "AutoUpdateEnabled": true
}
```

| Key                     | Type | State | Description                                                                        |
|-------------------------|------|-------|------------------------------------------------------------------------------------|
| **JoinDiscordButton**   | bool | true  | Attaches the Join 420 Clan button to your Discord activity.                        |
| **RichPresenceEnabled** | bool | true  | Controls whether Rich Presence connects and broadcasts on startup.                 |
| **UseSessionTimestamp** | bool | false | `false` = Clan founding timestamp (`Aug 24, 2026`); `true` = App launch timestamp. |
| **AutoUpdateEnabled**   | bool | true  | Automatically downloads and installs newer GitHub Releases when available.         |

---

## Troubleshooting

### Presence does not appear on Discord:
- Ensure Discord Desktop (not only the web browser client) is running.
- Open Discord User Settings → Activity Privacy and verify Display current activity as a status message is enabled.
- Make sure neither Discord nor 420-clan-rpc.exe is running as Administrator while the other is running as a standard user.
- Right-click the tray icon and click Refresh Presence.

---

## License

This project is licensed under the **[MIT License](https://github.com/InfoBlock/420-Discord-RPC/blob/main/LICENSE)**.

---

## Credits

Created and maintained by InfoBlock for the 420 Clan community.

---

### `LICENSE`

```text
MIT License

Copyright (c) 2026 InfoBlock

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```
