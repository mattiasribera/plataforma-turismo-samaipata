// Client-side validation shared by the Atractivo and Servicio wizards.
// Rules mirror the API validators (CreateAtractivoCommandValidator,
// UpdateAtractivoCommandValidator, ServicioSaveDto/ServicioValidator) plus the
// per-template "requerido" flags, so staff see problems next to each field
// instead of a 400 from the server.
import type { PlantillaConfig, WizardFormData } from './types';

export type CampoWizard =
  | 'plantilla'
  | 'nombre'
  | 'categoria'
  | 'descripcion'
  | 'ubicacion'
  | 'fotos'
  | 'whatsApp'
  | 'precio'
  | 'telefono';

export type ErroresCampos = Partial<Record<CampoWizard, string>>;

export interface ValidacionCampos {
  errores: ErroresCampos;
  requeridos: ReadonlySet<CampoWizard>;
}

export type TipoWizard = 'atractivo' | 'servicio';

export interface ContextoValidacion {
  tipo: TipoWizard;
  plantilla: PlantillaConfig | null;
  modoEdicion: boolean;
}

export interface DatosValidacion {
  formData: WizardFormData;
  categoriaId: string | undefined;
  cantidadFotos: number;
  telefono?: string;
}

const NOMBRE_MIN = 3;
const NOMBRE_MAX = 100;
const DESCRIPCION_MAX = 500;
// Atractivo API allows 20 characters, Servicio API allows 30.
const WHATSAPP_MAX: Record<TipoWizard, number> = { atractivo: 20, servicio: 30 };
const WHATSAPP_PATRON = /^[\d\s+\-()]+$/;
const TELEFONO_PATRON = /^[\d\s+]+$/;

export const campoId = (campo: CampoWizard) => `wizard-${campo}`;
export const errorId = (campo: CampoWizard) => `wizard-${campo}-error`;

/**
 * Accessibility props for a field: id (focus target), aria-invalid,
 * aria-describedby (error first, then optional help text) and aria-required.
 */
export function propsCampo(
  campo: CampoWizard,
  { errores, requeridos }: ValidacionCampos,
  opciones: { mensaje?: string; ayudaId?: string } = {},
) {
  const mensaje = opciones.mensaje ?? errores[campo];
  const describedBy = [mensaje ? errorId(campo) : null, opciones.ayudaId].filter(Boolean).join(' ');
  return {
    id: campoId(campo),
    'aria-invalid': mensaje ? (true as const) : undefined,
    'aria-describedby': describedBy || undefined,
    'aria-required': requeridos.has(campo) ? (true as const) : undefined,
  };
}

/** Red border for invalid inputs; keeps the existing focus styles. */
export const bordeCampo = (mensaje?: string) => (mensaje ? 'border-red-500' : 'border-slate-600');

export function camposRequeridos({ plantilla, modoEdicion }: ContextoValidacion): Set<CampoWizard> {
  const requeridos = new Set<CampoWizard>(['nombre', 'categoria', 'descripcion']);
  if (!modoEdicion) requeridos.add('plantilla');
  if (plantilla?.campos?.fotos?.requerido) requeridos.add('fotos');
  if (plantilla?.campos?.latitud?.requerido) requeridos.add('ubicacion');
  if (plantilla?.campos?.whatsApp?.requerido) requeridos.add('whatsApp');
  if (plantilla?.campos?.precioAproximado?.requerido) requeridos.add('precio');
  return requeridos;
}

const esNegativo = (valor: number | undefined) => valor != null && Number(valor) < 0;

/** Returns every current field error, keyed by field. Steps pick the fields they show. */
export function validarCampos(datos: DatosValidacion, ctx: ContextoValidacion): ErroresCampos {
  const { formData, categoriaId, cantidadFotos, telefono } = datos;
  const requeridos = camposRequeridos(ctx);
  const errores: ErroresCampos = {};

  if (requeridos.has('plantilla') && !formData.plantillaId) {
    errores.plantilla = ctx.tipo === 'servicio'
      ? 'Seleccione qué tipo de servicio es.'
      : 'Seleccione qué tipo de lugar es.';
  }

  const nombre = formData.nombre.trim();
  if (!nombre) errores.nombre = 'Escriba el nombre.';
  else if (nombre.length < NOMBRE_MIN) errores.nombre = `El nombre debe tener al menos ${NOMBRE_MIN} letras.`;
  else if (nombre.length > NOMBRE_MAX) errores.nombre = `El nombre no puede tener más de ${NOMBRE_MAX} caracteres.`;

  if (!categoriaId) errores.categoria = 'Seleccione una categoría.';

  const descripcion = formData.descripcion.trim();
  if (!descripcion) errores.descripcion = 'Escriba una descripción breve.';
  else if (descripcion.length > DESCRIPCION_MAX) {
    errores.descripcion = `La descripción no puede tener más de ${DESCRIPCION_MAX} caracteres.`;
  }

  const { latitud, longitud } = formData;
  if (latitud === undefined || longitud === undefined) {
    if (requeridos.has('ubicacion')) errores.ubicacion = 'Marque la ubicación haciendo clic en el mapa.';
  } else if (
    Number.isNaN(Number(latitud)) || Number.isNaN(Number(longitud))
    || latitud < -90 || latitud > 90 || longitud < -180 || longitud > 180
  ) {
    errores.ubicacion = 'La ubicación marcada no es válida. Vuelva a marcarla en el mapa.';
  }

  const fotosMin = ctx.plantilla?.campos?.fotos?.min || 1;
  if (requeridos.has('fotos') && cantidadFotos < fotosMin) {
    errores.fotos = fotosMin === 1 ? 'Agregue al menos una foto.' : `Agregue al menos ${fotosMin} fotos.`;
  }

  const whatsApp = formData.whatsApp.trim();
  const whatsAppMax = WHATSAPP_MAX[ctx.tipo];
  if (!whatsApp) {
    if (requeridos.has('whatsApp')) errores.whatsApp = 'Escriba el número de WhatsApp.';
  } else if (!WHATSAPP_PATRON.test(whatsApp)) {
    errores.whatsApp = 'El WhatsApp solo puede tener números, espacios y los signos + - ( ).';
  } else if (whatsApp.length > whatsAppMax) {
    errores.whatsApp = `El WhatsApp no puede tener más de ${whatsAppMax} caracteres.`;
  }

  if (esNegativo(formData.precioAproximado) || esNegativo(formData.precioHasta)) {
    errores.precio = 'El precio no puede ser negativo.';
  } else if (requeridos.has('precio') && !formData.esGratis && formData.precioAproximado == null) {
    errores.precio = 'Escriba el precio o marque "Gratis".';
  }

  const tel = telefono?.trim();
  if (tel && !TELEFONO_PATRON.test(tel)) {
    errores.telefono = 'El teléfono solo puede tener números, espacios y el signo +.';
  }

  return errores;
}
