import apiClient from '../lib/api/axios-client';
import type {
  Atractivo, Servicio, Categoria, Ubicacion, DatoUtil,
  DashboardStats, PagedResult, AtractivoQueryParameters,
  ServicioQueryParameters, DatoUtilQueryParameters, Usuario,
  Noticia, NoticiaQueryParameters,
  Itinerario, SaveItinerario, HealthReport,
} from '../types';

const buildQueryString = (params: Record<string, unknown>) => {
  const query = new URLSearchParams();
  Object.entries(params).forEach(([key, value]) => {
    if (value !== undefined && value !== null) query.append(key, value.toString());
  });
  const res = query.toString();
  return res ? `?${res}` : '';
};

export const api = {
  atractivos: {
    getAll: (params: AtractivoQueryParameters = {}) =>
      apiClient.get<PagedResult<Atractivo>>(`/atractivos${buildQueryString(params)}`),
    getById: (id: string) => apiClient.get<Atractivo>(`/atractivos/${id}`),
    create: (data: Partial<Atractivo>) => apiClient.post<Atractivo>('/atractivos', data),
    update: (id: string, data: Partial<Atractivo>) => apiClient.put(`/atractivos/${id}`, data),
    delete: (id: string) => apiClient.delete(`/atractivos/${id}`),
    updateEstado: (id: string, data: { estado: number; motivoCierre?: string | null }) =>
      apiClient.patch(`/atractivos/${id}/estado`, data),
    reorderImages: (id: string, orden: { id: string; orden: number }[]) =>
      apiClient.put(`/atractivos/${id}/imagenes/reordenar`, orden),
  },
  servicios: {
    getAll: (params: ServicioQueryParameters = {}) =>
      apiClient.get<PagedResult<Servicio>>(`/servicios${buildQueryString(params)}`),
    getById: (id: string) => apiClient.get<Servicio>(`/servicios/${id}`),
    create: (data: Partial<Servicio>) => apiClient.post<Servicio>('/servicios', data),
    update: (id: string, data: Partial<Servicio>) => apiClient.put(`/servicios/${id}`, data),
    delete: (id: string) => apiClient.delete(`/servicios/${id}`),
    reorderImages: (id: string, orden: { id: string; orden: number }[]) =>
      apiClient.put(`/servicios/${id}/imagenes/reordenar`, orden),
  },
  categorias: {
    getAll: () => apiClient.get<Categoria[]>('/categorias'),
    getById: (id: string) => apiClient.get<Categoria>(`/categorias/${id}`),
    create: (data: Partial<Categoria>) => apiClient.post<Categoria>('/categorias', data),
    update: (id: string, data: Partial<Categoria>) => apiClient.put(`/categorias/${id}`, data),
    delete: (id: string) => apiClient.delete(`/categorias/${id}`),
  },
  ubicaciones: {
    getAll: () => apiClient.get<Ubicacion[]>('/ubicaciones'),
    getById: (id: string) => apiClient.get<Ubicacion>(`/ubicaciones/${id}`),
    create: (data: Partial<Ubicacion>) => apiClient.post<Ubicacion>('/ubicaciones', data),
    update: (id: string, data: Partial<Ubicacion>) => apiClient.put(`/ubicaciones/${id}`, data),
    delete: (id: string) => apiClient.delete(`/ubicaciones/${id}`),
    mover: (id: string, targetId: string) =>
      apiClient.post(`/ubicaciones/${id}/mover`, { ubicacionDestinoId: targetId }),
  },
  datosUtiles: {
    getAll: (params: DatoUtilQueryParameters = {}) =>
      apiClient.get<PagedResult<DatoUtil>>(`/datosutiles${buildQueryString(params)}`),
    getById: (id: string) => apiClient.get<DatoUtil>(`/datosutiles/${id}`),
    create: (data: Partial<DatoUtil>) => apiClient.post<DatoUtil>('/datosutiles', data),
    update: (id: string, data: Partial<DatoUtil>) => apiClient.put(`/datosutiles/${id}`, data),
    delete: (id: string) => apiClient.delete(`/datosutiles/${id}`),
  },
  usuarios: {
    getAll: () => apiClient.get<Usuario[]>('/usuarios'),
    getById: (id: string) => apiClient.get<Usuario>(`/usuarios/${id}`),
    create: (data: Partial<Usuario>) => apiClient.post<Usuario>('/usuarios', data),
    update: (id: string, data: Partial<Usuario>) => apiClient.put(`/usuarios/${id}`, data),
    delete: (id: string) => apiClient.delete(`/usuarios/${id}`),
  },
  auth: {
    login: (credentials: { email: string; password: string }) => apiClient.post('/auth/login', credentials),
    logout: () => apiClient.post('/auth/logout'),
  },
  contactos: {
    getAll: (params: Record<string, unknown>) => apiClient.get(`/contactos${buildQueryString(params)}`),
    delete: (id: string) => apiClient.delete(`/contactos/${id}`),
  },
  alertas: {
    getActivas: () => apiClient.get('/alertas'),
    getAll: () => apiClient.get('/alertas/todas'),
    create: (data: Record<string, unknown>) => apiClient.post('/alertas', data),
    desactivar: (id: string) => apiClient.patch(`/alertas/${id}/desactivar`),
    delete: (id: string) => apiClient.delete(`/alertas/${id}`),
  },
  scraper: {
    googleMaps: (url: string) => apiClient.post('/scraper/google-maps', { url }),
  },
  auditoria: {
    getActividad: (params: Record<string, unknown>) => apiClient.get(`/auditoria/actividad${buildQueryString(params)}`),
    getAccesos: (params: Record<string, unknown>) => apiClient.get(`/auditoria/accesos${buildQueryString(params)}`),
  },
  noticias: {
    getAll: (params: NoticiaQueryParameters = {}) =>
      apiClient.get<PagedResult<Noticia>>(`/admin/noticias${buildQueryString(params)}`),
    getById: (id: string) => apiClient.get<Noticia>(`/admin/noticias/${id}`),
    create: (data: Partial<Noticia>) => apiClient.post<Noticia>('/admin/noticias', data),
    update: (id: string, data: Partial<Noticia>) => apiClient.put(`/admin/noticias/${id}`, data),
    delete: (id: string) => apiClient.delete(`/admin/noticias/${id}`),
  },
  itinerarios: {
    getAll: (params: ItinerarioQueryParameters = {}) =>
      apiClient.get<PagedResult<Itinerario>>(`/itinerarios${buildQueryString(params)}`),
    getById: (id: string) => apiClient.get<Itinerario>(`/itinerarios/${id}`),
    create: (data: SaveItinerario) => apiClient.post<Itinerario>('/itinerarios', data),
    update: (id: string, data: SaveItinerario) => apiClient.put<Itinerario>(`/itinerarios/${id}`, data),
    delete: (id: string) => apiClient.delete(`/itinerarios/${id}`),
  },
  getDashboardStats: () => apiClient.get<DashboardStats>('/admin/stats'),
  /** Public health: overall status plus each check's name, status and duration (no details outside Development). */
  getHealth: () => apiClient.get<HealthReport, HealthReport>('/health'),
  /** SuperAdmin-only health report with exception text, usage figures and descriptions. */
  getDetailedHealth: () => apiClient.get<HealthReport, HealthReport>('/v1/health/detailed'),
};
