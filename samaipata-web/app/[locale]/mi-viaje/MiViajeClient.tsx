'use client';

import { useState, useEffect, useCallback, useMemo } from 'react';
import { Link } from '@/src/i18n/navigation';
import SafeImage from '@/components/ui/SafeImage';
import { db } from '@/lib/indexeddb';
import { calcularETA, TRAMO_INFO, TRAMO_ORDER } from '../mapa/rn7-coords';
import {
  ArrowLeft,
  ArrowUp,
  ArrowDown,
  Car,
  Map as MapIcon,
  Clock,
  AlertTriangle,
  Ban,
  CheckCircle,
  Info,
  GripVertical,
  MapPin,
  X,
  Check,
  Cloud,
  Trash2,
  Loader,
} from 'lucide-react';
import { toast } from 'sonner';
import {
  getDeviceToken,
  getPlan,
  savePlan as savePlanToServer,
  deletePlan as deletePlanFromServer,
  buildPlanItems,
  type PlanViajeDto,
} from '@/lib/trip-api';

// ── Tipos locales ───────────────────────────────────────────────────────────

interface ViajeAtractivo {
  id: string;
  slug: string;
  nombre: string;
  descripcion: string;
  imagenUrl: string;
  categoria: { nombre: string } | null;
  latitud: number | null;
  longitud: number | null;
  zona: string;
  visitado: boolean;
}

/** Estructura persistida localmente en localStorage. */
interface LocalTripData {
  order: string[];
  visitados: Record<string, boolean>;
  updatedAt: string;
}

const LOCAL_STORAGE_KEY = 'samaipata-mi-viaje';

const ZONA_LABELS: Record<string, string> = {
  'sc-la-guardia': 'Santa Cruz → La Guardia',
  'la-guardia-el-torno': 'La Guardia → El Torno',
  'el-torno-angostura': 'El Torno → La Angostura',
  'angostura-bermejo': 'La Angostura → Bermejo',
  'bermejo-cuevas': 'Bermejo → Las Cuevas',
  'cuevas-samaipata': 'Las Cuevas → Samaipata',
};

function getZonaForCoords(lat: number | null, lng: number | null): string {
  if (lat == null || lng == null) return 'cuevas-samaipata';
  if (lat < -17.9) return 'sc-la-guardia';
  if (lat < -17.97) return 'la-guardia-el-torno';
  if (lat < -18.1) return 'el-torno-angostura';
  if (lat < -18.16) return 'angostura-bermejo';
  if (lat < -18.177) return 'bermejo-cuevas';
  return 'cuevas-samaipata';
}

// ── Helpers de persistencia local ───────────────────────────────────────────

function saveLocalTrip(order: string[], visitados: Record<string, boolean>): void {
  const data: LocalTripData = {
    order,
    visitados,
    updatedAt: new Date().toISOString(),
  };
  localStorage.setItem(LOCAL_STORAGE_KEY, JSON.stringify(data));
}

function loadLocalTrip(): LocalTripData | null {
  try {
    const raw = localStorage.getItem(LOCAL_STORAGE_KEY);
    return raw ? (JSON.parse(raw) as LocalTripData) : null;
  } catch {
    return null;
  }
}

/**
 * Aplica un trip guardado (desde servidor o localStorage) sobre el catálogo
 * completo de atractivos, filtrando solo los incluidos en el orden guardado.
 */
function applySavedTrip(
  catalog: ViajeAtractivo[],
  itemIds: string[],
  visitadoMap: Map<string, boolean>
): { atractivos: ViajeAtractivo[]; order: string[] } {
  const byId = new Map(catalog.map((a) => [a.id, a]));

  const filtered: ViajeAtractivo[] = [];
  const order: string[] = [];

  for (const id of itemIds) {
    const match = byId.get(id);
    if (match) {
      filtered.push({
        ...match,
        visitado: visitadoMap.get(id) ?? false,
      });
      order.push(id);
    }
  }

  // Si el trip no trajo IDs que sigan existiendo en el catálogo,
  // retornamos el catálogo completo como fallback
  if (filtered.length === 0) {
    return {
      atractivos: catalog.map((a) => ({ ...a, visitado: false })),
      order: catalog.map((a) => a.id),
    };
  }

  return { atractivos: filtered, order };
}

