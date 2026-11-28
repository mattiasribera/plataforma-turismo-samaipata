import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import type { Alerta } from '../../types';
import { api } from '../../services/api-client';

export function useAlertas() {
  return useQuery({
    queryKey: ['alertas'],
    queryFn: () => api.alertas.getAll() as Promise<Alerta[]>,
  });
}

export function useCreateAlerta() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (data: Record<string, unknown>) => api.alertas.create(data),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['alertas'] }),
  });
}

export function useDesactivarAlerta() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (id: string) => api.alertas.desactivar(id),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['alertas'] }),
  });
}
