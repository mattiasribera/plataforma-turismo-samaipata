import { useState, useEffect, useCallback, useMemo } from 'react';
import { Layout } from '../components/Layout';
import { api } from '../services/api-client';
import { isConfigLoading, getBaseUrl } from '../lib/api/config';
import { useAuthStore } from '../lib/api/useAuthStore';
import type { HealthReport } from '../types';
import {
  RefreshCw, CheckCircle, XCircle, AlertTriangle, Activity,
  Database, HardDrive, Cpu, Loader2, Server, Wifi, WifiOff,
  Globe, Zap, ExternalLink, Clock
} from 'lucide-react';

/**
 * Extrae el origen de la URL de la API para SignalR SSE.
 * Evita el bug de .replace('/api', '') que corrompe el hostname
 * (ej: "https://api.visita-samaipata.me" → "https://.visita-samaipata.me").
 */
function getApiOrigin(apiUrl: string): string {
  try {
    const url = new URL(apiUrl);
    return url.origin;
  } catch {
    return apiUrl.replace(/\/api$/, '');
  }
}

interface VercelDeployment {
  uid: string;
  name: string;
  state: string;
  createdAt: string;
  readyAt?: string;
  url?: string;
}

const STATUS_CONFIG: Record<string, { icon: typeof CheckCircle; color: string; bg: string; text: string; label: string; barColor: string }> = {
  Healthy:    { icon: CheckCircle,    color: 'text-emerald-500', bg: 'bg-emerald-500',   text: 'bg-emerald-50 border-emerald-200',   label: 'Saludable',  barColor: 'bg-emerald-500' },
  Unhealthy:  { icon: XCircle,        color: 'text-red-500',     bg: 'bg-red-500',       text: 'bg-red-50 border-red-200',           label: 'Crítico',    barColor: 'bg-red-500' },
  Degraded:   { icon: AlertTriangle,  color: 'text-amber-500',   bg: 'bg-amber-500',     text: 'bg-amber-50 border-amber-200',       label: 'Degradado',  barColor: 'bg-amber-500' },
};


const CHECK_ICONS: Record<string, typeof Database> = {
  postgresql: Database,
  memory: Cpu,
  processMemory: Server,
  diskStorage: HardDrive,
};

const CHECK_LABELS: Record<string, string> = {
  postgresql: 'Base de Datos',
  memory: 'Memoria RAM',
  processMemory: 'Memoria Proceso',
  diskStorage: 'Almacenamiento',
};

function StatusBadge({ status }: { status: string }) {
  const config = STATUS_CONFIG[status] ?? STATUS_CONFIG.Degraded;
  const Icon = config.icon;
  return (
    <div className={`inline-flex items-center gap-2 px-4 py-1.5 rounded-full border text-sm font-bold ${config.color} ${config.text}`}>
      <Icon size={16} />
      {config.label}
    </div>
  );
}

function UsageBar({ percent, status }: { percent: number; status: string }) {
  const config = STATUS_CONFIG[status] ?? STATUS_CONFIG.Degraded;
  const clampedPercent = Math.min(Math.max(percent, 0), 100);
  return (
    <div className="w-full bg-slate-200 rounded-full h-2.5 overflow-hidden">
      <div
        className={`h-full rounded-full transition-all duration-700 ${config.barColor}`}
        style={{ width: `${clampedPercent}%` }}
      />
    </div>
  );
}

