import type { Usuario } from '../types';
import apiClient from '../lib/api/axios-client';

// The axios response interceptor already unwraps `response.data`,
// so the second generic types the resolved value as the payload itself.
export const userService = {
  getAll: (): Promise<Usuario[]> =>
    apiClient.get<Usuario[], Usuario[]>('/usuarios'),

  getById: (id: string): Promise<Usuario> =>
    apiClient.get<Usuario, Usuario>(`/usuarios/${id}`),

  create: (data: Partial<Usuario>): Promise<Usuario> =>
    apiClient.post<Usuario, Usuario>('/usuarios', data),

  update: async (id: string, data: Partial<Usuario>): Promise<void> => {
    await apiClient.put(`/usuarios/${id}`, data);
  },

  delete: async (id: string): Promise<void> => {
    await apiClient.delete(`/usuarios/${id}`);
  },
};
