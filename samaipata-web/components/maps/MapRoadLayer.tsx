'use client';

import { Source, Layer } from 'react-map-gl/maplibre';
import type { Feature, LineString, Geometry, FeatureCollection } from 'geojson';
import type * as GeoJSON from 'geojson';
import type { ExpressionSpecification, LineLayerSpecification } from 'maplibre-gl';
import { useMemo } from 'react';


export interface TramoPopupInfo {
  longitude: number;
  latitude: number;
  zona: string;
  nivel: number;
  mensaje: string | null;
}

interface MapRoadLayerProps {
  routeGeoJSON: FeatureCollection | Feature<LineString> | null;
  tramosMap?: Record<string, number> | null;
}

function lineWidthAt(zoom8: number, zoom12: number, zoom16: number): ExpressionSpecification {
  return [
    'interpolate',
    ['linear'],
    ['zoom'],
    8, zoom8,
    12, zoom12,
    16, zoom16,
  ] as unknown as ExpressionSpecification;
}

const ROAD_OPEN = '#22c55e';
const ROAD_CAUTION = '#f59e0b';
const ROAD_CLOSED = '#ef4444';

export function MapRoadLayer({ routeGeoJSON, tramosMap }: MapRoadLayerProps) {
  const data = useMemo(() => {
    if (!routeGeoJSON || !('features' in routeGeoJSON)) return routeGeoJSON;
    return {
      ...routeGeoJSON,
      features: routeGeoJSON.features.map((f) => {
        const zona = (f.properties as Record<string, unknown>)?.zona as string | undefined;
        const nivel = tramosMap?.[zona ?? ''] ?? 1;
        const color = nivel >= 3 ? ROAD_CLOSED : nivel >= 2 ? ROAD_CAUTION : ROAD_OPEN;
        return { ...f, properties: { ...f.properties, color } };
      }),
    } as FeatureCollection;
  }, [routeGeoJSON, tramosMap]);

  const lineColorExpr = ['get', 'color'] as unknown as string;

  const lineLayer: LineLayerSpecification = {
    id: 'ruta-line',
    type: 'line',
    source: 'ruta-source',
    paint: {
      'line-color': lineColorExpr,
      'line-width': lineWidthAt(3, 6, 12),
      'line-opacity': 1,
    },
    layout: {
      'line-cap': 'round',
      'line-join': 'round',
    },
  };

  const lineGlowLayer: LineLayerSpecification = {
    id: 'ruta-glow',
    type: 'line',
    source: 'ruta-source',
    paint: {
      'line-color': lineColorExpr,
      'line-width': lineWidthAt(7.5, 15, 30),
      'line-opacity': 0.4,
      'line-blur': 8,
    },
  };

  const lineShadowLayer: LineLayerSpecification = {
    id: 'ruta-shadow',
    type: 'line',
    source: 'ruta-source',
    paint: {
      'line-color': '#000',
      'line-width': lineWidthAt(5, 8, 14),
      'line-opacity': 0.2,
      'line-offset': 2,
    },
  };

  if (!data) return null;
  return (
    <Source id="ruta-source" type="geojson" data={data as GeoJSON.FeatureCollection | GeoJSON.Feature}>
      <Layer {...lineShadowLayer} />
      <Layer {...lineGlowLayer} />
      <Layer {...lineLayer} />
    </Source>
  );
}

export function extractRoadPopupInfo(feature: unknown): TramoPopupInfo | null {
  const f = feature as { properties?: Record<string, unknown>; geometry?: Geometry } | undefined;
  if (!f) return null;
  const { zona, nivel, mensaje } = f.properties || {};
  if (!zona) return null;
  const geom = f.geometry;
  if (!geom || geom.type !== 'LineString') return null;
  const coords: number[][] = (geom as { coordinates: number[][] }).coordinates || [];
  const midIndex = Math.floor(coords.length / 2);
  const [longitude, latitude] = coords[midIndex] || [0, 0];
  return { longitude, latitude, zona: String(zona), nivel: Number(nivel), mensaje: mensaje ? String(mensaje) : null };
}


export interface TramoGeometry {
  /** [[minLng, minLat], [maxLng, maxLat]] */
  bounds: [[number, number], [number, number]];
  /** Northernmost vertex: anchoring info overlays here keeps them off the line. */
  north: [number, number];
}

/** Full-resolution geometry of one tramo from the source GeoJSON (not tile-clipped rendered features). */
export function getTramoGeometry(
  routeGeoJSON: FeatureCollection | Feature<LineString> | null | undefined,
  zona: string,
): TramoGeometry | null {
  if (!routeGeoJSON) return null;
  const features = 'features' in routeGeoJSON ? routeGeoJSON.features : [routeGeoJSON];
  let minLng = Infinity, minLat = Infinity, maxLng = -Infinity, maxLat = -Infinity;
  let north: [number, number] | null = null;
  for (const f of features) {
    if ((f.properties as Record<string, unknown> | null)?.zona !== zona || f.geometry?.type !== 'LineString') continue;
    for (const [lng, lat] of (f.geometry as LineString).coordinates) {
      minLng = Math.min(minLng, lng); maxLng = Math.max(maxLng, lng);
      minLat = Math.min(minLat, lat);
      if (lat > maxLat) { maxLat = lat; north = [lng, lat]; }
    }
  }
  if (!north) return null;
  return { bounds: [[minLng, minLat], [maxLng, maxLat]], north };
}
