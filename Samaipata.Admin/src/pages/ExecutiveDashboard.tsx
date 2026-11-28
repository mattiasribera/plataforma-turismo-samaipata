import { useEffect, useState } from 'react';
import { Layout } from '../components/Layout';
import { Mountain, Coffee, Users } from 'lucide-react';
import { statsService } from '../services/statsService';
import { useContactos } from '../hooks/queries/useContactos';
import type { DashboardStats } from '../types';

function KPICard({
  icon: Icon,
  label,
  value,
  color,
}: {
  icon: React.ElementType;
  label: string;
  value: string | number;
  color: string;
}) {
  const colorMap: Record<string, string> = {
    emerald: 'bg-emerald-500/15 text-emerald-500',
    blue: 'bg-blue-500/15 text-blue-500',
    purple: 'bg-purple-500/15 text-purple-500',
  };

  return (
    <div className="rounded-2xl border border-slate-700/50 bg-slate-800/80 p-6">
      <div className="flex items-center gap-3 mb-3">
        <div className={`p-2.5 rounded-xl ${colorMap[color] ?? colorMap.emerald}`}>
          <Icon className="w-5 h-5" />
        </div>
        <span className="text-xs font-medium text-slate-400 uppercase tracking-wider">{label}</span>
      </div>
      <div className="text-4xl font-black text-slate-100 tracking-tight">{value}</div>
    </div>
  );
}

export function ExecutiveDashboard() {
  const [stats, setStats] = useState<DashboardStats | null>(null);
  const [loading, setLoading] = useState(true);
  // /admin/stats exposes no contacts total; a 1-item page of the contactos list carries it.
  const { data: contactos } = useContactos(1, 1);

  useEffect(() => {
    statsService.getDashboardStats()
      .then(setStats)
      .catch(console.error)
      .finally(() => setLoading(false));
  }, []);

  if (loading) {
    return (
      <Layout>
        <div className="flex items-center justify-center h-96">
          <div className="text-slate-400 animate-pulse">Cargando...</div>
        </div>
      </Layout>
    );
  }

  return (
    <Layout>
      <div className="space-y-6">
        <div className="mb-8">
          <h1 className="text-3xl font-black text-slate-100 tracking-tight">Panel principal</h1>
          <p className="text-slate-400 mt-1">Resumen general del sistema</p>
        </div>

        <div className="grid grid-cols-1 md:grid-cols-3 gap-4">
          <KPICard icon={Mountain} label="Atractivos" value={stats?.totalAtractivos || 0} color="emerald" />
          <KPICard icon={Coffee} label="Servicios" value={stats?.totalServicios || 0} color="blue" />
          <KPICard icon={Users} label="Contactos" value={contactos?.total ?? 0} color="purple" />
        </div>
      </div>
    </Layout>
  );
}