function SystemCheckCard({ check }: { check: NonNullable<HealthReport['checks']>[number] }) {
  const Icon = CHECK_ICONS[check.name] ?? Activity;
  const config = STATUS_CONFIG[check.status] ?? STATUS_CONFIG.Degraded;
  const label = CHECK_LABELS[check.name] ?? check.name;
  const duration = check.duration ?? 0;
  const usage = check.usagePercent ?? 0;
  const unit = check.unit ?? '%';

  return (
    <div className={`rounded-2xl border p-6 space-y-5 transition-all hover:scale-[1.02] ${config.text} bg-gradient-to-br from-slate-800 to-slate-900 border-slate-700`}>
      <div className="flex items-center justify-between">
        <div className="flex items-center gap-3">
          <div className={`p-3 rounded-xl ${config.bg} bg-opacity-20`}>
            <Icon size={24} className={config.color} />
          </div>
          <div>
            <p className="font-bold text-slate-100 text-base">{label}</p>
            <p className="text-xs text-slate-500 font-medium uppercase tracking-wider">{config.label}</p>
          </div>
        </div>
        <div className={`w-3.5 h-3.5 rounded-full ${config.bg} shadow-lg animate-pulse`} style={{ boxShadow: `0 0 14px ${config.color}` }} />
      </div>

      {usage > 0 && (
        <div className="space-y-2">
          <div className="flex justify-between items-center">
            <span className="text-xs text-slate-500 font-semibold uppercase tracking-wider">Uso</span>
            <span className="text-sm font-bold text-slate-200">
              {unit === '%' ? `${usage.toFixed(1)}%` : `${usage.toFixed(0)} ${unit}`}
            </span>
          </div>
          <UsageBar percent={unit === '%' ? usage : 0} status={check.status} />
          {check.description && (
            <p className="text-xs text-slate-500 text-right">{check.description}</p>
          )}
        </div>
      )}

      <div className="flex justify-between items-center pt-1 border-t border-slate-700/50">
        <span className="text-xs text-slate-500 font-semibold uppercase tracking-wider">Tiempo respuesta</span>
        <span className="text-sm font-bold text-slate-300">{(duration).toFixed(1)}ms</span>
      </div>

      {check.exception && (
        <div className="p-3 bg-red-500/10 border border-red-500/20 rounded-xl">
          <p className="text-xs font-bold text-red-400 uppercase mb-1">Error</p>
          <p className="text-xs text-red-300">{check.exception}</p>
        </div>
      )}
    </div>
  );
}


function MapaCard() {
  const [status, setStatus] = useState<'checking' | 'ok' | 'error'>('checking');
  const [latency, setLatency] = useState<number | null>(null);

  const check = useCallback(async () => {
    const tilesBase = 'https://tile.openstreetmap.org';
    const start = performance.now();
    try {
      const res = await fetch(`${tilesBase}/0/0/0.png`, { method: 'HEAD', cache: 'no-store' });
      const ms = performance.now() - start;
      setLatency(Math.round(ms));
      setStatus(res.ok ? 'ok' : 'error');
    } catch {
      setLatency(null);
      setStatus('error');
    }
  }, []);

  useEffect(() => {
    check();
    const id = setInterval(check, 60_000);
    return () => clearInterval(id);
  }, [check]);

  const config = status === 'ok'
    ? { icon: Globe, color: 'text-emerald-400', bg: 'bg-emerald-500', label: 'Tiles OK' }
    : status === 'error'
      ? { icon: XCircle, color: 'text-red-400', bg: 'bg-red-500', label: 'Error' }
      : { icon: Loader2, color: 'text-amber-400', bg: 'bg-amber-500', label: 'Verificando' };

  const Icon = config.icon;

  return (
    <div className={`rounded-2xl border p-5 bg-gradient-to-br from-slate-800 to-slate-900 border-slate-700`}>
      <div className="flex items-center justify-between mb-4">
        <div className="flex items-center gap-3">
          <div className={`p-2.5 rounded-xl ${config.bg} bg-opacity-20`}>
            <Icon size={20} className={`${config.color} ${status === 'checking' ? 'animate-spin' : ''}`} />
          </div>
          <div>
            <p className="font-bold text-slate-100 text-sm">Mapa (Tiles)</p>
            <p className={`text-xs font-medium ${config.color}`}>{config.label}</p>
          </div>
        </div>
        <div className={`w-2.5 h-2.5 rounded-full ${config.bg} ${status === 'ok' ? 'animate-pulse' : ''}`}
          style={{ boxShadow: status === 'ok' ? `0 0 8px ${config.color}` : 'none' }}
        />
      </div>
      {latency !== null && (
        <div className="flex justify-between items-center">
          <span className="text-xs text-slate-500">Latencia tiles</span>
          <span className="text-xs font-bold text-slate-300">{latency}ms</span>
        </div>
      )}
    </div>
  );
}

