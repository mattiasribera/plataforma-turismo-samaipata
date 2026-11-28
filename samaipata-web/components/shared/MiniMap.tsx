'use client';

import { useState, useEffect } from 'react';
import { Map, Marker } from 'react-map-gl/maplibre';
import type { MarkerEvent } from 'react-map-gl/maplibre';
import { MAP_STYLE_LIGHT, SAMAIPATA_CENTER } from '@/lib/map-constants';
import 'maplibre-gl/dist/maplibre-gl.css';

const MARKERS = [
  { lng: -63.8758, lat: -18.1798, label: '🏛️', name: 'Plaza Principal' },
  { lng: -63.8510, lat: -18.1620, label: '🏛️', name: 'El Fuerte' },
  { lng: -63.8230, lat: -18.1520, label: '🌿', name: 'Cuevas' },
  { lng: -63.9205, lat: -18.1865, label: '🧭', name: 'Mirador' },
];

export function MiniMap() {
  const [mounted, setMounted] = useState(false);

  useEffect(() => {
    setMounted(true);
  }, []);

  if (!mounted) {
    return <div className="w-full h-full bg-[#f4f1ea]" />;
  }

  return (
    <Map
      initialViewState={{
        latitude: SAMAIPATA_CENTER.lat,
        longitude: SAMAIPATA_CENTER.lng,
        zoom: 11,
      }}
      style={{ width: '100%', height: '100%' }}
      mapStyle={MAP_STYLE_LIGHT}
      attributionControl={false}
      scrollZoom={false}
      dragPan={false}
      doubleClickZoom={false}
      touchZoomRotate={false}
      dragRotate={false}
      keyboard={false}
      cursor="default"
    >
      {MARKERS.map((m, i) => (
        <Marker
          key={i}
          longitude={m.lng}
          latitude={m.lat}
          anchor="center"
          onClick={(e: MarkerEvent<MouseEvent>) => {
            e.originalEvent.stopPropagation();
          }}
        >
          <div
            className="w-9 h-9 rounded-full bg-white shadow-xl flex items-center justify-center text-base cursor-default"
            style={{ boxShadow: '0 8px 30px rgba(5, 150, 105, 0.25)' }}
            title={m.name}
          >
            {m.label}
          </div>
        </Marker>
      ))}
    </Map>
  );
}
