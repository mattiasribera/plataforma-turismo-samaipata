import type maplibregl from 'maplibre-gl';
import type { Feature, FeatureCollection, LineString } from 'geojson';

export type RouteGeoJSON = FeatureCollection | Feature<LineString>;
type LngLatBoundsTuple = [[number, number], [number, number]];

/** Matches Tailwind's `lg` breakpoint: below it the map uses the mobile layout (bottom sheet, BottomNav). */
export const MOBILE_QUERY = '(max-width: 1023px)';

/** Bottom of the mode toggle (top: 7rem, ~58px tall) plus a small gap. */
export const TOP_OVERLAY_PX = 180;

/** Room above a tramo for the desktop popup anchored at its northernmost point. */
export const DESKTOP_POPUP_HEIGHT_PX = 110;

/** Desktop overlays: RoadMonitorSidebar (left-4 w-80), control column (right-4) and ETA badge (bottom-6). */
const DESKTOP_SIDEBAR_RIGHT_PX = 16 + 320;
const DESKTOP_CONTROLS_WIDTH_PX = 88;
const DESKTOP_BOTTOM_OVERLAY_PX = 100;
const MARGIN_PX = 16;

/** Bounding box of every LineString coordinate in the route, or null when it has none. */
export function getRouteBounds(routeGeoJSON: RouteGeoJSON | null | undefined): LngLatBoundsTuple | null {
  if (!routeGeoJSON) return null;
  const features = 'features' in routeGeoJSON ? routeGeoJSON.features : [routeGeoJSON];
  let minLng = Infinity, minLat = Infinity, maxLng = -Infinity, maxLat = -Infinity;
  for (const feature of features) {
    const coords = (feature.geometry as { coordinates?: unknown } | null)?.coordinates;
    if (!Array.isArray(coords)) continue;
    for (const coord of coords) {
      if (!Array.isArray(coord) || coord.length < 2) continue;
      const [lng, lat] = coord as [number, number];
      minLng = Math.min(minLng, lng); maxLng = Math.max(maxLng, lng);
      minLat = Math.min(minLat, lat); maxLat = Math.max(maxLat, lat);
    }
  }
  if (minLng === Infinity) return null;
  return [[minLng, minLat], [maxLng, maxLat]];
}

export function fitMapToRoute(
  map: Pick<maplibregl.Map, 'fitBounds'>,
  routeGeoJSON: RouteGeoJSON | null | undefined,
  padding: number | maplibregl.PaddingOptions = 80,
) {
  const bounds = getRouteBounds(routeGeoJSON);
  if (!bounds) return;
  map.fitBounds(bounds, { padding, maxZoom: 12, duration: 1000 });
}

/**
 * Map padding that keeps content clear of the mobile overlays: `topPx` (toggle or
 * tramo card), the collapsed bottom sheet and any accessory stacked on top of it (the
 * ETA badge). Measures the collapsed sheet because a selection from the list collapses
 * it while this runs; the accessory moves with the sheet, so its offset is kept.
 */
export function getMobileMapPadding(map: Pick<maplibregl.Map, 'getContainer'>, topPx: number): maplibregl.PaddingOptions {
  const container = map.getContainer().getBoundingClientRect();
  const sheet = document.querySelector('[data-map-bottom-sheet]')?.getBoundingClientRect();
  const sheetHeader = document.querySelector('[data-map-bottom-sheet-header]')?.getBoundingClientRect();
  const accessory = document.querySelector('[data-map-bottom-sheet-accessory]')?.getBoundingClientRect();
  const accessoryRoom = sheet && accessory ? Math.max(0, sheet.top - accessory.top) : 0;
  const sheetTop = sheet && sheetHeader
    ? sheet.bottom - sheetHeader.height - accessoryRoom
    : container.bottom - 220;
  return {
    top: Math.max(MARGIN_PX, topPx - container.top + MARGIN_PX),
    bottom: Math.max(MARGIN_PX, container.bottom - sheetTop + MARGIN_PX),
    left: 24,
    right: 56,
  };
}

/**
 * Map padding that keeps content clear of the desktop overlays: the road sidebar on
 * the left, the floating controls on the right, the ETA badge at the bottom and
 * everything above `topPx` (navbar, mode toggle, optional popup room).
 */
export function getDesktopMapPadding(map: Pick<maplibregl.Map, 'getContainer'>, topPx: number): maplibregl.PaddingOptions {
  const container = map.getContainer().getBoundingClientRect();
  return {
    top: Math.max(MARGIN_PX, topPx - container.top + MARGIN_PX),
    bottom: DESKTOP_BOTTOM_OVERLAY_PX,
    left: Math.max(MARGIN_PX, DESKTOP_SIDEBAR_RIGHT_PX - container.left + MARGIN_PX * 2),
    right: DESKTOP_CONTROLS_WIDTH_PX,
  };
}