function VercelCard() {
  const [deployment, setDeployment] = useState<VercelDeployment | null>(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    const apiBase = getApiOrigin(getBaseUrl());
    const connectHealth = () => {
      const es = new EventSource(`${apiBase}/hubs/health/negotiate?negotiateVersion=1`, { withCredentials: false });

      es.onmessage = (event) => {
        try {
          const msg = JSON.parse(event.data);
          if (msg.type === 1 && msg.payload?.vercelDeployment) {
            setDeployment(msg.payload.vercelDeployment as VercelDeployment);
          }
        } catch { /* ignore */ }
      };

      es.onerror = () => {
        es.close();
      };
    };

    connectHealth();

    const id = setInterval(async () => {
      try {
        const res = await fetch(`${getBaseUrl()}/health/webhooks/vercel`, {
          withCredentials: true,
        });
        if (res.ok) {
          const data = await res.json();
          if (data.deployment) setDeployment(data.deployment);
        }
      } catch { /* silent */ }
      setLoading(false);
    }, 300_000);

    return () => {
      clearInterval(id);
    };
  }, []);

  const stateConfig: Record<string, { label: string; color: string; bg: string }> = {
    READY:   { label: 'Ready',   color: 'text-emerald-400', bg: 'bg-emerald-500' },
    ERROR:   { label: 'Error',   color: 'text-red-400',     bg: 'bg-red-500' },
    BUILDING: { label: 'Build',  color: 'text-amber-400',  bg: 'bg-amber-500' },
    QUEUED:  { label: 'Queued',  color: 'text-slate-400',  bg: 'bg-slate-500' },
  };

  const state = stateConfig[deployment?.state ?? ''] ?? { label: deployment?.state ?? 'Desconocido', color: 'text-slate-400', bg: 'bg-slate-500' };

  return (
    <div className={`rounded-2xl border p-5 bg-gradient-to-br from-slate-800 to-slate-900 border-slate-700`}>
      <div className="flex items-center justify-between mb-4">
        <div className="flex items-center gap-3">
          <div className={`p-2.5 rounded-xl ${state.bg} bg-opacity-20`}>
            <Zap size={20} className={state.color} />
          </div>
          <div>
            <p className="font-bold text-slate-100 text-sm">Vercel</p>
            <p className={`text-xs font-medium ${state.color}`}>{state.label}</p>
          </div>
        </div>
        <div className={`w-2.5 h-2.5 rounded-full ${state.bg} ${deployment?.state === 'READY' ? 'animate-pulse' : ''}`}
          style={{ boxShadow: deployment?.state === 'READY' ? `0 0 8px ${state.color}` : 'none' }}
        />
      </div>

      {loading && !deployment && (
        <div className="space-y-2">
          <div className="h-4 w-24 bg-slate-700 rounded animate-pulse" />
          <div className="h-3 w-16 bg-slate-700 rounded animate-pulse" />
        </div>
      )}

      {deployment && (
        <div className="space-y-2">
          <div className="flex justify-between items-center">
            <span className="text-xs text-slate-500">Deploy</span>
            <span className="text-xs font-mono text-slate-300 font-bold">{deployment.uid.slice(0, 8)}…</span>
          </div>
          {deployment.readyAt && (
            <div className="flex justify-between items-center">
              <span className="text-xs text-slate-500">Hace</span>
              <span className="text-xs text-slate-400 flex items-center gap-1">
                <Clock className="w-3 h-3" />
                {getTimeAgo(new Date(deployment.readyAt))}
              </span>
            </div>
          )}
          {deployment.url && (
            <a
              href={`https://${deployment.url}`}
              target="_blank"
              rel="noopener noreferrer"
              className="flex items-center gap-1 text-xs text-emerald-400 hover:text-emerald-300 mt-1"
            >
              Ver sitio <ExternalLink className="w-3 h-3" />
            </a>
          )}
        </div>
      )}
    </div>
  );
}

function getTimeAgo(date: Date): string {
  const seconds = Math.floor((Date.now() - date.getTime()) / 1000);
  if (seconds < 60) return 'menos de 1m';
  if (seconds < 3600) return `${Math.floor(seconds / 60)}m`;
  if (seconds < 86400) return `${Math.floor(seconds / 3600)}h`;
  return `${Math.floor(seconds / 86400)}d`;
}

function isHealthReport(value: unknown): value is HealthReport {
  return typeof value === 'object' && value !== null
    && Array.isArray((value as { checks?: unknown }).checks)
    && typeof (value as { status?: unknown }).status === 'string';
}

