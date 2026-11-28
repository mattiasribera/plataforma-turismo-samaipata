'use client';

import { useState, useMemo, useRef } from 'react';
import { motion, useScroll, useTransform } from 'framer-motion';
import SafeImage from '@/components/ui/SafeImage';
import { ServicioTuristico } from '@/types';
import { ShareButton } from './ShareButton';
import { getMediaUrl } from '@/lib/media';
import { buildWhatsAppLink } from '@/lib/whatsapp';
import { trackInteraccion } from '@/lib/api/telemetria';
import { MapModal } from '@/components/maps/MapModal';
import { Map } from 'lucide-react';
import Lightbox from 'yet-another-react-lightbox';
import Thumbnails from 'yet-another-react-lightbox/plugins/thumbnails';
import 'yet-another-react-lightbox/styles.css';
import 'yet-another-react-lightbox/plugins/thumbnails.css';
import type { SlotStyles } from 'yet-another-react-lightbox';

interface ServicioInteractiveProps {
  servicio: Pick<ServicioTuristico, 'id' | 'nombre' | 'slug' | 'latitud' | 'longitud' | 'whatsApp' | 'telefono' | 'galeria' | 'imagenPrincipal' | 'categoriaNombre' | 'categoria' | 'esDestacado' | 'opcionesVeganas' | 'direccion' | 'ubicacion' | 'horarioAtencion' | 'precioDesde' | 'moneda' | 'puntuacion' | 'descripcion' | 'serviciosIncluidosJson' | 'capacidad' | 'aceptaMascotas' | 'idiomas' | 'pilarSostenibilidad'>;
  locale: string;
  siteUrl: string;
}

