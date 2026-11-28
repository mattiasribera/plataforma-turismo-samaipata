import { useState } from 'react';
import { Layout } from '../components/Layout';
import {
  Loader2, ChevronLeft, ChevronRight,
  User, Plus, Edit, Trash2, RotateCcw, LogIn, LogOut, Shield,
  Filter, Eye, FilterX, Download, Calendar, Clock
} from 'lucide-react';
import { useAuditoria } from '../hooks/queries/useAuditoria';


interface AuditoriaItem {
  id: string;
  accion?: string;
  entidad?: string;
  entidadId?: string;
  emailUsuario?: string;
  nombreUsuario?: string;
  fecha?: string;
  datosAnterioresJson?: string;
  datosNuevosJson?: string;
  resultado?: string;
  emailIntentado?: string;
  direccionIp?: string;
  navegador?: string;
  mensajeError?: string;
}

type TabType = 'actividad' | 'timeline' | 'accesos';

const ACCION_ICONS: Record<string, typeof Edit> = {
  'Creó': Plus,
  'Actualizó': Edit,
  'Eliminó': Trash2,
  'Restauró': RotateCcw,
  'Inició sesión': LogIn,
  'Falló': LogOut,
};

const ACCION_COLORS: Record<string, string> = {
  'Creó': 'bg-emerald-500',
  'Actualizó': 'bg-blue-500',
  'Eliminó': 'bg-red-500',
  'Restauró': 'bg-purple-500',
  'Inició sesión': 'bg-teal-500',
  'Falló': 'bg-orange-500',
};

const ACCION_BG_COLORS: Record<string, string> = {
  'Creó': 'bg-emerald-500/10 text-emerald-400 border-emerald-500/30',
  'Actualizó': 'bg-blue-500/10 text-blue-400 border-blue-500/30',
  'Eliminó': 'bg-red-500/10 text-red-400 border-red-500/30',
  'Restauró': 'bg-purple-500/10 text-purple-400 border-purple-500/30',
  'Inició sesión': 'bg-teal-500/10 text-teal-400 border-teal-500/30',
  'Falló': 'bg-orange-500/10 text-orange-400 border-orange-500/30',
};

function formatDate(dateStr: string) {
  const d = new Date(dateStr);
  return d.toLocaleString('es-BO', {
    day: '2-digit', month: 'short', year: 'numeric',
    hour: '2-digit', minute: '2-digit'
  });
}

function prettyJson(jsonStr: string | undefined | null): Record<string, unknown> | null {
  if (!jsonStr) return null;
  try { return JSON.parse(jsonStr) as Record<string, unknown>; } catch { return null; }
}

function DiffView({ antes, despues }: { antes: Record<string, unknown>; despues: Record<string, unknown> }) {
  if (!antes && !despues) return null;
  const antesEntries = antes ? Object.entries(antes).filter(([, v]) => v != null) : [];
  const despuesEntries = despues ? Object.entries(despues).filter(([, v]) => v != null) : [];
  const todas = new Map<string, { antes: unknown; despues: unknown }>();
  for (const [k, v] of antesEntries) todas.set(k, { antes: v, despues: undefined });
  for (const [k, v] of despuesEntries) {
    const existing = todas.get(k);
    todas.set(k, { antes: existing?.antes, despues: v });
  }
  
  const formatValue = (val: unknown): string => {
    if (val === null || val === undefined) return '—';
    if (typeof val === 'boolean') return val ? 'Sí' : 'No';
    if (typeof val === 'object') return JSON.stringify(val);
    return String(val);
  };

  const labelMap: Record<string, string> = {
    nombre: 'Nombre',
    descripcion: 'Descripción',
    precio: 'Precio',
    categoria: 'Categoría',
    latitud: 'Latitud',
    longitud: 'Longitud',
    direccion: 'Dirección',
    telefono: 'Teléfono',
    horario: 'Horario',
    estado: 'Estado',
    activo: 'Activo',
    titulo: 'Título',
    contenido: 'Contenido',
    url: 'URL',
    imagen: 'Imagen',
  };

  const getLabel = (key: string): string => labelMap[key] || key;

  return (
    <div className="mt-2 space-y-1.5">
      {Array.from(todas.entries()).map(([key, { antes, despues }]) => {
        const changed = antes !== despues;
        return (
          <div key={key} className="flex items-start gap-2 text-sm py-1.5 px-2 rounded-lg bg-slate-900/50">
            <span className="text-slate-400 min-w-[100px] font-medium">{getLabel(key)}:</span>
            {antes !== undefined && (
              <span className={changed ? 'text-red-400 line-through bg-red-500/10 px-1.5 py-0.5 rounded' : 'text-slate-300'}>
                {formatValue(antes)}
              </span>
            )}
            {changed && <span className="text-slate-500 mx-1">→</span>}
            {despues !== undefined && (
              <span className={changed ? 'text-emerald-400 bg-emerald-500/10 px-1.5 py-0.5 rounded' : 'text-slate-300'}>
                {formatValue(despues)}
              </span>
            )}
          </div>
        );
      })}
    </div>
  );
}

