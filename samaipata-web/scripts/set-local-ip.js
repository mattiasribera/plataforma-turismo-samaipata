const fs = require('fs');
const path = require('path');
const os = require('os');

function getLocalIPv4() {
  const interfaces = os.networkInterfaces();
  for (const name of Object.keys(interfaces)) {
    for (const iface of interfaces[name]) {
      if (iface.family === 'IPv4' && !iface.internal) {
        const ip = iface.address;
        if (ip !== '127.0.0.1' && (ip.startsWith('192.168.') || ip.startsWith('10.') || ip.startsWith('172.'))) {
          return ip;
        }
      }
    }
  }
  return null;
}

const ip = getLocalIPv4();
if (!ip) {
  console.log('[set-local-ip] No local IP found, skipping (likely running in Docker)');
  process.exit(0);
}

const apiUrl = 'http://' + ip + ':50629/api';

const webEnvPath = path.join(__dirname, '..', '.env.local');

// Skip if NEXT_PUBLIC_API_URL is already set as env var (Docker/CI)
if (process.env.NEXT_PUBLIC_API_URL) {
  console.log('[set-local-ip] NEXT_PUBLIC_API_URL already set, skipping local config');
  process.exit(0);
}
let webEnvContent = fs.existsSync(webEnvPath) ? fs.readFileSync(webEnvPath, 'utf-8') : '';

const updates = [
  { key: 'NEXT_PUBLIC_API_URL', value: apiUrl },
  { key: 'LOCAL_IP', value: ip },
];

for (const u of updates) {
  const line = u.key + '=' + u.value;
  const pattern = new RegExp('^' + u.key + '=.*', 'gm');
  if (pattern.test(webEnvContent)) {
    webEnvContent = webEnvContent.replace(pattern, line);
  } else {
    webEnvContent += (webEnvContent && !webEnvContent.endsWith('\n') ? '\n' : '') + line + '\n';
  }
}

fs.writeFileSync(webEnvPath, webEnvContent.replace(/\r\n/g, '\n'));

const apiEnvPath = path.join(__dirname, '..', '..', 'Samaipata.API', 'Properties', '.env');
try {
  const apiEnvContent = ('LOCAL_IP=' + ip + '\nASPNETCORE_ENVIRONMENT=Development').replace(/\r\n/g, '\n');
  fs.writeFileSync(apiEnvPath, apiEnvContent);
  console.log('[set-local-ip] API CORS .env escrito: LOCAL_IP=' + ip);
} catch (e) {
  console.log('[set-local-ip] Skipping API .env write (path not accessible): ' + e.message);
}

console.log('[set-local-ip] NEXT_PUBLIC_API_URL=' + apiUrl);
console.log('[set-local-ip] API CORS .env escrito: LOCAL_IP=' + ip);
