'use client';

import { CATEGORY_COLORS } from '@/lib/mapCategoryColors';
import type { MapMarker } from '@/hooks/useMapMarkers';

interface MapSidebarProps {
  items: MapMarker[];
  onItemClick?: (marker: MapMarker) => void;
  className?: string;
}

function getCategoryHex(slug: string | null | undefined): string {
  if (!slug || !(slug in CATEGORY_COLORS)) {
    return CATEGORY_COLORS.default.hex;
  }
  return CATEGORY_COLORS[slug as keyof typeof CATEGORY_COLORS].hex;
}

export function MapSidebar({ items, onItemClick, className = '' }: MapSidebarProps) {
  if (items.length === 0) {
    return null;
  }

  return (
    <div className={`map-sidebar flex flex-col gap-2 p-3 overflow-y-auto ${className}`}>
      {items.map((item) => {
        const categorySlug = item.categoria?.slug || 'default';
        const categoryHex = getCategoryHex(categorySlug);
        
        return (
          <button
            type="button"
            key={item.id}
            onClick={() => onItemClick?.(item)}
            className="map-sidebar-item flex items-center gap-3 p-2 rounded-lg text-left transition-colors hover:bg-white/10"
          >
            <span 
              className="w-3 h-3 rounded-full flex-shrink-0" 
              style={{ backgroundColor: categoryHex }}
            />
            <div className="flex flex-col min-w-0">
              <span className="text-sm font-medium text-samaipata-on-surface truncate">
                {item.nombre}
              </span>
              {item.categoria?.nombre && (
                <span className="text-xs text-samaipata-on-surface/60">
                  {item.categoria.nombre}
                </span>
              )}
            </div>
          </button>
        );
      })}
    </div>
  );
}