import type { Feature, FeatureCollection, LineString } from 'geojson';
import rutaSamaipataScz from '@/data/ruta-samaipata-scz';
import { fetchApi } from '@/lib/api-client';

/** One RN7 segment as served by GET /api/v1/ruta-rn7 (coordinates are a "[[lat,lng],...]" JSON string). */
export interface RoadSegmentDto {
  id: string;
  zonaId: string;
  label: string;
  orden: number;
  coordenadasJson: string;
  version: number;
  createdAt: string;
  updatedAt: string;
  updatedBy: string | null;
}

export type RoadGeometrySource = 'api' | 'static';

export interface RoadGeoJSONResult {
  geoJSON: FeatureCollection;
  source: RoadGeometrySource;
}

/** Static copy bundled with the web; used whenever the API geometry cannot be trusted. */
export const STATIC_ROAD_GEOJSON: FeatureCollection = rutaSamaipataScz;

/** Seconds the server keeps the API geometry before refetching it. */
export const ROAD_GEOMETRY_REVALIDATE_SECONDS = 300;

function isValidPoint(point: unknown): point is [number, number] {
  if (!Array.isArray(point) || point.length !== 2) return false;
  const [lat, lng] = point;
  return (
    typeof lat === 'number' && Number.isFinite(lat) && lat >= -90 && lat <= 90 &&
    typeof lng === 'number' && Number.isFinite(lng) && lng >= -180 && lng <= 180
  );
}

function parseSegmentPoints(coordenadasJson: unknown): [number, number][] | null {
  if (typeof coordenadasJson !== 'string') return null;
  let points: unknown;
  try {
    points = JSON.parse(coordenadasJson);
  } catch {
    return null;
  }
  if (!Array.isArray(points) || points.length < 2 || !points.every(isValidPoint)) return null;
  return points;
}

/**
 * Converts the API response into the FeatureCollection the map draws (properties.zona, LineString [lng,lat]).
 * Coordinates are only swapped, never rounded, simplified or reordered; segments keep the API order.
 * Returns null when any part of the response is invalid, so callers fall back to the static copy as a whole.
 */
export function roadSegmentsToGeoJSON(body: unknown): FeatureCollection | null {
  if (!Array.isArray(body) || body.length === 0) return null;

  const seen = new Set<string>();
  const features: Feature<LineString>[] = [];
  for (const segment of body as Partial<RoadSegmentDto>[]) {
    const zona = segment?.zonaId;
    if (typeof zona !== 'string' || zona.length === 0 || seen.has(zona)) return null;
    seen.add(zona);

    const points = parseSegmentPoints(segment.coordenadasJson);
    if (!points) return null;

    features.push({
      type: 'Feature',
      properties: { zona },
      geometry: { type: 'LineString', coordinates: points.map(([lat, lng]) => [lng, lat]) },
    });
  }

  return { type: 'FeatureCollection', features };
}

function fallback(reason: string): RoadGeoJSONResult {
  console.warn(`[road-geometry] Using the static RN7 geometry: ${reason}`);
  return { geoJSON: STATIC_ROAD_GEOJSON, source: 'static' };
}

/**
 * Server-side fetch of the RN7 geometry. `apiBaseUrl` includes the `/api` prefix (as API_INTERNAL_URL does).
 * Never throws: any failure returns the static copy and logs a warning.
 */
export async function fetchRoadGeoJSON(
  apiBaseUrl: string | undefined,
  fetcher: typeof fetchApi = fetchApi,
): Promise<RoadGeoJSONResult> {
  if (!apiBaseUrl) return fallback('no API base URL configured');

  const url = `${apiBaseUrl.replace(/\/+$/, '')}/v1/ruta-rn7`;
  let body: unknown;
  try {
    const res = await fetcher(url, { next: { revalidate: ROAD_GEOMETRY_REVALIDATE_SECONDS } });
    if (!res.ok) return fallback(`GET ${url} returned ${res.status}`);
    body = await res.json();
  } catch (error) {
    return fallback(`GET ${url} failed (${error instanceof Error ? error.message : String(error)})`);
  }

  const geoJSON = roadSegmentsToGeoJSON(body);
  if (!geoJSON) return fallback(`GET ${url} returned an empty or invalid segment list`);
  return { geoJSON, source: 'api' };
}
