'use client';

import { useMemo } from 'react';
import { X, Search, MapPin, Landmark, Utensils } from 'lucide-react';
import type { MapMarker } from '@/hooks/useMapMarkers';
import { getCategoryConfig } from '@/lib/mapCategoryColors';

interface TourismSidebarProps {
  markers: MapMarker[];
  searchQuery: string;
  onSearchChange: (q: string) => void;
  onMarkerSelect: (m: MapMarker) => void;
  onClose: () => void;
}

function getCategoryIcon(slug?: string) {
  if (!slug) return MapPin;
  switch (slug) {
    case 'patrimonio-historia': return Landmark;
    case 'gastronomia': return Utensils;
    default: return MapPin;
  }
}

export function TourismSidebar({
  markers,
  searchQuery,
  onSearchChange,
  onMarkerSelect,
  onClose
}: TourismSidebarProps) {

  const categoryCounts = useMemo(() => {
    const counts = new Map<string, number>();
    for (const m of markers) {
      const slug = m.categoria?.slug || 'default';
      counts.set(slug, (counts.get(slug) || 0) + 1);
    }
    return counts;
  }, [markers]);

  const activeCategories = useMemo(() => {
    return Array.from(categoryCounts.entries())
      .sort((a, b) => b[1] - a[1]);
  }, [categoryCounts]);

  // Mobile: starts below the centered mode toggle (top 7rem, ~58px tall) instead of under it;
  // the max height keeps the same bottom edge above the EmergencyFab and BottomNav.
  return (
    <aside className="absolute top-[11rem] lg:top-24 left-4 z-[90] w-80 max-h-[calc(100dvh-26rem)] lg:max-h-[75vh] overflow-hidden cursor-default
                      bg-black/60 backdrop-blur-2xl rounded-3xl shadow-2xl
                      border border-white/10">
      {/* Header */}
      <div className="flex items-center justify-between px-5 pt-5 pb-3">
        <h2 className="text-lg font-bold text-white flex items-center gap-2 tracking-tight">
          Explorar
        </h2>
        <button onClick={onClose} className="w-8 h-8 rounded-full flex items-center justify-center text-white/40 hover:text-white/70 hover:bg-white/10 transition-all">
          <X className="w-4 h-4" />
        </button>
      </div>

      {/* Search */}
      <div className="px-5 pb-3">
        <div className="flex items-center gap-2 px-3 py-2.5 rounded-xl bg-white/10 border border-white/10 focus-within:border-emerald-500/50 transition-all">
          <Search className="w-4 h-4 text-white/40 shrink-0" />
          <input
            value={searchQuery}
            onChange={(e) => onSearchChange(e.target.value)}
            placeholder="Buscar lugares..."
            className="w-full bg-transparent text-sm text-white/80 placeholder:text-white/30 focus:outline-none"
          />
        </div>
      </div>

      {/* Category pills */}
      {activeCategories.length > 0 && (
        <div className="px-5 pb-4">
          <div className="flex gap-1.5 overflow-x-auto scrollbar-hide -mx-5 px-5 pb-1">
            {activeCategories.map(([slug, count]) => {
              const cfg = getCategoryConfig(slug);
              const Icon = getCategoryIcon(slug);
              return (
                <button
                  key={slug}
                  className="flex flex-col items-center gap-0.5 px-3 py-2 rounded-2xl
                             bg-white/5 border border-white/10 text-white/50
                             hover:bg-emerald-500/10 hover:text-emerald-400 hover:border-emerald-500/20
                             transition-all shrink-0 min-w-[56px]"
                  title={`${cfg.label} (${count})`}
                >
                  <Icon className="w-4 h-4" />
                  <span className="text-[9px] font-bold uppercase tracking-wider leading-tight text-center">
                    {cfg.label.length > 8 ? cfg.label.slice(0, 7) + '…' : cfg.label}
                  </span>
                  <span className="text-[9px] font-black text-white/20">{count}</span>
                </button>
              );
            })}
          </div>
        </div>
      )}

      {/* Results list */}
      <div className="overflow-y-auto max-h-[38vh] px-5 pb-5 space-y-1.5 scrollbar-hide">
        {markers.slice(0, 20).map((item) => {
          const imgSrc = item.imagenPrincipal || item.imagenUrl;
          const Icon = getCategoryIcon(item.categoria?.slug);
          return (
            <button
              key={item.id}
              onClick={() => onMarkerSelect(item)}
              className="w-full flex items-center gap-3 p-2 rounded-2xl text-left
                         transition-all duration-200 hover:bg-white/5 group"
            >
              {imgSrc ? (
                <div className="w-12 h-12 rounded-xl overflow-hidden shrink-0 bg-white/5 ring-1 ring-white/10 group-hover:ring-emerald-500/30 transition-all">
                  <img src={imgSrc} alt={item.nombre} className="w-full h-full object-cover" />
                </div>
              ) : (
                <div className="w-12 h-12 rounded-xl shrink-0 bg-white/5 flex items-center justify-center ring-1 ring-white/10">
                  <Icon className="w-5 h-5 text-white/30" />
                </div>
              )}
              <div className="min-w-0 flex-1">
                <p className="text-sm font-medium text-white/80 truncate group-hover:text-white transition-colors">
                  {item.nombre}
                </p>
                {item.categoria?.nombre && (
                  <p className="text-[10px] text-emerald-400/60 font-semibold uppercase tracking-wider mt-0.5">
                    {item.categoria.nombre}
                  </p>
                )}
              </div>
            </button>
          );
        })}
        {markers.length === 0 && (
          <p className="text-sm text-white/30 text-center py-8">
            No se encontraron lugares
          </p>
        )}
      </div>
    </aside>
  );
}
