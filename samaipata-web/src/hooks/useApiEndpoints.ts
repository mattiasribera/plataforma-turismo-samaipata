'use client';

import { useMemo } from 'react';
import { useApiConfig } from './useApiConfig';

interface ApiEndpoints {
  ATRACTIVOS: string;
  SERVICIOS: string;
  CATEGORIAS: string;
  UBICACIONES: string;
  DATOS_UTILES: string;
  CARRERA: string;
  ALERTAS: string;
  CLIMA: string;
  SEARCH: string;
  HEALTH: string;
}

export function useApiEndpoints() {
  const { baseUrl } = useApiConfig();

  const endpoints = useMemo<ApiEndpoints>(() => ({
    ATRACTIVOS: `${baseUrl}/atractivos`,
    SERVICIOS: `${baseUrl}/servicios`,
    CATEGORIAS: `${baseUrl}/categorias`,
    UBICACIONES: `${baseUrl}/ubicaciones`,
    DATOS_UTILES: `${baseUrl}/datosutiles`,
    CARRERA: `${baseUrl}/v1/carretera/estado`,
    ALERTAS: `${baseUrl}/alertas`,
    CLIMA: `${baseUrl}/clima`,
    SEARCH: `${baseUrl}/search`,
    HEALTH: `${baseUrl}/health`,
  }), [baseUrl]);

  return { endpoints, baseUrl };
}
