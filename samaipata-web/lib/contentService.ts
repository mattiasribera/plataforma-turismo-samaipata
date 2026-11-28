import axios from 'axios';

const API_BASE_URL = process.env.NEXT_PUBLIC_API_URL || '';

const apiClient = axios.create({
  baseURL: API_BASE_URL,
  headers: {
    'Content-Type': 'application/json',
  },
});

export interface DatoUtil {
  id: string;
  titulo: string;
  descripcion: string;
  categoria: string;
  enlace?: string;
  esActivo: boolean;
}

export interface Categoria {
  id: string;
  nombre: string;
  icono?: string;
}

export interface Clima {
  temperatura: number;
  condicion: string;
  humedad: number;
  pronostico: string[];
}

export const contentService = {
  getDatosUtiles: async (): Promise<DatoUtil[]> => {
    const response = await apiClient.get<DatoUtil[]>('/datosutiles');
    return response.data;
  },

  getCategorias: async (): Promise<Categoria[]> => {
    const response = await apiClient.get<Categoria[]>('/categorias');
    return response.data;
  },

  getClima: async (): Promise<Clima> => {
    const response = await apiClient.get<Clima>('/clima');
    return response.data;
  },
};
