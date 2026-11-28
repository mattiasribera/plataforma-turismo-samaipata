export interface GaleriaImagen {
  id?: string;
  url: string;
  publicId?: string;
  orden: number;
  esPrincipal?: boolean;
}


export enum NivelAlerta {
  Libre = 1,
  Precaucion = 2,
  Cerrado = 3
}

export interface EstadoCarretera {
  id: number;
  nivelAlerta: NivelAlerta;
  mensajeDetalle: string | null;
  fechaActualizacion: string;
  actualizadoPor: string | null;
  tramosJson: string | null;
}

export interface Usuario {
  id: string;
  email: string;
  nombre: string;
  rol: string;
  esActivo: boolean;
  lastLoginAt?: string;
  createdAt: string;
  updatedAt?: string;
}

export interface Ubicacion {
  id: string;
  nombre: string;
  slug: string;
  latitud?: number;
  longitud?: number;
  direccion?: string;
  createdAt: string;
  updatedAt?: string;
}

export interface Categoria {
  id: string;
  nombre: string;
  slug: string;
  icono?: string;
  color?: string;
  tipo: string;
  ordenDisplay: number;
  esActiva: boolean;
}

export interface Atractivo {
  id: string;
  nombre: string;
  slug: string;
  descripcion?: string;
  descripcionLarga?: string;
  dificultad?: string;
  mejorEpoca?: string;
  precioAproximado?: string;
  esPatrimonio: boolean;
  esDestacado: boolean;
  esActivo: boolean;
  ubicacion?: Ubicacion;
  categoria?: Categoria;
  ubicacionId?: string;
  categoriaId?: string;
  direccion?: string;
  whatsApp?: string;
  latitud?: number;
  longitud?: number;
  imagenes?: GaleriaImagen[];
  atractivoEtiquetas?: string[];
  notaCierre?: string;
}

export interface Servicio {
  id: string;
  nombre: string;
  slug: string;
  subcategoria?: string;
  descripcion?: string;
  precioDesde?: string;
  precioHasta?: string;
  horarioAtencion?: string;
  esActivo: boolean;
  ubicacion?: Ubicacion;
  categoria?: Categoria;
  direccion?: string;
  telefono?: string;
  latitud?: number;
  longitud?: number;
  categoriaNombre?: string;
  ubicacionId?: string;
  categoriaId?: string;
  esDestacado?: boolean;
  whatsApp?: string;
  imagenes?: GaleriaImagen[];
}

export interface DatoUtil {
  id: string;
  categoria: string;
  titulo: string;
  descripcion?: string;
  valor?: string;
  icono?: string;
  telefono?: string;
  latitud?: number;
  longitud?: number;
  ordenDisplay: number;
  esActivo: boolean;
  esEmergencia: boolean;
}

export interface UltimaEdicion {
  id: string;
  nombre: string;
  tipo: string;
  updatedAt: string;
}

export interface DashboardStats {
  totalAtractivos: number;
  totalServicios: number;
  totalDatosUtiles: number;
  totalCategorias: number;
  totalUbicaciones: number;
  totalUsuarios: number;
  atractivosActivos: number;
  atractivosDestacados: number;
  serviciosActivos: number;
  serviciosDestacados: number;
  visitasTotales: number;
  interesDestacado?: string;
  topAtractivos: { id: string, nombre: string, categoria: { nombre: string }, visitasCount: number }[];
  visitasPorCategoria: { nombre: string; visitas: number }[];
  ultimasEdiciones: UltimaEdicion[];
  categoriasPorTipo: { tipo: string; count: number }[];
  derivacionesMesActual: number;
  derivacionesMesAnterior: number;
  variacionPorcentual: number;
  topAtractivosTelemetria: EntidadRankingDto[];
  topServiciosTelemetria: EntidadRankingDto[];
  totalWhatsApp: number;
  totalLlamadas: number;
}

