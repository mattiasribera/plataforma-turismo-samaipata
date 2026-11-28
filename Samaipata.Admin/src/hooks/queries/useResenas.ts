import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import type { ResenaAdmin } from '../../types';
import apiClient from '../../lib/api/axios-client';

export function useResenas(page: number, estadoFilter: string) {
  return useQuery({
    queryKey: ['resenas', page, estadoFilter],
    queryFn: async () => {
      const data = await apiClient.get<{ items: ResenaAdmin[]; totalCount: number; totalPages: number }>('/resenas', {
        params: { page, pageSize: 20, ...(estadoFilter !== 'todas' ? { estado: estadoFilter } : {}) },
      });
      return data;
    },
  });
}

export function useToggleResena() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: ({ id, aprobada }: { id: string; aprobada: boolean }) =>
      apiClient.patch(`/resenas/${id}`, { esAprobada: aprobada }),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['resenas'] }),
  });
}

export function useDeleteResena() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (id: string) => apiClient.delete(`/resenas/${id}`),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['resenas'] }),
  });
}
