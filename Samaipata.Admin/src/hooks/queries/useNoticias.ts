import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { api } from '../../services/api-client';
import type { Noticia, NoticiaQueryParameters } from '../../types';

export function useNoticias(params?: NoticiaQueryParameters) {
  return useQuery({
    queryKey: ['noticias', params],
    queryFn: () => api.noticias.getAll(params),
  });
}

export function useNoticiaById(id: string) {
  return useQuery({
    queryKey: ['noticias', id],
    queryFn: () => api.noticias.getById(id),
    enabled: !!id,
  });
}

export function useCreateNoticia() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (data: Partial<Noticia>) => api.noticias.create(data),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['noticias'] }),
  });
}

export function useUpdateNoticia() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ id, data }: { id: string; data: Partial<Noticia> }) =>
      api.noticias.update(id, data),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['noticias'] }),
  });
}

export function useDeleteNoticia() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (id: string) => api.noticias.delete(id),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['noticias'] }),
  });
}
