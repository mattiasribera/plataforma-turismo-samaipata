import type { FeatureCollection } from 'geojson';
import {
  fitMapToRoute,
  getDesktopMapPadding,
  getMobileMapPadding,
  getRouteBounds,
} from '@/app/[locale]/mapa/map-camera';

const route: FeatureCollection = {
  type: 'FeatureCollection',
  features: [
    {
      type: 'Feature',
      properties: { zona: 'a' },
      geometry: { type: 'LineString', coordinates: [[-63.9, -18.2], [-63.8, -18.1]] },
    },
    {
      type: 'Feature',
      properties: { zona: 'b' },
      geometry: { type: 'LineString', coordinates: [[-63.7, -18.15], [-63.5, -17.9]] },
    },
  ],
};

function mockMap(rect: Partial<DOMRect> = {}) {
  const container = document.createElement('div');
  container.getBoundingClientRect = () => ({ top: 0, left: 0, bottom: 900, right: 1440, ...rect }) as DOMRect;
  return { fitBounds: vi.fn(), getContainer: () => container };
}

afterEach(() => {
  document.body.innerHTML = '';
});

describe('getRouteBounds', () => {
  it('spans every coordinate of every feature', () => {
    expect(getRouteBounds(route)).toEqual([[-63.9, -18.2], [-63.5, -17.9]]);
  });

  it('returns null for a missing or empty route', () => {
    expect(getRouteBounds(null)).toBeNull();
    expect(getRouteBounds({ type: 'FeatureCollection', features: [] })).toBeNull();
  });
});

describe('fitMapToRoute', () => {
  it('fits the map instance to the route bounds with the given padding', () => {
    const map = mockMap();
    const padding = { top: 196, bottom: 100, left: 368, right: 88 };
    fitMapToRoute(map, route, padding);
    expect(map.fitBounds).toHaveBeenCalledWith(
      [[-63.9, -18.2], [-63.5, -17.9]],
      { padding, maxZoom: 12, duration: 1000 },
    );
  });

  it('does nothing when the route has no coordinates', () => {
    const map = mockMap();
    fitMapToRoute(map, { type: 'FeatureCollection', features: [] });
    expect(map.fitBounds).not.toHaveBeenCalled();
  });
});

describe('getDesktopMapPadding', () => {
  it('clears the sidebar, controls, ETA badge and the area above topPx', () => {
    expect(getDesktopMapPadding(mockMap(), 180)).toEqual({ top: 196, bottom: 100, left: 368, right: 88 });
  });

  it('adds the requested extra top room (popup above the tramo)', () => {
    expect(getDesktopMapPadding(mockMap(), 290).top).toBe(306);
  });
});

describe('getMobileMapPadding', () => {
  it('keeps content above the collapsed bottom sheet', () => {
    const sheet = document.createElement('div');
    sheet.setAttribute('data-map-bottom-sheet', '');
    sheet.getBoundingClientRect = () => ({ bottom: 744 }) as DOMRect;
    const header = document.createElement('div');
    header.setAttribute('data-map-bottom-sheet-header', '');
    header.getBoundingClientRect = () => ({ height: 120 }) as DOMRect;
    document.body.append(sheet, header);

    const padding = getMobileMapPadding(mockMap({ bottom: 844, right: 390 }), 180);
    expect(padding).toEqual({ top: 196, bottom: 844 - (744 - 120) + 16, left: 24, right: 56 });
  });

  it('also keeps content above an accessory stacked on top of the sheet (ETA badge)', () => {
    const sheet = document.createElement('div');
    sheet.setAttribute('data-map-bottom-sheet', '');
    sheet.getBoundingClientRect = () => ({ top: 632, bottom: 744 }) as DOMRect;
    const header = document.createElement('div');
    header.setAttribute('data-map-bottom-sheet-header', '');
    header.getBoundingClientRect = () => ({ height: 112 }) as DOMRect;
    const accessory = document.createElement('div');
    accessory.setAttribute('data-map-bottom-sheet-accessory', '');
    accessory.getBoundingClientRect = () => ({ top: 576 }) as DOMRect;
    document.body.append(sheet, header, accessory);

    const padding = getMobileMapPadding(mockMap({ bottom: 844, right: 390 }), 180);
    // Collapsed sheet top (744 - 112 = 632) minus the 56px the accessory adds above it.
    expect(padding.bottom).toBe(844 - 576 + 16);
  });
});
