'use client';

import dynamic from 'next/dynamic';
import type { UnifiedMapMode } from './UnifiedMapClient';
import type { FeatureCollection } from 'geojson';

const MapContent = dynamic(() => import('./UnifiedMapClient'), {
  ssr: false,
  loading: () => (
    <div className="h-screen flex items-center justify-center bg-stone-50 dark:bg-black">
      <div className="flex flex-col items-center gap-4">
        <div className="relative">
          <div className="w-14 h-14 border-[3px] border-emerald-500/20 border-t-emerald-500 rounded-full animate-spin" />
        </div>
        <p className="text-stone-400 dark:text-white/30 font-black uppercase tracking-[0.3em] text-[9px]">
          Desplegando mapa…
        </p>
      </div>
    </div>
  ),
});

interface MapPageClientProps {
  routeGeoJSON: FeatureCollection;
  initialMode: UnifiedMapMode;
}

export function MapPageClient({ routeGeoJSON, initialMode }: MapPageClientProps) {
  return (
    <div className="fixed inset-0 h-screen w-full bg-stone-50 dark:bg-black">
      <MapContent routeGeoJSON={routeGeoJSON} initialMode={initialMode} retenes={[]} />
    </div>
  );
}
