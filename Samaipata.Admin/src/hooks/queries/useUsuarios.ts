import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import type { Usuario } from '../../types';
import { api } from '../../services/api-client';

export function useUsuarios() {
  return useQuery({
    queryKey: ['usuarios'],
    queryFn: () => api.usuarios.getAll(),
  });
}

export function useDeleteUsuario() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (id: string) => api.usuarios.delete(id),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['usuarios'] }),
  });
}
