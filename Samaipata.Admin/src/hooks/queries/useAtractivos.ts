import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import type { Atractivo, PagedResult, AtractivoQueryParameters } from '../../types';
import { api } from '../../services/api-client';

export function useAtractivos(params: AtractivoQueryParameters = {}) {
  return useQuery({
    queryKey: ['atractivos', params],
    queryFn: () => api.atractivos.getAll(params),
  });
}

export function useAtractivo(id: string) {
  return useQuery({
    queryKey: ['atractivos', id],
    queryFn: () => api.atractivos.getById(id),
    enabled: !!id,
  });
}

export function useDeleteAtractivo() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (id: string) => api.atractivos.delete(id),
    onSuccess: () => qc.refetchQueries({ queryKey: ['atractivos'] }),
  });
}
