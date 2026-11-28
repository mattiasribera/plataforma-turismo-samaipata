import type { Feature } from 'geojson';
import { logger } from '@/lib/logger';

const OSRM_PUBLIC_URL = 'https://router.project-osrm.org';

export const PLAZA_SAMAIPATA_COORDS = {
  lng: -63.87577449995408,
  lat: -18.17978098885207,
} as const;

interface OSRMRouteResponse {
  code: string;
  routes: Array<{
    geometry: {
      type: string;
      coordinates: [number, number][];
      distance: number;
      duration: number;
    };
  }>;
}

export async function fetchRouteFromPlaza(
  destLat: number,
  destLng: number
): Promise<{ routeGeoJSON: Feature | null; distanceKm: number; durationMin: number }> {
  const origin = PLAZA_SAMAIPATA_COORDS;
  
  const url = new URL(`${OSRM_PUBLIC_URL}/route/v1/driving/${origin.lng},${origin.lat};${destLng},${destLat}`);
  url.searchParams.set('overview', 'full');
  url.searchParams.set('geometries', 'geojson');
  url.searchParams.set('steps', 'false');
  url.searchParams.set('annotations', 'false');

  try {
    const response = await fetch(url.toString(), {
      next: { revalidate: 300 },
    });

    if (!response.ok) {
      logger.error('[OSRM] HTTP error:', response.status);
      return { routeGeoJSON: null, distanceKm: 0, durationMin: 0 };
    }

    const data: OSRMRouteResponse = await response.json();

    if (data.code !== 'Ok' || !data.routes?.length) {
      logger.error('[OSRM] No route found:', data.code);
      return { routeGeoJSON: null, distanceKm: 0, durationMin: 0 };
    }

    const route = data.routes[0];
    const distanceKm = route.geometry.distance / 1000;
    const durationMin = route.geometry.duration / 60;

    const routeGeoJSON: Feature = {
      type: 'Feature',
      properties: {
        distance: distanceKm,
        duration: durationMin,
      },
      geometry: {
        type: 'LineString',
        coordinates: route.geometry.coordinates,
      },
    };

    return { routeGeoJSON, distanceKm, durationMin };
  } catch (error) {
    logger.error('[OSRM] Fetch error:', error);
    return { routeGeoJSON: null, distanceKm: 0, durationMin: 0 };
  }
}

export function formatDistance(km: number): string {
  if (km < 1) {
    return `${Math.round(km * 1000)} m`;
  }
  return `${km.toFixed(1)} km`;
}

export function formatDuration(minutes: number): string {
  if (minutes < 60) {
    return `${Math.round(minutes)} min`;
  }
  const hours = Math.floor(minutes / 60);
  const mins = Math.round(minutes % 60);
  return mins > 0 ? `${hours}h ${mins}min` : `${hours}h`;
}