function exportToCSV(items: AuditoriaItem[], tab: TabType) {
  let headers: string[];
  const fieldMap: Record<string, keyof AuditoriaItem> = {};
  if (tab === 'accesos') {
    headers = ['Fecha', 'Email', 'Resultado', 'IP', 'Navegador'];
    fieldMap.Fecha = 'fecha';
    fieldMap.Email = 'emailIntentado';
    fieldMap.Resultado = 'resultado';
    fieldMap.IP = 'direccionIp';
    fieldMap.Navegador = 'navegador';
  } else {
    headers = ['Fecha', 'Usuario', 'Accion', 'Entidad', 'ID Entidad'];
    fieldMap.Fecha = 'fecha';
    fieldMap.Usuario = 'emailUsuario';
    fieldMap.Accion = 'accion';
    fieldMap.Entidad = 'entidad';
    fieldMap['ID Entidad'] = 'entidadId';
  }
  const rows = items.map(item => headers.map(h => String(item[fieldMap[h]] ?? '').replace(/"/g, '""')));
  const csvContent = [headers.join(','), ...rows.map(r => r.map(c => `"${c}"`).join(','))].join('\n');
  const blob = new Blob([csvContent], { type: 'text/csv;charset=utf-8;' });
  const link = document.createElement('a');
  link.href = URL.createObjectURL(blob);
  link.download = `auditoria_${new Date().toISOString().split('T')[0]}.csv`;
  link.click();
}

function TimelineItem({ item }: { item: AuditoriaItem }) {
  const accion = String(item.accion ?? '');
  const IconComponent = ACCION_ICONS[accion] || Edit;
  const colorClass = ACCION_COLORS[accion] || 'bg-slate-500';
  const bgClass = ACCION_BG_COLORS[accion] || 'bg-slate-500/10 text-slate-400 border-slate-500/30';

  return (
    <div className="relative flex gap-4">
      <div className="flex flex-col items-center">
        <div className={`w-10 h-10 rounded-full flex items-center justify-center ${colorClass} shadow-lg`}>
          <IconComponent size={18} className="text-white" />
        </div>
        <div className="w-px h-full bg-slate-700 my-2" />
      </div>
      <div className="flex-1 pb-6">
        <div className="bg-slate-800/60 border border-slate-700/50 rounded-xl p-4 hover:bg-slate-800 transition-colors">
          <div className="flex items-start justify-between gap-3">
            <div className="flex-1">
              <div className="flex items-center gap-2 flex-wrap mb-2">
                <span className={`text-xs font-semibold px-2.5 py-1 rounded-full border ${bgClass}`}>
                  {String(item.accion ?? '')}
                </span>
                <span className="text-sm text-slate-300 font-medium">{String(item.entidad ?? '')}</span>
                {item.entidadId != null && String(item.entidadId).length > 0 && (
                  <span className="text-xs text-slate-600 font-mono bg-slate-900/50 px-2 py-0.5 rounded">
                    #{String(item.entidadId).slice(0, 8)}
                  </span>
                )}
              </div>
              <div className="flex items-center gap-3 text-xs text-slate-500">
                <span className="flex items-center gap-1">
                  <User size={12} />
                  {String(item.emailUsuario || item.nombreUsuario || 'Sistema')}
                </span>
                <span className="flex items-center gap-1">
                  <Clock size={12} />
                  {formatDate(String(item.fecha ?? ''))}
                </span>
              </div>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}

export function AuditoriaPage() {
  const [tab, setTab] = useState<TabType>('actividad');
  const [page, setPage] = useState(1);
  const [expandedId, setExpandedId] = useState<string | null>(null);
  const pageSize = 30;

  const [filtroEmail, setFiltroEmail] = useState('');
  const [filtroAccion, setFiltroAccion] = useState('');
  const [filtroEntidad, setFiltroEntidad] = useState('');

  const { data, isLoading: loading } = useAuditoria(tab, page, {
    email: filtroEmail || undefined,
    accion: filtroAccion || undefined,
    entidad: filtroEntidad || undefined,
  });
  const items: AuditoriaItem[] = data?.items ?? [];
  const totalCount = data?.totalCount ?? 0;

  const totalPages = Math.ceil(totalCount / pageSize);

  const resetFilters = () => {
    setFiltroEmail('');
    setFiltroAccion('');
    setFiltroEntidad('');
    setPage(1);
  };

  const hasFilters = filtroEmail || filtroAccion || filtroEntidad;

  return (
    <Layout>
      <div className="mb-6 flex items-center justify-between">
        <div className="flex items-center gap-3">
          <div className="p-2 bg-indigo-500/20 rounded-xl">
            <Shield size={20} className="text-indigo-400" />
          </div>
          <div>
            <h1 className="text-2xl font-bold text-white">Auditoría del Sistema</h1>
            <p className="text-sm text-slate-400 mt-0.5">
              {totalCount} registro(s) encontrado(s)
            </p>
          </div>
        </div>
        <button
          onClick={() => exportToCSV(items, tab)}
          disabled={items.length === 0}
          className="flex items-center gap-2 px-4 py-2 bg-emerald-600 hover:bg-emerald-500 text-white text-sm font-medium rounded-lg transition-colors disabled:opacity-50 disabled:cursor-not-allowed"
        >
          <Download size={16} />
          Exportar CSV
        </button>
      </div>

      {/* Tabs */}
      <div className="flex gap-1 mb-6 bg-slate-800/50 p-1 rounded-xl w-fit">
        <button
          onClick={() => { setTab('actividad'); setPage(1); }}
          className={`flex items-center gap-2 px-4 py-2 rounded-lg text-sm font-medium transition-colors ${
            tab === 'actividad' ? 'bg-indigo-600 text-white' : 'text-slate-400 hover:text-white hover:bg-slate-700'
          }`}
        >
          <Eye size={15} />
          Lista
        </button>
        <button
          onClick={() => { setTab('timeline'); setPage(1); }}
          className={`flex items-center gap-2 px-4 py-2 rounded-lg text-sm font-medium transition-colors ${
            tab === 'timeline' ? 'bg-indigo-600 text-white' : 'text-slate-400 hover:text-white hover:bg-slate-700'
          }`}
        >
          <Calendar size={15} />
          Línea de Tiempo
        </button>
        <button
          onClick={() => { setTab('accesos'); setPage(1); }}
          className={`flex items-center gap-2 px-4 py-2 rounded-lg text-sm font-medium transition-colors ${
            tab === 'accesos' ? 'bg-indigo-600 text-white' : 'text-slate-400 hover:text-white hover:bg-slate-700'
          }`}
        >
          <LogIn size={15} />
          Accesos
        </button>
      </div>

      {/* Filters */}
      <div className="mb-6 flex flex-wrap gap-3 items-end">
        {(tab === 'actividad' || tab === 'timeline') && (
          <>
            <div>
              <label className="block text-xs text-slate-500 mb-1">Usuario</label>
              <div className="relative">
                <User size={14} className="absolute left-3 top-1/2 -translate-y-1/2 text-slate-500" />
                <input
                  type="text"
                  value={filtroEmail}
                  onChange={(e) => { setFiltroEmail(e.target.value); setPage(1); }}
                  placeholder="Filtrar por usuario..."
                  className="pl-9 pr-3 py-2 bg-slate-800 border border-slate-700 rounded-lg text-sm text-white placeholder-slate-500 focus:outline-none focus:ring-2 focus:ring-indigo-500 w-52"
                />
              </div>
            </div>

            <div>
              <label className="block text-xs text-slate-500 mb-1">Acción</label>
              <select
                value={filtroAccion}
                onChange={(e) => { setFiltroAccion(e.target.value); setPage(1); }}
                className="px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg text-sm text-white focus:outline-none focus:ring-2 focus:ring-indigo-500"
              >
                <option value="">Todas</option>
                <option value="Creó">Creó</option>
                <option value="Actualizó">Actualizó</option>
                <option value="Eliminó">Eliminó</option>
                <option value="Restauró">Restauró</option>
              </select>
            </div>

            <div>
              <label className="block text-xs text-slate-500 mb-1">Entidad</label>
              <select
                value={filtroEntidad}
                onChange={(e) => { setFiltroEntidad(e.target.value); setPage(1); }}
                className="px-3 py-2 bg-slate-800 border border-slate-700 rounded-lg text-sm text-white focus:outline-none focus:ring-2 focus:ring-indigo-500"
              >
                <option value="">Todas</option>
                <option value="Atractivo">Atractivo</option>
                <option value="Servicio">Servicio</option>
                <option value="Categoria">Categoría</option>
                <option value="DatoUtil">Dato Util</option>
                <option value="Ubicacion">Ubicación</option>
                <option value="Itinerario">Itinerario</option>
                <option value="Usuario">Usuario</option>
              </select>
            </div>
          </>
        )}

        {tab === 'accesos' && (
          <div>
            <label className="block text-xs text-slate-500 mb-1">Email</label>
            <div className="relative">
              <User size={14} className="absolute left-3 top-1/2 -translate-y-1/2 text-slate-500" />
              <input
                type="text"
                value={filtroEmail}
                onChange={(e) => { setFiltroEmail(e.target.value); setPage(1); }}
                placeholder="Filtrar por email..."
                className="pl-9 pr-3 py-2 bg-slate-800 border border-slate-700 rounded-lg text-sm text-white placeholder-slate-500 focus:outline-none focus:ring-2 focus:ring-indigo-500 w-52"
              />
            </div>
          </div>
        )}

        {hasFilters && (
          <button
            onClick={resetFilters}
            className="flex items-center gap-1 px-3 py-2 text-sm text-slate-400 hover:text-white hover:bg-slate-700 rounded-lg transition-colors"
          >
            <FilterX size={14} />
            Limpiar
          </button>
        )}
      </div>

      {/* Content */}
      {loading ? (
        <div className="flex items-center justify-center py-16">
          <Loader2 className="animate-spin text-indigo-500" size={32} />
        </div>
      ) : items.length === 0 ? (
        <div className="text-center py-16 text-slate-500">
          <Filter size={40} className="mx-auto mb-3 opacity-30" />
          <p>No hay registros para mostrar</p>
        </div>
      ) : tab === 'timeline' ? (
        <div className="max-w-3xl">
          {items.map((item: AuditoriaItem) => (
            <TimelineItem key={item.id} item={item} />
          ))}
        </div>
      ) : (
        <div className="space-y-2">
          {tab === 'actividad' && items.map((item: AuditoriaItem) => {
            const IconComponent = ACCION_ICONS[String(item.accion ?? '')] || Edit;
            const colorClass = ACCION_COLORS[String(item.accion ?? '')] || 'bg-slate-500';
            const isOpen = expandedId === item.id;
            const datosAntes = prettyJson(item.datosAnterioresJson);
            const datosDespues = prettyJson(item.datosNuevosJson);

            return (
              <div key={item.id} className="bg-slate-800/50 border border-slate-700 rounded-xl overflow-hidden">
                <div
                  className="flex items-center gap-4 px-5 py-4 cursor-pointer hover:bg-white/5 transition-colors"
                  onClick={() => setExpandedId(isOpen ? null : item.id)}
                >
                  <div className={`w-8 h-8 rounded-lg flex items-center justify-center flex-shrink-0 ${colorClass}`}>
                    <IconComponent size={15} className="text-white" />
                  </div>
                  <div className="flex-1 min-w-0">
                    <div className="flex items-center gap-2 flex-wrap">
                      <span className="font-semibold text-white text-sm">{item.accion}</span>
                      <span className="text-slate-400 text-sm">{item.entidad}</span>
                      {item.entidadId && (
                        <span className="text-xs text-slate-600 font-mono">#{item.entidadId?.slice(0, 8)}</span>
                      )}
                    </div>
                    <div className="flex items-center gap-3 mt-1 text-xs text-slate-500">
                      <span>{item.emailUsuario || item.nombreUsuario || 'Sistema'}</span>
                      <span>•</span>
                      <span>{formatDate(String(item.fecha ?? ''))}</span>
                    </div>
                  </div>
                  <div className={`transition-transform ${isOpen ? 'rotate-90' : ''}`}>
                    <ChevronRight size={16} className="text-slate-500" />
                  </div>
                </div>

                {isOpen && (
                  <div className="px-5 pb-4 border-t border-slate-700/50 pt-3">
                    <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                      {datosAntes && (
                        <div>
                          <p className="text-xs font-semibold text-red-400 uppercase mb-1">Antes</p>
                          <DiffView antes={datosAntes} despues={{}} />
                        </div>
                      )}
                      {datosDespues && (
                        <div>
                          <p className="text-xs font-semibold text-emerald-400 uppercase mb-1">Después</p>
                          <DiffView antes={{}} despues={datosDespues} />
                        </div>
                      )}
                      {!datosAntes && !datosDespues && (
                        <p className="text-slate-500 text-xs col-span-2">Sin datos adicionales</p>
                      )}
                    </div>
                  </div>
                )}
              </div>
            );
          })}

          {tab === 'accesos' && items.map((item: AuditoriaItem) => {
            const esExito = item.resultado === 'Exito';
            return (
              <div key={item.id} className="bg-slate-800/50 border border-slate-700 rounded-xl px-5 py-4 flex items-center gap-4 hover:bg-white/5 transition-colors">
                <div className={`w-8 h-8 rounded-full flex items-center justify-center flex-shrink-0 ${esExito ? 'bg-emerald-500/20 text-emerald-400' : 'bg-red-500/20 text-red-400'}`}>
                  {esExito ? <LogIn size={15} /> : <LogOut size={15} />}
                </div>
                <div className="flex-1 min-w-0">
                  <div className="flex items-center gap-2 flex-wrap">
                    <span className={`text-xs font-bold px-2 py-0.5 rounded-full ${esExito ? 'bg-emerald-500/20 text-emerald-300' : 'bg-red-500/20 text-red-300'}`}>
                      {item.resultado}
                    </span>
                    <span className="text-sm text-white">{item.emailIntentado}</span>
                  </div>
                  {item.mensajeError && (
                    <p className="text-xs text-red-400 mt-0.5">{item.mensajeError}</p>
                  )}
                  <div className="flex items-center gap-3 mt-1 text-xs text-slate-500">
                    <span>{item.direccionIp}</span>
                    {item.navegador && <span>• {item.navegador.slice(0, 50)}{item.navegador.length > 50 ? '...' : ''}</span>}
                  </div>
                </div>
                <div className="text-xs text-slate-500 flex-shrink-0">
                  {formatDate(String(item.fecha ?? ''))}
                </div>
              </div>
            );
          })}
        </div>
      )}

      {/* Pagination */}
      {totalPages > 1 && (
        <div className="flex items-center justify-between mt-6 pt-4 border-t border-slate-800">
          <p className="text-sm text-slate-500">
            Página {page} de {totalPages} — {totalCount} registros
          </p>
          <div className="flex gap-2">
            <button
              onClick={() => setPage(p => Math.max(1, p - 1))}
              disabled={page <= 1}
              className="p-2 bg-slate-800 border border-slate-700 rounded-lg text-slate-400 hover:text-white disabled:opacity-30 disabled:cursor-not-allowed transition-colors"
            >
              <ChevronLeft size={16} />
            </button>
            <button
              onClick={() => setPage(p => Math.min(totalPages, p + 1))}
              disabled={page >= totalPages}
              className="p-2 bg-slate-800 border border-slate-700 rounded-lg text-slate-400 hover:text-white disabled:opacity-30 disabled:cursor-not-allowed transition-colors"
            >
              <ChevronRight size={16} />
            </button>
          </div>
        </div>
      )}
    </Layout>
  );
}
