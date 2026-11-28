// ── Tile math ────────────────────────────────────────────

interface BoundingBox {
  north: number;
  south: number;
  east: number;
  west: number;
}

/** Convert lng to tile X at given zoom */
function lngToTileX(lng: number, zoom: number): number {
  return Math.floor(((lng + 180) / 360) * Math.pow(2, zoom));
}

/** Convert lat to tile Y at given zoom (TMS/OSM convention) */
function latToTileY(lat: number, zoom: number): number {
  const latRad = (lat * Math.PI) / 180;
  return Math.floor(
    (1 - Math.log(Math.tan(latRad) + 1 / Math.cos(latRad)) / Math.PI) / 2 * Math.pow(2, zoom)
  );
}

// ── Zone bounding boxes ──────────────────────────────────

const ZONE_BOUNDS: Record<string, BoundingBox> = {
  centro:   { north: -18.148, south: -18.170, east: -63.868, west: -63.885 },
  fuerte:   { north: -18.105, south: -18.120, east: -63.845, west: -63.865 },
  cascadas: { north: -18.175, south: -18.215, east: -63.735, west: -63.765 },
  higuera:  { north: -18.000, south: -18.800, east: -63.200, west: -64.200 },
  viñedos:  { north: -18.145, south: -18.175, east: -63.855, west: -63.885 },
};

// Default: Samaipata general area
const SAMAIPATA_BOUNDS: BoundingBox = {
  north: -18.100, south: -18.230, east: -63.730, west: -63.900,
};

// ── Tile URL generators ──────────────────────────────────

const TILE_URL_TEMPLATES = [
  (z: number, x: number, y: number) =>
    `https://a.basemaps.cartocdn.com/light_all/${z}/${x}/${y}.png`,
  (z: number, x: number, y: number) =>
    `https://b.basemaps.cartocdn.com/light_all/${z}/${x}/${y}.png`,
];

function generateTileUrlsForBounds(
  bounds: BoundingBox,
  minZoom: number,
  maxZoom: number,
): string[] {
  const urls: string[] = [];

  for (let z = minZoom; z <= maxZoom; z++) {
    const xMin = lngToTileX(bounds.west, z);
    const xMax = lngToTileX(bounds.east, z);
    const yMin = latToTileY(bounds.north, z);
    const yMax = latToTileY(bounds.south, z);

    for (let x = xMin; x <= xMax; x++) {
      for (let y = yMin; y <= yMax; y++) {
        for (const template of TILE_URL_TEMPLATES) {
          urls.push(template(z, x, y));
        }
      }
    }
  }

  return urls;
}

// ── Precache tiles via Service Worker ────────────────────

export interface PrecacheResult {
  total: number;
  cached: number;
}

/**
 * Calculate and precache map tiles for a zone (zoom 12-15).
 * Sends tiles to the Service Worker via postMessage.
 */
export function precacheMapTiles(zonaId: string): Promise<PrecacheResult> {
  const bounds = ZONE_BOUNDS[zonaId] ?? SAMAIPATA_BOUNDS;
  const tileUrls = generateTileUrlsForBounds(bounds, 12, 15);

  if (!('serviceWorker' in navigator) || tileUrls.length === 0) {
    return Promise.resolve({ total: tileUrls.length, cached: 0 });
  }

  return new Promise((resolve) => {
    const send = () => {
      const controller = navigator.serviceWorker.controller;
      if (!controller) {
        resolve({ total: tileUrls.length, cached: 0 });
        return;
      }

      const handleMessage = (event: MessageEvent) => {
        if (event.data?.type === 'PRECACHE_TILES_DONE') {
          navigator.serviceWorker.removeEventListener('message', handleMessage);
          resolve({
            total: event.data.total,
            cached: event.data.fetched,
          });
        }
      };

      navigator.serviceWorker.addEventListener('message', handleMessage);

      controller.postMessage({
        type: 'PRECACHE_TILES',
        urls: tileUrls,
      });
    };

    navigator.serviceWorker.ready.then(send).catch(() => {
      resolve({ total: tileUrls.length, cached: 0 });
    });
  });
}

/**
 * Get the estimated tile count for a zone (for UI progress display).
 */
export function getEstimatedTileCount(zonaId: string): number {
  const bounds = ZONE_BOUNDS[zonaId] ?? SAMAIPATA_BOUNDS;
  return generateTileUrlsForBounds(bounds, 12, 15).length;
}

export { ZONE_BOUNDS, SAMAIPATA_BOUNDS };