export function HealthDashboard() {
  // Only SuperAdmin can read the detailed report (memory, disk, ABC errors); other roles get statuses only.
  const isSuperAdmin = useAuthStore((state) => state.user?.rol === 'SuperAdmin');
  const [report, setReport] = useState<HealthReport | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [lastRefresh, setLastRefresh] = useState<Date>(new Date());
  const [configReady, setConfigReady] = useState(false);

  useEffect(() => {
    if (!isConfigLoading()) {
      setConfigReady(true);
    } else {
      const checkConfig = setInterval(() => {
        if (!isConfigLoading()) {
          setConfigReady(true);
          clearInterval(checkConfig);
        }
      }, 100);
      return () => clearInterval(checkConfig);
    }
  }, []);

  const fetchHealth = useCallback(async () => {
    if (!configReady) return;
    setLoading(true);
    setError(null);
    try {
      const data = isSuperAdmin ? await api.getDetailedHealth() : await api.getHealth();
      setReport(data);
      setLastRefresh(new Date());
    } catch (err) {
      // Both endpoints answer 503 with the full report when a check is Unhealthy: show it instead of only the error.
      const body = (err as { response?: { data?: unknown } }).response?.data;
      if (isHealthReport(body)) {
        setReport(body);
        setLastRefresh(new Date());
      } else {
        setError(err instanceof Error ? err.message : 'Error al obtener el estado del sistema');
      }
    } finally {
      setLoading(false);
    }
  }, [configReady, isSuperAdmin]);

  useEffect(() => {
    if (configReady) {
      fetchHealth();
      const interval = setInterval(fetchHealth, 30_000);
      return () => clearInterval(interval);
    }
  }, [configReady, fetchHealth]);

  const globalConfig = STATUS_CONFIG[report?.status ?? 'Healthy'] ?? STATUS_CONFIG.Degraded;
  const GlobalIcon = globalConfig.icon;
  const totalDuration = report?.totalDuration ?? 0;

  return (
    <Layout>
      <div className="space-y-8">
        <div className="flex items-center justify-between">
          <div>
            <h1 className="text-3xl font-bold text-slate-100 flex items-center gap-3">
              <Activity className="text-emerald-400" size={28} />
              Estado del Sistema
            </h1>
            <p className="text-slate-400 text-sm mt-1">
              Monitoreo en tiempo real · Última actualización: {lastRefresh.toLocaleTimeString()}
            </p>
          </div>
          <button
            onClick={fetchHealth}
            disabled={loading}
            className="flex items-center gap-2 px-4 py-2 bg-slate-800 border border-slate-700 rounded-xl text-slate-300 hover:bg-slate-700 transition-colors"
          >
            {loading ? <Loader2 size={16} className="animate-spin" /> : <RefreshCw size={16} />}
            Refrescar
          </button>
        </div>

        {/* Global Status Banner */}
        <div className={`relative overflow-hidden rounded-3xl border p-8 ${globalConfig.text} bg-gradient-to-br from-slate-800 to-slate-900`}>
          <div className="absolute -top-8 -right-8 w-48 h-48 rounded-full opacity-10 blur-3xl" style={{ background: globalConfig.bg }} />
          <div className="relative flex items-center gap-6">
            <div className={`p-5 rounded-2xl ${globalConfig.bg} bg-opacity-20`}>
              <GlobalIcon size={56} className={globalConfig.color} />
            </div>
            <div className="flex-1">
              <div className="flex items-center gap-3 mb-2">
                <StatusBadge status={report?.status ?? 'Healthy'} />
              </div>
              <h2 className="text-4xl font-black text-slate-100">
                {report?.status === 'Healthy' ? 'Servicios del Ecosistema' : 'Atención requerida'}
              </h2>
              {report && (
                <p className="text-slate-400 text-sm mt-1">
                  Verificación completada en <strong className="text-slate-300">{totalDuration.toFixed(1)}ms</strong>
                </p>
              )}
              {report && !isSuperAdmin && (
                <p className="text-slate-500 text-xs mt-1">
                  Vista resumida: el detalle de cada servicio solo está disponible para SuperAdmin.
                </p>
              )}
            </div>
          </div>
        </div>

        {/* Real-time cards */}
        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-4">
          <MapaCard />
        </div>

        {error && (
          <div className="p-6 bg-red-500/10 border border-red-500/20 rounded-2xl text-red-400 flex items-center gap-3">
            <XCircle size={20} />
            <span className="font-medium">{error}</span>
          </div>
        )}

        {report && report.checks.length > 0 && (
          <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-5">
            {report.checks.map((check) => (
              <SystemCheckCard key={check.name} check={check} />
            ))}
          </div>
        )}

        {loading && !report && (
          <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-5">
            {[1, 2, 3].map((i) => (
              <div key={i} className="h-48 rounded-2xl border border-slate-700 bg-slate-800/50 animate-pulse" />
            ))}
          </div>
        )}
      </div>
    </Layout>
  );
}
