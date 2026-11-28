'use client';

import { useEffect, useRef, useMemo } from 'react';
import maplibregl from 'maplibre-gl';
import type { Feature } from 'geojson';
import { PLAZA_SAMAIPATA_COORDS, formatDistance, formatDuration } from '@/lib/osrm';

const HOME_ICON_SVG = `<svg xmlns="http://www.w3.org/2000/svg" width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M3 9l9-7 9 7v11a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z"></path><polyline points="9 22 9 12 15 12 15 22"></polyline></svg>`;

interface RouteMapProps {
  destLat: number;
  destLng: number;
  destNombre: string;
  routeGeoJSON: Feature | null;
  distanciaKm: number;
  duracionMin: number;
}

const MAP_STYLE = {
  version: 8,
  sources: {
    'esri-satellite': {
      type: 'raster',
      tiles: ['https://server.arcgisonline.com/ArcGIS/rest/services/World_Imagery/MapServer/tile/{z}/{y}/{x}'],
      tileSize: 256,
      attribution: '&copy; Esri World Imagery'
    },
    'carto-labels': {
      type: 'raster',
      tiles: ['https://a.basemaps.cartocdn.com/light_only_labels/{z}/{x}/{y}@2x.png'],
      tileSize: 256
    }
  },
  layers: [
    { id: 'satellite-layer', type: 'raster', source: 'esri-satellite', paint: { 'raster-opacity': 1 } },
    { id: 'labels-layer', type: 'raster', source: 'carto-labels', paint: { 'raster-opacity': 0.8 } }
  ]
};

export default function RouteMap({ destLat, destLng, routeGeoJSON, distanciaKm, duracionMin }: RouteMapProps) {
  const mapContainer = useRef<HTMLDivElement>(null);
  const mapRef = useRef<maplibregl.Map | null>(null);

  const destino = useMemo<[number, number]>(() => [destLng, destLat], [destLat, destLng]);
  const plaza = useMemo<[number, number]>(() => [PLAZA_SAMAIPATA_COORDS.lng, PLAZA_SAMAIPATA_COORDS.lat], []);

  const hasValidRoute = useMemo(() => routeGeoJSON && routeGeoJSON.geometry.type === 'LineString' && 
    Array.isArray(routeGeoJSON.geometry.coordinates) && 
    routeGeoJSON.geometry.coordinates.length > 1, [routeGeoJSON]);

  useEffect(() => {
    if (!mapContainer.current) return;

    const map = new maplibregl.Map({
      container: mapContainer.current,
      style: MAP_STYLE as maplibregl.StyleSpecification,
      center: plaza,
      zoom: 13,
      pitch: 45
    });

    mapRef.current = map;

    map.on('load', () => {
      const bounds = new maplibregl.LngLatBounds().extend(plaza).extend(destino);
      map.fitBounds(bounds, { padding: { top: 100, bottom: 100, left: 100, right: 100 }, duration: 2000 });

      const routeData = hasValidRoute
        ? routeGeoJSON
        : {
            type: 'Feature' as const,
            properties: {},
            geometry: { type: 'LineString' as const, coordinates: [plaza, destino] }
          };

      map.addSource("route", { type: "geojson", data: routeData as GeoJSON.Feature });

      map.addLayer({
        id: 'route-line',
        type: 'line',
        source: 'route',
        layout: { 'line-join': 'round', 'line-cap': 'round' },
        paint: {
          'line-color': hasValidRoute ? '#10b981' : '#94a3b8',
          'line-width': hasValidRoute ? 5 : 3,
          'line-opacity': hasValidRoute ? 1 : 0.5,
          ...(hasValidRoute ? {} : { 'line-dasharray': [2, 1] })
        }
      });

      const plazaEl = document.createElement('div');
      plazaEl.innerHTML = `
        <div class="bg-stone-900 text-white p-2 rounded-xl shadow-xl flex items-center justify-center border-2 border-white transform scale-90 hover:scale-110 transition-transform">
          ${HOME_ICON_SVG}
        </div>
      `;
      new maplibregl.Marker({ element: plazaEl }).setLngLat(plaza).addTo(map);

      const destEl = document.createElement('div');
      destEl.innerHTML = `
        <div class="relative flex h-10 w-10 items-center justify-center group/pin">
          <span class="animate-ping absolute inline-flex h-8 w-8 rounded-full ${hasValidRoute ? 'bg-emerald-400' : 'bg-stone-400'} opacity-60"></span>
          <span class="relative inline-flex rounded-full h-4 w-4 ${hasValidRoute ? 'bg-emerald-500' : 'bg-stone-500'} border-2 border-white shadow-[0_0_15px_rgba(16,185,129,1)]"></span>
        </div>
      `;
      new maplibregl.Marker({ element: destEl }).setLngLat(destino).addTo(map);
    });

    return () => {
      mapRef.current?.remove();
      mapRef.current = null;
    };
  }, [destino, routeGeoJSON, hasValidRoute, plaza]);

  const distanceDisplay = distanciaKm > 0 ? formatDistance(distanciaKm) : null;
  const durationDisplay = duracionMin > 0 ? formatDuration(duracionMin) : null;

  return (
    <div className="relative h-full w-full group overflow-hidden rounded-card-2xl">
      <div ref={mapContainer} className="h-full w-full grayscale-[0.2] contrast-[1.1] touch-none" />

      <div className="absolute bottom-6 left-6 z-10 flex flex-col gap-2">
        <div className="bg-white/90 backdrop-blur-xl border border-white p-4 rounded-2xl shadow-2xl">
          <p className="text-[10px] font-black uppercase text-stone-400 mb-1 tracking-widest">
            {hasValidRoute ? 'Ruta Real' : 'Distancia Recta'}
          </p>
          <div className="flex items-center gap-2">
            <span className="text-2xl font-black text-stone-900 tracking-tighter">
              {distanceDisplay || `${distanciaKm.toFixed(1)} km`}
            </span>
            {durationDisplay && (
              <span className="text-stone-500 text-[10px] font-bold uppercase">
                • {durationDisplay} en auto
              </span>
            )}
          </div>
        </div>
      </div>

      <div className="absolute top-6 right-6 z-10">
        <div className={`px-3 py-1.5 rounded-full shadow-lg flex items-center gap-2 border transition-transform hover:scale-110 ${
          hasValidRoute 
            ? 'bg-emerald-500/90 border-emerald-400/50' 
            : 'bg-stone-500/90 border-stone-400/50'
        }`}>
          <div className={`w-2 h-2 rounded-full animate-pulse shadow-xl ${hasValidRoute ? 'bg-white' : 'bg-stone-300'}`} />
          <span className="text-[10px] font-black uppercase text-white tracking-widest">
            {hasValidRoute ? 'Ruta OSRM' : 'WebGL Activo'}
          </span>
        </div>
      </div>
    </div>
  );
}
