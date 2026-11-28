'use client';

import { useState, useEffect, type ReactNode, type CSSProperties } from 'react';
import { Map, NavigationControl, FullscreenControl } from 'react-map-gl/maplibre';
import type { MapLayerMouseEvent } from 'react-map-gl/maplibre';
import type maplibregl from 'maplibre-gl';
import { MAP_STYLE_LIGHT, SAMAIPATA_CENTER, ZOOM_LEVEL } from '@/lib/map-constants';
import 'maplibre-gl/dist/maplibre-gl.css';

interface MapBaseClientProps {
  children?: ReactNode;
  interactiveLayerIds?: string[];
  onClick?: (event: MapLayerMouseEvent) => void;
  onMapLoad?: (map: maplibregl.Map) => void;
  cursor?: string;
  initialViewState?: { latitude: number; longitude: number; zoom: number };
  className?: string;
  /** Extra style for the zoom control container (e.g. lift it above floating buttons). */
  navigationControlStyle?: CSSProperties;
}

export function MapBaseClient({
  children,
  interactiveLayerIds,
  onClick,
  onMapLoad,
  cursor = 'grab',
  initialViewState = {
    latitude: SAMAIPATA_CENTER.lat,
    longitude: SAMAIPATA_CENTER.lng,
    zoom: ZOOM_LEVEL,
  },
  className = 'h-screen w-full',
  navigationControlStyle,
}: MapBaseClientProps) {
  const [mounted, setMounted] = useState(false);

  useEffect(() => {
    setMounted(true);
  }, []);

  if (!mounted) {
    return <div className={`${className} bg-stone-50`} />;
  }

  return (
    <Map
      initialViewState={initialViewState}
      style={{ width: '100%', height: '100%' }}
      mapStyle={MAP_STYLE_LIGHT}
      attributionControl={false}
      interactiveLayerIds={interactiveLayerIds}
      onClick={onClick}
      cursor={cursor}
      onLoad={(e: maplibregl.MapLibreEvent) => onMapLoad?.(e.target)}
    >
      <NavigationControl position="bottom-right" style={navigationControlStyle} />
      <FullscreenControl position="top-right" />
      {children}
    </Map>
  );
}
