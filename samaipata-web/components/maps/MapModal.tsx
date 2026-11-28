'use client';

import { useMemo, useRef, useEffect } from 'react';
import dynamic from 'next/dynamic';
import Link from 'next/link';
import { useLocale } from 'next-intl';
import { motion, AnimatePresence } from 'framer-motion';
import { Marker } from 'react-map-gl/maplibre';
import type maplibregl from 'maplibre-gl';
// import type { MapRef } from 'react-map-gl/maplibre';
import { Map, X, Maximize2 } from 'lucide-react';
import { SAMAIPATA_CENTER } from '@/lib/map-constants';

const MapBaseClient = dynamic(() => import('@/components/maps/MapBaseClient').then(m => ({ default: m.MapBaseClient })), { ssr: false });

interface MapItem {
  id: string;
  nombre: string;
  slug: string;
  latitud?: number | null;
  longitud?: number | null;
  imagenUrl?: string | null;
}

interface MapModalProps {
  open: boolean;
  onClose: () => void;
  items?: MapItem[];
  singleMarker?: { lat: number; lng: number; nombre: string };
  mode: 'list' | 'detail';
}

export function MapModal({ open, onClose, items, singleMarker, mode }: MapModalProps) {
  const locale = useLocale();
  const hasCoords = mode === 'detail'
    ? !!singleMarker
    : (items?.some(i => i.latitud && i.longitud) ?? false);
  const mapRef = useRef<maplibregl.Map | null>(null);

  const initialViewState = useMemo(() => {
    if (mode === 'detail' && singleMarker) {
      return {
        latitude: singleMarker.lat,
        longitude: singleMarker.lng,
        zoom: 15,
      };
    }
    return {
      latitude: SAMAIPATA_CENTER.lat,
      longitude: SAMAIPATA_CENTER.lng,
      zoom: 12,
    };
  }, [mode, singleMarker]);

  useEffect(() => {
    if (!mapRef.current) return;
    if (mode === 'detail' && singleMarker) {
      mapRef.current.flyTo({ center: [singleMarker.lng, singleMarker.lat], zoom: 15, duration: 1500 });
    } else {
      mapRef.current.flyTo({ center: [SAMAIPATA_CENTER.lng, SAMAIPATA_CENTER.lat], zoom: 12, duration: 1500 });
    }
  }, [mode, singleMarker]);

  return (
    <AnimatePresence>
      {open && (
        <motion.div
          initial={{ opacity: 0 }}
          animate={{ opacity: 1 }}
          exit={{ opacity: 0 }}
          transition={{ duration: 0.2 }}
          className="fixed inset-0 z-[200] bg-black/70 backdrop-blur-sm flex items-center justify-center p-4 safe-pad-top safe-pad-bottom"
          onClick={onClose}
        >
          <motion.div
            initial={{ scale: 0.95, opacity: 0, y: 20 }}
            animate={{ scale: 1, opacity: 1, y: 0 }}
            exit={{ scale: 0.95, opacity: 0, y: 20 }}
            transition={{ duration: 0.2, ease: 'easeOut' }}
            className="relative w-full max-w-4xl max-h-[80vh] rounded-3xl overflow-hidden bg-stone-900 shadow-2xl border border-white/10"
            onClick={(e: React.MouseEvent) => e.stopPropagation()}
          >
            <div className="absolute top-0 left-0 right-0 z-10 flex items-center justify-between px-4 py-3 bg-gradient-to-b from-black/60 to-transparent">
              <span className="flex items-center gap-2 text-sm font-bold text-white">
                <Map className="w-4 h-4" />
                {mode === 'detail' ? singleMarker?.nombre : `${items?.length ?? 0} lugares`}
              </span>
              <div className="flex items-center gap-2">
                <Link
                  href={`/${locale}/mapa`}
                  className="flex items-center gap-1.5 px-3 py-1.5 rounded-full text-xs font-bold text-white/80 hover:text-white bg-white/10 hover:bg-white/20 transition-colors backdrop-blur-sm"
                >
                  <Maximize2 className="w-3 h-3" />
                  Mapa completo
                </Link>
                <button
                  type="button"
                  onClick={onClose}
                  className="p-1.5 rounded-full bg-white/10 hover:bg-white/20 text-white transition-colors backdrop-blur-sm"
                  aria-label="Cerrar mapa"
                >
                  <X className="w-4 h-4" />
                </button>
              </div>
            </div>

            <div className="w-full h-[60vh] min-h-[400px]">
              {hasCoords ? (
                <MapBaseClient
                  initialViewState={initialViewState}
                  onMapLoad={(m: maplibregl.Map) => { mapRef.current = m; }}
                  className="w-full h-full"
                >
                  {mode === 'detail' && singleMarker && (
                    <Marker
                      latitude={singleMarker.lat}
                      longitude={singleMarker.lng}
                    >
                      <div className="relative">
                        <div className="w-6 h-6 bg-emerald-500 rounded-full border-2 border-white shadow-lg flex items-center justify-center">
                          <div className="w-2 h-2 bg-white rounded-full" />
                        </div>
                      </div>
                    </Marker>
                  )}
                  {mode === 'list' && items?.map((item) => {
                    if (!item.latitud || !item.longitud) return null;
                    return (
                      <Marker
                        key={item.id}
                        latitude={item.latitud}
                        longitude={item.longitud}
                      >
                        <div className="w-8 h-8 bg-emerald-500 rounded-full border-2 border-white shadow-xl flex items-center justify-center cursor-pointer hover:scale-110 transition-transform">
                          <Map className="w-4 h-4 text-white" />
                        </div>
                      </Marker>
                    );
                  })}
                </MapBaseClient>
              ) : (
                <div className="w-full h-full flex items-center justify-center text-white/40">
                  <div className="text-center">
                    <Map className="w-12 h-12 mx-auto mb-3 opacity-30" />
                    <p className="text-sm font-medium">Sin coordenadas disponibles</p>
                  </div>
                </div>
              )}
            </div>
          </motion.div>
        </motion.div>
      )}
    </AnimatePresence>
  );
}
