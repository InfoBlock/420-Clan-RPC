using System.Diagnostics;
using System.Net.Http.Headers;
using System.Reflection;
using System.Text.Json;
using System.Threading;
using DiscordRPC;
using Microsoft.Win32;

namespace ClanRpc420;

internal sealed class AppConfig
{
    public bool JoinDiscordButton { get; set; } = true;
    public bool RichPresenceEnabled { get; set; } = true;
    public bool UseSessionTimestamp { get; set; } = false;
}

internal static class Program
{
    private const string ClientId = "1540293363889217577";
    private const string ButtonLabel = "Join 420 Clan";
    private const string ButtonUrl = "https://discord.com/invite/Eh6weTmxfW";
    private const string AuthorUrl = "https://blockbio.pages.dev";

    private const string GitHubOwner = "InfoBlock";
    private const string GitHubRepo = "420-discord-rpc";
    private const string AssetName = "420-clan-rpc.exe";

    private const string RunRegistryPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string StartupValueName = "420ClanRpc";

    private const string SingleInstanceMutexName = @"Local\420ClanRpc_SingleInstance_Mutex";

    private static readonly DateTime ServerCreatedAtUtc =
        DateTimeOffset.Parse("2026-08-24T18:58:00+02:00").UtcDateTime;

    private static readonly DateTime SessionStartedAtUtc = DateTime.UtcNow;

    private static readonly Dictionary<string, string> Tooltips = new()
    {
        ["connected"] = "420 Clan Rich Presence - Connected",
        ["disabled"] = "420 Clan Rich Presence - Disabled",
        ["disconnected"] = "420 Clan Rich Presence - Disconnected",
        ["updating"] = "420 Clan Rich Presence - Updating..."
    };

    private static readonly HttpClient Http = CreateHttpClient();

    private static Mutex? _singleInstanceMutex;
    private static bool _ownsMutex;

    private static NotifyIcon? _trayIcon;
    private static ContextMenuStrip? _contextMenu;
    private static ToolStripMenuItem? _versionItem;
    private static ToolStripMenuItem? _statusItem;
    private static ToolStripMenuItem? _creditItem;
    private static ToolStripMenuItem? _openDiscordItem;
    private static ToolStripMenuItem? _toggleItem;
    private static ToolStripMenuItem? _refreshItem;
    private static ToolStripMenuItem? _joinButtonItem;
    private static ToolStripMenuItem? _sessionTimerItem;
    private static ToolStripMenuItem? _startupItem;
    private static ToolStripMenuItem? _openConfigFolderItem;
    private static ToolStripMenuItem? _updateItem;
    private static System.Windows.Forms.Timer? _presenceTimer;
    private static System.Windows.Forms.Timer? _updateTimer;

    private static DiscordRpcClient? _rpc;
    private static bool _enabled = true;
    private static bool _joinButtonEnabled = true;
    private static bool _useSessionTimestamp;
    private static bool _isConnected;
    private static bool _isUpdating;

