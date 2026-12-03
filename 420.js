const path = require('path');
const fs = require('fs');
const https = require('https');
const { spawn } = require('child_process');
const RPC = require('discord-rpc');
const SysTray = require('systray2').default;
const pkgInfo = require('./package.json');

const clientId = '1540293363889217577';

const TOOLTIPS = new Map([
  ['connected', '420 Clan Rich Presence - Connected'],
  ['disabled', '420 Clan Rich Presence - Disabled'],
  ['disconnected', '420 Clan Rich Presence - Disconnected'],
  ['updating', '420 Clan Rich Presence - Updating...'],
]);

// Exact server creation time: August 24, 2026 at 6:58 PM Berlin Time (CEST, UTC+2)
const SERVER_CREATED_AT = new Date('2026-08-24T18:58:00+02:00');

// RPC Button config (Discord requires valid http/https URLs; max 2 buttons)
const RPC_BUTTONS = [
  {
    label: 'Join 420 Clan',
    url: 'https://discord.com/invite/Eh6weTmxfW',
  },
];

// GitHub Release settings
const GITHUB_OWNER = 'InfoBlock';
const GITHUB_REPO = '420-discord-rpc';
const ASSET_NAME = '420-clan-rpc.exe';
const CURRENT_VERSION = pkgInfo.version || '1.0.0';

// Resolve icon path both in dev mode and inside a pkg executable
const iconPath = path.join(__dirname, 'logo.ico');
const iconBase64 = fs.existsSync(iconPath)
  ? fs.readFileSync(iconPath).toString('base64')
  : '';

RPC.register(clientId);

let rpc = null;
let enabled = true;
let isConnected = false;
let isConnecting = false;
let isUpdating = false;
let systray = null;
let trayReady = false;

// Prevent unhandled IPC socket EOF/EPIPE errors from crashing the tray app
process.on('uncaughtException', (err) => {
  if (err && (err.code === 'EOF' || err.code === 'EPIPE' || err.code === 'ECONNRESET')) {
    isConnecting = false;
    isConnected = false;
    rpc = null;
    syncTrayUI();
    return;
  }
  console.error('Uncaught exception:', err);
});

process.on('unhandledRejection', (reason) => {
  console.error('Unhandled rejection:', reason);
});

function parseSemver(ver) {
  return String(ver || '0.0.0')
    .replace(/^v/i, '')
    .split('.')
    .map((n) => parseInt(n, 10) || 0);
}

function isNewerVersion(latestTag, currentVer) {
  const latest = parseSemver(latestTag);
  const current = parseSemver(currentVer);
  const len = Math.max(latest.length, current.length);

  for (let i = 0; i < len; i++) {
    const a = latest[i] || 0;
    const b = current[i] || 0;
    if (a > b) return true;
    if (a < b) return false;
  }
  return false;
}

function fetchJson(url) {
  return new Promise((resolve, reject) => {
    const req = https.get(
      url,
      {
        headers: {
          'User-Agent': `${GITHUB_REPO}-updater`,
          Accept: 'application/vnd.github+json',
        },
      },
      (res) => {
        if (res.statusCode >= 300 && res.statusCode < 400 && res.headers.location) {
          return fetchJson(res.headers.location).then(resolve).catch(reject);
        }
        if (res.statusCode !== 200) {
          res.resume();
          return reject(new Error(`HTTP ${res.statusCode}`));
        }
        let raw = '';
        res.on('data', (chunk) => (raw += chunk));
        res.on('end', () => {
          try {
            resolve(JSON.parse(raw));
          } catch (err) {
            reject(err);
          }
        });
      }
    );
    req.on('error', reject);
  });
}

function downloadFile(url, destPath) {
  return new Promise((resolve, reject) => {
    const req = https.get(
      url,
      {
        headers: {
          'User-Agent': `${GITHUB_REPO}-updater`,
          Accept: 'application/octet-stream',
        },
      },
      (res) => {
        if (res.statusCode >= 300 && res.statusCode < 400 && res.headers.location) {
          return downloadFile(res.headers.location, destPath).then(resolve).catch(reject);
        }
        if (res.statusCode !== 200) {
          res.resume();
          return reject(new Error(`Download failed with HTTP ${res.statusCode}`));
        }
        const fileStream = fs.createWriteStream(destPath);
        res.pipe(fileStream);
        fileStream.on('finish', () => fileStream.close(resolve));
        fileStream.on('error', (err) => {
          fs.unlink(destPath, () => reject(err));
        });
      }
    );
    req.on('error', reject);
  });
}

