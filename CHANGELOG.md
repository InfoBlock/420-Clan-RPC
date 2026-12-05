## [1.1.8] - 2026-12-05

### Added
- Added GitHub API rate-limit detection (`403` / `429` with `X-RateLimit-Remaining` / `X-RateLimit-Reset` / `Retry-After`) and backoff handling in `CheckForUpdatesAsync()`.
- Added file size and optional SHA-256 integrity verification (`VerifyDownloadedFileAsync()`) for downloaded `.new` release binaries before replacing `420 Clan.exe`.
- Added opt-in diagnostic logging (`DiagnosticLogging` in `config.json` and **Diagnostic Log (app.log)** in the tray menu) writing timestamped entries to `%LocalAppData%\420-clan-rpc\app.log`.

[unreleased]: https://github.com/InfoBlock/420-discord-rpc/compare/v1.1.8...HEAD
[1.1.8]: https://github.com/InfoBlock/420-discord-rpc/compare/v1.1.7...v1.1.8
[1.1.7]: https://github.com/InfoBlock/420-discord-rpc/compare/v1.1.6...v1.1.7
[1.1.6]: https://github.com/InfoBlock/420-discord-rpc/compare/v1.1.5...v1.1.6
[1.1.5]: https://github.com/InfoBlock/420-discord-rpc/compare/v1.1.4...v1.1.5
[1.1.4]: https://github.com/InfoBlock/420-discord-rpc/compare/v1.1.3...v1.1.4
[1.1.3]: https://github.com/InfoBlock/420-discord-rpc/compare/v1.1.2...v1.1.3
[1.1.2]: https://github.com/InfoBlock/420-discord-rpc/compare/v1.1.1..v1.1.2
[1.1.1]: https://github.com/InfoBlock/420-discord-rpc/releases/tag/v1.1.1
[1.1.0]: https://github.com/InfoBlock/420-discord-rpc/releases/tag/v1.1.0
[1.0.0]: https://github.com/InfoBlock/420-discord-rpc/releases/tag/v1.0.0
