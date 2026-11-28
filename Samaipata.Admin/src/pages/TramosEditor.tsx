import { useState, useCallback, useMemo, useRef, useEffect } from 'react';
import Map, {
  Marker,
  NavigationControl,
  Source,
  Layer,
} from 'react-map-gl/maplibre';
import type { MapRef, MapLayerMouseEvent } from 'react-map-gl/maplibre';
import maplibregl from 'maplibre-gl';
import 'maplibre-gl/dist/maplibre-gl.css';
import { Layout } from '../components/Layout';
import { ConfirmDialog } from '../components/shared/ConfirmDialog';
import {
  useTramos, useSaveTramo, parseCoords, TramoSaveError, CONFLICT_MESSAGE,
} from '../hooks/queries/useTramos';
import type { RutaTramo } from '../hooks/queries/useTramos';
import { toast } from 'sonner';
import {
  Save, Loader2, RotateCcw, AlertTriangle, Plus,
  Trash2, ChevronRight, MapPin, GripVertical,
} from 'lucide-react';

// ── Constants ───────────────────────────────────────────────
const MAP_STYLE = 'https://basemaps.cartocdn.com/gl/dark-matter-gl-style/style.json';
const INITIAL_VIEW = { longitude: -63.88, latitude: -18.18, zoom: 10 };

const SECTION_COLORS: Record<string, string> = {
  'sc-la-guardia': '#22c55e',
  'la-guardia-el-torno': '#3b82f6',
  'el-torno-angostura': '#f59e0b',
  'angostura-bermejo': '#ef4444',
  'bermejo-cuevas': '#8b5cf6',
  'cuevas-samaipata': '#06b6d4',
};

// ── Types ───────────────────────────────────────────────────
/** Editable segment. Coordinates are `[lat, lng]`, the same order the API stores. */
interface SectionData {
  zonaId: string;
  label: string;
  orden: number;
  coordenadas: [number, number][];
}

/** Last saved state of a segment, used to detect unsaved edits and as the concurrency version. */
interface SavedSection {
  label: string;
  coordsKey: string;
  version: number;
  updatedAt?: string | null;
  updatedBy?: string | null;
}

interface DragState {
  sectionIdx: number;
  pointIdx: number;
  isConnection: boolean; // first or last point shared with neighbor
}

// ── Helpers ─────────────────────────────────────────────────
/** Points are stored with 6 decimals (~0.1 m); keep that precision when editing. */
const roundCoord = (value: number) => Math.round(value * 1e6) / 1e6;

/** Neighbouring segments further apart than this (degrees, ~100 m) get a warning. */
const CONNECTION_TOLERANCE = 0.001;

const coordsKey = (coords: [number, number][]) => JSON.stringify(coords);

function toSection(t: RutaTramo): SectionData {
  return { zonaId: t.zonaId, label: t.label, orden: t.orden, coordenadas: parseCoords(t.coordenadasJson) };
}

function toSaved(t: RutaTramo): SavedSection {
  return {
    label: t.label,
    coordsKey: coordsKey(parseCoords(t.coordenadasJson)),
    version: t.version,
    updatedAt: t.updatedAt,
    updatedBy: t.updatedBy,
  };
}

/** Blocking errors: a segment needs at least 2 points to be saved. */
function validateSections(sections: SectionData[]): string[] {
  return sections
    .filter(s => s.coordenadas.length < 2)
    .map(s => `${s.label}: necesita al menos 2 puntos`);
}

/** Non-blocking warnings: neighbouring segments whose ends are far apart. */
function connectionWarnings(sections: SectionData[]): string[] {
  const warnings: string[] = [];
  for (let i = 0; i < sections.length - 1; i++) {
    const curr = sections[i];
    const next = sections[i + 1];
    const lastPt = curr.coordenadas[curr.coordenadas.length - 1];
    const firstPt = next.coordenadas[0];
    if (!lastPt || !firstPt) continue;
    if (Math.abs(lastPt[0] - firstPt[0]) > CONNECTION_TOLERANCE || Math.abs(lastPt[1] - firstPt[1]) > CONNECTION_TOLERANCE) {
      warnings.push(`${curr.label} ↔ ${next.label}: los extremos no coinciden`);
    }
  }
  return warnings;
}

