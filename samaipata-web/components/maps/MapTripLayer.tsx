'use client';

import { useEffect, useRef, useState } from 'react';
import { useMap } from 'react-map-gl/maplibre';
import maplibregl from 'maplibre-gl';
import { db } from '@/lib/indexeddb';

export function MapTripLayer() {
  const { current: mapRef } = useMap();
  const markerRefs = useRef<maplibregl.Marker[]>([]);
  const [items, setItems] = useState<Array<{ id: string; nombre: string; slug: string; latitud: number | null; longitud: number | null }>>([]);

  useEffect(() => {
    db.getAtractivos().then((atractivos) => {
      setItems(atractivos.map(a => ({
        id: a.id,
        nombre: a.nombre,
        slug: a.slug,
        latitud: a.latitud,
        longitud: a.longitud,
      })));
    });
  }, []);

  useEffect(() => {
    const map = mapRef?.getMap();
    if (!map || items.length === 0) return;

    markerRefs.current.forEach(m => m.remove());
    markerRefs.current = [];

    for (const item of items) {
      if (!item.latitud || !item.longitud) continue;

      const el = document.createElement('div');
      el.className = 'relative flex h-10 w-10 items-center justify-center cursor-pointer';
      el.innerHTML = `
        <span class="absolute inline-flex h-8 w-8 rounded-full bg-emerald-400 opacity-40 animate-ping" />
        <div class="relative inline-flex rounded-full h-5 w-5 bg-emerald-500 border-[3px] border-white shadow-lg shadow-emerald-500/50" />
      `;

      el.addEventListener('click', () => {
        window.location.href = `/atractivos/${item.slug}`;
      });

      const m = new maplibregl.Marker({ element: el })
        .setLngLat([item.longitud, item.latitud])
        .addTo(map);

      markerRefs.current.push(m);
    }

    return () => {
      markerRefs.current.forEach(m => m.remove());
      markerRefs.current = [];
    };
  }, [mapRef, items]);

  return null;
}
