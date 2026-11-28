import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { api } from '../../services/api-client';

export function useItinerarios(page: number = 1, pageSize: number = 10) {
  return useQuery({
    queryKey: ['itinerarios', page, pageSize],
    queryFn: () => api.itinerarios.getAll({ page, pageSize }),
    staleTime: 30_000,
  });
}

export function useItinerario(id: string) {
  return useQuery({
    queryKey: ['itinerarios', id],
    queryFn: () => api.itinerarios.getById(id),
    enabled: !!id,
  });
}

export function useDeleteItinerario() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (id: string) => api.itinerarios.delete(id),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['itinerarios'] }),
  });
}
