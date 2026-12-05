## [1.1.4] - 2026-12-05

### Added
- Appended the active version (`v...`) to `LargeImageText` (`420 CLAN 🌿 💚 (v...)`) in `PushActivity()`.
- Added `SyncStartWithWindowsPath()` to keep `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` (`420ClanRpc`) aligned with `Environment.ProcessPath` on startup when **Start with Windows** is enabled.

### Changed
- Updated `ConnectRpc()` to reset `_isConnected` and dispose any existing `DiscordRpcClient` instance before initializing a new connection.

### Fixed
- Fixed Rich Presence failing to reappear after a Discord restart by handling `_rpc.OnClose` and recreating `DiscordRpcClient` cleanly.
- Removed unsupported `DiscordRpcClient.Synchronize()` calls (`CS1061`), added a null guard before `_singleInstanceMutex.WaitOne()` (`CS8602`), and updated `LoadTrayIcon()` to avoid `Assembly.GetExecutingAssembly().Location` (`IL3000`) during single-file `dotnet publish`.

[unreleased]: https://github.com/InfoBlock/420-discord-rpc/compare/v1.1.4...HEAD
[1.1.4]: https://github.com/InfoBlock/420-discord-rpc/compare/v1.1.3...v1.1.4
[1.1.3]: https://github.com/InfoBlock/420-discord-rpc/compare/v1.1.2...v1.1.3
[1.1.2]: https://github.com/InfoBlock/420-discord-rpc/compare/v1.1.1..v1.1.2
[1.1.1]: https://github.com/InfoBlock/420-discord-rpc/releases/tag/v1.1.1
[1.1.0]: https://github.com/InfoBlock/420-discord-rpc/releases/tag/v1.1.0
[1.0.0]: https://github.com/InfoBlock/420-discord-rpc/releases/tag/v1.0.0
