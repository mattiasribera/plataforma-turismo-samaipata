import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import type { ServicioQueryParameters } from '../../types';
import { api } from '../../services/api-client';

export function useServicios(params: ServicioQueryParameters = {}) {
  return useQuery({
    queryKey: ['servicios', params],
    queryFn: () => api.servicios.getAll(params),
  });
}

export function useServicioById(id: string) {
  return useQuery({
    queryKey: ['servicios', id],
    queryFn: () => api.servicios.getById(id),
    enabled: !!id,
  });
}

export function useDeleteServicio() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (id: string) => api.servicios.delete(id),
    onSuccess: () => qc.refetchQueries({ queryKey: ['servicios'] }),
  });
}
