'use client';

import { useEffect, useRef } from 'react';
import { useMap } from 'react-map-gl/maplibre';
import maplibregl from 'maplibre-gl';
import type { MapMarker } from '@/hooks/useMapMarkers';
import { getCategoryConfig } from '@/lib/mapCategoryColors';

interface MapMarkerLayerProps {
  markers: MapMarker[];
  onMarkerClick?: (marker: MapMarker) => void;
  selectedId?: string | null;
}

function buildGlowOrb(hex: string, glowRGB: string, emoji: string, isSelected: boolean): string {
  return `<div class="relative w-12 h-12 flex items-center justify-center" style="will-change: opacity">
    <div class="absolute inset-0 rounded-full transition-all duration-300" style="
      background: radial-gradient(circle at 50% 50%, ${hex}66 0%, ${hex}22 45%, transparent 70%);
      ${isSelected ? `backdrop-filter: blur(16px); -webkit-backdrop-filter: blur(16px); background: radial-gradient(circle at 50% 50%, ${hex}88 0%, ${hex}44 40%, transparent 70%);` : ''}
    "></div>
    <div class="relative w-8 h-8 rounded-full bg-white shadow-xl flex items-center justify-center text-sm leading-none transition-transform duration-200 hover:scale-110" style="
      box-shadow: 0 8px 30px rgba(${glowRGB}, 0.25), 0 0 20px rgba(${glowRGB}, 0.1);
    ">
      <span style="font-size: 15px; line-height: 1;">${emoji}</span>
    </div>
  </div>`;
}

export function MapMarkerLayer({ markers, onMarkerClick, selectedId }: MapMarkerLayerProps) {
  const { current: mapRef } = useMap();
  const markerRefs = useRef<maplibregl.Marker[]>([]);

  useEffect(() => {
    const map = mapRef?.getMap();
    if (!map) return;

    markerRefs.current.forEach(m => m.remove());
    markerRefs.current = [];

    for (const marker of markers) {
      if (!marker.latitud || !marker.longitud) continue;

      const cfg = getCategoryConfig(marker.categoria?.slug);
      const isSelected = marker.id === selectedId;
      const html = buildGlowOrb(cfg.hex, cfg.glowRGB, cfg.emoji, isSelected);

      const el = document.createElement('div');
      el.className = 'cursor-pointer';
      el.style.width = '48px';
      el.style.height = '48px';
      el.style.lineHeight = '0';
      el.innerHTML = html;

      el.addEventListener('click', (e) => {
        e.stopPropagation();
        onMarkerClick?.(marker);
      });

      const m = new maplibregl.Marker({ element: el, anchor: 'center' })
        .setLngLat([marker.longitud, marker.latitud])
        .addTo(map);

      markerRefs.current.push(m);
    }

    return () => {
      markerRefs.current.forEach(m => m.remove());
      markerRefs.current = [];
    };
  }, [mapRef, markers, onMarkerClick, selectedId]);

  return null;
}
