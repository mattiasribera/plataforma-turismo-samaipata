'use client';

import { Link } from '@/src/i18n/navigation';
import { Card, CardContent } from '@/components/ui/card';
import { MapPin, Banknote, Star, StarHalf, ArrowUpRight, Clock, Leaf } from 'lucide-react';
import { ServicioTuristico, NivelPilar } from '@/types';
import { cn, EASE } from '@/lib/utils';
import SafeImage from '@/components/ui/SafeImage';
import { motion, AnimatePresence } from 'framer-motion';
import { useState, memo } from 'react';

import { SERVICE_COLORS } from '@/lib/theme';

function getCategoryBadge(nombre?: string | null) {
  if (!nombre) return null;
  return SERVICE_COLORS[nombre as keyof typeof SERVICE_COLORS]
    ?? Object.entries(SERVICE_COLORS).find(([k]) => nombre.toLowerCase().includes(k.toLowerCase()))?.[1]
    ?? { emoji: '🏷️', label: nombre, bg: 'bg-stone-50', text: 'text-stone-700', color: 'hsl(var(--muted-foreground))' };
}

function getPilarBadge(pilar: NivelPilar) {
  switch (pilar) {
    case NivelPilar.Ambiental:
      return { emoji: '🌿', label: 'Ambiental', bg: 'bg-emerald-100', text: 'text-emerald-700', border: 'border-emerald-200' };
    case NivelPilar.Cultural:
      return { emoji: '🎭', label: 'Cultural', bg: 'bg-purple-100', text: 'text-purple-700', border: 'border-purple-200' };
    case NivelPilar.Destacado:
      return { emoji: '⭐', label: 'Destacado', bg: 'bg-amber-100', text: 'text-amber-700', border: 'border-amber-200' };
    case NivelPilar.Comunitario:
      return { emoji: '🤝', label: 'Comunitario', bg: 'bg-blue-100', text: 'text-blue-700', border: 'border-blue-200' };
    default:
      return null;
  }
}

interface Props {
  servicio: ServicioTuristico;
  className?: string;
}

