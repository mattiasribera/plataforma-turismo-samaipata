import { useState, useEffect, useCallback, useMemo } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { Layout } from '../components/Layout';
import { ConfirmDialog } from '../components/shared/ConfirmDialog';
import { ArrowLeft, Loader2 } from 'lucide-react';
import { api } from '../services/api-client';
import type { GaleriaImagen, ApiErrorResponse } from '../types';
import { useQuery } from '@tanstack/react-query';
import { useCategorias } from '../hooks/queries/useCategorias';
import { toast } from 'sonner';

// Wizard components
import { WizardStepper } from '../components/Wizard/WizardStepper';
import { PasoBasico } from '../components/Wizard/PasoBasico';
import { PasoUbicacion } from '../components/Wizard/PasoUbicacion';
import { PasoFotos } from '../components/Wizard/PasoFotos';
import { PasoContacto } from '../components/Wizard/PasoContacto';
import type { PlantillaConfig, WizardFormData } from '../components/Wizard/types';
import { crearFormDataVacio, generarSlug } from '../components/Wizard/types';
import { useFieldErrors } from '../hooks/useFieldErrors';
import type { CampoWizard, ValidacionCampos } from '../components/Wizard/validacion';
import { camposRequeridos, validarCampos } from '../components/Wizard/validacion';
import { useValidacionWizard } from '../components/Wizard/useValidacionWizard';
import { AvisoErrores, LeyendaRequeridos } from '../components/Wizard/CamposValidacion';

// Plantillas
import atractivoNatural from '../templates/atractivoNatural.json';
import atractivoCultural from '../templates/atractivoCultural.json';
import servicioRestaurante from '../templates/servicioRestaurante.json';
import servicioHospedaje from '../templates/servicioHospedaje.json';
import servicioTour from '../templates/servicioTour.json';

const PLANTILLAS: PlantillaConfig[] = [
  atractivoNatural as PlantillaConfig,
  atractivoCultural as PlantillaConfig,
  servicioRestaurante as PlantillaConfig,
  servicioHospedaje as PlantillaConfig,
  servicioTour as PlantillaConfig,
];

const PASOS = [
  { numero: 1, titulo: 'Lo Básico', icono: 'basico' },
  { numero: 2, titulo: 'Ubicación', icono: 'ubicacion' },
  { numero: 3, titulo: 'Fotos', icono: 'fotos' },
  { numero: 4, titulo: 'Contacto', icono: 'contacto' },
];

// Fields of each step, in on-screen order (first invalid one gets focus).
const CAMPOS_POR_PASO: CampoWizard[][] = [
  ['plantilla', 'nombre', 'categoria', 'descripcion'],
  ['ubicacion'],
  ['fotos'],
  ['whatsApp', 'precio'],
];

