'use client';

import { useEffect, useRef, useState } from 'react';
import { useMap } from 'react-map-gl/maplibre';
import maplibregl from 'maplibre-gl';

interface RetenFeature {
  geometry: { type: 'Point'; coordinates: [number, number] };
  properties: { type: string; nombre: string; tramo: string; vigencia?: number };
}

interface MapRetenesLayerProps {
  retenes: RetenFeature[];
}

const MIN_ZOOM_LEVEL = 11;

function getRetenIconHtml(): string {
  return `
    <div class="relative flex items-center justify-center cursor-pointer group">
      <span class="absolute rounded-full bg-blue-500/30 h-12 w-12 animate-pulse"></span>
      <div class="relative z-10 flex items-center justify-center w-10 h-10 bg-white dark:bg-stone-800 rounded-full shadow-lg border-2 border-blue-500 group-hover:scale-110 transition-transform">
        <span class="text-xl select-none pointer-events-none">🛑</span>
      </div>
    </div>
  `;
}

export function MapRetenesLayer({ retenes }: MapRetenesLayerProps) {
  const { current: mapRef } = useMap();
  const markerRefs = useRef<maplibregl.Marker[]>([]);
  const [popup, setPopup] = useState<{ lng: number; lat: number; nombre: string } | null>(null);
  const [isVisible, setIsVisible] = useState(false);

  // Handle zoom-based visibility
  useEffect(() => {
    const map = mapRef?.getMap();
    if (!map) return;

    const checkZoom = () => {
      const zoom = map.getZoom();
      setIsVisible(zoom > MIN_ZOOM_LEVEL);
    };

    checkZoom();
    map.on('zoom', checkZoom);

    return () => {
      map.off('zoom', checkZoom);
    };
  }, [mapRef]);

  // Add/remove markers based on zoom
  useEffect(() => {
    const map = mapRef?.getMap();
    if (!map || !isVisible) {
      markerRefs.current.forEach(m => m.remove());
      markerRefs.current = [];
      return;
    }

    for (const reten of retenes) {
      const [lng, lat] = reten.geometry.coordinates;
      if (lng == null || lat == null) continue;

      const el = document.createElement('div');
      el.innerHTML = getRetenIconHtml();
      el.style.zIndex = '50';
      el.style.opacity = '0';
      el.style.transition = 'opacity 0.2s ease';

      // Fade in after a short delay
      setTimeout(() => {
        el.style.opacity = '1';
      }, 50);

      el.addEventListener('click', (e) => {
        e.stopPropagation();
        setPopup({ lng, lat, nombre: reten.properties.nombre });
      });

      const marker = new maplibregl.Marker({ element: el })
        .setLngLat([lng, lat])
        .addTo(map);

      markerRefs.current.push(marker);
    }

    return () => {
      markerRefs.current.forEach(m => m.remove());
      markerRefs.current = [];
    };
  }, [mapRef, retenes, isVisible]);

  if (retenes.length === 0 || !isVisible) return null;

  return (
    <>
      {popup && mapRef && (
        <div
          className="maplibregl-popup"
          style={{
            position: 'absolute',
            left: mapRef.getMap().project([popup.lng, popup.lat]).x,
            top: mapRef.getMap().project([popup.lng, popup.lat]).y,
            transform: 'translate(-50%, -100%)',
          }}
        >
          <div className="bg-white dark:bg-stone-800 rounded-lg shadow-xl p-3 min-w-[150px] border border-blue-200 dark:border-blue-800">
            <div className="flex items-center gap-2">
              <span className="text-xl">🛑</span>
              <div>
                <p className="text-sm font-bold text-slate-800 dark:text-white">{popup.nombre}</p>
                <p className="text-[10px] text-slate-500 dark:text-slate-400">Retén / Control</p>
              </div>
            </div>
            <button
              type="button"
              onClick={() => setPopup(null)}
              className="absolute top-1 right-1 text-slate-400 hover:text-slate-600 text-xs"
            >
              ✕
            </button>
          </div>
        </div>
      )}
    </>
  );
}