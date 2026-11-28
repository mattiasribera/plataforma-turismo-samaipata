import { useState, useCallback, useRef, useEffect } from 'react';
import Map, {
  Marker,
  Popup,
  NavigationControl,
  ScaleControl,
  Source,
  Layer,
} from 'react-map-gl/maplibre';
import type { MapRef, MapLayerMouseEvent } from 'react-map-gl/maplibre';
import maplibregl from 'maplibre-gl';
import 'maplibre-gl/dist/maplibre-gl.css';
import { TIPO_LABELS, NIVEL_LABELS, NIVEL_EMOJI } from '../services/incidenteService';
import type { IncidenteProperties } from '../services/incidenteService';

const MAP_STYLE = 'https://basemaps.cartocdn.com/gl/dark-matter-gl-style/style.json';

const ROAD_LAYER = {
  id: 'ruta-line',
  type: 'line' as const,
  paint: {
    'line-color': '#10b981',
    'line-width': 5,
    'line-opacity': 0.8,
  },
};

const ROAD_SOURCE = {
  id: 'ruta-source',
  type: 'geojson' as const,
  data: { type: 'FeatureCollection' as const, features: [] },
};

const TIPO_EMOJI: Record<string, string> = {
  derrumbe: '🪨',
  accidente: '💥',
  inundacion: '🌊',
  obras: '🚧',
  animal: '🐄',
  nieve: '❄️',
  otro: '⚠️',
};

interface Coords {
  lng: number;
  lat: number;
}

interface Props {
  incidentes: IncidenteProperties[];
  onCreatePin: (coords: Coords) => void;
  onEdit: (incidente: IncidenteProperties) => void;
  onDelete: (id: number) => void;
  onToggleActive: (id: number, activo: boolean) => void;
}

const INITIAL_VIEW = {
  longitude: -63.020,
  latitude: -17.940,
  zoom: 9,
};

