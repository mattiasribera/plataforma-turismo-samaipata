import { useState, useMemo } from 'react';
import { useQuery } from '@tanstack/react-query';
import { API_BASE_URL } from '@/config/api';

export interface MapMarker {
  id: string;
  nombre: string;
  latitud: number;
  longitud: number;
  categoria: { slug: string; nombre: string } | null;
  slug: string;
  tipo: 'atractivos' | 'servicios';
  descripcion?: string | null;
  imagenUrl?: string | null;
  imagenPrincipal?: string | null;
  precioAproximado?: number | null;
  precioDesde?: number | null;
  moneda: string;
  subcategoria?: string | null;
  categoriaId?: string | null;
}

export type MapMode = 'atractivos' | 'servicios';

export function useMapMarkers() {
  const [activeCategory, setActiveCategory] = useState<string | null>(null);
  const [searchQuery, setSearchQuery] = useState('');

  const atractivosQuery = useQuery<MapMarker[]>({
    queryKey: ['mapMarkers', 'atractivos'],
    queryFn: async () => {
      const res = await fetch(`${API_BASE_URL}/atractivos`);
      if (!res.ok) throw new Error('Failed to fetch atractivos');
      const data = await res.json();
      return data.items || data;
    },
    staleTime: 5 * 60 * 1000,
  });

  const serviciosQuery = useQuery<MapMarker[]>({
    queryKey: ['mapMarkers', 'servicios'],
    queryFn: async () => {
      const res = await fetch(`${API_BASE_URL}/servicios`);
      if (!res.ok) throw new Error('Failed to fetch servicios');
      const data = await res.json();
      return data.items || data;
    },
    staleTime: 5 * 60 * 1000,
  });

  const loading = atractivosQuery.isLoading || serviciosQuery.isLoading;
  const error = atractivosQuery.error || serviciosQuery.error;

  const atractivos = atractivosQuery.data ?? [];
  const servicios = serviciosQuery.data ?? [];

  // Combinar atractivos y servicios en una sola lista con tipo
  const allItems = useMemo(() => {
    return [
      ...atractivos.map(a => ({ ...a, tipo: 'atractivos' as const })),
      ...servicios.map(s => ({ ...s, tipo: 'servicios' as const }))
    ];
  }, [atractivos, servicios]);

  const markers = useMemo(() => {
    let filtered = allItems;
    if (activeCategory) {
      filtered = filtered.filter(i => i.categoria?.slug === activeCategory);
    }
    if (searchQuery) {
      const q = searchQuery.toLowerCase();
      filtered = filtered.filter(i => i.nombre.toLowerCase().includes(q));
    }
    return filtered;
  }, [allItems, activeCategory, searchQuery]);

  const categorias = useMemo(() => {
    const map = new Map<string, { slug: string; nombre: string }>();
    allItems.forEach(item => {
      if (item.categoria?.slug && !map.has(item.categoria.slug)) {
        map.set(item.categoria.slug, item.categoria);
      }
    });
    return Array.from(map.values());
  }, [allItems]);

  return {
    markers,
    allAtractivos: atractivos,
    allServicios: servicios,
    loading,
    error: error ? (error instanceof Error ? error.message : 'Error desconocido') : null,
    refetch: () => { atractivosQuery.refetch(); serviciosQuery.refetch(); },
    activeCategory, setActiveCategory,
    searchQuery, setSearchQuery,
    categorias,
  };
}
