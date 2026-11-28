import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import type { DatoUtil, DatoUtilQueryParameters } from '../../types';
import { api } from '../../services/api-client';

export function useDatosUtiles(params: DatoUtilQueryParameters = {}) {
  return useQuery({
    queryKey: ['datosUtiles', params],
    queryFn: () => api.datosUtiles.getAll(params),
  });
}

export function useDeleteDatoUtil() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (id: string) => api.datosUtiles.delete(id),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['datosUtiles'] }),
  });
}
