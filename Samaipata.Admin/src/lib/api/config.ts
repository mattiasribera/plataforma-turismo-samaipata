interface ApiConfig {
  api: {
    baseUrl: string;
    signalR: {
      carretera: string;
      live: string;
    };
    grafana?: string;
  };
}

const defaultBaseUrl = (import.meta.env.VITE_API_URL || '/api') as string;

/** Resuelve el puerto de la API según el protocolo: HTTPS → 50630, HTTP → 50629 */
function getApiPort(): string {
  try {
    return window.location.protocol === 'https:' ? '50630' : '50629';
  } catch {
    return '50629';
  }
}

/**
 * Construye URL de SignalR con puerto API correcto.
 * Usa URL API nativa para robustez.
 */
function buildSignalRUrl(_baseUrl: string, hubName: string): string {
  let signalRUrl: string;
  try {
    const url = new URL(window.location.href);
    url.port = '';
    url.pathname = `/hubs/${hubName}`;
    signalRUrl = url.origin + url.pathname;
  } catch {
    signalRUrl = `/hubs/${hubName}`;
  }
  if (import.meta.env.DEV) console.log('[SignalR] Built URL:', signalRUrl, '| hostname:', window.location.hostname);
  return signalRUrl;
}

let configCache: ApiConfig | null = null;
let configPromise: Promise<ApiConfig> | null = null;

async function loadConfig(): Promise<ApiConfig> {
  if (configCache) {
    return configCache;
  }

  if (configPromise) {
    return configPromise;
  }

  configPromise = fetch('/config/api-config.json')
    .then(response => {
      if (!response.ok) {
        throw new Error('No se pudo cargar la configuración');
      }
      return response.json();
    })
    .then(data => {
      configCache = data;
      return data;
    })
    .catch(err => {
      if (import.meta.env.DEV) console.warn('Usando configuración por defecto:', err);
      const defaultConfig: ApiConfig = {
        api: {
          baseUrl: defaultBaseUrl,
          signalR: {
            carretera: buildSignalRUrl(defaultBaseUrl, 'carretera'),
            live: buildSignalRUrl(defaultBaseUrl, 'live'),
          },
        },
      };
      configCache = defaultConfig;
      return defaultConfig;
    });

  return configPromise;
}

export async function getApiConfig(): Promise<ApiConfig> {
  return loadConfig();
}

export function getBaseUrl(): string {
  if (configCache?.api.baseUrl) return configCache.api.baseUrl;
  // Fallback: construir URL desde el hostname del navegador
  try {
    const url = new URL(window.location.href);
    url.port = getApiPort();
    url.pathname = '/api';
    return url.origin + url.pathname;
  } catch {
    return defaultBaseUrl;
  }
}

export function getSignalRCarretera(): string {
  return configCache?.api.signalR.carretera || buildSignalRUrl(defaultBaseUrl, 'carretera');
}

export function getSignalRLive(): string {
  return configCache?.api.signalR.live || buildSignalRUrl(defaultBaseUrl, 'live');
}

export function getGrafanaUrl(): string {
  const fromConfig = configCache?.api.grafana;
  if (fromConfig) return fromConfig;
  try {
    return `http://${window.location.hostname}:3100`;
  } catch {
    return import.meta.env.VITE_GRAFANA_URL || 'http://localhost:3100';
  }
}

export function isConfigLoading(): boolean {
  return configPromise !== null && configCache === null;
}

// Iniciar carga de configuración al importar el módulo (antes del render)
// para que getBaseUrl() tenga el valor correcto cuando se haga la primera petición
loadConfig();
