## [1.1.3] - 2026-12-03

### Added
- Added the current app version (`v...`) to `LargeImageText` (`420 CLAN 🌿 💚 (v...)`) in `PushActivity()`.

### Fixed
- Removed calls to `DiscordRpcClient.Synchronize()` (`CS1061`), added a null check before `_singleInstanceMutex.WaitOne()` (`CS8602`), and updated `LoadTrayIcon()` to avoid `Assembly.GetExecutingAssembly().Location` (`IL3000`) during single-file `dotnet publish`.

[unreleased]: https://github.com/InfoBlock/420-discord-rpc/compare/v1.1.3...HEAD
[1.1.3]: https://github.com/InfoBlock/420-discord-rpc/compare/v1.1.2...v1.1.3
[1.1.2]: https://github.com/InfoBlock/420-discord-rpc/compare/v1.1.1..v1.1.2
[1.1.1]: https://github.com/InfoBlock/420-discord-rpc/releases/tag/v1.1.1
[1.1.0]: https://github.com/InfoBlock/420-discord-rpc/releases/tag/v1.1.0
[1.0.0]: https://github.com/InfoBlock/420-discord-rpc/releases/tag/v1.0.0
