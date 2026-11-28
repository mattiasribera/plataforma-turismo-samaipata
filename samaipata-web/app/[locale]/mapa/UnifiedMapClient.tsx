'use client';

import { useState, useCallback, useEffect, useRef, useMemo } from 'react';
import { useLocale, useTranslations } from 'next-intl';
import { Popup, Marker } from 'react-map-gl/maplibre';
import type { MapLayerMouseEvent } from 'react-map-gl/maplibre';
import type maplibregl from 'maplibre-gl';
import { 
  Map, MapPin, Clock, 
  Expand, Crosshair, AlertTriangle, AlertCircle, X
} from 'lucide-react';

// Componentes Extraídos
import { RoadMonitorSidebar } from '@/components/maps/RoadMonitorSidebar';
import { TourismSidebar } from './TourismSidebar';

// Otros subcomponentes y hooks
import { Skeleton } from '@/components/ui/skeleton';
import { useOfflineContext } from '@/components/providers/OfflineProvider';
import { useRoadStatus, TRAMO_IDS } from '@/hooks/useRoadStatus';
import { useMapMarkers } from '@/hooks/useMapMarkers';
import { useMapLayers, type MapLayer } from '@/hooks/useMapLayers';
import { useCarreteraPolling } from '@/hooks/useCarreteraPolling';
import { useMapState } from '@/hooks/useMapState';
import { SAMAIPATA_CENTER, ZOOM_LEVEL } from '@/lib/map-constants';
import { cn } from '@/lib/utils';
import { MapBaseClient, MapFlyController } from '@/components/maps';
import { MapRoadLayer, extractRoadPopupInfo, getTramoGeometry, type TramoPopupInfo } from '@/components/maps/MapRoadLayer';
import { MapMarkerLayer } from '@/components/maps/MapMarkerLayer';
import { MapRetenesLayer } from '@/components/maps/MapRetenesLayer';
import { MapTripLayer } from '@/components/maps/MapTripLayer';
import { MarkerPopupContent } from '@/components/maps/MarkerPopupContent';
import { useAlertasPolling } from '@/hooks/useAlertasPolling';
import { useCarreteraSummary } from '@/hooks/useCarreteraSummary';
import type { Feature, LineString, FeatureCollection } from 'geojson';
import { calcularETA } from './rn7-coords';
import {
  DESKTOP_POPUP_HEIGHT_PX,
  MOBILE_QUERY,
  TOP_OVERLAY_PX,
  fitMapToRoute,
  getDesktopMapPadding,
  getMobileMapPadding,
} from './map-camera';
import 'maplibre-gl/dist/maplibre-gl.css';

export type UnifiedMapMode = 'lugares' | 'carretera';

const CARRRETERA_VIEW = { latitude: -17.98, longitude: -63.53, zoom: 9 };

const TRAMO_LABELS: Record<string, string> = {
  'sc-la-guardia': 'Santa Cruz → La Guardia',
  'la-guardia-el-torno': 'La Guardia → El Torno',
  'el-torno-angostura': 'El Torno → La Angostura',
  'angostura-bermejo': 'La Angostura → Bermejo',
  'bermejo-cuevas': 'Bermejo → Las Cuevas',
  'cuevas-samaipata': 'Las Cuevas → Samaipata',
};

interface UnifiedMapClientProps {
  routeGeoJSON: FeatureCollection | Feature<LineString>;
  retenes?: unknown[];
  initialMode?: UnifiedMapMode;
}

function useIsMobileMap() {
  const [isMobile, setIsMobile] = useState(false);
  useEffect(() => {
    const mql = window.matchMedia(MOBILE_QUERY);
    const update = () => setIsMobile(mql.matches);
    update();
    mql.addEventListener('change', update);
    return () => mql.removeEventListener('change', update);
  }, []);
  return isMobile;
}

function tramoStatusClass(nivel: number) {
  return nivel === 1 ? 'bg-emerald-500/20 text-emerald-400' :
    nivel === 2 ? 'bg-amber-500/20 text-amber-400' : 'bg-red-500/20 text-red-400';
}

function tramoStatusLabel(nivel: number) {
  return nivel === 1 ? 'TRANSITABLE' : nivel === 2 ? 'PRECAUCIÓN' : 'BLOQUEADO';
}