// ════════════════════════════════════════════════════════════════
// COMPONENTE PRINCIPAL
// ════════════════════════════════════════════════════════════════
export function AtractivoForm() {
  const navigate = useNavigate();
  const { id } = useParams<{ id?: string }>();
  const modoEdicion = Boolean(id);

  // ── Estado del wizard ──────────────────────────────────────
  const [pasoActual, setPasoActual] = useState(0);
  const [guardando, setGuardando] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [apiError, setApiError] = useState<ApiErrorResponse | null>(null);
  const fieldErrors = useFieldErrors(apiError);

  // ── Datos del formulario ───────────────────────────────────
  const [formData, setFormData] = useState<WizardFormData>(crearFormDataVacio());
  const [imagenes, setImagenes] = useState<GaleriaImagen[]>([]);
  // Set only by user edits (not by loading edit data), so leaving can ask before discarding.
  const [hayCambios, setHayCambios] = useState(false);
  const [confirmSalirOpen, setConfirmSalirOpen] = useState(false);

  // ── Catálogos ──────────────────────────────────────────────
  const { data: categorias = [] } = useCategorias();

  // ── Cargar datos en modo edición ───────────────────────────
  const { data: atractivoEdit, isLoading: loadingEdit } = useQuery({
    queryKey: ['atractivos', id],
    queryFn: () => api.atractivos.getById(id!),
    enabled: !!id,
  });

  useEffect(() => {
    if (atractivoEdit) {
      const data = atractivoEdit.data || atractivoEdit;
      const precio = data.precioAproximado != null
        ? Number(data.precioAproximado)
        : undefined;
      setFormData({
        plantillaId: null,
        nombre: data.nombre || '',
        slug: data.slug || '',
        descripcion: data.descripcion || '',
        descripcionLarga: data.descripcionLarga || '',
        dificultad: data.dificultad || 'Media',
        categoriaId: data.categoriaId,
        latitud: data.latitud,
        longitud: data.longitud,
        direccion: data.direccion || '',
        whatsApp: data.whatsApp || '',
        precioAproximado: precio,
        precioHasta: undefined,
        esGratis: precio === 0,
        mejorEpoca: data.mejorEpoca || '',
        esPatrimonio: data.esPatrimonio ?? false,
        esDestacado: data.esDestacado ?? false,
        esActivo: data.esActivo ?? true,
      });
      setImagenes((data.imagenes || []).map((img: GaleriaImagen, idx: number) => ({
        id: img.id,
        url: img.url,
        publicId: img.publicId,
        orden: img.orden ?? idx,
      })));
    }
  }, [atractivoEdit]);

  // ── Handlers ───────────────────────────────────────────────
  const handleSelectPlantilla = useCallback((plantillaId: string) => {
    const plantilla = PLANTILLAS.find(p => p.id === plantillaId);
    if (!plantilla) return;

    setFormData(prev => ({
      ...prev,
      plantillaId,
      dificultad: (plantilla.defaults.dificultad as string) || prev.dificultad,
      esPatrimonio: (plantilla.defaults.esPatrimonio as boolean) ?? prev.esPatrimonio,
      mejorEpoca: (plantilla.defaults.mejorEpoca as string) || prev.mejorEpoca,
    }));
  }, []);

  const handleFieldChange = useCallback((campo: keyof WizardFormData, valor: WizardFormData[keyof WizardFormData]) => {
    setHayCambios(true);
    setFormData(prev => {
      const nuevo = { ...prev, [campo]: valor };
      // Auto-generar slug cuando cambia el nombre
      if (campo === 'nombre' && !modoEdicion && typeof valor === 'string') {
        nuevo.slug = generarSlug(valor);
      }
      return nuevo;
    });
  }, [modoEdicion]);

  const handleCoordenadas = useCallback((lat: number, lng: number) => {
    setHayCambios(true);
    setFormData(prev => ({ ...prev, latitud: lat, longitud: lng }));
  }, []);

  const handleImagenesChange = useCallback((nuevas: GaleriaImagen[]) => {
    setHayCambios(true);
    setImagenes(nuevas);
  }, []);

  const solicitarSalida = useCallback(() => {
    if (hayCambios) setConfirmSalirOpen(true);
    else navigate('/atractivos');
  }, [hayCambios, navigate]);

  // ── Validación por paso ────────────────────────────────────
  const plantillaActiva = useMemo(
    () => PLANTILLAS.find(p => p.id === formData.plantillaId) || null,
    [formData.plantillaId],
  );
  const contextoValidacion = useMemo(
    () => ({ tipo: 'atractivo' as const, plantilla: plantillaActiva, modoEdicion }),
    [plantillaActiva, modoEdicion],
  );
  const erroresActuales = useMemo(() => validarCampos({
    formData,
    categoriaId: formData.categoriaId,
    cantidadFotos: imagenes.length,
  }, contextoValidacion), [formData, imagenes.length, contextoValidacion]);
  const { errores, validarPaso, validarTodo, limpiar, hayErrores } = useValidacionWizard({
    erroresActuales,
    camposPorPaso: CAMPOS_POR_PASO,
    pasoActual,
  });
  const validacion: ValidacionCampos = useMemo(
    () => ({ errores, requeridos: camposRequeridos(contextoValidacion) }),
    [errores, contextoValidacion],
  );

  // ── Navegación entre pasos ─────────────────────────────────
  const irSiguiente = () => {
    if (!validarPaso(pasoActual)) return;
    setPasoActual(prev => Math.min(prev + 1, PASOS.length - 1));
  };

  const irAnterior = () => {
    limpiar();
    setPasoActual(prev => Math.max(prev - 1, 0));
  };

  // ── Publicar / Guardar ─────────────────────────────────────
  const handlePublicar = async () => {
    // Validate every step; jump to the first one with problems.
    const pasoInvalido = validarTodo();
    if (pasoInvalido !== -1) {
      setPasoActual(pasoInvalido);
      return;
    }

    setGuardando(true);
    setApiError(null);

    // Filter out pending-upload temp IDs from images (only send real persisted images)
    const cleanImages = imagenes.filter(img => !img.id?.startsWith('pending-'));

    const dataToSend = {
      nombre: formData.nombre.trim(),
      slug: formData.slug.trim() || generarSlug(formData.nombre),
      descripcion: formData.descripcion.trim(),
      descripcionLarga: formData.descripcionLarga?.trim() || undefined,
      dificultad: formData.dificultad || 'Media',
      latitud: formData.latitud,
      longitud: formData.longitud,
      direccion: formData.direccion?.trim() || undefined,
      whatsApp: formData.whatsApp?.trim() || undefined,
      precioAproximado: formData.precioAproximado != null ? String(formData.precioAproximado) : undefined,
      precioHasta: formData.precioHasta != null ? String(formData.precioHasta) : undefined,
      mejorEpoca: formData.mejorEpoca?.trim() || undefined,
      esPatrimonio: formData.esPatrimonio,
      esDestacado: formData.esDestacado,
      esActivo: formData.esActivo,
      categoriaId: formData.categoriaId || undefined,
      imagenes: cleanImages.map((img, idx) => ({
        id: img.id && img.id.startsWith('uploading-')
          ? '00000000-0000-0000-0000-000000000000'
          : (img.id || '00000000-0000-0000-0000-000000000000'),
        url: img.url,
        publicId: img.publicId || undefined,
        orden: img.orden ?? idx,
        esPrincipal: idx === 0,
      })),
    };

    localStorage.setItem('sai_atractivo_draft', JSON.stringify(dataToSend));

    try {
      if (modoEdicion && id) {
        await api.atractivos.update(id, dataToSend);
        toast.success('¡Atractivo actualizado!', {
          description: `"${formData.nombre}" se guardó correctamente.`,
        });
      } else {
        await api.atractivos.create(dataToSend);
        toast.success('¡Atractivo publicado!', {
          description: `"${formData.nombre}" ya está en el portal.`,
        });
      }
      localStorage.removeItem('sai_atractivo_draft');
      navigate('/atractivos');
    } catch (err: unknown) {
      if (err && typeof err === 'object' && 'apiError' in err) {
        setApiError((err as { apiError: import('../types').ApiErrorResponse }).apiError);
      } else {
        const errorMsg = err instanceof Error ? err.message : String(err);
        setError(errorMsg);
        toast.error('Error al guardar. Tus datos están respaldados como borrador.', { description: errorMsg });
      }
    } finally {
      setGuardando(false);
    }
  };

  // ── Loading state ──────────────────────────────────────────
  if (loadingEdit) {
    return (
      <Layout>
        <div className="flex items-center justify-center h-64">
          <Loader2 className="animate-spin text-emerald-500" size={40} />
        </div>
      </Layout>
    );
  }

  // ── Render ─────────────────────────────────────────────────
  return (
    <Layout>
      <div className="max-w-3xl mx-auto pb-10">
        {/* Header */}
        <div className="flex items-center gap-4 mb-6">
          <button onClick={solicitarSalida} aria-label="Volver"
            className="p-2 hover:bg-slate-700 rounded-full transition-colors">
            <ArrowLeft size={22} className="text-slate-400" />
          </button>
          <div>
            <h1 className="text-xl font-bold text-slate-100">
              {modoEdicion ? 'Editar Atractivo' : 'Nuevo Atractivo'}
            </h1>
            <p className="text-xs text-slate-500">
              {modoEdicion ? 'Modifica la información del atractivo' : 'Siga los 4 pasos para publicar'}
            </p>
          </div>
        </div>

        {/* Global API error banner */}
        {fieldErrors.globalError && !fieldErrors.any && (
          <div className="bg-red-500/10 border border-red-500/20 text-red-400 px-4 py-3 rounded-xl mb-6 text-sm">
            {fieldErrors.globalError}
          </div>
        )}
        {/* Generic error (network, etc.) */}
        {error && !fieldErrors.globalError && (
          <div className="bg-red-500/10 border border-red-500/20 text-red-400 px-4 py-3 rounded-xl mb-6 text-sm">
            {error}
          </div>
        )}

        {/* Stepper */}
        <WizardStepper pasos={PASOS} pasoActual={pasoActual} />

        {/* Contenido del paso actual */}
        <div className="bg-slate-800 rounded-2xl border border-slate-700 p-6 sm:p-8">
          {/* Título del paso */}
          <h2 className="text-lg font-bold text-slate-100 mb-6 flex items-center gap-2">
            <span className="flex h-7 w-7 items-center justify-center rounded-full bg-emerald-500/20 text-emerald-400 text-sm font-bold">
              {pasoActual + 1}
            </span>
            {PASOS[pasoActual].titulo}
          </h2>
          <LeyendaRequeridos />

          {/* PASO 1: Básico */}
          {pasoActual === 0 && (
            <PasoBasico
              plantillas={PLANTILLAS}
              plantillaSeleccionada={formData.plantillaId}
              onSelectPlantilla={handleSelectPlantilla}
              nombre={formData.nombre}
              onNombreChange={val => handleFieldChange('nombre', val)}
              descripcion={formData.descripcion}
              onDescripcionChange={val => handleFieldChange('descripcion', val)}
              dificultad={formData.dificultad}
              onDificultadChange={val => handleFieldChange('dificultad', val)}
              modoEdicion={modoEdicion}
              fieldErrors={fieldErrors}
              validacion={validacion}
              categorias={categorias.filter(c => c.tipo === 'Atractivo')}
              categoriaId={formData.categoriaId}
              onCategoriaChange={val => handleFieldChange('categoriaId', val)}
            />
          )}

          {/* PASO 2: Ubicación */}
          {pasoActual === 1 && (
            <PasoUbicacion
              plantilla={plantillaActiva}
              latitud={formData.latitud}
              longitud={formData.longitud}
              direccion={formData.direccion}
              onCoordenadasChange={handleCoordenadas}
              onDireccionChange={val => handleFieldChange('direccion', val)}
              fieldErrors={fieldErrors}
              validacion={validacion}
            />
          )}

          {/* PASO 3: Fotos */}
          {pasoActual === 2 && (
            <PasoFotos
              plantilla={plantillaActiva}
              imagenes={imagenes}
              onImagenesChange={handleImagenesChange}
              onImageError={msg => toast.error(msg)}
              imageFolder="samaipata/atractivos"
              validacion={validacion}
            />
          )}

          {/* PASO 4: Contacto */}
          {pasoActual === 3 && (
            <PasoContacto
              plantilla={plantillaActiva}
              formData={formData}
              imagenes={imagenes}
              onFieldChange={handleFieldChange}
              onPublicar={handlePublicar}
              guardando={guardando}
              modoEdicion={modoEdicion}
              validacion={validacion}
              fieldErrors={fieldErrors}
            />
          )}

          {/* Aviso general; cada campo muestra su propio error */}
          <AvisoErrores visible={hayErrores} />

          {/* Navegación (el último paso publica desde PasoContacto) */}
          <div className="flex justify-between mt-8 pt-6 border-t border-slate-700">
            <button
              type="button"
              onClick={pasoActual === 0 ? solicitarSalida : irAnterior}
              className="px-5 py-2.5 border border-slate-600 rounded-xl text-sm text-slate-300 hover:bg-slate-700 transition-colors"
            >
              {pasoActual === 0 ? 'Cancelar' : '← Anterior'}
            </button>
            {pasoActual < PASOS.length - 1 && (
              <button
                type="button"
                onClick={irSiguiente}
                className="px-6 py-2.5 bg-emerald-600 hover:bg-emerald-700
                  text-white text-sm font-semibold rounded-xl transition-colors"
              >
                Siguiente →
              </button>
            )}
          </div>
        </div>
      </div>
      <ConfirmDialog
        isOpen={confirmSalirOpen}
        title="Descartar cambios"
        message="Hay cambios sin guardar en este atractivo. Si sale ahora, se perderán."
        confirmLabel="Descartar cambios"
        cancelLabel="Seguir editando"
        onConfirm={() => { setConfirmSalirOpen(false); navigate('/atractivos'); }}
        onCancel={() => setConfirmSalirOpen(false)}
      />
    </Layout>
  );
}
