import type { AtractivoTuristico } from './atractivos';

export interface Categoria {
  id: string;
  nombre: string;
  slug: string;
  icono?: string | null;
  color?: string | null;
  ordenDisplay: number;
  esActiva: boolean;
  atractivos?: AtractivoTuristico[] | null;
  servicios?: any[] | null;
}

export enum NivelPilar {
  Ninguno = 0,
  Comunitario = 1,
  Ambiental = 2,
  Cultural = 3,
  Destacado = 4,
}

export interface Ubicacion {
  id: string;
  nombre: string;
  latitud: number;
  longitud: number;
  direccion: string;
  telefono?: string | null;
  email?: string | null;
  sitioWeb?: string | null;
  createdAt: string;
  updatedAt: string;
}

export interface ApiResponse<T> {
  data: T;
  message?: string;
  success: boolean;
}

export interface DatoUtil {
  id: string;
  categoria: string;
  titulo: string;
  descripcion?: string | null;
  valor?: string | null;
  icono?: string | null;
  ordenDisplay: number;
  esActivo: boolean;
  createdAt: string;
  updatedAt: string;
}

export interface PagedResult<T> {
  items: T[];
  metadata: {
    totalCount: number;
    pageSize: number;
    currentPage: number;
    totalPages: number;
    hasNext: boolean;
    hasPrevious: boolean;
  };
}

export interface QueryParameters {
  page?: number;
  pageSize?: number;
  sortBy?: string;
  sortDirection?: 'Asc' | 'Desc';
}

export interface DatoUtilQueryParameters extends QueryParameters {
  categoria?: string;
}

export interface Noticia {
  id: string;
  titulo: string;
  slug: string;
  resumen?: string | null;
  contenidoHtml: string;
  fechaEvento?: string | null;
  estado: string;
  imagenPrincipalPublicId?: string | null;
  imagenPrincipalUrl?: string | null;
  createdAt: string;
  updatedAt?: string | null;
}

export interface ImagenDto {
  id: string;
  url: string;
  publicId?: string | null;
  orden: number;
  esPrincipal: boolean;
}

export interface UbicacionSlimDto {
  id: string;
  nombre: string;
  latitud?: number | null;
  longitud?: number | null;
  direccion?: string | null;
}

export interface CategoriaSlimDto {
  id: string;
  nombre: string;
  slug: string;
}

export interface ResenaResponseDto {
  id: string;
  atractivoId: string;
  nombreAutor: string;
  paisOrigen?: string | null;
  puntuacion: number;
  comentario: string;
  idioma: string;
  fechaResena: string;
}