export const ServicioCard = memo(function ServicioCard({ servicio, className }: Props) {
  const [isHovered, setIsHovered] = useState(false);
  const categoryBadge = getCategoryBadge(servicio.categoriaNombre || servicio.categoria?.nombre);
  const pilarBadge = getPilarBadge(servicio.pilarSostenibilidad);

  return (
    <motion.div 
      layout
      whileHover={{ 
        y: -12,
        transition: { duration: 0.4, ease: EASE } 
      }}
      onMouseEnter={() => setIsHovered(true)}
      onMouseLeave={() => setIsHovered(false)}
      className={cn("block group h-full", className)}
    >
      <Link
        href={`/servicios/${servicio.slug}`}
        className="block h-full rounded-card-2xl focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-emerald-500 focus-visible:ring-offset-2"
      >
        <Card className="overflow-hidden glass-premium border-white/20 h-full flex flex-col transition-all duration-500 rounded-card-2xl relative group-hover:shadow-2xl group-hover:shadow-sky-900/10">
        
          {/* Contenedor de Imagen con Aspect Ratio Estricto */}
          <div className="relative aspect-video w-full overflow-hidden">
            <motion.div 
              layoutId={`servicio-image-${servicio.slug}`}
              className="absolute inset-0 z-0"
            >
              <SafeImage
                src={servicio.imagenPrincipal}
                alt={servicio.nombre}
                fill
                isThumbnail={true}
                className="transition-transform duration-2000 ease-out group-hover:scale-110"
              />
            </motion.div>
          
            {/* Overlays */}
            <div className="absolute inset-0 bg-gradient-to-t from-stone-900/90 via-stone-900/20 to-transparent opacity-60 group-hover:opacity-40 transition-opacity" />

            {/* Badges permanentes */}
            <div className="absolute top-6 left-6 flex flex-wrap gap-2 z-20">
              {servicio.esDestacado && (
                <div className="bg-amber-400 text-stone-900 text-[10px] font-black uppercase px-3 py-1 rounded-full shadow-xl flex items-center gap-1">
                  <Star className="w-3 h-3 fill-stone-900" /> Imperdible
                </div>
              )}
              {pilarBadge && pilarBadge !== getPilarBadge(NivelPilar.Destacado) && (
                <div className={cn(
                  "text-[10px] font-black uppercase px-3 py-1 rounded-full shadow-xl flex items-center gap-1 border",
                  pilarBadge.bg, pilarBadge.text, pilarBadge.border
                )}>
                  <span>{pilarBadge.emoji}</span>
                  <span>{pilarBadge.label}</span>
                </div>
              )}
              {servicio.opcionesVeganas && (
                <div className="bg-emerald-500 text-white text-[10px] font-black uppercase px-3 py-1 rounded-full shadow-xl flex items-center gap-1">
                  <Leaf className="w-3 h-3" /> Vegano
                </div>
              )}
            </div>

            {/* Información en Hover */}
            <AnimatePresence>
              {isHovered && (
                <motion.div 
                  initial={{ opacity: 0, y: 10 }}
                  animate={{ opacity: 1, y: 0 }}
                  exit={{ opacity: 0, y: 10 }}
                  className="absolute inset-x-0 bottom-0 p-6 bg-gradient-to-t from-black/80 to-transparent z-30 motion-reduce:hidden"
                >
                  <div className="flex items-center gap-2 text-sky-400 font-bold text-xs uppercase tracking-widest mb-2">
                    <StarHalf className="w-3 h-3" />
                    <span>{servicio.puntuacion || 5}.0 puntuación</span>
                  </div>
                  <div className="flex items-center justify-between text-white">
                     <div className="flex items-center gap-1 text-sm font-bold">
                         <Banknote className="w-4 h-4 text-sky-400" />
                         <span>Desde {servicio.precioDesde} {servicio.moneda}</span>
                      </div>
                     <ArrowUpRight className="w-5 h-5 text-white/50 group-hover:text-white transition-colors" />
                  </div>
                </motion.div>
              )}
            </AnimatePresence>

            {/* Título (con layoutId para continuidad) */}
            <motion.div 
              layoutId={`servicio-title-${servicio.slug}`}
              className={cn(
                "absolute left-6 right-6 z-20 transition-all duration-500",
                isHovered ? "bottom-24" : "bottom-6"
              )}
            >
              <h3 className="text-3xl font-black text-white leading-tight tracking-tight drop-shadow-[0_2px_10px_rgba(0,0,0,0.5)]">
                {servicio.nombre}
              </h3>
            </motion.div>
          </div>

          {/* Contenido Base */}
          <CardContent className="p-6 flex-grow flex flex-col border-t border-white/10">
            <div className="space-y-4 flex-grow">
              {categoryBadge && (
                <div className={cn(
                  "inline-flex items-center gap-1.5 px-3 py-1 rounded-full text-[10px] font-black uppercase border tracking-widest",
                  categoryBadge.bg, categoryBadge.text,
                  "border-current/10"
                )}>
                  <span>{categoryBadge.emoji}</span>
                  <span>{categoryBadge.label}</span>
                </div>
              )}

              <p className="text-sm text-stone-600 line-clamp-2 leading-relaxed font-medium">
                {servicio.descripcion || 'Servicio turístico de calidad en el corazón de Samaipata.'}
              </p>
            </div>
          
            <div className="pt-4 mt-auto flex items-center justify-between">
              <div className="flex items-center gap-1.5 text-[10px] text-stone-400 font-black uppercase tracking-[0.15em]">
                <MapPin className="w-3 h-3 text-sky-500" />
                <span>{servicio.direccion || servicio.ubicacion?.nombre || 'Samaipata, Bolivia'}</span>
              </div>
              {servicio.horarioAtencion && (
                <div className="flex items-center gap-1 text-[10px] text-stone-400 font-bold italic">
                  <Clock className="w-3 h-3" />
                  <span>{servicio.horarioAtencion}</span>
                </div>
              )}
            </div>
          </CardContent>
        </Card>
      </Link>
    </motion.div>
  );
}, (prev, next) => prev.servicio.id === next.servicio.id && prev.className === next.className);