export interface EntidadRankingDto {
  id: string;
  nombre: string;
  totalInteracciones: number;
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

export interface AtractivoQueryParameters extends QueryParameters {
  esDestacado?: boolean;
  categoria?: string;
}

export interface ServicioQueryParameters extends QueryParameters {
  esDestacado?: boolean;
  categoria?: string;
  subcategoria?: string;
}

export interface DatoUtilQueryParameters extends QueryParameters {
  categoria?: string;
}

export interface Noticia {
  id: string;
  titulo: string;
  slug: string;
  resumen?: string;
  contenidoHtml: string;
  fechaEvento?: string;
  estado: string;
  imagenPrincipalPublicId?: string;
  imagenPrincipalUrl?: string;
  createdAt: string;
  updatedAt?: string;
}

export interface NoticiaQueryParameters extends QueryParameters {
  estado?: string;
}

/**
 * One health check. The public `/api/health` only fills name, status and duration (description,
 * exception and data are null/empty outside Development); `/api/v1/health/detailed` (SuperAdmin)
 * adds exception text, description and usage figures.
 */
export interface HealthCheck {
  name: string;
  status: string;
  duration: number;
  description?: string | null;
  exception?: string | null;
  data?: Record<string, unknown>;
  usagePercent?: number | null;
  unit?: string | null;
}

/** Health report returned by both `/api/health` and `/api/v1/health/detailed`. */
export interface HealthReport {
  status: string;
  totalDuration: number;
  checks: HealthCheck[];
}

export interface Incidente {
  id: number;
  ruta: string;
  tramo: string;
  zona: string;
  latitud: number;
  longitud: number;
  ubicacionLng?: number;
  ubicacionLat?: number;
  sector: string;
  progInicio: string;
  nivelAlerta: number;
  estado: string;
  evento: string;
  clima: string;
  horarioCorte?: string;
  desvio?: string;
  descripcion?: string;
  fotoUrl?: string;
  fechaIncidente: string;
  fechaActualizacion: string;
  fuente: string;
  isManual: boolean;
  creadoPor?: string;
}

export interface Alerta {
  id: string;
  titulo: string;
  descripcion: string;
  tipo: string;
  tipoValor: number;
  severidad: string;
  severidadValor: number;
  zonaAfectada?: string;
  fechaInicio: string;
  fechaFin?: string;
  activa: boolean;
  creadaPor?: string;
  createdAt: string;
}

export interface ApiErrorResponse {
  type?: string;
  title: string;
  status: number;
  errors?: Record<string, string[]>;
  traceId?: string;
}

export interface ResenaAdmin {
  id: string;
  atractivoId: string;
  nombreAtractivo: string;
  nombreAutor: string;
  paisOrigen?: string;
  puntuacion: number;
  comentario: string;
  idioma: string;
  esAprobada: boolean;
  fechaResena: string;
}

export interface Contacto {
  id: string;
  nombre: string;
  email: string;
  telefono?: string;
  mensaje?: string;
  fecha: string;
}


// ── Itinerarios ────────────────────────────────────────────────

export interface ItinerarioItem {
  id: string;
  itinerarioId: string;
  diaNumero: number;
  orden: number;
  titulo: string;
  descripcion?: string;
  horaInicio?: string;
  horaFin?: string;
  atractivoId?: string;
  notas?: string;
}

export interface Itinerario {
  id: string;
  titulo: string;
  slug: string;
  descripcionCorta?: string;
  descripcionLarga?: string;
  imagenPrincipal?: string;
  duracionDias?: number;
  duracionHoras?: number;
  dificultad?: string;
  presupuestoAproximado?: number;
  moneda: string;
  esDestacado: boolean;
  esActivo: boolean;
  visitasCount: number;
  createdAt: string;
  updatedAt?: string;
  items: ItinerarioItem[];
}

export interface SaveItinerarioItem {
  diaNumero: number;
  orden: number;
  titulo: string;
  descripcion?: string;
  horaInicio?: string;
  horaFin?: string;
  atractivoId?: string;
  notas?: string;
}

export interface SaveItinerario {
  titulo: string;
  slug?: string;
  descripcionCorta?: string;
  descripcionLarga?: string;
  imagenPrincipal?: string;
  duracionDias?: number;
  duracionHoras?: number;
  dificultad?: string;
  presupuestoAproximado?: number;
  moneda?: string;
  esDestacado: boolean;
  esActivo: boolean;
  items?: SaveItinerarioItem[];
}

export interface ItinerarioQueryParameters {
  page?: number;
  pageSize?: number;
  sortBy?: string;
  sortDirection?: 'Asc' | 'Desc';
}

export interface TerminoBusquedaStat {
  termino: string;
  totalBusquedas: number;
}

export interface BusquedasStats {
  topBusquedas: TerminoBusquedaStat[];
  topSinResultados: TerminoBusquedaStat[];
}