function applyDownloadedExeAndRestart(newExePath, targetExePath) {
  const batPath = path.join(path.dirname(targetExePath), '_update_420_rpc.bat');
  const batContent = [
    '@echo off',
    'setlocal',
    'set "TARGET=' + targetExePath + '"',
    'set "NEWEXE=' + newExePath + '"',
    ':waitloop',
    'timeout /t 1 /nobreak >nul',
    'move /y "%NEWEXE%" "%TARGET%" >nul 2>&1',
    'if errorlevel 1 goto waitloop',
    'start "" "%TARGET%"',
    '(goto) 2>nul & del "%~f0"',
  ].join('\r\n');

  fs.writeFileSync(batPath, batContent, 'utf8');

  const updaterProc = spawn('cmd.exe', ['/c', batPath], {
    detached: true,
    stdio: 'ignore',
    windowsHide: true,
  });
  updaterProc.unref();

  cleanupAndExit();
}

async function checkForUpdates() {
  if (!process.pkg || process.platform !== 'win32' || isUpdating) return;
  if (GITHUB_OWNER === 'YOUR_GITHUB_USERNAME' || GITHUB_REPO === 'YOUR_REPO_NAME') return;

  try {
    const apiUrl = `https://api.github.com/repos/${GITHUB_OWNER}/${GITHUB_REPO}/releases/latest`;
    const release = await fetchJson(apiUrl);
    if (!release || !release.tag_name) return;

    if (!isNewerVersion(release.tag_name, CURRENT_VERSION)) return;

    const asset = Array.isArray(release.assets)
      ? release.assets.find((a) => a.name === ASSET_NAME)
      : null;
    if (!asset || !asset.browser_download_url) return;

    isUpdating = true;
    syncTrayUI();

    const targetExePath = process.execPath;
    const tempExePath = path.join(path.dirname(targetExePath), `${ASSET_NAME}.new`);

    await downloadFile(asset.browser_download_url, tempExePath);
    applyDownloadedExeAndRestart(tempExePath, targetExePath);
  } catch (err) {
    isUpdating = false;
    console.error('Auto-update check failed:', err.message || err);
    syncTrayUI();
  }
}

function getStatusLabel() {
  if (isUpdating) return 'Status: Updating...';
  if (!enabled) return 'Status: Disabled';
  return isConnected ? 'Status: Connected' : 'Status: Disconnected';
}

function getCurrentTooltip() {
  if (isUpdating) return TOOLTIPS.get('updating');
  if (!enabled) return TOOLTIPS.get('disabled');
  return isConnected ? TOOLTIPS.get('connected') : TOOLTIPS.get('disconnected');
}

function attachSocketErrorGuard(client) {
  const socket = client && client.transport && client.transport.socket;
  if (socket && typeof socket.on === 'function' && !socket._420ErrorGuarded) {
    socket._420ErrorGuarded = true;
    socket.on('error', () => {
      isConnecting = false;
      isConnected = false;
      if (rpc === client) {
        rpc = null;
      }
      syncTrayUI();
    });
  }
}

function connectRpc() {
  if (isConnected || isConnecting || !enabled) return;
  isConnecting = true;

  const client = new RPC.Client({ transport: 'ipc' });

  client.on('ready', () => {
    attachSocketErrorGuard(client);
    isConnecting = false;
    isConnected = true;
    rpc = client;

    if (!enabled) {
      client.clearActivity().catch(() => {});
    } else {
      pushActivity(client);
    }
    syncTrayUI();
  });

  client.on('disconnected', () => {
    isConnecting = false;
    isConnected = false;
    if (rpc === client) {
      rpc = null;
    }
    syncTrayUI();
  });

  const loginPromise = client.login({ clientId });
  attachSocketErrorGuard(client);

  // Socket is sometimes created slightly after login() is invoked
  setImmediate(() => attachSocketErrorGuard(client));

  loginPromise.catch((err) => {
    attachSocketErrorGuard(client);
    isConnecting = false;
    isConnected = false;
    if (rpc === client) {
      rpc = null;
    }
    console.error('Discord RPC login failed:', err && err.message ? err.message : err);
    syncTrayUI();
  });
}

