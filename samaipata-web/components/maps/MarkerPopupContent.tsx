'use client';

import { MapPin, Navigation, ArrowUpRight, Check } from 'lucide-react';

interface MarkerPopupContentProps {
  nombre: string;
  slug: string;
  tipo: string;
  latitud: number;
  longitud: number;
  categoria: { slug?: string; nombre: string } | null;
  imagenUrl: string | null;
  locale: string;
}

export function MarkerPopupContent({
  nombre,
  slug,
  tipo,
  latitud,
  longitud,
  categoria,
  imagenUrl,
  locale,
}: MarkerPopupContentProps) {
  const isOfficial =
    categoria?.slug === 'municipio' ||
    categoria?.slug === 'oficial' ||
    categoria?.nombre?.toLowerCase().includes('abc');

  return (
    <div className="overflow-hidden rounded-xl bg-white/95 backdrop-blur-xl shadow-2xl">
      {imagenUrl && (
        <div className="relative aspect-[4/3] w-full overflow-hidden bg-stone-100">
          <img
            src={imagenUrl}
            alt={nombre}
            className="w-full h-full object-cover"
            loading="lazy"
          />
          <div className="absolute inset-0 bg-gradient-to-t from-black/40 via-transparent to-transparent" />
          {categoria && (
            <span className="absolute top-2 left-2 inline-flex items-center gap-1 px-2 py-0.5 rounded-full bg-white/90 backdrop-blur-sm text-[10px] font-black text-stone-700 uppercase tracking-widest shadow-xl">
              {categoria.nombre}
            </span>
          )}
        </div>
      )}

      <div className="p-4 space-y-3">
        <div className="space-y-1.5">
          <h3 className="font-display text-lg font-black text-stone-900 leading-tight tracking-tight">
            {nombre}
          </h3>

          {isOfficial && (
            <span className="inline-flex items-center gap-1 px-2 py-0.5 rounded-full bg-emerald-50 text-emerald-700 text-[10px] font-bold border border-emerald-200">
              <Check className="w-3 h-3" /> Verificado
            </span>
          )}
        </div>

        <div className="flex gap-2">
          <a
            href={`https://waze.com/ul?ll=${latitud},${longitud}&navigate=yes`}
            target="_blank"
            rel="noopener noreferrer"
            className="flex-1 flex items-center justify-center gap-1.5 h-10 rounded-full bg-emerald-600 text-white text-[11px] font-bold uppercase tracking-wider hover:bg-emerald-500 hover:scale-[1.03] active:scale-95 transition-all duration-200 shadow-xl"
          >
            <Navigation className="w-3.5 h-3.5" /> Waze
          </a>
          <a
            href={`https://www.google.com/maps/dir/?api=1&destination=${latitud},${longitud}`}
            target="_blank"
            rel="noopener noreferrer"
            className="flex-1 flex items-center justify-center gap-1.5 h-10 rounded-full bg-stone-800 text-white text-[11px] font-bold uppercase tracking-wider hover:bg-stone-700 hover:scale-[1.03] active:scale-95 transition-all duration-200 border border-white/10 shadow-xl"
          >
            <MapPin className="w-3.5 h-3.5" /> Maps
          </a>
        </div>

        <a
          href={`/${locale}/${tipo}/${slug}`}
          className="flex items-center justify-center gap-1 text-xs font-bold text-emerald-600 hover:text-emerald-500 hover:underline transition-colors pt-0.5"
        >
          Ver más detalles <ArrowUpRight className="w-3 h-3" />
        </a>
      </div>
    </div>
  );
}