export function IncidenteMap({ incidentes, onCreatePin, onEdit, onDelete, onToggleActive }: Props) {
  const mapRef = useRef<MapRef>(null);
  const [dropMode, setDropMode] = useState(false);
  const [cursor, setCursor] = useState<string>('grab');
  const [selectedIncidente, setSelectedIncidente] = useState<IncidenteProperties | null>(null);
  const [hoveredId, setHoveredId] = useState<string | null>(null);
  const [routeGeoJSON, setRouteGeoJSON] = useState<any>(null);

  useEffect(() => {
    setCursor(dropMode ? 'crosshair' : 'grab');
  }, [dropMode]);

  // Fetch route GeoJSON from public folder (same as web)
  useEffect(() => {
    fetch('/ruta7-abc-simplified.json')
      .then(res => res.json())
      .then(data => {
        const roadFeature = data.features?.find(
          (f: { geometry?: { type?: string }; properties?: Record<string, unknown> }) => f.geometry?.type === 'LineString' && 
            (f.properties?.type === 'carretera' || f.properties?.type === 'road')
        );
        if (roadFeature) {
          setRouteGeoJSON({
            type: 'FeatureCollection',
            features: [roadFeature],
          });
        }
      })
      .catch(() => {
        // Silently fail - map works without road
      });
  }, []);

  const handleMapClick = useCallback(
    (e: MapLayerMouseEvent) => {
      if (!dropMode) return;
      const { lng, lat } = e.lngLat;
      onCreatePin({ lng, lat });
      setDropMode(false);
      setCursor('grab');
      mapRef.current?.flyTo({
        center: [lng, lat],
        zoom: 14,
        duration: 800,
      });
    },
    [dropMode, onCreatePin]
  );

  const handleKeyDown = useCallback(
    (e: React.KeyboardEvent) => {
      if (e.key === 'Escape' && dropMode) {
        setDropMode(false);
        setCursor('grab');
      }
    },
    [dropMode]
  );

  const isManual = (i: IncidenteProperties) => i.isManual;
  const isAutomatic = (i: IncidenteProperties) => !i.isManual;

  return (
    <div
      className="relative w-full h-full rounded-2xl overflow-hidden border border-slate-700"
      onKeyDown={handleKeyDown}
      tabIndex={0}
    >
      {/* Drop Pin Mode Banner */}
      {dropMode && (
        <div className="absolute top-3 left-1/2 -translate-x-1/2 z-10 flex items-center gap-2 px-4 py-2.5 bg-amber-500 text-black text-sm font-bold rounded-full shadow-xl pointer-events-none">
          <span className="text-base">📍</span>
          Haz clic en el mapa para ubicar el incidente · <kbd className="px-1.5 py-0.5 bg-black/20 rounded text-xs">Esc</kbd> para cancelar
        </div>
      )}

      <Map
        ref={mapRef}
        mapStyle={MAP_STYLE}
        initialViewState={INITIAL_VIEW}
        style={{ width: '100%', height: '100%' }}
        cursor={cursor}
        onClick={handleMapClick}
        mapLib={maplibregl}
        attributionControl={false}
      >
        <NavigationControl position="top-right" />
        <ScaleControl position="bottom-left" unit="metric" />

        {/* Carretera RN7 from GeoJSON */}
        {routeGeoJSON && (
          <Source id="ruta-source" type="geojson" data={routeGeoJSON}>
            <Layer {...ROAD_LAYER} />
          </Source>
        )}

        {/* Incidentes manuales — naranja con borde */}
        {incidentes
          .filter(i => isManual(i) && i.activo)
          .map(inc => (
            <Marker
              key={inc.id}
              longitude={inc.longitud}
              latitude={inc.latitud}
              anchor="bottom"
              onClick={(e) => {
                e.originalEvent.stopPropagation();
                setSelectedIncidente(inc);
              }}
            >
              <div
                className={`relative group cursor-pointer transition-transform duration-150 ${
                  hoveredId === inc.id ? 'scale-125 z-20' : 'hover:scale-110'
                }`}
                onMouseEnter={() => setHoveredId(inc.id)}
                onMouseLeave={() => setHoveredId(null)}
              >
                <div className="relative">
                  <div className="absolute -inset-1 bg-white/30 rounded-full" />
                  <div className="relative w-8 h-8 bg-orange-500 rounded-full flex items-center justify-center shadow-lg shadow-orange-500/50 border-2 border-white">
                    <span className="text-sm">{TIPO_EMOJI[inc.tipo] ?? '⚠️'}</span>
                  </div>
                  <div className="absolute -bottom-1 left-1/2 -translate-x-1/2 w-0 h-0 border-l-4 border-r-4 border-t-4 border-l-transparent border-r-transparent border-t-orange-500" />
                </div>
                {inc.nivel === 3 && (
                  <div className="absolute -top-1 -right-1 w-3 h-3 bg-red-500 rounded-full border border-white animate-pulse" />
                )}
              </div>
            </Marker>
          ))}

        {/* Incidentes automáticos — azul */}
        {incidentes
          .filter(i => isAutomatic(i) && i.activo)
          .map(inc => (
            <Marker
              key={inc.id}
              longitude={inc.longitud}
              latitude={inc.latitud}
              anchor="bottom"
              onClick={e => {
                e.originalEvent.stopPropagation();
                setSelectedIncidente(inc);
              }}
            >
              <div
                className={`relative group cursor-pointer transition-transform duration-150 ${
                  hoveredId === inc.id ? 'scale-125 z-20' : 'hover:scale-110'
                }`}
                onMouseEnter={() => setHoveredId(inc.id)}
                onMouseLeave={() => setHoveredId(null)}
              >
                <div className="relative">
                  <div className="absolute -inset-1 bg-white/30 rounded-full" />
                  <div className="relative w-7 h-7 bg-blue-500 rounded-full flex items-center justify-center shadow-lg shadow-blue-500/40 border-2 border-white/50">
                    <span className="text-xs">{TIPO_EMOJI[inc.tipo] ?? '⚠️'}</span>
                  </div>
                  <div className="absolute -bottom-1 left-1/2 -translate-x-1/2 w-0 h-0 border-l-4 border-r-4 border-t-4 border-l-transparent border-r-transparent border-t-blue-500" />
                </div>
                {inc.nivel === 3 && (
                  <div className="absolute -top-1 -right-1 w-3 h-3 bg-red-500 rounded-full border border-white animate-pulse" />
                )}
              </div>
            </Marker>
          ))}

        {/* Popup */}
        {selectedIncidente && (
          <Popup
            longitude={selectedIncidente.longitud}
            latitude={selectedIncidente.latitud}
            anchor="bottom"
            offset={20}
            closeOnClick={false}
            onClose={() => setSelectedIncidente(null)}
            className="incident-popup"
          >
            <div className="min-w-[220px] p-3">
              <div className="flex items-center justify-between mb-2">
                <span className="text-2xl">{TIPO_EMOJI[selectedIncidente.tipo]}</span>
                <span className={`text-xs font-bold px-2 py-0.5 rounded-full
                  ${selectedIncidente.nivel === 1 ? 'bg-blue-100 text-blue-700' :
                    selectedIncidente.nivel === 2 ? 'bg-yellow-100 text-yellow-700' :
                    'bg-red-100 text-red-700'}`}>
                  {NIVEL_EMOJI[selectedIncidente.nivel]} {NIVEL_LABELS[selectedIncidente.nivel]}
                </span>
              </div>
              <h3 className="font-bold text-gray-900 text-sm mb-1">{selectedIncidente.titulo}</h3>
              <p className="text-xs text-gray-600 mb-2">{selectedIncidente.descripcion}</p>
              <div className="text-[10px] text-gray-400 space-y-0.5">
                <p>{TIPO_LABELS[selectedIncidente.tipo]}</p>
                <p>{selectedIncidente.latitud.toFixed(4)}°, {selectedIncidente.longitud.toFixed(4)}°</p>
                <p className={selectedIncidente.isManual ? 'text-orange-500 font-medium' : 'text-blue-500'}>
                  {selectedIncidente.isManual ? '🔒 Manual' : '🤖 ABC'}
                </p>
              </div>
              <div className="flex gap-2 mt-3 pt-2 border-t">
                <button
                  onClick={() => { onEdit(selectedIncidente); setSelectedIncidente(null); }}
                  className="flex-1 text-xs bg-blue-500 hover:bg-blue-600 text-white font-medium py-1.5 rounded-lg transition-colors"
                >
                  Editar
                </button>
                <button
                  onClick={() => { onToggleActive(selectedIncidente.id, !selectedIncidente.activo); setSelectedIncidente(null); }}
                  className={`flex-1 text-xs font-medium py-1.5 rounded-lg transition-colors ${
                    selectedIncidente.activo
                      ? 'bg-slate-200 hover:bg-slate-300 text-slate-700'
                      : 'bg-green-500 hover:bg-green-600 text-white'
                  }`}
                >
                  {selectedIncidente.activo ? 'Desactivar' : 'Activar'}
                </button>
                <button
                  onClick={() => { onDelete(selectedIncidente.id); setSelectedIncidente(null); }}
                  className="flex-1 text-xs bg-red-500 hover:bg-red-600 text-white font-medium py-1.5 rounded-lg transition-colors"
                >
                  Eliminar
                </button>
              </div>
            </div>
          </Popup>
        )}
      </Map>

      {/* Toolbar */}
      <div className="absolute bottom-4 right-4 flex flex-col gap-2 z-10">
        <button
          onClick={() => {
            setDropMode(m => !m);
          }}
          className={`flex items-center gap-2 px-4 py-2.5 rounded-xl text-sm font-bold shadow-lg transition-all
            ${dropMode
              ? 'bg-amber-500 text-black animate-pulse'
              : 'bg-slate-800 text-slate-200 border border-slate-700 hover:bg-slate-700'
            }`}
        >
          <span>{dropMode ? '✕' : '＋'}</span>
          <span>{dropMode ? 'Cancelar' : 'Agregar Incidente'}</span>
        </button>
      </div>

      {/* Legend */}
      <div className="absolute bottom-4 left-4 bg-slate-900/90 backdrop-blur-sm border border-slate-700 rounded-xl p-3 z-10">
        <p className="text-[10px] text-slate-400 font-semibold uppercase tracking-wider mb-2">Leyenda</p>
        <div className="space-y-1.5">
          <div className="flex items-center gap-2">
            <div className="w-4 h-4 bg-orange-500 rounded-full border-2 border-white shadow shadow-orange-500/40" />
            <span className="text-xs text-slate-300">Manual (Admin)</span>
          </div>
          <div className="flex items-center gap-2">
            <div className="w-4 h-4 bg-blue-500 rounded-full border-2 border-white/50 shadow shadow-blue-500/30" />
            <span className="text-xs text-slate-300">Automático (ABC)</span>
          </div>
          <div className="flex items-center gap-2">
            <div className="w-3 h-3 bg-red-500 rounded-full animate-pulse" />
            <span className="text-xs text-slate-300">Cerrado</span>
          </div>
          <div className="flex items-center gap-2 mt-1 pt-1 border-t border-slate-700">
            <div className="w-8 h-0.5 bg-green-500/60 rounded-full" />
            <span className="text-xs text-slate-300">Ruta RN7</span>
          </div>
        </div>
      </div>
    </div>
  );
}

function RouteLine({ coordinates }: { coordinates: [number, number][] }) {
  return (
    <svg
      style={{
        position: 'absolute',
        top: 0,
        left: 0,
        width: '100%',
        height: '100%',
        pointerEvents: 'none',
        overflow: 'visible',
      }}
    >
      <defs>
        <linearGradient id="road-gradient" x1="0" y1="0" x2="1" y2="0">
          <stop offset="0%" stopColor="rgb(34,197,94)" stopOpacity="0.6" />
          <stop offset="100%" stopColor="rgb(34,197,94)" stopOpacity="0.3" />
        </linearGradient>
      </defs>
      <polyline
        fill="none"
        stroke="url(#road-gradient)"
        strokeWidth="5"
        strokeLinecap="round"
        strokeLinejoin="round"
        points={coordinates.map(([x, y]) => `${x},${y}`).join(' ')}
      />
      <polyline
        fill="none"
        stroke="rgba(34,197,94,0.15)"
        strokeWidth="12"
        strokeLinecap="round"
        strokeLinejoin="round"
        points={coordinates.map(([x, y]) => `${x},${y}`).join(' ')}
      />
    </svg>
  );
}
