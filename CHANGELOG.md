## [1.1.2] - 2026-12-03

### Added
- Added `SyncStartWithWindowsPath()` to keep the `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` (`420ClanRpc`) registry entry synced with `Environment.ProcessPath` on startup when **Start with Windows** is enabled.
- Added version display (`Version: v...`) above `Status: ...` with separators, creator credit (`Coded by InfoBlock`), **Join Discord Button** toggle, and **Start with Windows** toggle in the tray menu.

### Changed
- Called `_rpc.Synchronize()` after presence updates and clears so changes apply without waiting on delayed queue flushes.
- Attached the `Join 420 Clan` invite button only when **Join Discord Button** is enabled.

### Fixed
- Fixed Rich Presence status showing connected without displaying activity after a Discord restart by handling `_rpc.OnClose` and resetting connection state cleanly.
- Flushed presence state via `_rpc.Synchronize()` during cleanup before disposing `DiscordRpcClient`.

[unreleased]: https://github.com/InfoBlock/420-discord-rpc/compare/v1.1.2...HEAD
[1.1.2]: https://github.com/InfoBlock/420-discord-rpc/compare/v1.1.1..v1.1.2
[1.1.1]: https://github.com/InfoBlock/420-discord-rpc/releases/tag/v1.1.1
[1.1.0]: https://github.com/InfoBlock/420-discord-rpc/releases/tag/v1.1.0
[1.0.0]: https://github.com/InfoBlock/420-discord-rpc/releases/tag/v1.0.0
