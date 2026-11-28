import type { StyleSpecification } from 'maplibre-gl';

export const SAMAIPATA_CENTER = { lat: -18.17978098885207, lng: -63.87577449995408 };
export const ZOOM_LEVEL = 14;

export const MAP_STYLE_LIGHT: StyleSpecification = {
  version: 8,
  sources: {
    'osm': {
      type: 'raster',
      tiles: ['https://tile.openstreetmap.org/{z}/{x}/{y}.png'],
      tileSize: 256,
      attribution: '&copy; OpenStreetMap contributors',
    },
  },
  layers: [{ id: 'osm-layer', type: 'raster', source: 'osm', minzoom: 6, maxzoom: 19 }],
};
