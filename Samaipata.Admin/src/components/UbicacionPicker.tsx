import { useRef, useEffect, useState } from 'react';
import Map, { Marker, NavigationControl, Source, Layer } from 'react-map-gl/maplibre';
import type { MapRef, MapLayerMouseEvent } from 'react-map-gl/maplibre';
import maplibregl from 'maplibre-gl';
import 'maplibre-gl/dist/maplibre-gl.css';
import { api } from '../services/api-client';

const MAP_STYLE = 'https://basemaps.cartocdn.com/gl/dark-matter-gl-style/style.json';
const SAMAIPATA_CENTER = { longitude: -63.874, latitude: -18.178, zoom: 13 };

interface UbicacionPickerProps {
  latitud: number;
  longitud: number;
  onChange: (lat: number, lng: number) => void;
  height?: string;
}

function MapPinMarker() {
  return (
    <div className="relative flex flex-col items-center" style={{ transform: 'translateY(-100%)' }}>
      <div
        className="w-8 h-8 rounded-full flex items-center justify-center shadow-lg border-2 border-white cursor-grab active:cursor-grabbing"
        style={{
          backgroundColor: '#22c55e',
          boxShadow: '0 2px 8px rgba(0,0,0,0.4), 0 0 0 3px rgba(34,197,94,0.3)',
        }}
      >
        <svg width="14" height="14" viewBox="0 0 24 24" fill="white">
          <path d="M12 2C8.13 2 5 5.13 5 9c0 5.25 7 13 7 13s7-7.75 7-13c0-3.87-3.13-7-7-7z" />
        </svg>
      </div>
      <div
        className="w-0 h-0"
        style={{
          borderLeft: '6px solid transparent',
          borderRight: '6px solid transparent',
          borderTop: '6px solid #22c55e',
          marginTop: '-1px',
        }}
      />
    </div>
  );
}


export function UbicacionPicker({ latitud, longitud, onChange, height = '300px' }: UbicacionPickerProps) {
  const mapRef = useRef<MapRef>(null);
  const [routeGeoJSON, setRouteGeoJSON] = useState<any>(null);


  useEffect(() => {
    fetch('/ruta7-abc-simplified.json')
      .then(res => res.json())
      .then(data => {
        const roadFeature = data.features?.find(
          (f: { geometry?: { type?: string }; properties?: Record<string, unknown> }) => f.geometry?.type === 'LineString' &&
            (f.properties?.type === 'carretera' || f.properties?.type === 'road')
        );
        if (roadFeature) {
          setRouteGeoJSON({ type: 'FeatureCollection', features: [roadFeature] });
        }
      })
      .catch(() => {});
  }, []);

  const handleMapClick = (e: MapLayerMouseEvent) => {
    const { lng, lat } = e.lngLat;
    onChange(Math.round(lat * 1000000) / 1000000, Math.round(lng * 1000000) / 1000000);
  };

  const handleDragEnd = (e: unknown) => {
    const lngLat = (e as { lngLat?: { lat: number; lng: number } }).lngLat;
    if (lngLat) {
      onChange(
        Math.round(lngLat.lat * 1000000) / 1000000,
        Math.round(lngLat.lng * 1000000) / 1000000
      );
    }
  };

  const handleGetCurrentLocation = () => {
    if (!navigator.geolocation) return;
    navigator.geolocation.getCurrentPosition(
      (pos) => {
        onChange(
          Math.round(pos.coords.latitude * 1000000) / 1000000,
          Math.round(pos.coords.longitude * 1000000) / 1000000
        );
        mapRef.current?.flyTo({ center: [pos.coords.longitude, pos.coords.latitude], zoom: 15, duration: 800 });
      },
      () => {},
      { enableHighAccuracy: true, timeout: 10000 }
    );
  };

  useEffect(() => {
    if (latitud && longitud) {
      mapRef.current?.flyTo({ center: [longitud, latitud], zoom: 15, duration: 800 });
    }
  }, [latitud, longitud]);

  const hasCoords = latitud !== undefined && longitud !== undefined;

  return (
    <div className="space-y-2">
      <div className="relative rounded-xl overflow-hidden border border-slate-600" style={{ height }}>
        <Map
          ref={mapRef}
          mapStyle={MAP_STYLE}
          initialViewState={SAMAIPATA_CENTER}
          style={{ width: '100%', height: '100%' }}
          onClick={handleMapClick}
          mapLib={maplibregl}
          attributionControl={false}
          cursor="crosshair"
        >
          <NavigationControl position="top-right" />


          {routeGeoJSON && (
            <Source id="ruta-source" type="geojson" data={routeGeoJSON}>
              <Layer
                id="ruta-line"
                type="line"
                paint={{ 'line-color': '#10b981', 'line-width': 4, 'line-opacity': 0.7 }}
              />
            </Source>
          )}

          {hasCoords && (
            <Marker
              longitude={longitud}
              latitude={latitud}
              anchor="bottom"
              draggable
              onDragEnd={handleDragEnd}
            >
              <MapPinMarker />
            </Marker>
          )}
        </Map>

        <button
          type="button"
          onClick={handleGetCurrentLocation}
          className="absolute top-3 right-3 z-10 bg-slate-800/90 hover:bg-slate-700 text-slate-200 px-3 py-1.5 rounded-lg border border-slate-600 text-xs font-medium transition-colors shadow-lg backdrop-blur-sm"
        >
          Mi ubicación
        </button>
      </div>

      <div className="flex items-center gap-3">
        <div className="flex-1 flex items-center gap-2 px-3 py-2 bg-slate-700/50 rounded-lg border border-slate-600">
          <span className="text-xs text-slate-400 w-14">Lat:</span>
          <span className="text-sm text-slate-200 font-mono">{latitud.toFixed(6)}</span>
        </div>
        <div className="flex-1 flex items-center gap-2 px-3 py-2 bg-slate-700/50 rounded-lg border border-slate-600">
          <span className="text-xs text-slate-400 w-14">Lng:</span>
          <span className="text-sm text-slate-200 font-mono">{longitud.toFixed(6)}</span>
        </div>
      </div>

      <p className="text-xs text-slate-500">
        <strong>Arrastra</strong> el pin o haz <strong>clic</strong> en el mapa para ajustar la ubicación.
      </p>
    </div>
  );
}
