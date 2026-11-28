import { useState } from 'react';
import { Layout } from '../components/Layout';
import { BarChart3, ExternalLink, RefreshCw } from 'lucide-react';
import { getGrafanaUrl } from '../lib/api/config';

const DASHBOARDS = [
  {
    uid: 'api-health',
    title: 'API Health & Performance',
    description: 'Request rate, latency, errors, .NET runtime',
    icon: '🩺',
  },
  {
    uid: 'carretera-cache',
    title: 'Carretera, Cache & DB',
    description: 'Road status, Redis hit rate, PostgreSQL, failed searches',
    icon: '🛣️',
  },
];

export function MonitoreoPage() {
  const [refreshKey, setRefreshKey] = useState(0);
  const grafanaUrl = getGrafanaUrl();

  return (
    <Layout>
      <div className="space-y-6">
        {/* Header */}
        <div className="flex items-start justify-between">
          <div>
            <h1 className="text-2xl font-bold text-slate-100 flex items-center gap-3">
              <BarChart3 className="w-7 h-7 text-emerald-400" />
              Centro de Monitoreo
            </h1>
            <p className="text-sm text-slate-400 mt-1">
              Dashboards de Grafana — métricas en tiempo real de Samaipata
            </p>
          </div>
          <div className="flex items-center gap-3">
            <button
              onClick={() => setRefreshKey(k => k + 1)}
              className="p-2 rounded-lg hover:bg-slate-700 text-slate-400 hover:text-white transition-colors"
              title="Recargar"
            >
              <RefreshCw className="w-4 h-4" />
            </button>
          </div>
        </div>

        {/* Dashboards */}
        <div className="space-y-8">
          {DASHBOARDS.map((db) => (
              <div key={db.uid} className="space-y-3">
                {/* Dashboard header */}
                <div className="flex items-center justify-between">
                  <div className="flex items-center gap-3">
                    <span className="text-2xl">{db.icon}</span>
                    <div>
                      <h2 className="text-lg font-bold text-slate-100">{db.title}</h2>
                      <p className="text-xs text-slate-500">{db.description}</p>
                    </div>
                  </div>
                  <a
                    href={`${grafanaUrl}/d/${db.uid}`}
                    target="_blank"
                    rel="noopener noreferrer"
                    className="flex items-center gap-1.5 px-3 py-1.5 rounded-lg text-xs font-bold text-slate-400 hover:text-white hover:bg-slate-700 transition-colors"
                  >
                    Abrir en Grafana <ExternalLink className="w-3 h-3" />
                  </a>
                </div>

                {/* iframe */}
                <div className="relative w-full rounded-2xl overflow-hidden border border-slate-700 bg-slate-900" style={{ height: '600px' }}>
                  <iframe
                    key={refreshKey}
                    src={`${grafanaUrl}/d/${db.uid}?kiosk=1&theme=dark&orgId=1`}
                    className="w-full h-full border-0"
                    title={db.title}
                    allow="fullscreen"
                    loading="lazy"
                  />
                </div>
              </div>
            ))}
          </div>
      </div>
    </Layout>
  );
}
