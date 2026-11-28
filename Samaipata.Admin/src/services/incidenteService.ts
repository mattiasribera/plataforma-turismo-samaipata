import apiClient from '../lib/api/axios-client';

export interface IncidenteProperties {
  id: number;
  tipo: string;
  nivel: number;
  titulo: string;
  descripcion: string;
  latitud: number;
  longitud: number;
  activo: boolean;
  isManual: boolean;
  ruta: string;
  tramo: string;
  zona: string;
  sector: string;
  progInicio: string;
  fechaInicio: string;
  fechaFin?: string;
  fotoUrl?: string;
  clima: string;
  fuente: string;
  creadoPor?: string;
  eventos: string[];
  mensaje: string | null;
  fecha: string;
  fechaActualizacion: string;
}

export const TIPO_LABELS: Record<string, string> = {
  derrumbe: 'Derrumbe', accidente: 'Accidente', inundacion: 'Inundación',
  obras: 'Obras en vía', animal: 'Animal en vía', nieve: 'Nieve/Hielo',
};

export const NIVEL_LABELS: Record<number, string> = {
  1: 'Información', 2: 'Precaución', 3: 'Cerrado',
};

export const NIVEL_EMOJI: Record<number, string> = {
  1: '🔵', 2: '🟡', 3: '🔴',
};

interface IncidenteUpdateData {
  titulo?: string;
  descripcion?: string;
  tipo?: string;
  nivel?: number;
  latitud?: number;
  longitud?: number;
  fechaInicio?: string;
  fechaFin?: string;
  fotoUrl?: string;
  estado?: string;
  Evento?: string;
  Descripcion?: string;
  Zona?: string;
  NivelAlerta?: number;
  Estado?: string;
  Latitud?: number;
  Longitud?: number;
}

function mapApiResponse(item: Record<string, unknown>): IncidenteProperties {
  return {
    id: item.id ?? item.Id,
    tipo: (item.evento ?? item.Evento ?? '').toLowerCase(),
    nivel: item.nivelAlerta ?? item.NivelAlerta ?? 1,
    titulo: item.titulo ?? item.Titulo ?? item.evento ?? item.Evento ?? '',
    descripcion: item.descripcion ?? item.Descripcion ?? '',
    latitud: item.latitud ?? item.Latitud ?? 0,
    longitud: item.longitud ?? item.Longitud ?? 0,
    activo: item.activo ?? item.Activo ?? true,
    isManual: item.isManual ?? item.IsManual ?? false,
    ruta: item.ruta ?? item.Ruta ?? '',
    tramo: item.tramo ?? item.Tramo ?? '',
    zona: item.zona ?? item.Zona ?? '',
    sector: item.sector ?? item.Sector ?? '',
    progInicio: item.progInicio ?? item.ProgInicio ?? '',
    fechaInicio: item.fechaIncidente ?? item.FechaIncidente ?? item.fechaInicio ?? '',
    fechaFin: item.fechaFin ?? item.FechaFin ?? undefined,
    fotoUrl: item.fotoUrl ?? item.FotoUrl ?? undefined,
    clima: item.clima ?? item.Clima ?? '',
    fuente: item.fuente ?? item.Fuente ?? '',
    creadoPor: item.creadoPor ?? item.CreadoPor ?? undefined,
    eventos: item.eventos ?? item.Eventos ?? [],
    mensaje: item.descripcion ?? item.Descripcion ?? null,
    fecha: item.fechaIncidente ?? item.FechaIncidente ?? item.fecha ?? '',
    fechaActualizacion: item.fechaActualizacion ?? item.FechaActualizacion ?? '',
  };
}

// The axios response interceptor already unwraps `response.data`,
// so the second generic types the resolved value as the payload itself.
type ApiItem = Record<string, unknown>;

export const incidenteService = {
  async list(): Promise<IncidenteProperties[]> {
    const items = await apiClient.get<ApiItem[], ApiItem[]>('/v1/incidentes');
    return items.map(mapApiResponse);
  },

  async get(id: number): Promise<IncidenteProperties> {
    const item = await apiClient.get<ApiItem, ApiItem>(`/v1/incidentes/${id}`);
    return mapApiResponse(item);
  },

  async create(data: { titulo: string; descripcion: string; tipo: string; nivel: number; latitud: number; longitud: number; fechaInicio?: string; fechaFin?: string; fotoUrl?: string }): Promise<IncidenteProperties> {
    const payload = {
      Evento: data.titulo, Descripcion: data.descripcion, Zona: data.tipo,
      NivelAlerta: data.nivel, Estado: 'Activo',
      Latitud: data.latitud, Longitud: data.longitud,
      ...(data.fechaInicio ? { FechaIncidente: data.fechaInicio } : {}),
      ...(data.fechaFin ? { FechaFin: data.fechaFin } : {}),
      ...(data.fotoUrl ? { FotoUrl: data.fotoUrl } : {}),
    };
    const item = await apiClient.post<ApiItem, ApiItem>('/v1/incidentes', payload);
    return mapApiResponse(item);
  },

  async update(id: number, data: IncidenteUpdateData): Promise<IncidenteProperties> {
    const payload = {
      Evento: data.titulo ?? data.Evento,
      Descripcion: data.descripcion ?? data.Descripcion,
      Zona: data.tipo ?? data.Zona,
      NivelAlerta: data.nivel ?? data.NivelAlerta ?? 1,
      Estado: data.estado ?? data.Estado ?? 'A',
      Latitud: data.latitud ?? data.Latitud,
      Longitud: data.longitud ?? data.Longitud,
      ...(data.fechaInicio ? { FechaIncidente: data.fechaInicio } : {}),
      ...(data.fechaFin ? { FechaFin: data.fechaFin } : {}),
      ...(data.fotoUrl ? { FotoUrl: data.fotoUrl } : {}),
    };
    const item = await apiClient.put<ApiItem, ApiItem>(`/v1/incidentes/${id}`, payload);
    return mapApiResponse(item);
  },

  async delete(id: number): Promise<void> {
    await apiClient.delete(`/v1/incidentes/${id}`);
  },

  async toggleActive(id: number, activo: boolean): Promise<IncidenteProperties> {
    const item = await apiClient.patch<ApiItem, ApiItem>(`/v1/incidentes/${id}`, {
      Estado: activo ? 'A' : 'I',
    });
    return mapApiResponse(item);
  },
};