function pushActivity(client = rpc) {
  if (!client || !enabled || !isConnected) return;
  if (!client.transport || !client.transport.socket || client.transport.socket.destroyed) {
    isConnected = false;
    rpc = null;
    syncTrayUI();
    return;
  }

  attachSocketErrorGuard(client);

  client
    .setActivity({
      details: '💚 One Clan. One Family. 420.',
      state: '🌿 Stay High. Stay Loyal.',
      startTimestamp: SERVER_CREATED_AT,
      largeImageKey: '420_clan',
      largeImageText: '420 CLAN 🌿 💚',
      buttons: RPC_BUTTONS,
      instance: false,
    })
    .catch(() => {
      isConnected = false;
      rpc = null;
      syncTrayUI();
    });
}

async function setPresenceEnabled(nextState) {
  enabled = nextState;

  if (enabled) {
    if (!rpc || !isConnected) {
      connectRpc();
    } else {
      pushActivity(rpc);
    }
  } else if (rpc && isConnected) {
    try {
      await rpc.clearActivity();
    } catch (_) {}
  }

  syncTrayUI();
}

async function cleanupAndExit() {
  if (rpc) {
    try {
      await rpc.clearActivity();
      await rpc.destroy();
    } catch (_) {}
  }
  if (systray) {
    try {
      systray.kill(false);
    } catch (_) {}
  }
  process.exit(0);
}

function getMenuItems() {
  return [
    {
      title: getStatusLabel(),
      tooltip: getStatusLabel(),
      checked: false,
      enabled: false,
    },
    {
      title: enabled ? 'Disable Rich Presence' : 'Enable Rich Presence',
      tooltip: enabled ? 'Pause Discord status' : 'Resume Discord status',
      checked: false,
      enabled: !isUpdating,
      click: () => setPresenceEnabled(!enabled),
    },
    {
      title: 'Check for Updates',
      tooltip: 'Check GitHub for a newer version',
      checked: false,
      enabled: !isUpdating,
      click: () => checkForUpdates(),
    },
    SysTray.separator,
    {
      title: 'Close',
      tooltip: 'Close application',
      checked: false,
      enabled: true,
      click: () => cleanupAndExit(),
    },
  ];
}

function canSendTrayAction() {
  return Boolean(trayReady && systray && systray._process && systray._process.stdin);
}

function syncTrayUI() {
  if (!canSendTrayAction()) return;

  try {
    systray.sendAction({
      type: 'update-item',
      item: {
        icon: iconBase64,
        title: '',
        tooltip: getCurrentTooltip(),
        checked: false,
        enabled: true,
      },
      seq_id: 0,
    });

    const items = getMenuItems();
    items.forEach((item, index) => {
      if (item === SysTray.separator) return;
      systray.sendAction({
        type: 'update-item',
        item,
        seq_id: index + 1,
      });
    });
  } catch (err) {
    console.error('Tray update error:', err.message || err);
  }
}

systray = new SysTray({
  menu: {
    icon: iconBase64,
    title: '',
    tooltip: getCurrentTooltip(),
    items: getMenuItems(),
  },
  debug: false,
  copyDir: true,
});

systray.onClick((action) => {
  const matched = getMenuItems()[action.seq_id - 1];
  if (matched && matched.enabled && typeof matched.click === 'function') {
    matched.click();
  }
});

systray
  .ready()
  .then(() => {
    trayReady = true;
    syncTrayUI();
    connectRpc();
  })
  .catch((err) => {
    console.error('Failed to start system tray:', err);
    connectRpc();
  });

// Reconnect automatically if Discord wasn't open yet, or refresh activity every 15s
setInterval(() => {
  if (!enabled) return;
  if (!isConnected) {
    connectRpc();
  } else {
    pushActivity(rpc);
  }
}, 15000);

// Check on launch and every 30 minutes
checkForUpdates();
setInterval(() => {
  checkForUpdates();
}, 30 * 60 * 1000);