export default function ServicioInteractive({ 
  servicio, 
  locale, 
  siteUrl,
}: ServicioInteractiveProps) {
  const [lightboxIndex, setLightboxIndex] = useState(-1);
  const [mapOpen, setMapOpen] = useState(false);
  const galeria = useMemo(() => servicio.galeria || [], [servicio.galeria]);
  const tieneGaleria = galeria.length > 0;
  const heroRef = useRef<HTMLDivElement>(null);

  const { scrollYProgress } = useScroll({ target: heroRef, offset: ['start start', 'end start'] });
  const heroY = useTransform(scrollYProgress, [0, 1], ['0%', '30%']);
  const heroScale = useTransform(scrollYProgress, [0, 1], [1, 1.1]);

  // Prefer the WhatsApp number, fall back to the phone only if it is a real number.
  const whatsappMessage = `Hola, vi "${servicio.nombre}" en Samaipata.Web y quisiera consultar disponibilidad.`;
  const whatsappLink =
    buildWhatsAppLink(servicio.whatsApp, whatsappMessage) ?? buildWhatsAppLink(servicio.telefono, whatsappMessage);

  const catName = servicio.categoriaNombre || servicio.categoria?.nombre || 'Servicio';
  const price = servicio.precioDesde ? `Desde ${servicio.precioDesde} ${servicio.moneda}` : null;

  return (
    <>
      {/* ── HERO ────────────────────────────────────────────── */}
      <section ref={heroRef} className="relative w-full h-[75dvh] overflow-hidden">
        <motion.div style={{ y: heroY, scale: heroScale }} className="absolute inset-0">
          {servicio.imagenPrincipal && (
            <SafeImage
              src={getMediaUrl(servicio.imagenPrincipal)}
              alt={servicio.nombre}
              fill
              className="object-cover"
              priority
            />
          )}
        </motion.div>
        <div className="absolute inset-0 bg-gradient-to-t from-white dark:from-black via-transparent to-white/30 dark:to-black/30" />
      </section>

      {/* ── TITLE OVERLAY ──────────────────────────────────── */}
      <div className="relative z-10 -mt-32 md:-mt-48 px-6 md:px-16 max-w-[1800px] mx-auto">
        <motion.div
          initial={{ opacity: 0, y: 40 }}
          animate={{ opacity: 1, y: 0 }}
          transition={{ duration: 0.8, ease: [0.16, 1, 0.3, 1] }}
        >
          <div className="flex flex-wrap items-center gap-3 mb-4">
            <span className="text-[10px] font-black uppercase tracking-widest text-amber-600 dark:text-amber-400 bg-amber-50 dark:bg-amber-500/10 px-4 py-1.5 rounded-full">
              {catName}
            </span>
            {servicio.esDestacado && (
              <span className="text-[10px] font-black uppercase tracking-widest text-stone-900 dark:text-black bg-amber-400 px-4 py-1.5 rounded-full flex items-center gap-1.5">
                ★ Destacado
              </span>
            )}
            {servicio.opcionesVeganas && (
              <span className="text-[10px] font-black uppercase tracking-widest text-emerald-700 dark:text-emerald-400 bg-emerald-50 dark:bg-emerald-500/10 px-4 py-1.5 rounded-full">
                🌿 Vegano
              </span>
            )}
          </div>

          {/* Quick info bar */}
          <div className="flex flex-wrap items-center gap-6 mt-6 text-stone-500 dark:text-white/40 text-sm font-medium">
            <span>📍 {servicio.direccion || servicio.ubicacion?.nombre || 'Samaipata, Bolivia'}</span>
            {servicio.horarioAtencion && <span>🕐 {servicio.horarioAtencion}</span>}
            {price && <span>💰 {price}</span>}
            {servicio.puntuacion && <span>⭐ {servicio.puntuacion}</span>}
          </div>

          <div className="mt-4">
            <ShareButton title={servicio.nombre} url={`${siteUrl}/${locale}/servicios/${servicio.slug}`} />
          </div>
        </motion.div>
      </div>

      {/* ── GALLERY ────────────────────────────────────────── */}
      {tieneGaleria && (
        <section className="space-y-8">
          <div className="flex items-center gap-4 text-amber-600 dark:text-amber-400">
            <div className="w-12 h-[2px] bg-current" />
            <span className="font-black uppercase tracking-[0.3em] text-[10px]">Atmósfera Visual</span>
          </div>
          <div className="grid grid-cols-2 gap-4">
            {galeria.slice(0, 4).map((img, idx) => (
              <button
                key={idx}
                onClick={() => setLightboxIndex(idx)}
                className={`relative overflow-hidden rounded-3xl group cursor-pointer ${idx === 0 ? 'col-span-2 aspect-[16/9]' : 'aspect-square'}`}
              >
                <SafeImage
                  src={getMediaUrl(img)}
                  alt={`${servicio.nombre} ${idx + 1}`}
                  fill
                  className="object-cover transition-transform duration-1000 group-hover:scale-110"
                />
                <div className="absolute inset-0 bg-black/0 group-hover:bg-black/10 transition-colors duration-300" />
              </button>
            ))}
          </div>
        </section>
      )}

      {/* ── MAP ─────────────────────────────────────────────── */}
      <section className="space-y-8">
        <div className="flex items-center gap-4 text-amber-600 dark:text-amber-400">
          <div className="w-12 h-[2px] bg-current" />
          <span className="font-black uppercase tracking-[0.3em] text-[10px]">Ubicación</span>
        </div>
        <button
          onClick={() => setMapOpen(true)}
          className="relative w-full aspect-video min-h-[250px] rounded-3xl overflow-hidden bg-stone-100 dark:bg-white/5 border border-stone-200 dark:border-white/5 group cursor-pointer"
        >
          <div className="absolute inset-0 bg-gradient-to-br from-amber-900/30 to-stone-900/50" />
          <div className="absolute inset-0 flex flex-col items-center justify-center gap-3 transition-transform duration-500 group-hover:scale-105">
            <div className="w-16 h-16 rounded-full bg-amber-500/20 backdrop-blur-sm border border-amber-400/30 flex items-center justify-center">
              <Map className="w-8 h-8 text-amber-400" />
            </div>
            <span className="text-lg font-bold text-white drop-shadow-lg">
              Ver ubicación exacta
            </span>
            <span className="text-xs text-white/50">
              {servicio.latitud?.toFixed(4)}, {servicio.longitud?.toFixed(4)}
            </span>
          </div>
        </button>
      </section>

      <MapModal
        open={mapOpen}
        onClose={() => setMapOpen(false)}
        singleMarker={servicio.latitud && servicio.longitud ? {
          lat: servicio.latitud,
          lng: servicio.longitud,
          nombre: servicio.nombre,
        } : undefined}
        mode="detail"
      />

      {/* ── NAVEGAR ──────────────────────────────────────────── */}
      {servicio.latitud && servicio.longitud && (
        <section className="space-y-8 mt-12">
          <div className="flex items-center gap-4 text-amber-600 dark:text-amber-400">
            <div className="w-12 h-[2px] bg-current" />
            <span className="font-black uppercase tracking-[0.3em] text-[10px]">Llegar hasta aquí</span>
          </div>
          <div className="flex gap-3">
            <a
              href={`https://waze.com/ul?ll=${servicio.latitud},${servicio.longitud}&navigate=yes`}
              target="_blank" rel="noopener noreferrer"
              className="flex-1 flex items-center justify-center gap-2 px-4 py-3 rounded-full bg-emerald-600 text-white text-xs font-black uppercase tracking-wider hover:bg-emerald-500 transition-all shadow-lg"
            >
              Waze
            </a>
            <a
              href={`https://www.google.com/maps/dir/?api=1&destination=${servicio.latitud},${servicio.longitud}`}
              target="_blank" rel="noopener noreferrer"
              className="flex-1 flex items-center justify-center gap-2 px-4 py-3 rounded-full bg-stone-900 text-white text-xs font-black uppercase tracking-wider hover:bg-stone-800 transition-all shadow-lg border border-white/10"
            >
              Google Maps
            </a>
          </div>
        </section>
      )}

      {/* ── CONTACT PANEL ──────────────────────────────────── */}
      <div className="space-y-6">
        <div className="bg-stone-50 dark:bg-white/3 rounded-3xl p-8 space-y-6">
          <div className="space-y-2">
            <h3 className="text-xl font-black tracking-tight">¿Te interesa este lugar?</h3>
            <p className="text-sm text-stone-500 dark:text-white/40 font-medium leading-relaxed">
              Contacta directamente para consultar disponibilidad.
            </p>
          </div>

          {price && (
            <div className="bg-white dark:bg-white/5 rounded-2xl p-5 text-center">
              <p className="text-[10px] font-black uppercase tracking-widest text-stone-400 dark:text-white/30 mb-1">Precio referencial</p>
              <p className="text-3xl font-black text-stone-900 dark:text-white font-mono tracking-tight">
                {servicio.precioDesde} <span className="text-base text-stone-400 dark:text-white/30">{servicio.moneda}</span>
              </p>
            </div>
          )}

          {whatsappLink && (
            <a
              href={whatsappLink}
              target="_blank"
              rel="noopener noreferrer"
              onClick={() => trackInteraccion(servicio.id, 'Servicio', 'WhatsAppClick')}
              className="flex items-center justify-center gap-3 w-full bg-emerald-500 hover:bg-emerald-400 text-white py-4 rounded-2xl font-black text-xs uppercase tracking-widest transition-all shadow-lg"
            >
              💬 Contactar por WhatsApp
            </a>
          )}

          {servicio.telefono && (
            <a
              href={`tel:${servicio.telefono}`}
              onClick={() => trackInteraccion(servicio.id, 'Servicio', 'LlamadaClick')}
              className="flex items-center justify-center gap-3 w-full bg-stone-900 dark:bg-white text-white dark:text-black py-4 rounded-2xl font-black text-xs uppercase tracking-widest"
            >
              📞 Llamar Directo
            </a>
          )}
        </div>

        {/* Technical stats */}
        <div className="bg-stone-50 dark:bg-white/3 rounded-3xl p-6">
          <p className="text-[10px] font-black uppercase tracking-widest text-stone-400 dark:text-white/30 mb-4">Información técnica</p>
          <div className="space-y-1">
            <div className="flex items-center gap-3 py-3 border-b border-stone-100 dark:border-white/5 last:border-0">
              <span className="w-10 h-10 bg-amber-50 dark:bg-amber-500/10 rounded-xl flex items-center justify-center shrink-0">🕐</span>
              <div className="flex-1 min-w-0">
                <p className="text-[10px] font-black uppercase tracking-widest text-stone-400 dark:text-white/30">Horarios</p>
                <p className="text-sm font-bold text-stone-900 dark:text-white truncate">{servicio.horarioAtencion || 'Consultar'}</p>
              </div>
            </div>
            <div className="flex items-center gap-3 py-3 border-b border-stone-100 dark:border-white/5 last:border-0">
              <span className="w-10 h-10 bg-amber-50 dark:bg-amber-500/10 rounded-xl flex items-center justify-center shrink-0">👥</span>
              <div className="flex-1 min-w-0">
                <p className="text-[10px] font-black uppercase tracking-widest text-stone-400 dark:text-white/30">Capacidad</p>
                <p className="text-sm font-bold text-stone-900 dark:text-white truncate">{servicio.capacidad ? `${servicio.capacidad} personas` : 'Consultar'}</p>
              </div>
            </div>
            <div className="flex items-center gap-3 py-3 border-b border-stone-100 dark:border-white/5 last:border-0">
              <span className="w-10 h-10 bg-amber-50 dark:bg-amber-500/10 rounded-xl flex items-center justify-center shrink-0">🐾</span>
              <div className="flex-1 min-w-0">
                <p className="text-[10px] font-black uppercase tracking-widest text-stone-400 dark:text-white/30">Mascotas</p>
                <p className="text-sm font-bold text-stone-900 dark:text-white truncate">{servicio.aceptaMascotas ? 'Bienvenidas' : 'No permitidas'}</p>
              </div>
            </div>
            {servicio.idiomas && (
              <div className="flex items-center gap-3 py-3 border-b border-stone-100 dark:border-white/5 last:border-0">
                <span className="w-10 h-10 bg-amber-50 dark:bg-amber-500/10 rounded-xl flex items-center justify-center shrink-0">🌐</span>
                <div className="flex-1 min-w-0">
                  <p className="text-[10px] font-black uppercase tracking-widest text-stone-400 dark:text-white/30">Idiomas</p>
                  <p className="text-sm font-bold text-stone-900 dark:text-white truncate">{servicio.idiomas}</p>
                </div>
              </div>
            )}
          </div>
        </div>
      </div>

      {/* ── LIGHTBOX ───────────────────────────────────────── */}
      <Lightbox
        open={lightboxIndex >= 0}
        close={() => setLightboxIndex(-1)}
        index={lightboxIndex}
        slides={galeria.map(img => ({ src: getMediaUrl(img) }))}
        plugins={[Thumbnails]}
        styles={{ container: { backgroundColor: 'rgba(0,0,0,0.98)' } } as SlotStyles}
        thumbnails={{ position: 'bottom', width: 120, height: 80, gap: 12, padding: 24 }}
      />
    </>
  );
}