function formatSavedAt(value?: string | null): string | null {
  if (!value) return null;
  const date = new Date(value);
  return Number.isNaN(date.getTime())
    ? null
    : date.toLocaleString('es-BO', { dateStyle: 'short', timeStyle: 'short' });
}

// ── Component ───────────────────────────────────────────────
export function TramosEditor() {
  const { data: tramos, isLoading, refetch } = useTramos();
  const saveMutation = useSaveTramo();
  const mapRef = useRef<MapRef>(null);

  const [sections, setSections] = useState<SectionData[]>([]);
  const [saved, setSaved] = useState<Record<string, SavedSection>>({});
  const [saveErrors, setSaveErrors] = useState<Record<string, string>>({});
  const [isSaving, setIsSaving] = useState(false);
  const [isRestoring, setIsRestoring] = useState(false);
  const [dragState, setDragState] = useState<DragState | null>(null);
  const [expandedSection, setExpandedSection] = useState<string | null>(null);
  const [panelOpen, setPanelOpen] = useState(true);
  const [confirmResetOpen, setConfirmResetOpen] = useState(false);
  const initialized = useRef(false);

  /** Replaces the editor state with the given saved segments (discarding unsaved edits). */
  const loadFromServer = useCallback((list: RutaTramo[]) => {
    const ordered = [...list].sort((x, y) => x.orden - y.orden);
    setSections(ordered.map(toSection));
    setSaved(Object.fromEntries(ordered.map(t => [t.zonaId, toSaved(t)])));
    setSaveErrors({});
  }, []);

  // Initialise once from the first load; later refetches must not wipe unsaved edits.
  useEffect(() => {
    if (tramos && !initialized.current) {
      initialized.current = true;
      loadFromServer(tramos);
    }
  }, [tramos, loadFromServer]);

  // Validation
  const errors = useMemo(() => validateSections(sections), [sections]);
  const warnings = useMemo(() => connectionWarnings(sections), [sections]);
  const isValid = errors.length === 0;

  const changedIds = useMemo(
    () => sections
      .filter(s => {
        const base = saved[s.zonaId];
        return !base || base.label !== s.label || base.coordsKey !== coordsKey(s.coordenadas);
      })
      .map(s => s.zonaId),
    [sections, saved]
  );

  // ── Drag handlers ───────────────────────────────────────
  const handleMarkerDragStart = useCallback(
    (sectionIdx: number, pointIdx: number) => {
      const isConnection =
        pointIdx === 0 && sectionIdx > 0 ||
        pointIdx === sections[sectionIdx].coordenadas.length - 1 &&
          sectionIdx < sections.length - 1;
      setDragState({ sectionIdx, pointIdx, isConnection });
    },
    [sections]
  );

  const handleMarkerDrag = useCallback(
    (e: { lngLat: { lng: number; lat: number } }) => {
      if (!dragState) return;
      const { sectionIdx, pointIdx, isConnection } = dragState;
      const newLng = roundCoord(e.lngLat.lng);
      const newLat = roundCoord(e.lngLat.lat);
      const pt: [number, number] = [newLat, newLng];

      setSections(prev => {
        const next = prev.map(s => ({
          ...s,
          coordenadas: [...s.coordenadas],
        }));

        // Update this point
        next[sectionIdx].coordenadas[pointIdx] = pt;

        // If connection point, update neighbor too
        if (isConnection) {
          // Last point of section → first point of next section
          if (pointIdx === prev[sectionIdx].coordenadas.length - 1 && sectionIdx < next.length - 1) {
            next[sectionIdx + 1].coordenadas[0] = pt;
          }
          // First point of section → last point of prev section
          if (pointIdx === 0 && sectionIdx > 0) {
            next[sectionIdx - 1].coordenadas[next[sectionIdx - 1].coordenadas.length - 1] = pt;
          }
        }

        return next;
      });
    },
    [dragState]
  );

  const handleMarkerDragEnd = useCallback(() => {
    setDragState(null);
  }, []);

  // ── Click to add point ──────────────────────────────────
  const handleMapClick = useCallback(
    (e: MapLayerMouseEvent) => {
      if (!expandedSection) return;
      const idx = sections.findIndex(s => s.zonaId === expandedSection);
      if (idx === -1) return;

      const { lng, lat } = e.lngLat;
      const pt: [number, number] = [roundCoord(lat), roundCoord(lng)];

      // Find closest segment and insert point
      setSections(prev => {
        const next = prev.map(s => ({ ...s, coordenadas: [...s.coordenadas] }));
        const coords = next[idx].coordenadas;

        // Find nearest segment
        let bestDist = Infinity;
        let insertIdx = coords.length; // default: append
        for (let i = 0; i < coords.length - 1; i++) {
          const [aLat, aLng] = coords[i];
          const [bLat, bLng] = coords[i + 1];
          // Point-to-segment distance
          const dx = bLng - aLng;
          const dy = bLat - aLat;
          const lenSq = dx * dx + dy * dy;
          const t = lenSq === 0 ? 0 : Math.max(0, Math.min(1, ((lng - aLng) * dx + (lat - aLat) * dy) / lenSq));
          const projLng = aLng + t * dx;
          const projLat = aLat + t * dy;
          const dist = (lng - projLng) ** 2 + (lat - projLat) ** 2;
          if (dist < bestDist) {
            bestDist = dist;
            insertIdx = i + 1;
          }
        }

        next[idx].coordenadas.splice(insertIdx, 0, pt);
        return next;
      });

      toast.success('Punto agregado', { duration: 1500 });
    },
    [expandedSection, sections]
  );

  // ── Remove point ────────────────────────────────────────
  const handleRemovePoint = useCallback(
    (sectionIdx: number, pointIdx: number) => {
      setSections(prev => {
        const next = prev.map(s => ({ ...s, coordenadas: [...s.coordenadas] }));
        if (next[sectionIdx].coordenadas.length <= 2) {
          toast.error('Mínimo 2 puntos por tramo');
          return prev;
        }
        next[sectionIdx].coordenadas.splice(pointIdx, 1);
        return next;
      });
    },
    []
  );

  // ── Save (one request per changed segment) ─────────────
  const handleSave = useCallback(async () => {
    if (!isValid) {
      toast.error('Corrija los errores antes de guardar');
      return;
    }
    if (changedIds.length === 0) {
      toast.info('No hay cambios para guardar');
      return;
    }

    setIsSaving(true);
    let savedCount = 0;
    let conflict = false;
    const failures: Record<string, string> = {};

    for (const zonaId of changedIds) {
      const section = sections.find(s => s.zonaId === zonaId);
      if (!section) continue;
      try {
        const result = await saveMutation.mutateAsync({
          zonaId,
          label: section.label,
          orden: section.orden,
          coordenadas: section.coordenadas,
          version: saved[zonaId]?.version ?? 0,
        });
        setSaved(prev => ({ ...prev, [zonaId]: toSaved(result) }));
        savedCount++;
      } catch (err) {
        if (err instanceof TramoSaveError && err.status === 409) conflict = true;
        failures[zonaId] = err instanceof Error ? err.message : 'No se pudo guardar el tramo';
      }
    }

    setSaveErrors(failures);
    setIsSaving(false);

    const failedCount = Object.keys(failures).length;
    if (failedCount === 0) {
      toast.success(savedCount === 1 ? '1 tramo guardado' : `${savedCount} tramos guardados`);
    } else if (conflict) {
      toast.error(CONFLICT_MESSAGE);
    } else {
      toast.error(failedCount === 1 ? 'No se pudo guardar 1 tramo' : `No se pudieron guardar ${failedCount} tramos`);
    }
  }, [isValid, changedIds, sections, saved, saveMutation]);

  // ── Restore the last saved drawing ─────────────────────
  const handleRestore = useCallback(async () => {
    setConfirmResetOpen(false);
    setIsRestoring(true);
    const result = await refetch();
    setIsRestoring(false);
    if (result.data) {
      loadFromServer(result.data);
      toast.success('Se cargó el último dibujo guardado');
    } else {
      toast.error('No se pudo cargar el último dibujo guardado. Sus cambios se mantienen.');
    }
  }, [refetch, loadFromServer]);

  // ── GeoJSON for lines ──────────────────────────────────
  const geojson = useMemo(() => ({
    type: 'FeatureCollection' as const,
    features: sections.map(s => ({
      type: 'Feature' as const,
      properties: { zonaId: s.zonaId, color: SECTION_COLORS[s.zonaId] ?? '#fff' },
      geometry: {
        type: 'LineString' as const,
        coordinates: s.coordenadas.map(([lat, lng]) => [lng, lat]),
      },
    })),
  }), [sections]);

  // ── All markers ────────────────────────────────────────
  const markers = useMemo(() => {
    const result: { key: string; lat: number; lng: number; sectionIdx: number; pointIdx: number; isConnection: boolean; color: string }[] = [];
    sections.forEach((s, si) => {
      s.coordenadas.forEach(([lat, lng], pi) => {
        const isConnection =
          (pi === 0 && si > 0) ||
          (pi === s.coordenadas.length - 1 && si < sections.length - 1);
        result.push({
          key: `${s.zonaId}-${pi}`,
          lat, lng,
          sectionIdx: si,
          pointIdx: pi,
          isConnection,
          color: SECTION_COLORS[s.zonaId] ?? '#fff',
        });
      });
    });
    return result;
  }, [sections]);

  if (isLoading) {
    return (
      <Layout>
        <div className="flex items-center justify-center py-20">
          <Loader2 className="w-8 h-8 animate-spin text-emerald-500" />
          <span className="ml-3 text-slate-400">Cargando tramos...</span>
        </div>
      </Layout>
    );
  }

  return (
    <Layout>
      <div className="flex gap-4 h-[calc(100vh-8rem)]">
        {/* ── Map ──────────────────────────────────────── */}
        <div className="flex-1 relative rounded-2xl overflow-hidden border border-slate-700">
          {expandedSection && (
            <div className="absolute top-3 left-1/2 -translate-x-1/2 z-10 flex items-center gap-2 px-4 py-2 bg-emerald-500/90 text-white text-sm font-bold rounded-full shadow-xl pointer-events-none">
              <Plus size={14} />
              Haga clic en el mapa para agregar puntos al tramo seleccionado
            </div>
          )}

          <Map
            ref={mapRef}
            mapStyle={MAP_STYLE}
            initialViewState={INITIAL_VIEW}
            style={{ width: '100%', height: '100%' }}
            cursor={expandedSection ? 'crosshair' : 'grab'}
            onClick={handleMapClick}
            mapLib={maplibregl}
            attributionControl={false}
          >
            <NavigationControl position="top-right" />

            {/* Lines */}
            <Source id="tramos" type="geojson" data={geojson}>
              <Layer
                id="tramo-lines"
                type="line"
                paint={{
                  'line-color': ['get', 'color'],
                  'line-width': 4,
                  'line-opacity': 0.9,
                }}
              />
            </Source>

            {/* Markers */}
            {markers.map(m => (
              <Marker
                key={m.key}
                longitude={m.lng}
                latitude={m.lat}
                anchor="center"
                draggable
                onDragStart={() => handleMarkerDragStart(m.sectionIdx, m.pointIdx)}
                onDrag={handleMarkerDrag}
                onDragEnd={handleMarkerDragEnd}
              >
                <div
                  className="group cursor-grab active:cursor-grabbing"
                  title={`${sections[m.sectionIdx]?.label} — punto ${m.pointIdx + 1}`}
                >
                  <div
                    className="w-4 h-4 rounded-full border-2 border-white shadow-lg transition-transform group-hover:scale-150"
                    style={{
                      backgroundColor: m.isConnection ? '#fff' : m.color,
                      borderColor: m.color,
                      boxShadow: `0 0 8px ${m.color}66`,
                    }}
                  />
                  {m.isConnection && (
                    <div className="absolute -top-1 -right-1 w-2 h-2 bg-amber-400 rounded-full" />
                  )}
                </div>
              </Marker>
            ))}
          </Map>

          {/* Legend */}
          <div className="absolute bottom-4 left-4 bg-slate-900/90 backdrop-blur-sm border border-slate-700 rounded-xl p-3 z-10">
            <p className="text-[10px] text-slate-400 font-semibold uppercase tracking-wider mb-2">
              Secciones
            </p>
            <div className="space-y-1.5">
              {sections.map(s => (
                <div key={s.zonaId} className="flex items-center gap-2">
                  <div
                    className="w-3 h-3 rounded-full"
                    style={{ backgroundColor: SECTION_COLORS[s.zonaId] }}
                  />
                  <span className="text-[10px] text-slate-300">
                    {s.label} ({s.coordenadas.length} pts)
                  </span>
                </div>
              ))}
              <div className="flex items-center gap-2 mt-1 pt-1 border-t border-slate-700">
                <div className="w-3 h-3 rounded-full bg-white border-2 border-amber-400" />
                <span className="text-[10px] text-slate-400">Punto de conexión</span>
              </div>
            </div>
          </div>
        </div>

        {/* ── Side Panel ──────────────────────────────── */}
        <div
          className={`${panelOpen ? 'w-80' : 'w-12'} bg-slate-800/50 border border-slate-700 rounded-2xl flex flex-col transition-all overflow-hidden flex-shrink-0`}
        >
          {/* Panel header */}
          <div className="flex items-center justify-between p-3 border-b border-slate-700">
            {panelOpen && (
              <h2 className="text-sm font-bold text-slate-100 flex items-center gap-2">
                <MapPin size={16} className="text-emerald-400" />
                Editor de Tramos
              </h2>
            )}
            <button
              onClick={() => setPanelOpen(!panelOpen)}
              aria-label={panelOpen ? 'Contraer panel' : 'Expandir panel'}
              className="p-1.5 hover:bg-slate-700 rounded-lg text-slate-400 hover:text-slate-200 transition-colors"
            >
              <ChevronRight size={16} className={`transition-transform ${panelOpen ? 'rotate-180' : ''}`} />
            </button>
          </div>

          {panelOpen && (
            <>
              {/* Validation */}
              {!isValid && (
                <div className="mx-3 mt-3 px-3 py-2 bg-red-500/10 border border-red-500/30 rounded-lg">
                  <div className="flex items-center gap-2 text-xs text-red-400 font-medium">
                    <AlertTriangle size={12} />
                    {errors.length} error{errors.length > 1 ? 'es' : ''}
                  </div>
                  {errors.map((e, i) => (
                    <p key={i} className="text-[10px] text-red-400/80 mt-1">{e}</p>
                  ))}
                </div>
              )}
              {warnings.length > 0 && (
                <div className="mx-3 mt-3 px-3 py-2 bg-amber-500/10 border border-amber-500/30 rounded-lg">
                  <div className="flex items-center gap-2 text-xs text-amber-300 font-medium">
                    <AlertTriangle size={12} aria-hidden="true" />
                    Avisos (no impiden guardar)
                  </div>
                  {warnings.map((w, i) => (
                    <p key={i} className="text-[10px] text-amber-300/80 mt-1">{w}</p>
                  ))}
                </div>
              )}

              {/* Section list */}
              <div className="flex-1 overflow-y-auto p-3 space-y-2">
                {sections.map((s, si) => {
                  const color = SECTION_COLORS[s.zonaId] ?? '#fff';
                  const isExpanded = expandedSection === s.zonaId;
                  const base = saved[s.zonaId];
                  const isChanged = changedIds.includes(s.zonaId);
                  const saveError = saveErrors[s.zonaId];
                  const savedAt = formatSavedAt(base?.updatedAt);
                  return (
                    <div
                      key={s.zonaId}
                      className={`bg-slate-900/50 border rounded-xl transition-all ${
                        saveError ? 'border-red-500/60' : isExpanded ? 'border-emerald-500/50' : 'border-slate-700'
                      }`}
                    >
                      {/* Section header */}
                      <button
                        onClick={() => setExpandedSection(isExpanded ? null : s.zonaId)}
                        aria-expanded={isExpanded}
                        className="w-full flex items-center gap-3 p-3 text-left"
                      >
                        <div
                          className="w-3 h-3 rounded-full flex-shrink-0"
                          style={{ backgroundColor: color }}
                        />
                        <div className="flex-1 min-w-0">
                          <p className="text-xs font-semibold text-slate-200 truncate">{s.label}</p>
                          <p className="text-[10px] text-slate-500">
                            {s.coordenadas.length} puntos
                            {isChanged && <span className="ml-1 text-amber-300">· sin guardar</span>}
                          </p>
                          {base && (
                            <p className="text-[10px] text-slate-500 truncate">
                              Versión {base.version}
                              {base.updatedBy ? ` · ${base.updatedBy}` : ''}
                              {savedAt ? ` · ${savedAt}` : ''}
                            </p>
                          )}
                        </div>
                        <GripVertical size={14} className="text-slate-600" />
                      </button>

                      {saveError && (
                        <p role="alert" className="mx-3 mb-3 px-2 py-1.5 rounded-lg bg-red-500/10 text-[11px] text-red-300">
                          {saveError}
                        </p>
                      )}

                      {/* Expanded: point list */}
                      {isExpanded && (
                        <div className="px-3 pb-3 space-y-1 border-t border-slate-700 pt-2">
                          {s.coordenadas.map(([lat, lng], pi) => {
                            const isConnection =
                              (pi === 0 && si > 0) ||
                              (pi === s.coordenadas.length - 1 && si < sections.length - 1);
                            return (
                              <div
                                key={pi}
                                className={`flex items-center gap-2 px-2 py-1 rounded-lg text-[10px] ${
                                  isConnection ? 'bg-amber-500/10' : 'bg-slate-800/50'
                                }`}
                              >
                                <span className="text-slate-500 w-4 text-center">{pi + 1}</span>
                                <span className="font-mono text-slate-300 flex-1">
                                  {lat.toFixed(3)}, {lng.toFixed(3)}
                                </span>
                                {isConnection && (
                                  <span className="text-amber-400 text-[8px] font-bold">🔗</span>
                                )}
                                <button
                                  onClick={(e) => {
                                    e.stopPropagation();
                                    handleRemovePoint(si, pi);
                                  }}
                                  className="p-0.5 hover:bg-red-500/20 rounded text-slate-500 hover:text-red-400 transition-colors"
                                  title="Eliminar punto"
                                  aria-label={`Eliminar punto ${pi + 1}`}
                                >
                                  <Trash2 size={10} />
                                </button>
                              </div>
                            );
                          })}
                          <p className="text-[9px] text-slate-600 mt-1 text-center">
                            Haga clic en el mapa para agregar puntos
                          </p>
                        </div>
                      )}
                    </div>
                  );
                })}
              </div>

              {/* Actions */}
              <div className="p-3 border-t border-slate-700 space-y-2">
                <button
                  onClick={() => setConfirmResetOpen(true)}
                  disabled={isSaving || isRestoring}
                  className="w-full flex items-center justify-center gap-2 px-4 py-2.5 bg-slate-700 hover:bg-slate-600 text-slate-300 text-sm font-medium rounded-xl transition-colors"
                >
                  {isRestoring ? <Loader2 size={14} className="animate-spin" /> : <RotateCcw size={14} />}
                  Restaurar último guardado
                </button>
                <button
                  onClick={() => void handleSave()}
                  disabled={!isValid || isSaving || isRestoring || changedIds.length === 0}
                  className="w-full flex items-center justify-center gap-2 px-4 py-2.5 bg-emerald-600 hover:bg-emerald-500 disabled:opacity-40 disabled:cursor-not-allowed text-white text-sm font-bold rounded-xl transition-all shadow-lg shadow-emerald-500/20"
                >
                  {isSaving ? (
                    <Loader2 size={14} className="animate-spin" />
                  ) : (
                    <Save size={14} />
                  )}
                  {isSaving
                    ? 'Guardando...'
                    : changedIds.length > 0
                      ? `Guardar cambios (${changedIds.length})`
                      : 'Sin cambios'}
                </button>
              </div>
            </>
          )}
        </div>
      </div>
      <ConfirmDialog
        isOpen={confirmResetOpen}
        title="Restaurar último guardado"
        message="Se descartarán los cambios sin guardar y se cargará el último dibujo guardado de cada tramo. No se guarda nada en el servidor."
        confirmLabel="Restaurar"
        onConfirm={() => void handleRestore()}
        onCancel={() => setConfirmResetOpen(false)}
      />
    </Layout>
  );
}