    private static string GetConfigDirectoryPath()
    {
        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "420-clan-rpc");
    }

    private static string GetConfigFilePath()
    {
        return Path.Combine(GetConfigDirectoryPath(), "config.json");
    }

    private static AppConfig LoadConfig()
    {
        try
        {
            string path = GetConfigFilePath();
            if (!File.Exists(path))
            {
                return new AppConfig();
            }

            string json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<AppConfig>(json) ?? new AppConfig();
        }
        catch
        {
            return new AppConfig();
        }
    }

    private static void SaveConfig()
    {
        try
        {
            string path = GetConfigFilePath();
            string? dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrWhiteSpace(dir))
            {
                Directory.CreateDirectory(dir);
            }

            var config = new AppConfig
            {
                JoinDiscordButton = _joinButtonEnabled,
                RichPresenceEnabled = _enabled,
                UseSessionTimestamp = _useSessionTimestamp
            };

            string json = JsonSerializer.Serialize(
                config,
                new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(path, json);
        }
        catch
        {

        }
    }

    private static void OpenUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url)) return;

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true
            });
        }
        catch
        {

        }
    }

    private static void OpenConfigFolder()
    {
        try
        {
            string dir = GetConfigDirectoryPath();
            Directory.CreateDirectory(dir);
            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = $"\"{dir}\"",
                UseShellExecute = true
            });
        }
        catch
        {

        }
    }

    private static void ShowTrayNotification(string title, string message, ToolTipIcon icon = ToolTipIcon.Info)
    {
        if (_trayIcon is null) return;

        void Show()
        {
            _trayIcon.BalloonTipTitle = title;
            _trayIcon.BalloonTipText = message;
            _trayIcon.BalloonTipIcon = icon;
            _trayIcon.ShowBalloonTip(3500);
        }

        if (_contextMenu is not null && _contextMenu.IsHandleCreated && _contextMenu.InvokeRequired)
        {
            _contextMenu.Invoke(Show);
        }
        else
        {
            Show();
        }
    }

    [STAThread]
    private static void Main()
    {
        _singleInstanceMutex = new Mutex(initiallyOwned: false, name: SingleInstanceMutexName, createdNew: out _);
        if (_singleInstanceMutex is not null)
        {
            try
            {
                _ownsMutex = _singleInstanceMutex.WaitOne(TimeSpan.Zero, exitContext: false);
            }
            catch (AbandonedMutexException)
            {

                _ownsMutex = true;
            }
        }

        if (!_ownsMutex)
        {
            _singleInstanceMutex?.Dispose();
            _singleInstanceMutex = null;
            return;
        }

        AppConfig config = LoadConfig();
        _joinButtonEnabled = config.JoinDiscordButton;
        _enabled = config.RichPresenceEnabled;
        _useSessionTimestamp = config.UseSessionTimestamp;
        SyncStartWithWindowsPath();

        ApplicationConfiguration.Initialize();

        _trayIcon = new NotifyIcon
        {
            Icon = LoadTrayIcon(),
            Text = GetCurrentTooltip(),
            Visible = true
        };

        BuildContextMenu();
        _trayIcon.ContextMenuStrip = _contextMenu;

        if (_enabled)
        {
            ConnectRpc();
        }

        _presenceTimer = new System.Windows.Forms.Timer { Interval = 30_000 };
        _presenceTimer.Tick += (_, _) =>
        {
            if (!_enabled || _isUpdating) return;

            if (_rpc is null || _rpc.IsDisposed || !_isConnected)
            {
                ConnectRpc();
            }
            else
            {
                PushActivity();
            }
        };
        _presenceTimer.Start();

        _updateTimer = new System.Windows.Forms.Timer { Interval = 60 * 60 * 1000 };
        _updateTimer.Tick += async (_, _) => await CheckForUpdatesAsync(manualCheck: false);
        _updateTimer.Start();

        _ = CheckForUpdatesAsync(manualCheck: false);

        Application.ApplicationExit += (_, _) => Cleanup();
        Application.Run();
    }

    private static bool IsStartWithWindowsEnabled()
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunRegistryPath, writable: false);
            object? value = key?.GetValue(StartupValueName);
            return value is string str && !string.IsNullOrWhiteSpace(str);
        }
        catch
        {
            return false;
        }
    }

    private static bool SetStartWithWindows(bool enable)
    {
        try
        {
            using RegistryKey key = Registry.CurrentUser.CreateSubKey(RunRegistryPath, writable: true);
            if (enable)
            {
                string? exePath = Environment.ProcessPath;
                if (string.IsNullOrWhiteSpace(exePath)) return false;
                key.SetValue(StartupValueName, $"\"{exePath}\"");
            }
            else
            {
                key.DeleteValue(StartupValueName, throwOnMissingValue: false);
            }
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static void SyncStartWithWindowsPath()
    {
        if (!IsStartWithWindowsEnabled()) return;

        try
        {
            string? exePath = Environment.ProcessPath;
            if (string.IsNullOrWhiteSpace(exePath)) return;

            string expectedValue = $"\"{exePath}\"";
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunRegistryPath, writable: true);
            if (key is null) return;

            string? currentValue = key.GetValue(StartupValueName) as string;
            if (!string.Equals(currentValue, expectedValue, StringComparison.OrdinalIgnoreCase))
            {
                key.SetValue(StartupValueName, expectedValue);
            }
        }
        catch
        {

        }
    }

    private static HttpClient CreateHttpClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        client.DefaultRequestHeaders.UserAgent.Add(
            new ProductInfoHeaderValue(GitHubRepo, GetCurrentVersionString()));
        client.DefaultRequestHeaders.Accept.Add(
            new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        return client;
    }

    private static Icon LoadTrayIcon()
    {
        try
        {
            string exePath = !string.IsNullOrWhiteSpace(Environment.ProcessPath)
                ? Environment.ProcessPath
                : Path.Combine(AppContext.BaseDirectory, AssetName);

            if (File.Exists(exePath))
            {
                Icon? extracted = Icon.ExtractAssociatedIcon(exePath);
                if (extracted is not null)
                {
                    return extracted;
                }
            }
        }
        catch
        {

        }

        return SystemIcons.Application;
    }

    private static string GetCurrentVersionString()
    {
        var ver = Assembly.GetExecutingAssembly().GetName().Version;
        if (ver is null) return "1.0.0";
        return $"{ver.Major}.{ver.Minor}.{ver.Build}";
    }

    private static string GetVersionLabel()
    {
        return $"Version: v{GetCurrentVersionString()}";
    }

    private static string GetStatusLabel()
    {
        if (_isUpdating) return "Status: Updating...";
        if (!_enabled) return "Status: Disabled";
        return _isConnected ? "Status: Connected" : "Status: Disconnected";
    }

    private static string GetCurrentTooltip()
    {
        if (_isUpdating) return Tooltips["updating"];
        if (!_enabled) return Tooltips["disabled"];
        return _isConnected ? Tooltips["connected"] : Tooltips["disconnected"];
    }

    private static void BuildContextMenu()
    {
        _versionItem = new ToolStripMenuItem(GetVersionLabel())
        {
            Enabled = false
        };

        _statusItem = new ToolStripMenuItem(GetStatusLabel())
        {
            Enabled = false
        };

        _creditItem = new ToolStripMenuItem("Coded by InfoBlock");
        _creditItem.Click += (_, _) => OpenUrl(AuthorUrl);

        _openDiscordItem = new ToolStripMenuItem("Open 420 Clan Discord");
        _openDiscordItem.Click += (_, _) => OpenUrl(ButtonUrl);

        _toggleItem = new ToolStripMenuItem(_enabled ? "Disable Rich Presence" : "Enable Rich Presence");
        _toggleItem.Click += (_, _) => SetPresenceEnabled(!_enabled);

        _refreshItem = new ToolStripMenuItem("Refresh Presence");
        _refreshItem.Click += (_, _) => RefreshPresence();

        _joinButtonItem = new ToolStripMenuItem("Join Discord Button")
        {
            CheckOnClick = true,
            Checked = _joinButtonEnabled
        };
        _joinButtonItem.CheckedChanged += (_, _) =>
        {
            if (_joinButtonItem is null) return;
            _joinButtonEnabled = _joinButtonItem.Checked;
            SaveConfig();
            if (_enabled && !_isUpdating && _isConnected)
            {
                PushActivity();
            }
            SyncTrayUi();
        };

        _sessionTimerItem = new ToolStripMenuItem("Session Elapsed Time")
        {
            CheckOnClick = true,
            Checked = _useSessionTimestamp
        };
        _sessionTimerItem.CheckedChanged += (_, _) =>
        {
            if (_sessionTimerItem is null) return;
            _useSessionTimestamp = _sessionTimerItem.Checked;
            SaveConfig();
            if (_enabled && !_isUpdating && _isConnected)
            {
                PushActivity();
            }
            SyncTrayUi();
        };

        _startupItem = new ToolStripMenuItem("Start with Windows")
        {
            CheckOnClick = true,
            Checked = IsStartWithWindowsEnabled()
        };
        _startupItem.CheckedChanged += (_, _) =>
        {
            if (_startupItem is null) return;
            bool desired = _startupItem.Checked;
            if (!SetStartWithWindows(desired))
            {
                _startupItem.Checked = IsStartWithWindowsEnabled();
            }
        };

        _openConfigFolderItem = new ToolStripMenuItem("Open Config Folder");
        _openConfigFolderItem.Click += (_, _) => OpenConfigFolder();

        _updateItem = new ToolStripMenuItem("Check for Updates");
        _updateItem.Click += async (_, _) => await CheckForUpdatesAsync(manualCheck: true);

        var closeItem = new ToolStripMenuItem("Close");
        closeItem.Click += (_, _) =>
        {
            Cleanup();
            Application.Exit();
        };

        _contextMenu = new ContextMenuStrip();
        _contextMenu.Items.AddRange(new ToolStripItem[]
        {
            _versionItem,
            new ToolStripSeparator(),
            _statusItem,
            new ToolStripSeparator(),
            _creditItem,
            _openDiscordItem,
            new ToolStripSeparator(),
            _toggleItem,
            _refreshItem,
            _joinButtonItem,
            _sessionTimerItem,
            _startupItem,
            _openConfigFolderItem,
            _updateItem,
            new ToolStripSeparator(),
            closeItem
        });
    }

    private static void SyncTrayUi()
    {
        if (_trayIcon is null) return;

        void Apply()
        {
            string tip = GetCurrentTooltip();
            _trayIcon.Text = tip.Length > 127 ? tip[..127] : tip;

            if (_versionItem is not null)
                _versionItem.Text = GetVersionLabel();

            if (_statusItem is not null)
                _statusItem.Text = GetStatusLabel();

            if (_toggleItem is not null)
            {
                _toggleItem.Text = _enabled ? "Disable Rich Presence" : "Enable Rich Presence";
                _toggleItem.Enabled = !_isUpdating;
            }

            if (_refreshItem is not null)
            {
                _refreshItem.Enabled = !_isUpdating;
            }

            if (_joinButtonItem is not null)
            {
                _joinButtonItem.Checked = _joinButtonEnabled;
                _joinButtonItem.Enabled = !_isUpdating;
            }

            if (_sessionTimerItem is not null)
            {
                _sessionTimerItem.Checked = _useSessionTimestamp;
                _sessionTimerItem.Enabled = !_isUpdating;
            }

            if (_startupItem is not null)
            {
                _startupItem.Checked = IsStartWithWindowsEnabled();
                _startupItem.Enabled = !_isUpdating;
            }

            if (_updateItem is not null)
            {
                _updateItem.Enabled = !_isUpdating;
            }
        }

        if (_contextMenu is not null && _contextMenu.IsHandleCreated && _contextMenu.InvokeRequired)
        {
            _contextMenu.Invoke(Apply);
        }
        else
        {
            Apply();
        }
    }

    private static void ConnectRpc()
    {
        if (!_enabled || _isUpdating) return;

        try
        {
            _isConnected = false;

            if (_rpc is not null && !_rpc.IsDisposed)
            {
                _rpc.Dispose();
                _rpc = null;
            }

            _rpc = new DiscordRpcClient(ClientId);

            _rpc.OnReady += (_, _) =>
            {
                _isConnected = true;
                if (_enabled)
                {
                    PushActivity();
                }
                else
                {
                    _rpc?.ClearPresence();
                }
                SyncTrayUi();
            };

            _rpc.OnClose += (_, _) =>
            {
                _isConnected = false;
                SyncTrayUi();
            };

            _rpc.OnConnectionFailed += (_, _) =>
            {
                _isConnected = false;
                SyncTrayUi();
            };

            _rpc.OnError += (_, _) =>
            {
                _isConnected = false;
                SyncTrayUi();
            };

            _rpc.Initialize();
        }
        catch
        {
            _isConnected = false;
            SyncTrayUi();
        }
    }

    private static void PushActivity()
    {
        if (_rpc is null || _rpc.IsDisposed || !_enabled || !_isConnected) return;

        try
        {
            DateTime startTimestamp = _useSessionTimestamp ? SessionStartedAtUtc : ServerCreatedAtUtc;

            var presence = new RichPresence
            {
                Details = "💚 One Clan. One Family. 420.",
                State = "🌿 Stay High. Stay Loyal.",
                Timestamps = new Timestamps
                {
                    Start = startTimestamp
                },
                Assets = new Assets
                {
                    LargeImageKey = "420_clan",
                    LargeImageText = $"420 CLAN 🌿 💚 (v{GetCurrentVersionString()})"
                }
            };

            if (_joinButtonEnabled && !string.IsNullOrWhiteSpace(ButtonUrl))
            {
                presence.Buttons = new[]
                {
                    new DiscordRPC.Button
                    {
                        Label = ButtonLabel,
                        Url = ButtonUrl
                    }
                };
            }

            _rpc.SetPresence(presence);
        }
        catch
        {
            _isConnected = false;
            SyncTrayUi();
        }
    }

    private static void RefreshPresence()
    {
        if (_isUpdating) return;

        if (!_enabled)
        {
            SetPresenceEnabled(true);
            return;
        }

        ConnectRpc();
        SyncTrayUi();
    }

    private static void SetPresenceEnabled(bool nextState)
    {
        _enabled = nextState;
        SaveConfig();

        if (_enabled)
        {
            if (_rpc is null || _rpc.IsDisposed || !_isConnected)
            {
                ConnectRpc();
            }
            else
            {
                PushActivity();
            }
        }
        else
        {
            try
            {
                if (_rpc is not null && !_rpc.IsDisposed)
                {
                    _rpc.ClearPresence();
                }
            }
            catch
            {

            }
        }

        SyncTrayUi();
    }

    private static async Task CheckForUpdatesAsync(bool manualCheck)
    {
        if (_isUpdating)
        {
            if (manualCheck)
            {
                ShowTrayNotification("420 Clan Rich Presence", "An update is already in progress.");
            }
            return;
        }

        string? exePath = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(exePath) || !File.Exists(exePath))
        {
            if (manualCheck)
            {
                ShowTrayNotification(
                    "420 Clan Rich Presence",
                    "Could not determine the executable path to update.",
                    ToolTipIcon.Warning);
            }
            return;
        }

        try
        {
            string releaseApiUrl =
                $"https://api.github.com/repos/{GitHubOwner}/{GitHubRepo}/releases/latest";
            string json = await Http.GetStringAsync(releaseApiUrl);

            using JsonDocument doc = JsonDocument.Parse(json);
            JsonElement root = doc.RootElement;

            if (!root.TryGetProperty("tag_name", out JsonElement tagElement))
            {
                if (manualCheck)
                {
                    ShowTrayNotification(
                        "420 Clan Rich Presence",
                        "No published releases found on GitHub.",
                        ToolTipIcon.Info);
                }
                return;
            }

            string? latestTag = tagElement.GetString();
            if (string.IsNullOrWhiteSpace(latestTag))
            {
                if (manualCheck)
                {
                    ShowTrayNotification(
                        "420 Clan Rich Presence",
                        "Could not read the latest release tag.",
                        ToolTipIcon.Warning);
                }
                return;
            }

            string currentVersion = GetCurrentVersionString();
            if (!IsNewerVersion(latestTag, currentVersion))
            {
                if (manualCheck)
                {
                    ShowTrayNotification(
                        "420 Clan Rich Presence",
                        $"You're up to date (v{currentVersion}).",
                        ToolTipIcon.Info);
                }
                return;
            }

            if (!root.TryGetProperty("assets", out JsonElement assetsElement) ||
                assetsElement.ValueKind != JsonValueKind.Array)
            {
                if (manualCheck)
                {
                    ShowTrayNotification(
                        "420 Clan Rich Presence",
                        $"Release {latestTag} has no downloadable assets yet.",
                        ToolTipIcon.Warning);
                }
                return;
            }

            string? downloadUrl = null;
            foreach (JsonElement asset in assetsElement.EnumerateArray())
            {
                if (asset.TryGetProperty("name", out JsonElement nameEl) &&
                    string.Equals(nameEl.GetString(), AssetName, StringComparison.OrdinalIgnoreCase) &&
                    asset.TryGetProperty("browser_download_url", out JsonElement urlEl))
                {
                    downloadUrl = urlEl.GetString();
                    break;
                }
            }

            if (string.IsNullOrWhiteSpace(downloadUrl))
            {
                if (manualCheck)
                {
                    ShowTrayNotification(
                        "420 Clan Rich Presence",
                        $"Release {latestTag} does not include {AssetName}.",
                        ToolTipIcon.Warning);
                }
                return;
            }

            _isUpdating = true;
            SyncTrayUi();

            ShowTrayNotification(
                "420 Clan Rich Presence",
                $"Downloading update {latestTag}...",
                ToolTipIcon.Info);

            string? exeDir = Path.GetDirectoryName(exePath);
            if (string.IsNullOrWhiteSpace(exeDir)) return;

            string tempExePath = Path.Combine(exeDir, $"{AssetName}.new");

            await using (Stream remoteStream = await Http.GetStreamAsync(downloadUrl))
            await using (FileStream localStream = File.Create(tempExePath))
            {
                await remoteStream.CopyToAsync(localStream);
            }

            ApplyDownloadedExeAndRestart(tempExePath, exePath, exeDir);
        }
        catch
        {
            _isUpdating = false;
            SyncTrayUi();

            if (manualCheck)
            {
                ShowTrayNotification(
                    "420 Clan Rich Presence",
                    "Failed to check for updates. Please check your internet connection.",
                    ToolTipIcon.Warning);
            }
        }
    }

    private static bool IsNewerVersion(string latestTag, string currentVersion)
    {
        string cleanLatest = latestTag.Trim().TrimStart('v', 'V').Split('-')[0];
        string cleanCurrent = currentVersion.Trim().TrimStart('v', 'V').Split('-')[0];

        if (Version.TryParse(NormalizeVersion(cleanLatest), out Version? latestVer) &&
            Version.TryParse(NormalizeVersion(cleanCurrent), out Version? currentVer))
        {
            return latestVer > currentVer;
        }

        return false;
    }

    private static string NormalizeVersion(string ver)
    {
        string[] parts = ver.Split('.', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length switch
        {
            0 => "0.0.0.0",
            1 => $"{parts[0]}.0.0.0",
            2 => $"{parts[0]}.{parts[1]}.0.0",
            3 => $"{parts[0]}.{parts[1]}.{parts[2]}.0",
            _ => string.Join(".", parts.Take(4))
        };
    }

    private static void ApplyDownloadedExeAndRestart(string newExePath, string targetExePath, string exeDir)
    {
        string batPath = Path.Combine(exeDir, "_update_420_rpc.bat");
        string batContent = string.Join("\r\n", new[]
        {
            "@echo off",
            "setlocal",
            $"set \"TARGET={targetExePath}\"",
            $"set \"NEWEXE={newExePath}\"",
            ":waitloop",
            "timeout /t 1 /nobreak >nul",
            "move /y \"%NEWEXE%\" \"%TARGET%\" >nul 2>&1",
            "if errorlevel 1 goto waitloop",
            "start \"\" \"%TARGET%\"",
            "(goto) 2>nul & del \"%~f0\""
        });

        File.WriteAllText(batPath, batContent);

        var psi = new ProcessStartInfo
        {
            FileName = "cmd.exe",
            Arguments = $"/c \"{batPath}\"",
            UseShellExecute = false,
            CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden
        };

        Process.Start(psi);

        Cleanup();
        Application.Exit();
    }

    private static void Cleanup()
    {
        _presenceTimer?.Stop();
        _presenceTimer?.Dispose();
        _presenceTimer = null;

        _updateTimer?.Stop();
        _updateTimer?.Dispose();
        _updateTimer = null;

        try
        {
            if (_rpc is not null && !_rpc.IsDisposed)
            {
                _rpc.ClearPresence();
                _rpc.Dispose();
            }
        }
        catch
        {

        }
        finally
        {
            _rpc = null;
        }

        if (_trayIcon is not null)
        {
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
            _trayIcon = null;
        }

        _contextMenu?.Dispose();
        _contextMenu = null;

        if (_singleInstanceMutex is not null)
        {
            if (_ownsMutex)
            {
                try
                {
                    _singleInstanceMutex.ReleaseMutex();
                }
                catch
                {

                }
                _ownsMutex = false;
            }

            _singleInstanceMutex.Dispose();
            _singleInstanceMutex = null;
        }
    }
}
