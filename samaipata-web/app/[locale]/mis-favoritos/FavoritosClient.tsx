'use client';

import { useState } from 'react';
import { useFavorites } from '@/hooks/useFavorites';
import { motion } from 'framer-motion';
import { Heart, MapPin, Trash2, ArrowRight, Car, Loader2 } from 'lucide-react';
import SafeImage from '@/components/ui/SafeImage';
import { Link, useRouter } from '@/src/i18n/navigation';
import { db } from '@/lib/indexeddb';
import { toast } from 'sonner';

export default function FavoritosClient() {
  const router = useRouter();
  const { favorites, toggle, clearAll, count } = useFavorites();
  const [addingToTrip, setAddingToTrip] = useState(false);

  if (count === 0) {
    return (
      <div className="min-h-screen bg-white dark:bg-black text-stone-900 dark:text-white">
        <div className="max-w-5xl mx-auto px-6 md:px-16 pt-40 pb-32">
          <motion.div
            initial={{ opacity: 0, y: 40 }}
            animate={{ opacity: 1, y: 0 }}
            className="text-center py-20"
          >
            <Heart className="mx-auto w-16 h-16 mb-6 text-stone-200 dark:text-white/10" />
            <h1 className="text-3xl md:text-4xl font-black tracking-tighter uppercase mb-3">
              Sin favoritos aún
            </h1>
            <p className="text-stone-400 dark:text-white/30 mb-8">
              Explora los atractivos y guarda los que más te interesen
            </p>
            <Link
              href="/atractivos"
              className="inline-flex items-center gap-2 bg-emerald-500 text-white px-8 py-3 rounded-full text-xs font-black uppercase tracking-widest hover:bg-emerald-600 transition-colors"
            >
              Explorar atractivos
              <ArrowRight className="w-4 h-4" />
            </Link>
          </motion.div>
        </div>
      </div>
    );
  }

  const addAllToTrip = async () => {
    setAddingToTrip(true);
    try {
      const atractivos = favorites.map(fav => ({
        id: fav.id,
        slug: fav.slug,
        nombre: fav.nombre,
        descripcion: '',
        descripcionLarga: '',
        imagenUrl: fav.imagenUrl || '',
        galeria: fav.imagenUrl ? [fav.imagenUrl] : [],
        latitud: null,
        longitud: null,
        categoria: fav.categoria ? { nombre: fav.categoria } : null,
        updatedAt: new Date().toISOString(),
      }));
      await db.saveAtractivos(atractivos);
      toast.success(`${atractivos.length} lugares añadidos a tu viaje`);
      router.push('/mi-viaje');
    } catch {
      toast.error('Error al añadir a Mi Viaje');
    } finally {
      setAddingToTrip(false);
    }
  };

  return (
    <div className="min-h-screen bg-white dark:bg-black text-stone-900 dark:text-white">
      <div className="max-w-5xl mx-auto px-6 md:px-16 pt-40 pb-32">
        {/* Header */}
        <div className="flex items-center justify-between mb-10">
          <div>
            <h1 className="text-3xl md:text-4xl font-black tracking-tighter uppercase">
              Mis Favoritos
            </h1>
            <p className="text-sm text-stone-400 dark:text-white/30 mt-1">
              {count} {count === 1 ? 'atractivo guardado' : 'atractivos guardados'}
            </p>
          </div>
          <div className="flex gap-2">
            <button
              onClick={addAllToTrip}
              disabled={addingToTrip || count === 0}
              className="flex items-center gap-2 px-4 py-2 rounded-full text-xs font-bold text-emerald-400 border border-emerald-500/20 hover:bg-emerald-500/10 transition-colors disabled:opacity-40"
            >
              {addingToTrip ? <Loader2 className="w-3.5 h-3.5 animate-spin" /> : <Car className="w-3.5 h-3.5" />}
              {addingToTrip ? 'Añadiendo...' : 'Planificar Viaje'}
            </button>
            <button
              onClick={clearAll}
              className="flex items-center gap-2 px-4 py-2 rounded-full text-xs font-bold text-red-400 border border-red-500/20 hover:bg-red-500/10 transition-colors"
            >
              <Trash2 className="w-3.5 h-3.5" />
              Limpiar todo
            </button>
          </div>
        </div>

        {/* Grid */}
        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-6">
          {favorites.map((fav, i) => (
            <motion.div
              key={fav.id}
              initial={{ opacity: 0, y: 20 }}
              animate={{ opacity: 1, y: 0 }}
              transition={{ delay: i * 0.05 }}
              className="group relative rounded-2xl overflow-hidden border border-stone-200 dark:border-white/5 hover:border-emerald-500/30 transition-colors"
            >
              <Link href={`/atractivos/${fav.slug}`} className="block">
                <div className="relative h-48 bg-stone-100 dark:bg-white/5">
                  {fav.imagenUrl ? (
                    <SafeImage
                      src={fav.imagenUrl}
                      alt={fav.nombre}
                      fill
                      className="object-cover group-hover:scale-105 transition-transform duration-500"
                    />
                  ) : (
                    <div className="absolute inset-0 flex items-center justify-center">
                      <MapPin className="w-8 h-8 text-stone-300 dark:text-white/10" />
                    </div>
                  )}
                  <div className="absolute inset-0 bg-gradient-to-t from-black/60 to-transparent" />
                </div>

                <div className="p-4">
                  <h3 className="text-sm font-black uppercase tracking-tight truncate">
                    {fav.nombre}
                  </h3>
                  {fav.categoria && (
                    <p className="text-[10px] font-bold text-emerald-500 uppercase tracking-wider mt-1">
                      {fav.categoria}
                    </p>
                  )}
                </div>
              </Link>

              {/* Remove button */}
              <button
                onClick={(e) => {
                  e.preventDefault();
                  toggle({
                    id: fav.id,
                    nombre: fav.nombre,
                    slug: fav.slug,
                    imagenUrl: fav.imagenUrl,
                    categoria: fav.categoria,
                  });
                }}
                className="absolute top-3 right-3 w-8 h-8 rounded-full bg-black/40 backdrop-blur-xl flex items-center justify-center text-white/60 hover:text-red-400 hover:bg-red-500/20 transition-colors"
                aria-label="Quitar de favoritos"
              >
                <Heart className="w-4 h-4 fill-red-500 text-red-500" />
              </button>
            </motion.div>
          ))}
        </div>
      </div>
    </div>
  );
}
