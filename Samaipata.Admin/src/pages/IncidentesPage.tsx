import { useState, useEffect, useCallback } from 'react';
import { Layout } from '../components/Layout';
import { ConfirmDialog } from '../components/shared/ConfirmDialog';
import { IncidenteMap } from '../components/IncidenteMap';
import { IncidenteFormModal } from '../components/IncidenteFormModal';
import { incidenteService } from '../services/incidenteService';
import type { IncidenteProperties } from '../services/incidenteService';
import type { FormData } from '../components/IncidenteFormModal';
import { toast } from 'sonner';
import { CheckCircle, XCircle, Loader2, Filter, List, Map as MapIcon } from 'lucide-react';

type ViewMode = 'map' | 'list';

export function IncidentesPage() {
  const [incidentes, setIncidentes] = useState<IncidenteProperties[]>([]);
  const [loading, setLoading] = useState(true);
  const [view, setView] = useState<ViewMode>('map');

  // Modal state
  const [modalOpen, setModalOpen] = useState(false);
  const [pendingCoords, setPendingCoords] = useState<{ lng: number; lat: number } | undefined>();
  const [editingIncidente, setEditingIncidente] = useState<IncidenteProperties | undefined>();
  const [incidenteToDelete, setIncidenteToDelete] = useState<IncidenteProperties | null>(null);

  // Filters
  const [filterTipo, setFilterTipo] = useState<string>('all');
  const [filterFuente, setFilterFuente] = useState<string>('all');
  const [filterActivo, setFilterActivo] = useState<string>('all');


  const load = useCallback(async () => {
    try {
      const data = await incidenteService.list();
      setIncidentes(data);
    } catch {
      toast.error('Error cargando incidentes');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => { load(); }, [load]);

  // Polling-based updates
  useEffect(() => {
    const interval = setInterval(load, 30_000);
    return () => clearInterval(interval);
  }, [load]);

  function handleCreatePin(coords: { lng: number; lat: number }) {
    setEditingIncidente(undefined);
    setPendingCoords(coords);
    setModalOpen(true);
  }

  function handleEdit(incidente: IncidenteProperties) {
    setPendingCoords(undefined);
    setEditingIncidente(incidente);
    setModalOpen(true);
  }

  async function handleSubmit(data: FormData) {
    if (editingIncidente) {
      const result = await incidenteService.update(editingIncidente.id, data as any);
      setIncidentes(prev => prev.map(i => i.id === result.id ? result : i));
      toast.success('Incidente actualizado');
    } else {
      const result = await incidenteService.create(data as any);
      setIncidentes(prev => [result, ...prev]);
      toast.success('Incidente creado');
    }
  }

  // Child views request deletion by id; the actual delete runs after ConfirmDialog.
  function handleDelete(id: number) {
    setIncidenteToDelete(incidentes.find(i => i.id === id) ?? null);
  }

  async function confirmDelete() {
    if (!incidenteToDelete) return;
    const id = incidenteToDelete.id;
    setIncidenteToDelete(null);
    try {
      await incidenteService.delete(id);
      setIncidentes(prev => prev.filter(i => i.id !== id));
      toast.success('Incidente eliminado');
    } catch (err: any) {
      toast.error(err.message || 'Error al eliminar');
    }
  }

  async function handleToggleActive(id: number, activo: boolean) {
    try {
      const updated = await incidenteService.toggleActive(id, activo);
      setIncidentes(prev => prev.map(i => i.id === id ? updated : i));
      toast.success(activo ? 'Incidente activado' : 'Incidente desactivado');
    } catch (err: any) {
      toast.error(err.message || 'Error al actualizar');
    }
  }

  const filtered = incidentes.filter(i => {
    if (filterTipo !== 'all' && i.tipo !== filterTipo) return false;
    if (filterFuente === 'manual' && !i.isManual) return false;
    if (filterFuente === 'abc' && i.isManual) return false;
    if (filterActivo === 'active' && !i.activo) return false;
    if (filterActivo === 'inactive' && i.activo) return false;
    return true;
  });

  const manualCount = incidentes.filter(i => i.isManual && i.activo).length;
  const abcCount = incidentes.filter(i => !i.isManual && i.activo).length;
  const criticalCount = incidentes.filter(i => i.nivel === 3 && i.activo).length;

  return (
    <Layout>
      <div className="flex flex-col h-[calc(100vh-6rem)]">
        {/* Header */}
        <div className="flex items-center justify-between mb-4 flex-shrink-0">
          <div>
            <h1 className="text-2xl font-bold text-slate-100 flex items-center gap-3">
              <span>🚧</span>
              Centro de Incidentes
            </h1>
            <div className="flex items-center gap-2 mt-0.5">
              <p className="text-sm text-slate-400">
                Gestiona todos los incidentes de la carretera — manuales y de la ABC (Administradora Boliviana de Carreteras)
              </p>
              <span className="flex items-center gap-1 text-xs text-slate-500">
                Actualización automática
              </span>
            </div>
          </div>
          <div className="flex items-center gap-3">
            {/* Stats */}
            <div className="flex items-center gap-2 mr-2">
              <span className="text-xs text-orange-400 font-medium flex items-center gap-1">
                <span className="w-2 h-2 bg-orange-500 rounded-full" />{manualCount} manuales
              </span>
              <span className="text-xs text-blue-400 font-medium flex items-center gap-1">
                <span className="w-2 h-2 bg-blue-500 rounded-full" />{abcCount} ABC
              </span>
              {criticalCount > 0 && (
                <span className="text-xs text-red-400 font-bold flex items-center gap-1">
                  <span className="w-2 h-2 bg-red-500 rounded-full animate-pulse" />{criticalCount} críticos
                </span>
              )}
            </div>

            {/* View toggle */}
            <div className="flex bg-slate-800 border border-slate-700 rounded-xl p-1">
              <button
                onClick={() => setView('map')}
                className={`flex items-center gap-1.5 px-3 py-1.5 rounded-lg text-xs font-medium transition-all ${
                  view === 'map' ? 'bg-emerald-500 text-white' : 'text-slate-400 hover:text-slate-200'
                }`}
              >
                <MapIcon className="w-3.5 h-3.5" /> Mapa
              </button>
              <button
                onClick={() => setView('list')}
                className={`flex items-center gap-1.5 px-3 py-1.5 rounded-lg text-xs font-medium transition-all ${
                  view === 'list' ? 'bg-emerald-500 text-white' : 'text-slate-400 hover:text-slate-200'
                }`}
              >
                <List className="w-3.5 h-3.5" /> Lista
              </button>
            </div>
          </div>
        </div>

        {/* Filters */}
        <div className="flex items-center gap-3 mb-4 flex-shrink-0">
          <Filter className="w-4 h-4 text-slate-500" />
          <select
            value={filterTipo}
            onChange={e => setFilterTipo(e.target.value)}
            className="px-3 py-1.5 bg-slate-800 border border-slate-700 rounded-lg text-xs text-slate-300 focus:outline-none focus:border-emerald-500"
          >
            <option value="all">Todos los tipos</option>
            <option value="derrumbe">Derrumbe</option>
            <option value="accidente">Accidente</option>
            <option value="inundacion">Inundación</option>
            <option value="obras">Obras</option>
            <option value="animal">Animal</option>
            <option value="nieve">Nieve</option>
            <option value="otro">Otro</option>
          </select>
          <select
            value={filterFuente}
            onChange={e => setFilterFuente(e.target.value)}
            className="px-3 py-1.5 bg-slate-800 border border-slate-700 rounded-lg text-xs text-slate-300 focus:outline-none focus:border-emerald-500"
          >
            <option value="all">Todas las fuentes</option>
            <option value="manual">Manuales</option>
            <option value="abc">ABC</option>
          </select>
          <select
            value={filterActivo}
            onChange={e => setFilterActivo(e.target.value)}
            className="px-3 py-1.5 bg-slate-800 border border-slate-700 rounded-lg text-xs text-slate-300 focus:outline-none focus:border-emerald-500"
          >
            <option value="all">Todos</option>
            <option value="active">Solo activos</option>
            <option value="inactive">Solo inactivos</option>
          </select>
          <span className="text-xs text-slate-500 ml-auto">
            {filtered.length} incidente{filtered.length !== 1 ? 's' : ''}
          </span>
        </div>

        {/* Content */}
        <div className="flex-1 min-h-0">
          {loading ? (
            <div className="flex items-center justify-center h-full">
              <Loader2 className="w-8 h-8 animate-spin text-emerald-500" />
            </div>
          ) : view === 'map' ? (
            <IncidenteMap
              incidentes={filtered}
              onCreatePin={handleCreatePin}
              onEdit={handleEdit}
              onDelete={handleDelete}
              onToggleActive={handleToggleActive}
            />
          ) : (
            <IncidenteListView
              incidentes={filtered}
              onEdit={handleEdit}
              onDelete={handleDelete}
              onToggleActive={handleToggleActive}
            />
          )}
        </div>
      </div>

      <IncidenteFormModal
        open={modalOpen}
        initialCoords={pendingCoords}
        initialData={editingIncidente}
        onSubmit={handleSubmit}
        onClose={() => { setModalOpen(false); setPendingCoords(undefined); setEditingIncidente(undefined); }}
      />
      <ConfirmDialog
        isOpen={incidenteToDelete !== null}
        title="Eliminar incidente"
        message={`¿Eliminar el incidente "${incidenteToDelete?.titulo ?? ''}"? Esta acción no se puede deshacer.`}
        confirmLabel="Eliminar"
        onConfirm={() => void confirmDelete()}
        onCancel={() => setIncidenteToDelete(null)}
      />
    </Layout>
  );
}

function IncidenteListView({
  incidentes,
  onEdit,
  onDelete,
  onToggleActive,
}: {
  incidentes: IncidenteProperties[];
  onEdit: (i: IncidenteProperties) => void;
  onDelete: (id: number) => void;
  onToggleActive: (id: number, activo: boolean) => void;
}) {
  if (incidentes.length === 0) {
    return (
      <div className="flex flex-col items-center justify-center h-full text-center">
        <span className="text-4xl">🛣️</span>
        <p className="text-slate-400 mt-3">No hay incidentes que coincidan con los filtros</p>
      </div>
    );
  }

  const TIPO_EMOJI: Record<string, string> = {
    derrumbe: '🪨', accidente: '💥', inundacion: '🌊',
    obras: '🚧', animal: '🐄', nieve: '❄️', otro: '⚠️',
  };

  return (
    <div className="bg-slate-800/50 border border-slate-700 rounded-2xl overflow-hidden">
      <table className="w-full text-sm">
        <thead>
          <tr className="border-b border-slate-700">
            {['Tipo', 'Título', 'Fuente', 'Nivel', 'Coordenadas', 'Estado', 'Acciones'].map(h => (
              <th key={h} className="px-4 py-3 text-left text-xs font-semibold text-slate-400 uppercase tracking-wider">{h}</th>
            ))}
          </tr>
        </thead>
        <tbody>
          {incidentes.map(inc => (
            <tr
              key={inc.id}
              className={`border-b border-slate-700/50 hover:bg-slate-700/30 transition-colors ${
                !inc.activo ? 'opacity-50' : ''
              }`}
            >
              <td className="px-4 py-3">
                <div className="flex items-center gap-2">
                  <span>{TIPO_EMOJI[inc.tipo] ?? '⚠️'}</span>
                  <span className="text-slate-300 capitalize">{inc.tipo}</span>
                </div>
              </td>
              <td className="px-4 py-3">
                <div>
                  <p className="text-slate-100 font-medium">{inc.titulo}</p>
                  <p className="text-slate-500 text-xs truncate max-w-[200px]">{inc.descripcion}</p>
                </div>
              </td>
              <td className="px-4 py-3">
                <span className={`text-xs font-medium px-2 py-0.5 rounded-full border ${
                  inc.isManual
                    ? 'bg-orange-500/10 border-orange-500/30 text-orange-400'
                    : 'bg-blue-500/10 border-blue-500/30 text-blue-400'
                }`}>
                  {inc.isManual ? '🔒 Manual' : '🤖 ABC'}
                </span>
              </td>
              <td className="px-4 py-3">
                <span className={`font-bold ${
                  inc.nivel === 1 ? 'text-blue-400' : inc.nivel === 2 ? 'text-yellow-400' : 'text-red-400'
                }`}>
                  {inc.nivel === 1 ? '🔵 Info' : inc.nivel === 2 ? '🟡 Precaución' : '🔴 Cerrado'}
                </span>
              </td>
              <td className="px-4 py-3 font-mono text-xs text-slate-400">
                {inc.latitud.toFixed(4)}°, {inc.longitud.toFixed(4)}°
              </td>
              <td className="px-4 py-3">
                <span className={`flex items-center gap-1 text-xs font-medium ${
                  inc.activo ? 'text-green-400' : 'text-slate-500'
                }`}>
                  {inc.activo ? <CheckCircle className="w-3.5 h-3.5" /> : <XCircle className="w-3.5 h-3.5" />}
                  {inc.activo ? 'Activo' : 'Inactivo'}
                </span>
              </td>
              <td className="px-4 py-3">
                <div className="flex items-center gap-2">
                  <button
                    onClick={() => onEdit(inc)}
                    className="text-xs px-2.5 py-1 bg-blue-500/20 text-blue-400 border border-blue-500/30 rounded-lg hover:bg-blue-500/30 transition-colors"
                  >
                    Editar
                  </button>
                  <button
                    onClick={() => onToggleActive(inc.id, !inc.activo)}
                    className={`text-xs px-2.5 py-1 rounded-lg border transition-colors ${
                      inc.activo
                        ? 'bg-slate-700 text-slate-400 border-slate-600 hover:bg-slate-600'
                        : 'bg-green-500/20 text-green-400 border-green-500/30 hover:bg-green-500/30'
                    }`}
                  >
                    {inc.activo ? 'Desactivar' : 'Activar'}
                  </button>
                  <button
                    onClick={() => onDelete(inc.id)}
                    className="text-xs px-2.5 py-1 bg-red-500/20 text-red-400 border border-red-500/30 rounded-lg hover:bg-red-500/30 transition-colors"
                  >
                    Eliminar
                  </button>
                </div>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
