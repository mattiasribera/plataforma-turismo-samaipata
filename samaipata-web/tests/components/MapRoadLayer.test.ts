import type { FeatureCollection } from 'geojson';
import { getTramoGeometry } from '@/components/maps/MapRoadLayer';

const route: FeatureCollection = {
  type: 'FeatureCollection',
  features: [
    {
      type: 'Feature',
      properties: { zona: 'a' },
      geometry: { type: 'LineString', coordinates: [[-63.9, -18.2], [-63.8, -18.1], [-63.7, -18.15]] },
    },
    {
      type: 'Feature',
      properties: { zona: 'b' },
      geometry: { type: 'LineString', coordinates: [[-63.7, -18.15], [-63.5, -17.9]] },
    },
  ],
};

describe('getTramoGeometry', () => {
  it('returns the bounds and the northernmost point of the requested tramo', () => {
    expect(getTramoGeometry(route, 'a')).toEqual({
      bounds: [[-63.9, -18.2], [-63.7, -18.1]],
      north: [-63.8, -18.1],
    });
  });

  it('returns null for an unknown tramo or a missing route', () => {
    expect(getTramoGeometry(route, 'zzz')).toBeNull();
    expect(getTramoGeometry(null, 'a')).toBeNull();
  });
});
