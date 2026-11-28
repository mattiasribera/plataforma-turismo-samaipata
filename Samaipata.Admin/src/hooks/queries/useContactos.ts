import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { api } from '../../services/api-client';

export interface ContactoItem {
  id: string;
  nombre: string;
  email: string;
  telefono?: string;
  mensaje?: string;
  fecha: string;
}

export interface ContactosResponse {
  data: ContactoItem[];
  total: number;
  page: number;
  pageSize: number;
}

export function useContactos(page: number, pageSize: number, search?: string) {
  const params: Record<string, string | number> = { page, pageSize };
  if (search) params.search = search;
  return useQuery({
    queryKey: ['contactos', { page, pageSize, search }],
    // The axios response interceptor resolves to the payload, not an AxiosResponse.
    queryFn: () => api.contactos.getAll(params) as unknown as Promise<ContactosResponse>,
  });
}

export function useDeleteContacto() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (id: string) => api.contactos.delete(id),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['contactos'] }),
  });
}
