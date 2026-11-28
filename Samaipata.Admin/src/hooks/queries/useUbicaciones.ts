import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import type { Ubicacion } from '../../types';
import { api } from '../../services/api-client';

export function useUbicaciones() {
  return useQuery({
    queryKey: ['ubicaciones'],
    queryFn: () => api.ubicaciones.getAll(),
  });
}

export function useDeleteUbicacion() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (id: string) => api.ubicaciones.delete(id),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['ubicaciones'] }),
  });
}
