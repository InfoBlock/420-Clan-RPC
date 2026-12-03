using System.Net.Http.Headers;
using System.Reflection;
using System.Text.Json;
using DiscordRPC;

namespace ClanRpc420;

internal static class Program
{
    private const string ClientId = "1540293363889217577";
    private const string ButtonLabel = "Join 420 Clan";
    private const string ButtonUrl = "https://discord.com/invite/Eh6weTmxfW";

    // GitHub Release settings
    private const string GitHubOwner = "InfoBlock";
    private const string GitHubRepo = "420-discord-rpc";
    private const string AssetName = "420-clan-rpc.exe";

    // Exact server creation time: August 24, 2026 at 6:58 PM Berlin Time (CEST, UTC+2)
    private static readonly DateTime ServerCreatedAtUtc =
        DateTimeOffset.Parse("2026-08-24T18:58:00+02:00").UtcDateTime;

    private static readonly Dictionary<string, string> Tooltips = new()
    {
        ["connected"] = "420 Clan Rich Presence - Connected",
        ["disabled"] = "420 Clan Rich Presence - Disabled",
        ["disconnected"] = "420 Clan Rich Presence - Disconnected",
        ["updating"] = "420 Clan Rich Presence - Updating..."
    };

    private static readonly HttpClient Http = CreateHttpClient();

    private static NotifyIcon? _trayIcon;
    private static ContextMenuStrip? _contextMenu;
    private static ToolStripMenuItem? _statusItem;
    private static ToolStripMenuItem? _toggleItem;
    private static ToolStripMenuItem? _updateItem;
    private static System.Windows.Forms.Timer? _presenceTimer;
    private static System.Windows.Forms.Timer? _updateTimer;

    private static DiscordRpcClient? _rpc;
    private static bool _enabled = true;
    private static bool _isConnected;
    private static bool _isUpdating;

    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        _trayIcon = new NotifyIcon
        {
            Icon = LoadTrayIcon(),
            Text = GetCurrentTooltip(),
            Visible = true
        };

        BuildContextMenu();
        _trayIcon.ContextMenuStrip = _contextMenu;

        ConnectRpc();

        _presenceTimer = new System.Windows.Forms.Timer { Interval = 15_000 };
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

        _updateTimer = new System.Windows.Forms.Timer { Interval = 30 * 60 * 1000 };
        _updateTimer.Tick += async (_, _) => await CheckForUpdatesAsync();
        _updateTimer.Start();

        _ = CheckForUpdatesAsync();

        Application.ApplicationExit += (_, _) => Cleanup();
        Application.Run();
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
            string exePath = Environment.ProcessPath ?? Assembly.GetExecutingAssembly().Location;
            Icon? extracted = Icon.ExtractAssociatedIcon(exePath);
            if (extracted is not null)
            {
                return extracted;
            }
        }
        catch
        {
            // Fall back to default application icon
        }

        return SystemIcons.Application;
    }

    private static string GetCurrentVersionString()
    {
        var ver = Assembly.GetExecutingAssembly().GetName().Version;
        if (ver is null) return "1.0.0";
        return $"{ver.Major}.{ver.Minor}.{ver.Build}";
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
        _statusItem = new ToolStripMenuItem(GetStatusLabel())
        {
            Enabled = false
        };

        _toggleItem = new ToolStripMenuItem(_enabled ? "Disable Rich Presence" : "Enable Rich Presence");
        _toggleItem.Click += (_, _) => SetPresenceEnabled(!_enabled);

        _updateItem = new ToolStripMenuItem("Check for Updates");
        _updateItem.Click += async (_, _) => await CheckForUpdatesAsync();

        var closeItem = new ToolStripMenuItem("Close");
        closeItem.Click += (_, _) =>
        {
            Cleanup();
            Application.Exit();
        };

        _contextMenu = new ContextMenuStrip();
        _contextMenu.Items.AddRange(new ToolStripItem[]
        {
            _statusItem,
            _toggleItem,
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
            // Windows NotifyIcon Text has a 127-character limit
            _trayIcon.Text = tip.Length > 127 ? tip[..127] : tip;

            if (_statusItem is not null)
                _statusItem.Text = GetStatusLabel();

            if (_toggleItem is not null)
            {
                _toggleItem.Text = _enabled ? "Disable Rich Presence" : "Enable Rich Presence";
                _toggleItem.Enabled = !_isUpdating;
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
            if (_rpc is not null && !_rpc.IsDisposed)
            {
                _rpc.Dispose();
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
                    _rpc.ClearPresence();
                }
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
            _rpc.SetPresence(new RichPresence
            {
                Details = "💚 One Clan. One Family. 420.",
                State = "🌿 Stay High. Stay Loyal.",
                Timestamps = new Timestamps
                {
                    Start = ServerCreatedAtUtc
                },
                Assets = new Assets
                {
                    LargeImageKey = "420_clan",
                    LargeImageText = "420 CLAN 🌿 💚"
                },
                Buttons = new[]
                {
                    new DiscordRPC.Button
                    {
                        Label = ButtonLabel,
                        Url = ButtonUrl
                    }
                }
            });
        }
        catch
        {
            _isConnected = false;
            SyncTrayUi();
        }
    }

    private static void SetPresenceEnabled(bool nextState)
    {
        _enabled = nextState;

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
                _rpc?.ClearPresence();
            }
            catch
            {
                // Ignore clear errors when disconnected
            }
        }

        SyncTrayUi();
    }

    private static async Task CheckForUpdatesAsync()
    {
        if (_isUpdating) return;

        string? exePath = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(exePath) || !File.Exists(exePath)) return;

        try
        {
            string releaseApiUrl =
                $"https://api.github.com/repos/{GitHubOwner}/{GitHubRepo}/releases/latest";
            string json = await Http.GetStringAsync(releaseApiUrl);

            using JsonDocument doc = JsonDocument.Parse(json);
            JsonElement root = doc.RootElement;

            if (!root.TryGetProperty("tag_name", out JsonElement tagElement)) return;
            string? latestTag = tagElement.GetString();
            if (string.IsNullOrWhiteSpace(latestTag)) return;

            if (!IsNewerVersion(latestTag, GetCurrentVersionString())) return;

            if (!root.TryGetProperty("assets", out JsonElement assetsElement) ||
                assetsElement.ValueKind != JsonValueKind.Array) return;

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

            if (string.IsNullOrWhiteSpace(downloadUrl)) return;

            _isUpdating = true;
            SyncTrayUi();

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

        var psi = new System.Diagnostics.ProcessStartInfo
        {
            FileName = "cmd.exe",
            Arguments = $"/c \"{batPath}\"",
            UseShellExecute = false,
            CreateNoWindow = true,
            WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden
        };

        System.Diagnostics.Process.Start(psi);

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
            // Ignore RPC cleanup errors on exit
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
    }
}