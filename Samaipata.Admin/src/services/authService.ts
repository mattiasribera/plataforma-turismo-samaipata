import apiClient from '../lib/api/axios-client';
import { useAuthStore } from '../lib/api/useAuthStore';

interface LoginResponse {
  email: string;
  nombre: string;
  rol: string;
  esActivo: boolean;
}

interface LoginCredentials {
  email: string;
  password: string;
}

export const authService = {
  login: async (credentials: LoginCredentials): Promise<LoginResponse> => {
    // The axios response interceptor already unwraps `response.data`.
    const user = await apiClient.post<LoginResponse, LoginResponse>('/auth/login', credentials);

    // JWT is now in HttpOnly cookie - set only user state
    useAuthStore.getState().setAuth({
      email: user.email,
      nombre: user.nombre,
      rol: user.rol
    });

    return user;
  },

  logout: async (): Promise<void> => {
    try {
      await apiClient.post('/auth/logout');
    } finally {
      useAuthStore.getState().logout();
    }
  },

  getCurrentUser: () => {
    return useAuthStore.getState().user;
  },

  isAuthenticated: () => {
    return useAuthStore.getState().isAuthenticated;
  },
};