function ModeToggle({ 
  mode, 
  onChange 
}: { 
  mode: UnifiedMapMode; 
  onChange: (m: UnifiedMapMode) => void 
}) {
  return (
    <div 
      className="absolute z-[100] flex items-center gap-1 p-1 bg-stone-900/80 backdrop-blur-xl rounded-full shadow-2xl border border-white/10"
      style={{ top: '7rem', left: '50%', transform: 'translateX(-50%)' }}
    >
      <button
        onClick={() => onChange('lugares')}
        className={`flex items-center gap-1.5 px-4 py-2 rounded-full text-xs font-black tracking-widest uppercase transition-all duration-300 ${
          mode === 'lugares'
            ? 'bg-emerald-500 text-white shadow-[0_0_20px_rgba(16,185,129,0.4)] scale-105'
            : 'text-stone-400 hover:text-white hover:bg-white/10'
        }`}
      >
        <MapPin className="w-3.5 h-3.5" />
        <span>Turismo</span>
      </button>
      <button
        onClick={() => onChange('carretera')}
        className={`flex items-center gap-1.5 px-4 py-2 rounded-full text-xs font-black tracking-widest uppercase transition-all duration-300 ${
          mode === 'carretera'
            ? 'bg-amber-500 text-white shadow-[0_0_20px_rgba(245,158,11,0.4)] scale-105'
            : 'text-stone-400 hover:text-white hover:bg-white/10'
        }`}
      >
        <Map className="w-3.5 h-3.5" />
        <span>Ruta RN7</span>
      </button>
    </div>
  );
}

function ETABadge({ routeGeoJSON, compact = false }: { routeGeoJSON: FeatureCollection; compact?: boolean }) {
  const tramosStatusMap: Record<string, number> = {};
  if (routeGeoJSON?.features) {
    for (const feature of routeGeoJSON.features) {
      const zona = feature.properties?.zona;
      const nivel = feature.properties?.nivel ?? 1;
      if (zona) tramosStatusMap[zona] = nivel;
    }
  }
  const eta = calcularETA(Object.keys(tramosStatusMap).length > 0 ? tramosStatusMap : null);

  const colors = {
    cerrado: 'bg-red-600/90 border-red-400/30 text-white',
    precaucion: 'bg-amber-500/90 border-amber-300/30 text-stone-900',
    libre: 'bg-emerald-600/90 border-emerald-400/30 text-white'
  };

  const currentStyle = eta.estado === 'cerrado' ? colors.cerrado : eta.estado === 'precaucion' ? colors.precaucion : colors.libre;

  const status = eta.estado === 'cerrado' ? 'Bloqueada' : 'En vivo';

  // Single line on mobile, where it sits in the narrow strip above the bottom sheet.
  if (compact) {
    return (
      <div className={`flex items-center gap-2 px-3 py-2 rounded-xl backdrop-blur-xl border shadow-xl whitespace-nowrap ${currentStyle}`}>
        <Clock className="w-3.5 h-3.5 shrink-0" />
        <p className="text-[11px] font-black uppercase tracking-wider">{eta.label} desde SCZ</p>
        <p className="text-[10px] font-medium opacity-80">· {status}</p>
      </div>
    );
  }

  return (
    <div className={`flex items-center gap-2 px-4 py-3 rounded-xl backdrop-blur-xl border shadow-xl ${currentStyle}`}>
      <Clock className="w-4 h-4" />
      <div>
        <p className="text-xs font-black uppercase tracking-wider">{eta.label} desde SCZ</p>
        <p className="text-[10px] font-medium opacity-80">120 km · {status}</p>
      </div>
    </div>
  );
}

/**
 * Live road alert card for alert levels 2 (caution) and 3 (blocked). `compact` fits the
 * narrow mobile strip above the bottom sheet, where the ETA badge below it already says
 * "En vivo", so only the live dot is kept.
 */
