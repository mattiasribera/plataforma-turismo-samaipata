'use client';

import { useState } from 'react';
import type { MapMode } from './useMapMarkers';

export type MapLayer = 'atractivos' | 'servicios' | 'carretera' | 'incidentes' | 'retenes';

const DEFAULT_LAYERS = new Set<MapLayer>(['carretera', 'incidentes']);

export function useMapLayers() {
  const [visibleLayers, setVisibleLayers] = useState<Set<MapLayer>>(DEFAULT_LAYERS);
  const [markerMode, setMarkerMode] = useState<MapMode>('atractivos');

  const showLayer = (layer: MapLayer) => {
    setVisibleLayers((prev) => {
      const next = new Set<string>();
      prev.forEach((v) => next.add(v));
      next.add(layer);
      return next as Set<MapLayer>;
    });
  };

  const hideLayer = (layer: MapLayer) => {
    setVisibleLayers((prev) => {
      const next = new Set(prev);
      next.delete(layer);
      return next;
    });
  };

  const toggleLayer = (layer: MapLayer) => {
    setVisibleLayers((prev) => {
      const next = new Set(prev);
      if (next.has(layer)) next.delete(layer);
      else next.add(layer);
      return next;
    });
  };

  const toggleMarkerMode = () => {
    setMarkerMode((prev) => (prev === 'atractivos' ? 'servicios' : 'atractivos'));
  };

  return {
    visibleLayers,
    markerMode,
    setMarkerMode,
    showLayer,
    hideLayer,
    toggleLayer,
    toggleMarkerMode,
    isLayerVisible: (layer: MapLayer) => visibleLayers.has(layer),
  };
}
