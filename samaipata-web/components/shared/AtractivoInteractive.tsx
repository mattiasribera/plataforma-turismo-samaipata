'use client';

import dynamic from 'next/dynamic';

import { useState, useMemo } from 'react';
import { motion } from 'framer-motion';
import SafeImage from '@/components/ui/SafeImage';
import { AtractivoTuristico } from '@/types';
import { ShareButton } from './ShareButton';
import { getMediaUrl } from '@/lib/media';
import { Map } from 'lucide-react';

const MapModal = dynamic(() => import('@/components/maps/MapModal').then(m => m.MapModal), { ssr: false });
const Lightbox = dynamic(() => import('yet-another-react-lightbox'), { ssr: false });
import Thumbnails from 'yet-another-react-lightbox/plugins/thumbnails';
import 'yet-another-react-lightbox/styles.css';
import 'yet-another-react-lightbox/plugins/thumbnails.css';

interface AtractivoInteractiveProps {
  atractivo: Pick<AtractivoTuristico, 'id' | 'nombre' | 'slug' | 'latitud' | 'longitud' | 'whatsApp' | 'galeria'>;
  locale: string;
  siteUrl: string;
  imagenUrl?: string | null;
}

export default function AtractivoInteractive({ 
  atractivo, 
  locale, 
  siteUrl, 
  imagenUrl,
}: AtractivoInteractiveProps) {
  const [lightboxIndex, setLightboxIndex] = useState(-1);
  const [mapOpen, setMapOpen] = useState(false);
  const galeria = useMemo(() => atractivo.galeria || [], [atractivo.galeria]);
  const tieneGaleria = galeria.length > 0;
  const heroSrc = imagenUrl || galeria[0] || undefined;

  return (
    <>
      {/* ── HERO ─────────────────────────────────────────────── */}
      <section className="relative w-full h-[100dvh] overflow-hidden -mt-20">
        {heroSrc && (
          <motion.div
            initial={{ scale: 1.05 }}
            animate={{ scale: 1 }}
            transition={{ duration: 1.5 }}
            className="absolute inset-0 w-full h-full"
          >
            <SafeImage src={getMediaUrl(heroSrc)} alt={atractivo.nombre} fill className="object-cover object-top" priority />
          </motion.div>
        )}
        <div className="absolute inset-0 bg-gradient-to-t from-black via-black/40 to-black/10 mix-blend-multiply" />
        <div className="absolute inset-x-0 bottom-0 h-[60vh] bg-gradient-to-t from-black to-transparent" />

        {/* ── BLOOM RADIAL ───────────────────────────────────── */}
        <div
          className="absolute inset-0 pointer-events-none opacity-40 md:opacity-60"
          style={{
            background: `radial-gradient(circle at 30% 60%, rgba(16, 185, 129, 0.15) 0%, transparent 50%),
                         radial-gradient(circle at 70% 30%, rgba(16, 185, 129, 0.05) 0%, transparent 40%)`
          }}
        />
      </section>

      {/* ── GALLERY ISLAND ───────────────────────────────────── */}
      {tieneGaleria && (
        <section className="space-y-16">
          <h3 className="text-[10px] uppercase tracking-[0.3em] text-white/40 font-black px-6 border-l-2 border-emerald-500">
            Archivo Visual
          </h3>
          <div className="flex gap-4 md:gap-8 overflow-x-auto scrollbar-hide snap-x pb-12">
            {galeria.map((img, idx) => (
              <button key={idx} onClick={() => setLightboxIndex(idx)}
                className="relative shrink-0 w-[80vw] md:w-[60vw] lg:w-[45vw] aspect-[4/5] rounded-card-xl overflow-hidden snap-center group border border-white/10"
              >
                <SafeImage src={getMediaUrl(img)} alt={`Foto ${idx + 1}`} fill className="object-cover transition-transform duration-1000 group-hover:scale-110" />
                <div className="absolute inset-0 bg-black/20 group-hover:bg-transparent transition-colors" />
              </button>
            ))}
          </div>
        </section>
      )}

      {/* ── MAP + SHARE ──────────────────────────────────────── */}
      <section className="space-y-16">
        <div className="flex flex-wrap items-center justify-between gap-4">
          <h3 className="min-w-0 text-4xl md:text-6xl font-black uppercase tracking-tighter">
            Coordenadas.
          </h3>
          <ShareButton title={atractivo.nombre} url={`${siteUrl}/${locale}/atractivos/${atractivo.slug}`} />
        </div>
        <button
          onClick={() => setMapOpen(true)}
          className="relative w-full aspect-video min-h-[250px] rounded-card-xl overflow-hidden border border-white/10 bg-surface-dark group cursor-pointer"
        >
          <div className="absolute inset-0 bg-gradient-to-br from-emerald-900/40 to-stone-900/60" />
          <div className="absolute inset-0 flex flex-col items-center justify-center gap-3 transition-transform duration-500 group-hover:scale-105">
            <div className="w-16 h-16 rounded-full bg-emerald-500/20 backdrop-blur-sm border border-emerald-400/30 flex items-center justify-center">
              <Map className="w-8 h-8 text-emerald-400" />
            </div>
            <span className="text-lg font-bold text-white drop-shadow-lg">
              Ver ubicación exacta
            </span>
            <span className="text-xs text-white/50">
              {atractivo.latitud?.toFixed(4)}, {atractivo.longitud?.toFixed(4)}
            </span>
          </div>
        </button>
      </section>

      <MapModal
        open={mapOpen}
        onClose={() => setMapOpen(false)}
        singleMarker={atractivo.latitud && atractivo.longitud ? {
          lat: atractivo.latitud,
          lng: atractivo.longitud,
          nombre: atractivo.nombre,
        } : undefined}
        mode="detail"
      />

      {/* ── NAVEGAR ──────────────────────────────────────────── */}
      {atractivo.latitud && atractivo.longitud && (
        <section className="space-y-8">
          <div className="flex items-center gap-4 text-emerald-600">
            <div className="w-12 h-[2px] bg-current" />
            <span className="font-black uppercase tracking-[0.3em] text-[10px]">Llegar hasta aquí</span>
          </div>
          <div className="flex gap-3">
            <a
              href={`https://waze.com/ul?ll=${atractivo.latitud},${atractivo.longitud}&navigate=yes`}
              target="_blank" rel="noopener noreferrer"
              className="flex-1 flex items-center justify-center gap-2 px-4 py-3 rounded-full bg-emerald-600 text-white text-xs font-black uppercase tracking-wider hover:bg-emerald-500 transition-all shadow-lg"
            >
              Waze
            </a>
            <a
              href={`https://www.google.com/maps/dir/?api=1&destination=${atractivo.latitud},${atractivo.longitud}`}
              target="_blank" rel="noopener noreferrer"
              className="flex-1 flex items-center justify-center gap-2 px-4 py-3 rounded-full bg-stone-900 text-white text-xs font-black uppercase tracking-wider hover:bg-stone-800 transition-all shadow-lg border border-white/10"
            >
              Google Maps
            </a>
          </div>
        </section>
      )}

      {/* ── LIGHTBOX ─────────────────────────────────────────── */}
      <Lightbox
        open={lightboxIndex >= 0}
        close={() => setLightboxIndex(-1)}
        index={lightboxIndex}
        slides={galeria.map((img) => ({ src: getMediaUrl(img) }))}
        plugins={[Thumbnails]}
        styles={{ container: { backgroundColor: 'rgba(0,0,0,0.98)' } }}
        thumbnails={{ position: 'bottom', width: 120, height: 80, gap: 12, padding: 24 }}
      />
    </>
  );
}
