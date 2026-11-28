import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import type { Categoria, QueryParameters } from '../../types';
import { api } from '../../services/api-client';

export function useCategorias(params?: QueryParameters) {
  return useQuery({
    queryKey: ['categorias', params],
    queryFn: async (): Promise<Categoria[]> => {
      const data = await api.categorias.getAll();
      return data;
    },
  });
}

export function useCategoriaById(id: string) {
  return useQuery({
    queryKey: ['categorias', id],
    queryFn: () => api.categorias.getById(id),
    enabled: !!id,
  });
}

export function useCreateCategoria() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (data: Partial<Categoria>) => api.categorias.create(data),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['categorias'] }),
  });
}

export function useUpdateCategoria() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ id, data }: { id: string; data: Partial<Categoria> }) =>
      api.categorias.update(id, data),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['categorias'] }),
  });
}

export function useDeleteCategoria() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (id: string) => api.categorias.delete(id),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['categorias'] }),
  });
}
