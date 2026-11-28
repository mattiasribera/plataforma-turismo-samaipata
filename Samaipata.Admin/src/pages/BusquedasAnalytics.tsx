import { BarChart3, Loader2, AlertCircle, TrendingUp } from 'lucide-react';
import type { ReactNode } from 'react';
import { Layout } from '../components/Layout';
import { useBusquedasStats } from '../hooks/queries/useBusquedasStats';
import type { TerminoBusquedaStat } from '../types';

interface TerminosPanelProps {
  title: string;
  icon: ReactNode;
  items: TerminoBusquedaStat[];
  countClassName: string;
}

function TerminosPanel({ title, icon, items, countClassName }: TerminosPanelProps) {
  return (
    <div className="bg-slate-800/50 border border-slate-700 rounded-2xl p-6">
      <h2 className="text-lg font-bold text-slate-100 flex items-center gap-2 mb-4">
        {icon}
        {title}
      </h2>
      {items.length > 0 ? (
        <ul className="space-y-2">
          {items.map((item) => (
            <li key={item.termino} className="flex items-center justify-between p-3 bg-slate-900 rounded-lg">
              <span className="text-sm text-slate-200">{item.termino}</span>
              <span className={`text-xs font-bold ${countClassName}`}>{item.totalBusquedas}</span>
            </li>
          ))}
        </ul>
      ) : (
        <p className="text-sm text-slate-500">Sin datos todavía</p>
      )}
    </div>
  );
}

export function BusquedasAnalytics() {
  const { data: stats, isLoading, isError, refetch } = useBusquedasStats();

  return (
    <Layout>
      <div className="max-w-4xl mx-auto">
        <div className="flex items-center gap-3 mb-8">
          <div className="p-2 bg-indigo-500/20 rounded-lg">
            <BarChart3 size={24} className="text-indigo-400" />
          </div>
          <div>
            <h1 className="text-2xl font-bold text-white">Analítica de Búsquedas</h1>
            <p className="text-sm text-slate-400">Qué buscan los visitantes en el portal</p>
          </div>
        </div>

        {isLoading && (
          <div className="flex items-center justify-center py-16">
            <Loader2 className="w-8 h-8 animate-spin text-indigo-400" />
          </div>
        )}

        {isError && (
          <div className="flex items-center justify-between gap-4 bg-red-500/10 border border-red-500/20 text-red-400 px-4 py-3 rounded-lg">
            <span>No se pudieron cargar las estadísticas de búsqueda.</span>
            <button
              type="button"
              onClick={() => refetch()}
              className="text-sm font-semibold underline hover:text-red-300"
            >
              Reintentar
            </button>
          </div>
        )}

        {stats && (
          <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
            <TerminosPanel
              title="Términos más buscados"
              icon={<TrendingUp className="w-5 h-5 text-emerald-400" />}
              items={stats.topBusquedas}
              countClassName="text-emerald-400"
            />
            <TerminosPanel
              title="Búsquedas sin resultados"
              icon={<AlertCircle className="w-5 h-5 text-amber-400" />}
              items={stats.topSinResultados}
              countClassName="text-amber-400"
            />
          </div>
        )}
      </div>
    </Layout>
  );
}
