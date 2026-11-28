'use client';

import { useQuery } from '@tanstack/react-query';
import api from '@/lib/api-client';
import { Categoria } from '@/types';

export const useCategorias = () => {
  return useQuery({
    queryKey: ['categorias'],
    queryFn: async () => {
      // Apunta al endpoint de tu API en .NET 8
      const { data } = await api.get<Categoria[]>('/categorias');
      return data;
    },
    staleTime: 1000 * 60 * 10, // 10 minutos (las categorías no cambian seguido)
  });
};