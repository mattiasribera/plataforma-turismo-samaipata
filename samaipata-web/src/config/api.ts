const API_BASE_URL = typeof window === 'undefined'
  ? (process.env.API_INTERNAL_URL || process.env.NEXT_PUBLIC_API_URL || '/api')
  : '/api';
const API_INTERNAL_URL = process.env.API_INTERNAL_URL || process.env.NEXT_PUBLIC_API_URL || '/api';

export const API_ENDPOINTS = {
  ATRACTIVOS: `${API_BASE_URL}/atractivos`,
  SERVICIOS: `${API_BASE_URL}/servicios`,
  CATEGORIAS: `${API_BASE_URL}/categorias`,
  UBICACIONES: `${API_BASE_URL}/ubicaciones`,
  DATOS_UTILES: `${API_BASE_URL}/datosutiles`,
  CARRERA: `${API_BASE_URL}/v1/carretera/estado`,
  ALERTAS: `${API_BASE_URL}/alertas`,
  CLIMA: `${API_BASE_URL}/clima`,
  SEARCH: `${API_BASE_URL}/search`,
  LEADS: `${API_BASE_URL}/leads`,
  HEALTH: `${API_BASE_URL}/health`,
};


export { API_BASE_URL, API_INTERNAL_URL };
export default API_BASE_URL;