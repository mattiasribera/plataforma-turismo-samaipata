'use client';

import { useState, useEffect, useCallback } from 'react';
import { Heart } from 'lucide-react';
import { cn } from '@/lib/utils';

interface FavoriteItem {
  id: string;
  nombre: string;
  slug: string;
  imagenUrl?: string;
  categoria?: string;
  savedAt: string;
}

const FAVORITES_KEY = 'samaipata_favorites';

function getFavorites(): FavoriteItem[] {
  if (typeof window === 'undefined') return [];
  try {
    const stored = localStorage.getItem(FAVORITES_KEY);
    return stored ? JSON.parse(stored) : [];
  } catch {
    return [];
  }
}

function setFavorites(favorites: FavoriteItem[]) {
  if (typeof window === 'undefined') return;
  localStorage.setItem(FAVORITES_KEY, JSON.stringify(favorites));
  window.dispatchEvent(new CustomEvent('favorites-changed'));
}

export function useFavorites() {
  const [favorites, setFavoritesState] = useState<FavoriteItem[]>([]);

  useEffect(() => {
    setFavoritesState(getFavorites());

    const handler = () => setFavoritesState(getFavorites());
    window.addEventListener('favorites-changed', handler);
    return () => window.removeEventListener('favorites-changed', handler);
  }, []);

  const toggle = useCallback((item: Omit<FavoriteItem, 'savedAt'>) => {
    setFavoritesState((prev) => {
      const exists = prev.find((f) => f.id === item.id);
      if (exists) {
        const updated = prev.filter((f) => f.id !== item.id);
        setFavorites(updated);
        return updated;
      } else {
        const updated = [...prev, { ...item, savedAt: new Date().toISOString() }];
        setFavorites(updated);
        return updated;
      }
    });
  }, []);

  const isFavorite = useCallback(
    (id: string) => favorites.some((f) => f.id === id),
    [favorites]
  );

  const clearAll = useCallback(() => {
    setFavorites([]);
    setFavoritesState([]);
  }, []);

  return { favorites, toggle, isFavorite, clearAll, count: favorites.length };
}

export function FavoriteButton({
  atractivo,
  size = 'md',
}: {
  atractivo: {
    id: string;
    nombre: string;
    slug: string;
    imagenUrl?: string;
    categoria?: { nombre?: string };
  };
  size?: 'sm' | 'md' | 'lg';
}) {
  const { toggle, isFavorite } = useFavorites();
  const fav = isFavorite(atractivo.id);

  const sizeClasses = {
    sm: 'w-4 h-4',
    md: 'w-5 h-5',
    lg: 'w-6 h-6',
  };

  return (
    <button
      onClick={(e) => {
        e.stopPropagation();
        toggle({
          id: atractivo.id,
          nombre: atractivo.nombre,
          slug: atractivo.slug,
          imagenUrl: atractivo.imagenUrl,
          categoria: atractivo.categoria?.nombre,
        });
      }}
      className={cn(
        'flex items-center justify-center rounded-full transition-all duration-300 backdrop-blur-xl border',
        fav
          ? 'bg-red-500/20 border-red-500/30 text-red-500 shadow-lg shadow-red-500/10'
          : 'bg-white/10 border-white/20 text-white/60 hover:text-red-400 hover:border-red-500/30 hover:bg-red-500/10'
      )}
      aria-label={fav ? 'Quitar de favoritos' : 'Agregar a favoritos'}
    >
      <Heart className={cn(sizeClasses[size], fav ? 'fill-red-500' : '')} />
    </button>
  );
}