function RoadAlertCard({ nivelAlerta, reason, compact = false }: {
  nivelAlerta: number;
  reason: string | null;
  compact?: boolean;
}) {
  const blocked = nivelAlerta === 3;
  return (
    <div className={cn(
      "flex items-center rounded-2xl shadow-2xl backdrop-blur-xl border pointer-events-auto",
      compact ? "w-full gap-2.5 px-3 py-2" : "inline-flex gap-3 px-5 py-3 max-w-md",
      blocked
        ? "bg-red-600/90 border-red-400/30 text-white"
        : "bg-amber-500/90 border-amber-300/30 text-stone-900"
    )}>
      <div className={cn(
        "rounded-full flex items-center justify-center shrink-0",
        compact ? "w-8 h-8" : "w-10 h-10",
        blocked ? "bg-red-500 animate-pulse" : "bg-amber-400"
      )}>
        <AlertTriangle className={cn(
          compact ? "w-4 h-4" : "w-5 h-5",
          blocked ? "text-white" : "text-amber-800"
        )} />
      </div>
      <div className="min-w-0 flex-1">
        <p className="text-sm font-bold leading-tight truncate">
          {blocked ? 'Ruta Bloqueada' : 'Precaución en la ruta'}
        </p>
        <p className={cn("text-xs opacity-80 truncate", !compact && "max-w-[200px]")}>
          {reason || (blocked ? 'Tramo cerrado al tránsito' : 'Conducir con precaución')}
        </p>
      </div>
      <div className="flex items-center gap-1 ml-auto shrink-0">
        <span className={cn(
          "w-2 h-2 rounded-full",
          blocked ? "bg-red-300 animate-ping" : "bg-amber-300"
        )} />
        {!compact && (
          <span className="text-[10px] font-bold uppercase tracking-wider opacity-70">En vivo</span>
        )}
      </div>
    </div>
  );
}

