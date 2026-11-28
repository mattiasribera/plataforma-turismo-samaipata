'use client';

import { useEffect } from 'react';
import { useMap } from 'react-map-gl/maplibre';

interface MapFlyControllerProps {
  flyToCenter: { lat: number; lng: number } | null;
}

export function MapFlyController({ flyToCenter }: MapFlyControllerProps) {
  const { current: mapRef } = useMap();

  useEffect(() => {
    const map = mapRef?.getMap();
    if (!flyToCenter || !map) return;
    map.flyTo({ center: [flyToCenter.lng, flyToCenter.lat], zoom: 15, duration: 1500 });
  }, [mapRef, flyToCenter]);

  return null;
}
