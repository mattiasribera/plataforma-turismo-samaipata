import { readFileSync } from 'fs';
import path from 'path';
import type { FeatureCollection, LineString } from 'geojson';
import rutaSamaipataScz from '@/data/ruta-samaipata-scz';
import {
  fetchRoadGeoJSON,
  roadSegmentsToGeoJSON,
  type RoadSegmentDto,
} from '@/lib/road-geometry';

interface GoldenFeature {
  properties: { zonaId: string; label: string; orden: number };
  geometry: { type: 'LineString'; coordinates: [number, number][] };
}

const golden = JSON.parse(
  readFileSync(path.resolve(__dirname, '../../../data/road/rn7-segments.geojson'), 'utf8'),
) as { features: GoldenFeature[] };

/** Builds the API DTOs exactly as GET /api/v1/ruta-rn7 serves them ([lat,lng] JSON strings). */
function goldenAsDtos(): RoadSegmentDto[] {
  return golden.features.map((f) => ({
    id: f.properties.zonaId,
    zonaId: f.properties.zonaId,
    label: f.properties.label,
    orden: f.properties.orden,
    coordenadasJson: JSON.stringify(f.geometry.coordinates.map(([lng, lat]) => [lat, lng])),
    version: 1,
    createdAt: '2026-10-12T00:00:00Z',
    updatedAt: '2026-10-12T00:00:00Z',
    updatedBy: null,
  }));
}

function coords(fc: FeatureCollection): [number, number][][] {
  return fc.features.map((f) => (f.geometry as LineString).coordinates as [number, number][]);
}

describe('roadSegmentsToGeoJSON', () => {
  it('reproduces the golden coordinates exactly, point by point', () => {
    const fc = roadSegmentsToGeoJSON(goldenAsDtos());
    expect(fc).not.toBeNull();
    const out = coords(fc!);
    const expected = golden.features.map((f) => f.geometry.coordinates);
    expect(out.map((c) => c.length)).toEqual([149, 194, 116, 187, 133, 272]);
    out.forEach((segment, i) =>
      segment.forEach((point, j) => {
        expect(point[0]).toBe(expected[i][j][0]);
        expect(point[1]).toBe(expected[i][j][1]);
      }),
    );
  });

  it('produces the same FeatureCollection shape as the static copy', () => {
    expect(roadSegmentsToGeoJSON(goldenAsDtos())).toStrictEqual(rutaSamaipataScz);
  });

  it('keeps the API order and tags every feature with its zona', () => {
    const fc = roadSegmentsToGeoJSON(goldenAsDtos())!;
    expect(fc.features.map((f) => f.properties?.zona)).toEqual(golden.features.map((f) => f.properties.zonaId));
  });

  const invalidCases: Array<[string, unknown]> = [
    ['an empty list', []],
    ['a non-array body', { items: [] }],
    ['null', null],
    ['a segment with one point', [{ ...goldenAsDtos()[0], coordenadasJson: '[[-18.1,-63.8]]' }]],
    ['malformed JSON', [{ ...goldenAsDtos()[0], coordenadasJson: '[[-18.1,-63.8],' }]],
    ['a non-numeric coordinate', [{ ...goldenAsDtos()[0], coordenadasJson: '[[-18.1,"x"],[-18.2,-63.9]]' }]],
    ['a three-value point', [{ ...goldenAsDtos()[0], coordenadasJson: '[[-18.1,-63.8,1],[-18.2,-63.9]]' }]],
    ['a latitude out of range', [{ ...goldenAsDtos()[0], coordenadasJson: '[[-118.1,-63.8],[-18.2,-63.9]]' }]],
    ['a missing zonaId', [{ ...goldenAsDtos()[0], zonaId: '' }]],
    ['duplicate zonaIds', [goldenAsDtos()[0], goldenAsDtos()[0]]],
  ];

  it.each(invalidCases)('returns null for %s', (_label, input) => {
    expect(roadSegmentsToGeoJSON(input)).toBeNull();
  });

  it('rejects the whole response when only one segment is invalid', () => {
    const dtos = goldenAsDtos();
    dtos[3] = { ...dtos[3], coordenadasJson: '[]' };
    expect(roadSegmentsToGeoJSON(dtos)).toBeNull();
  });
});

describe('fetchRoadGeoJSON', () => {
  const okResponse = (body: unknown) =>
    new Response(JSON.stringify(body), { status: 200, headers: { 'Content-Type': 'application/json' } });

  beforeEach(() => {
    vi.spyOn(console, 'warn').mockImplementation(() => {});
  });

  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('returns the API geometry when the response is valid', async () => {
    const fetcher = vi.fn().mockResolvedValue(okResponse(goldenAsDtos()));
    const result = await fetchRoadGeoJSON('http://api/api', fetcher);
    expect(fetcher).toHaveBeenCalledWith('http://api/api/v1/ruta-rn7', expect.objectContaining({ next: { revalidate: 300 } }));
    expect(result.source).toBe('api');
    expect(coords(result.geoJSON)).toEqual(golden.features.map((f) => f.geometry.coordinates));
    expect(console.warn).not.toHaveBeenCalled();
  });

  it.each<[string, () => Promise<Response>]>([
    ['a network error', () => Promise.reject(new Error('ECONNREFUSED'))],
    ['a non-200 status', () => Promise.resolve(new Response('boom', { status: 500 }))],
    ['an invalid JSON body', () => Promise.resolve(new Response('not json', { status: 200 }))],
    ['an empty list', () => Promise.resolve(okResponse([]))],
  ])('falls back to the static copy on %s and warns', async (_label, impl) => {
    const result = await fetchRoadGeoJSON('http://api/api', vi.fn().mockImplementation(impl));
    expect(result.source).toBe('static');
    expect(result.geoJSON).toBe(rutaSamaipataScz);
    expect(console.warn).toHaveBeenCalledTimes(1);
  });

  it('falls back to the static copy when no API base URL is configured', async () => {
    const fetcher = vi.fn();
    const result = await fetchRoadGeoJSON('', fetcher);
    expect(fetcher).not.toHaveBeenCalled();
    expect(result.source).toBe('static');
  });
});