export default function UnifiedMapClient({ 
  routeGeoJSON, 
  retenes = [],
  initialMode = 'lugares' 
}: UnifiedMapClientProps) {
  const locale = useLocale();
  const tCommon = useTranslations('Common');
  const isMobile = useIsMobileMap();
  const tramoCardRef = useRef<HTMLDivElement>(null);
  // Single source of the map instance for every camera action. This component renders
  // the <Map>, so useMap() here has no provider; MapBaseClient hands us the instance on load.
  const [loadedMap, setLoadedMap] = useState<maplibregl.Map | null>(null);
  const { isOnline } = useOfflineContext();

  const [mapMode, setMapMode] = useState<UnifiedMapMode>(initialMode);
  const [roadPopup, setRoadPopup] = useState<TramoPopupInfo | null>(null);
  const [userLocation, setUserLocation] = useState<{latitude: number; longitude: number} | null>(null);
  const [selectedMarker, setSelectedMarker] = useState<{
    id: string; nombre: string; slug: string;
    latitud: number; longitud: number;
    categoria: { slug?: string; nombre: string } | null;
    imagenUrl: string | null;
    tipo: string;
  } | null>(null);

  const { roadStatus } = useRoadStatus();
  const { markers, loading, error, searchQuery, setSearchQuery } = useMapMarkers();
  const { visibleLayers, toggleLayer } = useMapLayers();
  const { data: carreteraPolling } = useCarreteraPolling();
  const { alertas } = useAlertasPolling();
  const { summary: roadSummary } = useCarreteraSummary();
  const { mounted, flyToCenter, showPanel, setShowPanel, flyTo } = useMapState();
  const isIncidentesVisible = visibleLayers.has('incidentes');
  const isRoadVisible = visibleLayers.has('carretera');


  const tramosStatus = roadStatus?.tramos;

  const handleMapClick = useCallback((e: MapLayerMouseEvent) => {
    const feature = e.features?.[0];
    const info = extractRoadPopupInfo(feature);
    // The route GeoJSON carries no `nivel`; read the live status so the badge is accurate.
    setRoadPopup(info ? { ...info, nivel: tramosStatus?.[info.zona] ?? 1 } : null);
  }, [tramosStatus]);

  const handleTramoSelect = useCallback((zona: string) => {
    const geometry = getTramoGeometry(routeGeoJSON, zona);
    if (!geometry) return;
    setRoadPopup({
      longitude: geometry.north[0],
      latitude: geometry.north[1],
      zona,
      nivel: tramosStatus?.[zona] ?? 1,
      mensaje: null,
    });
  }, [routeGeoJSON, tramosStatus]);

  /** Padding that keeps framed content clear of the overlays above `topPx` and at the edges. */
  const getCameraPadding = useCallback((map: maplibregl.Map, topPx: number) => (
    isMobile ? getMobileMapPadding(map, topPx) : getDesktopMapPadding(map, topPx)
  ), [isMobile]);

  // Frame the selected tramo so it stays fully visible: on mobile between the tramo card
  // and the bottom sheet, on desktop below the popup anchored at its northernmost point.
  const selectedZona = roadPopup?.zona;
  useEffect(() => {
    if (!loadedMap || !selectedZona) return;
    const geometry = getTramoGeometry(routeGeoJSON, selectedZona);
    if (!geometry) return;
    const topPx = isMobile
      ? tramoCardRef.current?.getBoundingClientRect().bottom ?? TOP_OVERLAY_PX + 80
      : TOP_OVERLAY_PX + DESKTOP_POPUP_HEIGHT_PX;
    loadedMap.fitBounds(geometry.bounds, {
      padding: getCameraPadding(loadedMap, topPx),
      maxZoom: 14,
      duration: 800,
    });
  }, [isMobile, loadedMap, routeGeoJSON, selectedZona, getCameraPadding]);

  // Frame the whole route on load and on every switch to road mode, clear of the overlays
  // (the default view leaves part of it under the mobile sheet or the desktop sidebar).
  useEffect(() => {
    if (!loadedMap || mapMode !== 'carretera') return;
    fitMapToRoute(loadedMap, routeGeoJSON, getCameraPadding(loadedMap, TOP_OVERLAY_PX));
  }, [loadedMap, mapMode, routeGeoJSON, getCameraPadding]);

  const handleFitToRoute = useCallback(() => {
    if (loadedMap) fitMapToRoute(loadedMap, routeGeoJSON, getCameraPadding(loadedMap, TOP_OVERLAY_PX));
  }, [loadedMap, routeGeoJSON, getCameraPadding]);

  // GPS Watch Position
  useEffect(() => {
    if (!navigator.geolocation) return;
    const id = navigator.geolocation.watchPosition(
      (pos) => setUserLocation({ latitude: pos.coords.latitude, longitude: pos.coords.longitude }),
      () => {},
      { enableHighAccuracy: true, maximumAge: 10000, timeout: 5000 }
    );
    return () => navigator.geolocation.clearWatch(id);
  }, []);

  if (!mounted) return <div className="h-screen w-full flex items-center justify-center bg-black"><div className="w-8 h-8 border-4 border-emerald-500/20 border-t-emerald-500 rounded-full animate-spin" /></div>;
  if (!isOnline) return <div className="h-screen flex items-center justify-center bg-black text-stone-500">Modo offline - Conéctate para ver el mapa</div>;
  if (loading) return <div className="h-screen w-full bg-black"><Skeleton className="w-full h-full" /></div>;
  if (error) return <div className="h-screen flex items-center justify-center bg-black text-red-500">Error: {error}</div>;

  return (
    <div className="relative h-screen w-full bg-surface-dark overflow-hidden">
      {/* 1. Mode Toggle (Z-Index 100) */}
      <ModeToggle mode={mapMode} onChange={setMapMode} />

      {/* Road alert (level >= 2), desktop only: on mobile it is stacked above the bottom
          sheet with the ETA badge (RoadMonitorSidebar mobileAccessory) so it never covers it. */}
      {mapMode === 'carretera' && roadSummary && roadSummary.nivelAlerta >= 2 && (
        <div className="hidden lg:flex absolute bottom-32 left-4 right-4 z-[90] justify-center pointer-events-none">
          <RoadAlertCard nivelAlerta={roadSummary.nivelAlerta} reason={roadSummary.reason} />
        </div>
      )}

      {/* 2. Sidebar Lógica (Z-Index 90) */}
      {mapMode === 'lugares' ? (
        showPanel && (
          <TourismSidebar
            markers={markers}
            searchQuery={searchQuery}
            onSearchChange={setSearchQuery}
            onMarkerSelect={(m) => flyTo(m.latitud, m.longitud)}
            onClose={() => setShowPanel(false)}
          />
        )
      ) : (
        <RoadMonitorSidebar 
          tramos={roadStatus?.tramos || {}}
          labels={TRAMO_LABELS}
          tramoIds={TRAMO_IDS}
          onTramoClick={handleTramoSelect}
          mobileAccessory={
            <div className="flex flex-col items-start gap-2">
              {roadSummary && roadSummary.nivelAlerta >= 2 && (
                <RoadAlertCard nivelAlerta={roadSummary.nivelAlerta} reason={roadSummary.reason} compact />
              )}
              <ETABadge routeGeoJSON={routeGeoJSON as unknown as FeatureCollection} compact />
            </div>
          }
        />
      )}

      {/* 3. Canvas del Mapa */}
      <MapBaseClient
        initialViewState={mapMode === 'carretera' ? CARRRETERA_VIEW : { latitude: SAMAIPATA_CENTER.lat, longitude: SAMAIPATA_CENTER.lng, zoom: ZOOM_LEVEL }}
        interactiveLayerIds={mapMode === 'carretera' ? ['ruta-line'] : []}
        onClick={handleMapClick}
        onMapLoad={setLoadedMap}
        className="h-full w-full"
        // Keep the zoom buttons clear of the EmergencyFab / GPS FAB column on the right.
        navigationControlStyle={{ marginBottom: isMobile ? (userLocation ? '14.75rem' : '11rem') : '107px' }}
      >
        <MapFlyController flyToCenter={flyToCenter} />

        <MapRoadLayer
          routeGeoJSON={mapMode === 'carretera' ? routeGeoJSON : null}
          tramosMap={roadStatus?.tramos || {}}
        />

        {mapMode === 'lugares' && (
          <MapMarkerLayer
            markers={markers}
            selectedId={selectedMarker?.id ?? null}
            onMarkerClick={(m) => {
              flyTo(m.latitud, m.longitud);
              setSelectedMarker({
                id: m.id,
                nombre: m.nombre,
                slug: m.slug,
                latitud: m.latitud,
                longitud: m.longitud,
                categoria: m.categoria ? { slug: m.categoria.slug, nombre: m.categoria.nombre } : null,
                imagenUrl: m.imagenUrl || m.imagenPrincipal || null,
                tipo: m.tipo,
              });
            }}
          />
        )}

        {mapMode === 'carretera' && retenes && retenes.length > 0 && <MapRetenesLayer retenes={retenes as Array<unknown> as never[]} />}


        <MapTripLayer />

        {/* GPS Marker — ubicación actual del turista */}
        {userLocation && (
          <Marker latitude={userLocation.latitude} longitude={userLocation.longitude}>
            <div className="relative w-6 h-6 flex items-center justify-center">
              <div className="absolute w-6 h-6 bg-emerald-500/30 rounded-full animate-ping" />
              <div className="w-4 h-4 bg-emerald-500 rounded-full border-[3px] border-white shadow-lg" />
            </div>
          </Marker>
        )}

        {/* Alertas Vivas — marcadores pulsantes */}
        {(alertas ?? []).filter(a => a.activa).map(alerta => {
          const coords = alerta.zonaAfectada?.split(',').map(Number);
          if (!coords || coords.length < 2 || isNaN(coords[0]) || isNaN(coords[1])) return null;
          return (
            <Marker key={alerta.id} latitude={coords[0]} longitude={coords[1]}>
              <button
                onClick={() => flyTo(coords[0], coords[1])}
                className={`relative w-8 h-8 flex items-center justify-center ${
                  alerta.severidadValor >= 2 ? 'text-red-500' :
                  alerta.severidadValor >= 1 ? 'text-amber-500' : 'text-emerald-500'
                }`}
                title={alerta.titulo}
              >
                <div className={`absolute inset-0 rounded-full bg-current/30 animate-ping ${
                  alerta.severidadValor >= 2 ? 'opacity-80' : 'opacity-50'
                }`} />
                <AlertTriangle className="w-5 h-5 relative z-10 text-white drop-shadow-lg" fill="currentColor" />
              </button>
            </Marker>
          );
        })}

        {/* Popup de marcador — Infomercial Slate Boutique */}
        {mapMode === 'lugares' && selectedMarker && (
          <Popup
            longitude={selectedMarker.longitud}
            latitude={selectedMarker.latitud}
            anchor="bottom"
            onClose={() => setSelectedMarker(null)}
            closeButton={true}
            offset={20}
          >
            <MarkerPopupContent
              nombre={selectedMarker.nombre}
              slug={selectedMarker.slug}
              tipo={selectedMarker.tipo}
              latitud={selectedMarker.latitud}
              longitud={selectedMarker.longitud}
              categoria={selectedMarker.categoria}
              imagenUrl={selectedMarker.imagenUrl}
              locale={locale}
            />
          </Popup>
        )}

        {!isMobile && roadPopup && (mapMode === 'carretera' || isRoadVisible) && (
          <Popup
            longitude={roadPopup.longitude}
            latitude={roadPopup.latitude}
            anchor="bottom"
            onClose={() => setRoadPopup(null)}
          >
            <div className="p-3 max-w-[200px] bg-neutral-900 text-white rounded-xl shadow-2xl border border-white/10">
              <h3 className="font-black text-xs uppercase mb-2">{TRAMO_LABELS[roadPopup.zona] || roadPopup.zona}</h3>
              <div className={`px-2 py-1 rounded-full text-[10px] font-bold inline-block ${tramoStatusClass(roadPopup.nivel)}`}>
                {tramoStatusLabel(roadPopup.nivel)}
              </div>
            </div>
          </Popup>
        )}

      </MapBaseClient>

      {/* Mobile tramo info — compact card below the mode toggle instead of a popup over the line */}
      {isMobile && roadPopup && (mapMode === 'carretera' || isRoadVisible) && (
        <div
          ref={tramoCardRef}
          role="status"
          className="absolute z-[95] left-3 right-3 top-[11.25rem] flex items-center gap-3 p-3 bg-neutral-900/90 backdrop-blur-xl text-white rounded-2xl shadow-2xl border border-white/10"
        >
          <div className="flex-1 min-w-0">
            <h3 className="font-black text-xs uppercase truncate">{TRAMO_LABELS[roadPopup.zona] || roadPopup.zona}</h3>
            <div className={`mt-1 px-2 py-1 rounded-full text-[10px] font-bold inline-block ${tramoStatusClass(roadPopup.nivel)}`}>
              {tramoStatusLabel(roadPopup.nivel)}
            </div>
          </div>
          <button
            type="button"
            onClick={() => setRoadPopup(null)}
            className="w-11 h-11 shrink-0 rounded-full flex items-center justify-center text-white/60 hover:text-white hover:bg-white/10"
            aria-label={tCommon('cerrar')}
          >
            <X className="w-4 h-4" />
          </button>
        </div>
      )}

      {/* GPS FAB — Bordado de Luz Emerald */}
      {userLocation && (
        <button
          onClick={() => flyTo(userLocation.latitude, userLocation.longitude)}
          className="absolute z-[90] bottom-[calc(11rem+var(--sai-bottom,0px))] right-7
                     lg:bottom-[calc(1.5rem+var(--sai-bottom,0px))] lg:right-24
                     w-12 h-12 rounded-full bg-white/80 backdrop-blur-xl
                     border border-white/30
                     shadow-2xl shadow-emerald-500/10
                     flex items-center justify-center
                     hover:bg-white hover:scale-105 active:scale-95
                     transition-all duration-200"
          aria-label="Centrar en mi ubicación"
        >
          <Crosshair className="w-5 h-5 text-emerald-600 drop-shadow-sm" />
        </button>
      )}

      {/* 4. Controles Flotantes y Popups (Z-Index 80) */}
      <div className="absolute top-24 right-4 z-[80] hidden lg:flex flex-col gap-4">
        <button
          onClick={handleFitToRoute}
          className="p-3 bg-neutral-900/80 backdrop-blur-md rounded-full border border-white/10 text-white/70 hover:text-white transition-all shadow-xl"
          title="Ajustar ruta"
        >
          <Expand className="w-5 h-5" />
        </button>
        <button
          onClick={() => toggleLayer('incidentes' as MapLayer)}
          className={`p-3 rounded-full transition-all duration-200 ${
            isIncidentesVisible 
              ? 'bg-red-500/90 backdrop-blur-xl border border-red-400/20 shadow-2xl shadow-red-500/20 text-white' 
              : 'bg-neutral-900/80 backdrop-blur-md border border-white/10 text-white/70 hover:text-white shadow-xl'
          }`}
          title="Incidentes"
        >
          <AlertCircle className="w-5 h-5" />
        </button>
      </div>

      {/* Desktop ETA badge; on mobile it rides on top of the bottom sheet (RoadMonitorSidebar). */}
      {mapMode === 'carretera' && (
        <div className="hidden lg:block absolute bottom-6 left-1/2 -translate-x-1/2 z-[80] animate-in fade-in slide-in-from-bottom duration-700">
          <ETABadge routeGeoJSON={routeGeoJSON as unknown as FeatureCollection} />
        </div>
      )}

    </div>
  );
}