// ── Componente principal ────────────────────────────────────────────────────

export default function MiViajeClient() {
  const [atractivos, setAtractivos] = useState<ViajeAtractivo[]>([]);
  const [loading, setLoading] = useState(true);
  // eslint-disable-next-line @typescript-eslint/no-unused-vars
  const [roadStatus, setRoadStatus] = useState<{
    nivelAlertaGeneral: number;
    mensajeGeneral: string | null;
  } | null>(null);
  const [order, setOrder] = useState<string[]>([]);
  const [hasServerPlan, setHasServerPlan] = useState(false);
  const [saveLoading, setSaveLoading] = useState(false);
  const [deleteLoading, setDeleteLoading] = useState(false);
  const [confirmDelete, setConfirmDelete] = useState(false);

  // ── Carga inicial ───────────────────────────────────────────────────────
  useEffect(() => {
    let cancelled = false;

    async function loadData() {
      // 1. Cargar catálogo desde IndexedDB
      const [atractivosDb, roadDb] = await Promise.all([
        db.getAtractivos(),
        db.getRoadStatus(),
      ]);

      if (cancelled) return;

      const catalog: ViajeAtractivo[] = (atractivosDb || []).map((a) => ({
        id: a.id,
        slug: a.slug,
        nombre: a.nombre,
        descripcion: a.descripcion || '',
        imagenUrl: a.imagenUrl || '',
        categoria: a.categoria,
        latitud: a.latitud,
        longitud: a.longitud,
        zona: getZonaForCoords(a.latitud, a.longitud),
        visitado: false,
      }));

      // 2. Intentar cargar desde servidor (source of truth)
      let applied = false;
      try {
        const token = getDeviceToken();
        if (token) {
          const serverPlan: PlanViajeDto | null = await getPlan(token);
          if (serverPlan && serverPlan.items.length > 0) {
            const sorted = [...serverPlan.items].sort(
              (a, b) => a.orden - b.orden
            );
            const visitadoMap = new Map<string, boolean>(
              serverPlan.items.map((i) => [i.atractivoId, i.visitado])
            );
            const result = applySavedTrip(
              catalog,
              sorted.map((i) => i.atractivoId),
              visitadoMap
            );
            setAtractivos(result.atractivos);
            setOrder(result.order);
            setHasServerPlan(true);
            applied = true;

            // Sincronizar a localStorage
            const visitados: Record<string, boolean> = {};
            for (const item of serverPlan.items) {
              visitados[item.atractivoId] = item.visitado;
            }
            saveLocalTrip(result.order, visitados);
          }
        }
      } catch {
        // Silencio total — errores de red esperados sin conexión
      }

      // 3. Fallback: localStorage
      if (!applied) {
        const localTrip = loadLocalTrip();
        if (localTrip && localTrip.order.length > 0) {
          const visitadoMap = new Map(
            Object.entries(localTrip.visitados)
          );
          const result = applySavedTrip(catalog, localTrip.order, visitadoMap);
          setAtractivos(result.atractivos);
          setOrder(result.order);
        } else {
          // 4. Default: mostrar todo el catálogo
          setAtractivos(catalog);
          setOrder(catalog.map((a) => a.id));
        }
      }

      // Road status
      if (roadDb) {
        setRoadStatus({
          nivelAlertaGeneral: roadDb.nivelAlertaGeneral,
          mensajeGeneral: roadDb.mensajeGeneral,
        });
      }

      setLoading(false);
    }

    loadData();
    return () => {
      cancelled = true;
    };
  }, []);

  // ── Acciones locales ─────────────────────────────────────────────────────

  const toggleVisitado = useCallback((id: string) => {
    setAtractivos((prev) =>
      prev.map((a) => (a.id === id ? { ...a, visitado: !a.visitado } : a))
    );
  }, []);

  const moveUp = useCallback((index: number) => {
    if (index <= 0) return;
    setOrder((prev) => {
      const next = [...prev];
      [next[index - 1], next[index]] = [next[index], next[index - 1]];
      return next;
    });
  }, []);

  const moveDown = useCallback((index: number) => {
    setOrder((prev) => {
      if (index >= prev.length - 1) return prev;
      const next = [...prev];
      [next[index], next[index + 1]] = [next[index + 1], next[index]];
      return next;
    });
  }, []);

  const removeAtractivo = useCallback((id: string) => {
    setAtractivos((prev) => prev.filter((a) => a.id !== id));
    setOrder((prev) => prev.filter((i) => i !== id));
  }, []);

  // ── Sincronización con servidor ─────────────────────────────────────────

  const visitadosMap = useMemo(() => {
    const map: Record<string, boolean> = {};
    for (const a of atractivos) {
      map[a.id] = a.visitado;
    }
    return map;
  }, [atractivos]);

  const handleSaveToServer = useCallback(async () => {
    const token = getDeviceToken();
    if (!token) return;

    setSaveLoading(true);
    try {
      const items = buildPlanItems(order, new Map(Object.entries(visitadosMap)));
      await savePlanToServer(token, null, items);
      setHasServerPlan(true);

      // Persistir también en localStorage
      saveLocalTrip(order, visitadosMap);

      toast.success('Plan guardado en el servidor', {
        description: 'Tu itinerario está disponible en la nube.',
      });
    } catch (err) {
      toast.error('Error al guardar', {
        description:
          err instanceof Error ? err.message : 'No se pudo guardar el plan.',
      });
    } finally {
      setSaveLoading(false);
    }
  }, [order, visitadosMap]);

  const handleDeleteFromServer = useCallback(async () => {
    if (!confirmDelete) {
      setConfirmDelete(true);
      // Auto-cerrar confirmación tras 5s
      setTimeout(() => setConfirmDelete(false), 5000);
      return;
    }

    const token = getDeviceToken();
    if (!token) return;

    setDeleteLoading(true);
    try {
      await deletePlanFromServer(token);
      setHasServerPlan(false);
      setConfirmDelete(false);

      toast.success('Plan remoto eliminado');
    } catch (err) {
      toast.error('Error al eliminar', {
        description:
          err instanceof Error ? err.message : 'No se pudo eliminar el plan.',
      });
    } finally {
      setDeleteLoading(false);
    }
  }, [confirmDelete]);

  // ── Memorizados ──────────────────────────────────────────────────────────

  const orderedAtractivos = useMemo(() => {
    const map = new Map(atractivos.map((a) => [a.id, a]));
    return order.map((id) => map.get(id)).filter(Boolean) as ViajeAtractivo[];
  }, [atractivos, order]);

  const groupedByZone = useMemo(() => {
    const groups: Record<string, ViajeAtractivo[]> = {};
    for (const a of orderedAtractivos) {
      if (!groups[a.zona]) groups[a.zona] = [];
      groups[a.zona].push(a);
    }
    return groups;
  }, [orderedAtractivos]);

  const eta = useMemo(() => {
    return calcularETA(null);
  }, []);

  // ── Estados de carga / vacío ─────────────────────────────────────────────

  if (loading) {
    return (
      <div className="min-h-screen bg-stone-50 dark:bg-black flex items-center justify-center">
        <div className="text-center space-y-4">
          <div className="w-16 h-16 border-4 border-emerald-500/20 border-t-emerald-500 rounded-full animate-spin mx-auto" />
          <p className="text-stone-400 font-bold text-sm">
            Cargando tu viaje...
          </p>
        </div>
      </div>
    );
  }

  if (atractivos.length === 0) {
    return (
      <div className="min-h-screen bg-stone-50 dark:bg-black">
        <div className="max-w-3xl mx-auto px-6 py-16 text-center space-y-6">
          <div className="text-6xl">🗺️</div>
          <h1 className="text-3xl font-black text-stone-900 dark:text-white tracking-tight">
            Mi Viaje
          </h1>
          <p className="text-stone-500 dark:text-white/40 text-lg max-w-md mx-auto leading-relaxed">
            No tienes atractivos guardados aún. Explora el mapa o la lista de
            atractivos para empezar a planificar.
          </p>
          <div className="flex flex-col sm:flex-row gap-3 justify-center">
            <Link
              href="/mapa"
              className="inline-flex items-center justify-center gap-2 px-6 py-3 bg-emerald-600 text-white rounded-xl font-bold text-sm hover:bg-emerald-500 transition-colors"
            >
              <MapIcon className="w-4 h-4" />
              Abrir Mapa
            </Link>
            <Link
              href="/atractivos"
              className="inline-flex items-center justify-center gap-2 px-6 py-3 bg-stone-200 dark:bg-white/5 text-stone-700 dark:text-white rounded-xl font-bold text-sm hover:bg-stone-300 dark:hover:bg-white/10 transition-colors"
            >
              Ver Atractivos
            </Link>
          </div>
        </div>
      </div>
    );
  }

  // ── Render principal ─────────────────────────────────────────────────────

  return (
    <div className="min-h-screen bg-stone-50 dark:bg-black">
      {/* Header */}
      <div className="relative overflow-hidden bg-gradient-to-br from-emerald-600 via-emerald-700 to-teal-800">
        <div className="absolute inset-0 overflow-hidden">
          <div className="absolute -top-20 -right-20 w-80 h-80 rounded-full bg-emerald-500/20 blur-3xl" />
          <div className="absolute -bottom-10 -left-10 w-60 h-60 rounded-full bg-teal-400/20 blur-3xl" />
        </div>

        <div className="relative z-10 max-w-4xl mx-auto px-6 py-12 md:py-16">
          <Link
            href="/"
            className="inline-flex items-center gap-2 text-emerald-200 hover:text-white text-sm font-bold transition-colors mb-8"
          >
            <ArrowLeft className="w-4 h-4" />
            Volver
          </Link>

          <div className="flex items-start gap-5">
            <div className="w-16 h-16 rounded-3xl bg-white/10 backdrop-blur-sm border border-white/20 flex items-center justify-center flex-shrink-0">
              <Car className="w-8 h-8 text-white" />
            </div>

            <div>
              <h1 className="text-4xl md:text-5xl font-black text-white tracking-tight leading-[1.1]">
                Mi Viaje
              </h1>
              <p className="text-emerald-100 text-lg mt-3 max-w-lg leading-relaxed">
                {atractivos.length} atractivo
                {atractivos.length !== 1 ? 's' : ''} en tu itinerario ·
                Organiza tu ruta
              </p>
            </div>
          </div>

          {/* ETA Summary */}
          <div className="flex flex-wrap gap-4 mt-8 pt-6 border-t border-white/10">
            <div className="flex items-center gap-2 bg-white/10 backdrop-blur-sm rounded-xl px-4 py-3">
              <Clock className="w-5 h-5 text-emerald-300" />
              <div>
                <p className="text-[10px] font-black text-emerald-200 uppercase tracking-wider">
                  Tiempo estimado
                </p>
                <p className="text-lg font-black text-white">{eta.label}</p>
              </div>
            </div>
            <div className="flex items-center gap-2 bg-white/10 backdrop-blur-sm rounded-xl px-4 py-3">
              <MapIcon className="w-5 h-5 text-emerald-300" />
              <div>
                <p className="text-[10px] font-black text-emerald-200 uppercase tracking-wider">
                  Distancia total
                </p>
                <p className="text-lg font-black text-white">120 km</p>
              </div>
            </div>
            {eta.estado === 'cerrado' && (
              <div className="flex items-center gap-2 bg-red-500/20 backdrop-blur-sm rounded-xl px-4 py-3 border border-red-400/30">
                <Ban className="w-5 h-5 text-red-300" />
                <div>
                  <p className="text-[10px] font-black text-red-200 uppercase tracking-wider">
                    Alerta
                  </p>
                  <p className="text-sm font-bold text-red-100">
                    {eta.bloqueo?.zona}
                  </p>
                </div>
              </div>
            )}
            {eta.estado === 'precaucion' && (
              <div className="flex items-center gap-2 bg-amber-500/20 backdrop-blur-sm rounded-xl px-4 py-3 border border-amber-400/30">
                <AlertTriangle className="w-5 h-5 text-amber-300" />
                <div>
                  <p className="text-[10px] font-black text-amber-200 uppercase tracking-wider">
                    Precaución
                  </p>
                  <p className="text-sm font-bold text-amber-100">
                    Tiempo extendido
                  </p>
                </div>
              </div>
            )}
          </div>
        </div>
      </div>

      {/* Itinerary Content */}
      <div className="max-w-4xl mx-auto px-6 py-8 space-y-8">
        {/* Quick actions */}
        <div className="flex flex-wrap gap-3">
          <Link
            href="/mapa"
            className="flex items-center gap-2 px-4 py-2 bg-white dark:bg-white/5 rounded-xl text-sm font-bold text-stone-600 dark:text-white/70 border border-stone-200 dark:border-white/10 hover:bg-stone-50 dark:hover:bg-white/10 transition-colors"
          >
            <MapIcon className="w-4 h-4" />
            Mapa
          </Link>
          <Link
            href="/mapa?mode=carretera"
            className="flex items-center gap-2 px-4 py-2 bg-white dark:bg-white/5 rounded-xl text-sm font-bold text-stone-600 dark:text-white/70 border border-stone-200 dark:border-white/10 hover:bg-stone-50 dark:hover:bg-white/10 transition-colors"
          >
            <Car className="w-4 h-4" />
            Estado Ruta
          </Link>

          {/* Spacer */}
          <div className="flex-1" />

          {/* Guardar en servidor */}
          <button
            onClick={handleSaveToServer}
            disabled={saveLoading || atractivos.length === 0}
            className="inline-flex items-center gap-2 px-4 py-2 bg-emerald-600 text-white rounded-xl text-sm font-bold hover:bg-emerald-500 disabled:opacity-40 disabled:cursor-not-allowed transition-colors"
          >
            {saveLoading ? (
              <Loader className="w-4 h-4 animate-spin" />
            ) : (
              <Cloud className="w-4 h-4" />
            )}
            {saveLoading ? 'Guardando...' : 'Guardar en servidor'}
          </button>

          {/* Eliminar plan remoto */}
          {hasServerPlan && (
            <button
              onClick={handleDeleteFromServer}
              disabled={deleteLoading}
              className={`inline-flex items-center gap-2 px-4 py-2 rounded-xl text-sm font-bold transition-colors ${
                confirmDelete
                  ? 'bg-red-600 text-white hover:bg-red-500'
                  : 'bg-white dark:bg-white/5 text-stone-600 dark:text-white/70 border border-stone-200 dark:border-white/10 hover:bg-red-50 dark:hover:bg-red-500/10 hover:text-red-600 dark:hover:text-red-400'
              }`}
            >
              {deleteLoading ? (
                <Loader className="w-4 h-4 animate-spin" />
              ) : (
                <Trash2 className="w-4 h-4" />
              )}
              {deleteLoading
                ? 'Eliminando...'
                : confirmDelete
                  ? 'Confirmar eliminación'
                  : 'Eliminar plan remoto'}
            </button>
          )}
        </div>

        {/* Zone groups */}
        {TRAMO_ORDER.filter((zona) => groupedByZone[zona]?.length > 0).map(
          (zona) => {
            const items = groupedByZone[zona];
            const info = TRAMO_INFO[zona];

            return (
              <div key={zona} className="space-y-3">
                {/* Zone header */}
                <div className="flex items-center gap-3">
                  <div className="w-8 h-8 bg-emerald-100 dark:bg-emerald-500/10 rounded-xl flex items-center justify-center flex-shrink-0">
                    <MapPin className="w-4 h-4 text-emerald-600 dark:text-emerald-400" />
                  </div>
                  <div className="flex-1">
                    <h2 className="text-sm font-black text-stone-900 dark:text-white uppercase tracking-wider">
                      {info?.label || ZONA_LABELS[zona] || zona}
                    </h2>
                    <p className="text-xs text-stone-400 dark:text-white/30 font-medium">
                      {info?.descripcion} · {info?.kmEstimados} km · ~
                      {info?.minutosEstimados}min
                    </p>
                  </div>
                  <span className="text-xs font-bold text-stone-400 dark:text-white/30 bg-stone-100 dark:bg-white/5 px-2 py-1 rounded-lg">
                    {items.length}
                  </span>
                </div>

                {/* Atractivos list */}
                <div className="space-y-2 pl-0 md:pl-11">
                  {items.map((atractivo) => {
                    const idx = order.indexOf(atractivo.id);

                    return (
                      <div
                        key={atractivo.id}
                        className={`group flex items-start gap-3 p-4 bg-white dark:bg-white/3 rounded-2xl border border-stone-100 dark:border-white/5 hover:border-emerald-200 dark:hover:border-emerald-500/20 transition-colors ${
                          atractivo.visitado ? 'opacity-60' : ''
                        }`}
                      >
                        {/* Reorder controls */}
                        <div className="flex flex-col gap-0.5 pt-1">
                          <button
                            onClick={() => moveUp(idx)}
                            disabled={idx === 0}
                            className="p-1 text-stone-300 dark:text-white/20 hover:text-stone-600 dark:hover:text-white/50 disabled:opacity-20 transition-colors"
                            title="Mover arriba"
                          >
                            <ArrowUp className="w-3.5 h-3.5" />
                          </button>
                          <GripVertical className="w-3.5 h-3.5 text-stone-200 dark:text-white/10" />
                          <button
                            onClick={() => moveDown(idx)}
                            disabled={idx === order.length - 1}
                            className="p-1 text-stone-300 dark:text-white/20 hover:text-stone-600 dark:hover:text-white/50 disabled:opacity-20 transition-colors"
                            title="Mover abajo"
                          >
                            <ArrowDown className="w-3.5 h-3.5" />
                          </button>
                        </div>

                        {/* Image thumbnail */}
                        {atractivo.imagenUrl && (
                          <div className="w-16 h-16 rounded-xl overflow-hidden flex-shrink-0 bg-stone-100 dark:bg-white/5 relative">
                            <SafeImage
                              src={atractivo.imagenUrl}
                              alt={atractivo.nombre}
                              fill
                              sizes="64px"
                              className="object-cover"
                            />
                          </div>
                        )}

                        {/* Content */}
                        <div className="flex-1 min-w-0">
                          <div className="flex items-start gap-2">
                            <h3
                              className={`font-bold text-stone-900 dark:text-white text-sm ${
                                atractivo.visitado ? 'line-through' : ''
                              }`}
                            >
                              {atractivo.nombre}
                            </h3>
                            {atractivo.categoria?.nombre && (
                              <span className="text-[9px] font-black uppercase tracking-wider text-stone-400 dark:text-white/30 bg-stone-100 dark:bg-white/5 px-2 py-0.5 rounded-full flex-shrink-0">
                                {atractivo.categoria.nombre}
                              </span>
                            )}
                          </div>
                          {atractivo.descripcion && (
                            <p className="text-xs text-stone-500 dark:text-white/40 mt-1 line-clamp-2">
                              {atractivo.descripcion}
                            </p>
                          )}

                          {/* Action buttons */}
                          <div className="flex items-center gap-2 mt-2">
                            <button
                              onClick={() => toggleVisitado(atractivo.id)}
                              className={`flex items-center gap-1.5 text-xs font-bold px-2.5 py-1 rounded-lg transition-colors ${
                                atractivo.visitado
                                  ? 'bg-emerald-100 dark:bg-emerald-500/10 text-emerald-600 dark:text-emerald-400'
                                  : 'bg-stone-100 dark:bg-white/5 text-stone-400 dark:text-white/30 hover:bg-stone-200 dark:hover:bg-white/10'
                              }`}
                            >
                              {atractivo.visitado ? (
                                <>
                                  <Check className="w-3 h-3" />
                                  Visitado
                                </>
                              ) : (
                                <>
                                  <CheckCircle className="w-3 h-3" />
                                  Marcar visitado
                                </>
                              )}
                            </button>
                            <Link
                              href={`/atractivos/${atractivo.slug}`}
                              className="text-xs font-bold text-emerald-600 dark:text-emerald-400 hover:text-emerald-500 transition-colors"
                            >
                              Ver detalle →
                            </Link>
                            <button
                              onClick={() => removeAtractivo(atractivo.id)}
                              className="ml-auto p-1 text-stone-300 dark:text-white/20 hover:text-red-400 transition-colors"
                              title="Quitar del itinerario"
                            >
                              <X className="w-3.5 h-3.5" />
                            </button>
                          </div>
                        </div>
                      </div>
                    );
                  })}
                </div>
              </div>
            );
          }
        )}

        {/* Footer summary */}
        <div className="mt-12 p-5 rounded-2xl bg-stone-100 dark:bg-white/3 border border-stone-200 dark:border-white/5">
          <div className="flex items-center gap-3 mb-3">
            <Info className="w-5 h-5 text-stone-400 dark:text-white/30" />
            <h3 className="text-sm font-black text-stone-700 dark:text-stone-300 uppercase tracking-wider">
              Resumen del Viaje
            </h3>
            {hasServerPlan && (
              <span className="inline-flex items-center gap-1 text-[10px] font-bold text-emerald-600 dark:text-emerald-400 bg-emerald-100 dark:bg-emerald-500/10 px-2 py-0.5 rounded-full ml-auto">
                <Cloud className="w-3 h-3" />
                En la nube
              </span>
            )}
          </div>
          <div className="grid grid-cols-2 sm:grid-cols-4 gap-4">
            <div>
              <p className="text-[10px] font-black text-stone-400 dark:text-white/30 uppercase tracking-wider">
                Atractivos
              </p>
              <p className="text-xl font-black text-stone-900 dark:text-white">
                {atractivos.length}
              </p>
            </div>
            <div>
              <p className="text-[10px] font-black text-stone-400 dark:text-white/30 uppercase tracking-wider">
                Visitados
              </p>
              <p className="text-xl font-black text-emerald-600 dark:text-emerald-400">
                {atractivos.filter((a) => a.visitado).length}
              </p>
            </div>
            <div>
              <p className="text-[10px] font-black text-stone-400 dark:text-white/30 uppercase tracking-wider">
                Zonas
              </p>
              <p className="text-xl font-black text-stone-900 dark:text-white">
                {Object.keys(groupedByZone).length}
              </p>
            </div>
            <div>
              <p className="text-[10px] font-black text-stone-400 dark:text-white/30 uppercase tracking-wider">
                Tiempo
              </p>
              <p className="text-xl font-black text-stone-900 dark:text-white">
                {eta.label}
              </p>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}
