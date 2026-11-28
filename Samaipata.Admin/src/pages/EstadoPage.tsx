import { useState, useEffect } from 'react';
import { Layout } from '../components/Layout';
import { 
  Search, Loader2, MapPin, Clock
} from 'lucide-react';
import { api } from '../services/api-client';
import type { Atractivo, PagedResult } from '../types';
import { toast } from 'sonner';

// ── Estados disponibles ────────────────────────────────────────
const ESTADOS = [
  { valor: 1, label: 'Abierto', emoji: '🟢', color: 'green' },
  { valor: 2, label: 'Parcial', emoji: '🟡', color: 'yellow' },
  { valor: 3, label: 'Cerrado', emoji: '🔴', color: 'red' },
];

type EstadoValor = 1 | 2 | 3;

interface AtractivoConEstado extends Atractivo {
  estado?: string;
  motivoCierre?: string | null;
  ultimaActualizacionEstado?: string | null;
  actualizadoPorEstado?: string | null;
}

// ════════════════════════════════════════════════════════════════
// COMPONENTE PRINCIPAL
// ════════════════════════════════════════════════════════════════
export function EstadoPage() {
  const [atractivos, setAtractivos] = useState<AtractivoConEstado[]>([]);
  const [loading, setLoading] = useState(true);
  const [filtro, setFiltro] = useState('');
  const [filtroEstado, setFiltroEstado] = useState<string>('todos');
  const [editandoId, setEditandoId] = useState<string | null>(null);
  const [motivoLocal, setMotivoLocal] = useState('');
  const [guardandoId, setGuardandoId] = useState<string | null>(null);

  // Cargar atractivos
  useEffect(() => {
    setLoading(true);
    api.atractivos.getAll({ pageSize: 100 })
      .then((res: PagedResult<Atractivo>) => {
        setAtractivos(res.items as AtractivoConEstado[]);
      })
      .catch(() => toast.error('Error cargando atractivos'))
      .finally(() => setLoading(false));
  }, []);

  // Cambiar estado
  const handleCambiarEstado = async (id: string, nuevoEstado: EstadoValor) => {
    if (nuevoEstado === 3 && !motivoLocal.trim()) {
      setEditandoId(id);
      toast.warning('Escribe el motivo del cierre');
      return;
    }

    setGuardandoId(id);
    try {
      const res = await api.atractivos.updateEstado(id, {
        estado: nuevoEstado,
        motivoCierre: nuevoEstado === 3 ? motivoLocal.trim() : null,
      });

      setAtractivos(prev => prev.map(a => 
        a.id === id 
          ? { ...a, estado: res.estado, motivoCierre: res.motivoCierre, ultimaActualizacionEstado: res.ultimaActualizacionEstado }
          : a
      ));

      const estadoLabel = ESTADOS.find(e => e.valor === nuevoEstado)?.label || '';
      toast.success(`Estado actualizado: ${estadoLabel}`, {
        description: atractivos.find(a => a.id === id)?.nombre,
      });

      setEditandoId(null);
      setMotivoLocal('');
    } catch {
      toast.error('Error al actualizar estado');
    } finally {
      setGuardandoId(null);
    }
  };

  // Filtrar
  const atractivosFiltrados = atractivos.filter(a => {
    const matchNombre = a.nombre.toLowerCase().includes(filtro.toLowerCase());
    const matchEstado = filtroEstado === 'todos' || a.estado?.toLowerCase() === filtroEstado;
    return matchNombre && matchEstado;
  });

  // Mapear estado string a número
  const getEstadoNumero = (estado?: string): number => {
    if (estado === 'Abierto') return 1;
    if (estado === 'Parcial') return 2;
    if (estado === 'Cerrado') return 3;
    return 0;
  };

  const getEstadoEstilo = (estado?: string) => {
    if (estado === 'Cerrado') return { bg: 'bg-red-500/10', border: 'border-red-500/30', text: 'text-red-400' };
    if (estado === 'Parcial') return { bg: 'bg-yellow-500/10', border: 'border-yellow-500/30', text: 'text-yellow-400' };
    return { bg: 'bg-green-500/10', border: 'border-green-500/30', text: 'text-green-400' };
  };

  return (
    <Layout>
      <div className="max-w-5xl mx-auto space-y-6">
        {/* Header */}
        <div>
          <h1 className="text-xl font-bold text-slate-100">Estado de Atractivos</h1>
          <p className="text-sm text-slate-400 mt-0.5">
            Cambia el estado cuando la situación cambie (lluvia, mantenimiento, etc.)
          </p>
        </div>

        {/* Filtros */}
        <div className="flex flex-col sm:flex-row gap-3">
          <div className="relative flex-1">
            <Search className="absolute left-3 top-1/2 -translate-y-1/2 h-4 w-4 text-slate-500" />
            <input
              type="text"
              value={filtro}
              onChange={e => setFiltro(e.target.value)}
              placeholder="Buscar atractivo..."
              className="w-full pl-10 pr-4 py-2.5 bg-slate-800 border border-slate-700 rounded-xl text-sm text-slate-200 placeholder:text-slate-500 focus:outline-none focus:border-emerald-500"
            />
          </div>
          <div className="flex gap-2">
            {['todos', 'abierto', 'parcial', 'cerrado'].map(f => (
              <button
                key={f}
                onClick={() => setFiltroEstado(f)}
                className={`px-4 py-2 rounded-xl text-xs font-medium border transition-all ${
                  filtroEstado === f
                    ? f === 'cerrado' ? 'bg-red-500/15 border-red-500/50 text-red-400'
                      : f === 'parcial' ? 'bg-yellow-500/15 border-yellow-500/50 text-yellow-400'
                      : f === 'abierto' ? 'bg-green-500/15 border-green-500/50 text-green-400'
                      : 'bg-slate-700 border-slate-600 text-slate-200'
                    : 'bg-slate-800 border-slate-700 text-slate-400 hover:border-slate-600'
                }`}
              >
                {f === 'todos' ? 'Todos' : f === 'abierto' ? '🟢 Abiertos' : f === 'parcial' ? '🟡 Parciales' : '🔴 Cerrados'}
              </button>
            ))}
          </div>
        </div>

        {/* Contador */}
        <p className="text-xs text-slate-500">
          {atractivosFiltrados.length} atractivo{atractivosFiltrados.length !== 1 ? 's' : ''} encontrado{atractivosFiltrados.length !== 1 ? 's' : ''}
        </p>

        {/* Loading */}
        {loading && (
          <div className="flex items-center justify-center py-12">
            <Loader2 className="animate-spin text-emerald-500" size={32} />
          </div>
        )}

        {/* Lista de atractivos */}
        {!loading && (
          <div className="space-y-3">
            {atractivosFiltrados.map(atractivo => {
              const estadoNum = getEstadoNumero(atractivo.estado);
              const estilo = getEstadoEstilo(atractivo.estado);
              const estaEditando = editandoId === atractivo.id;
              const estaGuardando = guardandoId === atractivo.id;

              return (
                <div key={atractivo.id}
                  className={`rounded-xl border p-4 transition-all ${estilo.bg} ${estilo.border}`}>
                  
                  <div className="flex items-start justify-between gap-4">
                    {/* Info del atractivo */}
                    <div className="flex-1 min-w-0">
                      <div className="flex items-center gap-2">
                        <MapPin className="h-4 w-4 text-slate-500 flex-shrink-0" />
                        <h3 className="text-sm font-semibold text-slate-100 truncate">{atractivo.nombre}</h3>
                      </div>
                      
                      {/* Estado actual */}
                      <div className="flex items-center gap-2 mt-1.5">
                        <span className={`text-xs font-bold ${estilo.text}`}>
                          {atractivo.estado === 'Cerrado' ? '🔴 Cerrado' 
                            : atractivo.estado === 'Parcial' ? '🟡 Acceso parcial'
                            : '🟢 Abierto'}
                        </span>
                        {atractivo.motivoCierre && (
                          <span className="text-xs text-slate-400">— {atractivo.motivoCierre}</span>
                        )}
                      </div>

                      {atractivo.ultimaActualizacionEstado && (
                        <p className="text-[10px] text-slate-500 mt-1 flex items-center gap-1">
                          <Clock size={10} />
                          Actualizado: {new Date(atractivo.ultimaActualizacionEstado).toLocaleString('es-ES')}
                          {atractivo.actualizadoPorEstado && ` por ${atractivo.actualizadoPorEstado}`}
                        </p>
                      )}
                    </div>

                    {/* Botones de cambio de estado */}
                    <div className="flex items-center gap-1.5 flex-shrink-0">
                      {ESTADOS.map(estado => {
                        const esActual = estadoNum === estado.valor;
                        const esCerrado = estado.valor === 3;

                        return (
                          <button
                            key={estado.valor}
                            onClick={() => {
                              if (esCerrado && !esActual) {
                                setEditandoId(atractivo.id);
                                return;
                              }
                              if (!esActual) {
                                handleCambiarEstado(atractivo.id, estado.valor as EstadoValor);
                              }
                            }}
                            disabled={esActual || estaGuardando}
                            className={`relative px-3 py-2 rounded-lg text-xs font-medium border-2 transition-all ${
                              esActual
                                ? estado.color === 'green' ? 'border-green-500 bg-green-500/20 text-green-400 shadow-lg shadow-green-500/10'
                                  : estado.color === 'yellow' ? 'border-yellow-500 bg-yellow-500/20 text-yellow-400 shadow-lg shadow-yellow-500/10'
                                  : 'border-red-500 bg-red-500/20 text-red-400 shadow-lg shadow-red-500/10'
                                : 'border-slate-600 text-slate-400 hover:border-slate-500 hover:bg-slate-700/50'
                            } disabled:cursor-default`}
                          >
                            {estaGuardando && !esActual ? (
                              <Loader2 className="animate-spin h-3 w-3" />
                            ) : (
                              `${estado.emoji} ${estado.label}`
                            )}
                          </button>
                        );
                      })}
                    </div>
                  </div>

                  {/* Campo de motivo de cierre */}
                  {estaEditando && (
                    <div className="mt-3 pt-3 border-t border-slate-600/50 space-y-2">
                      <label className="text-xs font-medium text-red-300">Motivo del cierre (obligatorio):</label>
                      <div className="flex gap-2">
                        <input
                          type="text"
                          value={motivoLocal}
                          onChange={e => setMotivoLocal(e.target.value)}
                          placeholder="Ej: Lluvia fuerte, camino intransitable"
                          className="flex-1 px-3 py-2 bg-slate-700 border border-slate-600 rounded-lg text-sm text-slate-200 placeholder:text-slate-500 focus:outline-none focus:border-red-500"
                          autoFocus
                          onKeyDown={e => {
                            if (e.key === 'Enter' && motivoLocal.trim()) {
                              handleCambiarEstado(atractivo.id, 3);
                            }
                          }}
                        />
                        <button
                          onClick={() => handleCambiarEstado(atractivo.id, 3)}
                          disabled={!motivoLocal.trim() || estaGuardando}
                          className="px-4 py-2 bg-red-600 hover:bg-red-700 disabled:opacity-40 text-white text-sm font-medium rounded-lg transition-colors"
                        >
                          {estaGuardando ? <Loader2 className="animate-spin h-4 w-4" /> : 'Cerrar'}
                        </button>
                        <button
                          onClick={() => { setEditandoId(null); setMotivoLocal(''); }}
                          className="px-3 py-2 bg-slate-700 text-slate-300 text-sm rounded-lg hover:bg-slate-600"
                        >
                          ✕
                        </button>
                      </div>
                    </div>
                  )}
                </div>
              );
            })}

            {atractivosFiltrados.length === 0 && !loading && (
              <div className="text-center py-12 text-slate-500">
                <p className="text-sm">No se encontraron atractivos con estos filtros.</p>
              </div>
            )}
          </div>
        )}

        {/* Leyenda */}
        <div className="flex items-center gap-4 text-xs text-slate-500 border-t border-slate-700 pt-4">
          <span>⚡ Los cambios se publican inmediatamente en el sitio web</span>
        </div>
      </div>
    </Layout>
  );
}
