import { useState, useEffect } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { Layout } from '../components/Layout';
import { Save, ArrowLeft, Loader2, Plus, Trash2, GripVertical } from 'lucide-react';
import { api } from '../services/api-client';
import { useItinerario } from '../hooks/queries/useItinerarios';
import { useAtractivos } from '../hooks/queries/useAtractivos';
import { RichTextEditor } from '../components/RichTextEditor';
import { ImageUploader } from '../components/ImageUploader';
import type { GaleriaImagen, SaveItinerarioItem } from '../types';
import { toast } from 'sonner';

// ── Helpers ────────────────────────────────────────────────────
function getErrorMsg(err: unknown, fallback: string): string {
  if (err instanceof Error) return err.message;
  if (typeof err === 'object' && err !== null) {
    const withResp = err as { response?: { data?: { message?: string } }; message?: string };
    return withResp.response?.data?.message || withResp.message || fallback;
  }
  return fallback;
}

function generarSlug(texto: string): string {
  return texto
    .toLowerCase()
    .replace(/[^\w\sáéíóúñü]/g, '')
    .replace(/\s+/g, '-')
    .replace(/-+/g, '-')
    .replace(/^-+|-+$/g, '');
}

const DIFICULTAD_OPTIONS = ['Fácil', 'Media', 'Difícil', 'Experto'];
const MONEDA_OPTIONS = ['BOB', 'USD'];

function crearItemVacio(orden: number): SaveItinerarioItem {
  return {
    diaNumero: 1,
    orden,
    titulo: '',
    descripcion: '',
    horaInicio: undefined,
    horaFin: undefined,
    atractivoId: undefined,
    notas: '',
  };
}

// ════════════════════════════════════════════════════════════════
// ITINERARIO FORM
// ════════════════════════════════════════════════════════════════
export function ItinerarioForm() {
  const navigate = useNavigate();
  const { id } = useParams<{ id?: string }>();
  const isEditing = Boolean(id);

  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);

  // ── Form fields ────────────────────────────────────────────
  const [titulo, setTitulo] = useState('');
  const [slug, setSlug] = useState('');
  const [descripcionCorta, setDescripcionCorta] = useState('');
  const [descripcionLarga, setDescripcionLarga] = useState('');
  const [duracionDias, setDuracionDias] = useState<number | undefined>(undefined);
  const [duracionHoras, setDuracionHoras] = useState<number | undefined>(undefined);
  const [dificultad, setDificultad] = useState('Media');
  const [presupuestoAproximado, setPresupuestoAproximado] = useState<number | undefined>(undefined);
  const [moneda, setMoneda] = useState('BOB');
  const [esDestacado, setEsDestacado] = useState(false);
  const [esActivo, setEsActivo] = useState(true);

  // ── Image ──────────────────────────────────────────────────
  const [galleryImages, setGalleryImages] = useState<GaleriaImagen[]>([]);

  // ── Items ──────────────────────────────────────────────────
  const [items, setItems] = useState<SaveItinerarioItem[]>([]);

  // ── Catalogs ───────────────────────────────────────────────
  const { data: atractivosPaged } = useAtractivos({ page: 1, pageSize: 200 });
  const atractivosList = atractivosPaged?.items ?? [];

  // ── Edit mode: load existing data ──────────────────────────
  const { data: itinerarioEdit, isLoading: loadingEdit } = useItinerario(id!);

  useEffect(() => {
    if (itinerarioEdit) {
      setTitulo(itinerarioEdit.titulo);
      setSlug(itinerarioEdit.slug);
      setDescripcionCorta(itinerarioEdit.descripcionCorta ?? '');
      setDescripcionLarga(itinerarioEdit.descripcionLarga ?? '');
      setDuracionDias(itinerarioEdit.duracionDias ?? undefined);
      setDuracionHoras(itinerarioEdit.duracionHoras ?? undefined);
      setDificultad(itinerarioEdit.dificultad ?? 'Media');
      setPresupuestoAproximado(
        itinerarioEdit.presupuestoAproximado != null
          ? Number(itinerarioEdit.presupuestoAproximado)
          : undefined
      );
      setMoneda(itinerarioEdit.moneda || 'BOB');
      setEsDestacado(itinerarioEdit.esDestacado);
      setEsActivo(itinerarioEdit.esActivo);

      // Image
      if (itinerarioEdit.imagenPrincipal) {
        setGalleryImages([{
          id: 'existing-main',
          url: itinerarioEdit.imagenPrincipal,
          publicId: undefined,
          orden: 0,
          esPrincipal: true,
        }]);
      }

      // Items
      if (itinerarioEdit.items?.length > 0) {
        setItems(
          itinerarioEdit.items.map((it) => ({
            diaNumero: it.diaNumero,
            orden: it.orden,
            titulo: it.titulo,
            descripcion: it.descripcion ?? '',
            horaInicio: it.horaInicio,
            horaFin: it.horaFin,
            atractivoId: it.atractivoId,
            notas: it.notas ?? '',
          }))
        );
      }
    }
  }, [itinerarioEdit]);

  // ── Slug auto-generation ───────────────────────────────────
  const handleTituloChange = (val: string) => {
    setTitulo(val);
    if (!isEditing) {
      setSlug(generarSlug(val));
    }
  };

  // ── Items management ───────────────────────────────────────
  const addItem = () => {
    setItems((prev) => [...prev, crearItemVacio(prev.length)]);
  };

  const updateItem = (index: number, field: keyof SaveItinerarioItem, value: unknown) => {
    setItems((prev) =>
      prev.map((item, i) => (i === index ? { ...item, [field]: value } : item))
    );
  };

  const removeItem = (index: number) => {
    setItems((prev) =>
      prev
        .filter((_, i) => i !== index)
        .map((item, i) => ({ ...item, orden: i }))
    );
  };

  // ── Submit ─────────────────────────────────────────────────
  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setSaving(true);
    setError(null);

    if (!titulo.trim()) {
      toast.error('El título es obligatorio');
      setSaving(false);
      return;
    }

    const cleanImages = galleryImages.filter((img) => !img.id?.startsWith('pending-'));
    const mainImage = cleanImages[0];

    const dataToSend = {
      titulo: titulo.trim(),
      slug: slug.trim() || generarSlug(titulo),
      descripcionCorta: descripcionCorta.trim() || undefined,
      descripcionLarga: descripcionLarga || undefined,
      imagenPrincipal: mainImage?.url || undefined,
      duracionDias: duracionDias || undefined,
      duracionHoras: duracionHoras || undefined,
      dificultad: dificultad || undefined,
      presupuestoAproximado: presupuestoAproximado ?? undefined,
      moneda: moneda,
      esDestacado: esDestacado,
      esActivo: esActivo,
      items: items.length > 0 ? items : undefined,
    };

    localStorage.setItem('sai_itinerario_draft', JSON.stringify(dataToSend));

    try {
      if (isEditing && id) {
        await api.itinerarios.update(id, dataToSend);
        toast.success('Itinerario actualizado', {
          description: `"${dataToSend.titulo}" se ha actualizado correctamente.`,
        });
      } else {
        await api.itinerarios.create(dataToSend);
        toast.success('Itinerario creado', {
          description: `"${dataToSend.titulo}" ya está disponible en el portal.`,
        });
      }
      localStorage.removeItem('sai_itinerario_draft');
      navigate('/itinerarios');
    } catch (err: unknown) {
      const errorMsg = getErrorMsg(err, 'Error al guardar el itinerario.');
      setError(errorMsg);
      toast.error('Error al guardar. Tus datos están respaldados como borrador.', {
        description: errorMsg,
        duration: 5000,
      });
    } finally {
      setSaving(false);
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
      <div className="max-w-4xl mx-auto mb-10">
        {/* Header */}
        <div className="flex items-center gap-4 mb-8">
          <button
            onClick={() => navigate('/itinerarios')}
            className="p-3 hover:bg-slate-700 rounded-full transition-colors"
          >
            <ArrowLeft size={22} className="text-slate-400" />
          </button>
          <div>
            <h1 className="text-2xl font-bold text-slate-100">
              {isEditing ? 'Editar Itinerario' : 'Nuevo Itinerario'}
            </h1>
            <p className="text-xs text-slate-500">
              {isEditing
                ? 'Modifica la información del tour curado'
                : 'Crea un tour curado con múltiples actividades'}
            </p>
          </div>
        </div>

        {/* Error banner */}
        {error && (
          <div className="bg-red-500/10 border border-red-500/20 text-red-400 px-4 py-3 rounded-xl mb-6 text-sm">
            {error}
          </div>
        )}

        <form onSubmit={handleSubmit} className="space-y-8">
          {/* ═══ SECCIÓN: Información Básica ═══════════════════ */}
          <section className="bg-slate-800 rounded-2xl border border-slate-700 p-6 sm:p-8">
            <h2 className="text-lg font-bold text-slate-100 mb-6 flex items-center gap-2">
              <span className="flex h-7 w-7 items-center justify-center rounded-full bg-emerald-500/20 text-emerald-400 text-sm font-bold">
                1
              </span>
              Información Básica
            </h2>

            <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
              {/* Título */}
              <div className="md:col-span-2">
                <label className="block text-sm font-semibold text-slate-200 mb-2">
                  Título <span className="text-red-400">*</span>
                </label>
                <input
                  type="text"
                  value={titulo}
                  onChange={(e) => handleTituloChange(e.target.value)}
                  required
                  className="w-full px-4 py-2.5 bg-slate-700 border border-slate-600 rounded-xl text-slate-200 text-sm placeholder:text-slate-500 focus:outline-none focus:border-emerald-500 focus:ring-1 focus:ring-emerald-500"
                  placeholder="Ej: Ruta de los Misterios"
                />
              </div>

              {/* Slug */}
              <div className="md:col-span-2">
                <label className="block text-sm font-semibold text-slate-200 mb-2">Slug</label>
                <input
                  type="text"
                  value={slug}
                  onChange={(e) => setSlug(e.target.value)}
                  className="w-full px-4 py-2.5 bg-slate-700 border border-slate-600 rounded-xl text-slate-200 text-sm font-mono placeholder:text-slate-500 focus:outline-none focus:border-emerald-500 focus:ring-1 focus:ring-emerald-500"
                  placeholder="ruta-de-los-misterios"
                />
                <p className="text-xs text-slate-500 mt-1">Se genera automáticamente desde el título.</p>
              </div>

              {/* Descripción Corta */}
              <div className="md:col-span-2">
                <label className="block text-sm font-semibold text-slate-200 mb-2">Descripción Corta</label>
                <textarea
                  value={descripcionCorta}
                  onChange={(e) => setDescripcionCorta(e.target.value)}
                  rows={3}
                  maxLength={300}
                  className="w-full px-4 py-2.5 bg-slate-700 border border-slate-600 rounded-xl text-slate-200 text-sm placeholder:text-slate-500 focus:outline-none focus:border-emerald-500 focus:ring-1 focus:ring-emerald-500 resize-none"
                  placeholder="Resumen breve del itinerario (máx. 300 caracteres)"
                />
                <p className="text-xs text-slate-500 mt-1">
                  {300 - descripcionCorta.length} caracteres restantes
                </p>
              </div>
            </div>
          </section>

          {/* ═══ SECCIÓN: Detalles ══════════════════════════════ */}
          <section className="bg-slate-800 rounded-2xl border border-slate-700 p-6 sm:p-8">
            <h2 className="text-lg font-bold text-slate-100 mb-6 flex items-center gap-2">
              <span className="flex h-7 w-7 items-center justify-center rounded-full bg-emerald-500/20 text-emerald-400 text-sm font-bold">
                2
              </span>
              Detalles del Tour
            </h2>

            <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
              {/* Duración Días */}
              <div>
                <label className="block text-sm font-semibold text-slate-200 mb-2">Duración (días)</label>
                <input
                  type="number"
                  min={0}
                  value={duracionDias ?? ''}
                  onChange={(e) => setDuracionDias(e.target.value ? parseInt(e.target.value) : undefined)}
                  className="w-full px-4 py-2.5 bg-slate-700 border border-slate-600 rounded-xl text-slate-200 text-sm focus:outline-none focus:border-emerald-500 focus:ring-1 focus:ring-emerald-500"
                  placeholder="Ej: 3"
                />
              </div>

              {/* Duración Horas */}
              <div>
                <label className="block text-sm font-semibold text-slate-200 mb-2">Duración (horas)</label>
                <input
                  type="number"
                  min={0}
                  value={duracionHoras ?? ''}
                  onChange={(e) => setDuracionHoras(e.target.value ? parseInt(e.target.value) : undefined)}
                  className="w-full px-4 py-2.5 bg-slate-700 border border-slate-600 rounded-xl text-slate-200 text-sm focus:outline-none focus:border-emerald-500 focus:ring-1 focus:ring-emerald-500"
                  placeholder="Ej: 4"
                />
              </div>

              {/* Dificultad */}
              <div>
                <label className="block text-sm font-semibold text-slate-200 mb-2">Dificultad</label>
                <select
                  value={dificultad}
                  onChange={(e) => setDificultad(e.target.value)}
                  className="w-full px-4 py-2.5 bg-slate-700 border border-slate-600 rounded-xl text-slate-200 text-sm focus:outline-none focus:border-emerald-500 focus:ring-1 focus:ring-emerald-500"
                >
                  {DIFICULTAD_OPTIONS.map((opt) => (
                    <option key={opt} value={opt}>{opt}</option>
                  ))}
                </select>
              </div>

              {/* Presupuesto */}
              <div>
                <label className="block text-sm font-semibold text-slate-200 mb-2">Presupuesto Aproximado</label>
                <div className="flex gap-2">
                  <input
                    type="number"
                    min={0}
                    step={0.01}
                    value={presupuestoAproximado ?? ''}
                    onChange={(e) =>
                      setPresupuestoAproximado(e.target.value ? parseFloat(e.target.value) : undefined)
                    }
                    className="flex-1 px-4 py-2.5 bg-slate-700 border border-slate-600 rounded-xl text-slate-200 text-sm focus:outline-none focus:border-emerald-500 focus:ring-1 focus:ring-emerald-500"
                    placeholder="Ej: 250"
                  />
                  <select
                    value={moneda}
                    onChange={(e) => setMoneda(e.target.value)}
                    className="w-24 px-3 py-2.5 bg-slate-700 border border-slate-600 rounded-xl text-slate-200 text-sm focus:outline-none focus:border-emerald-500 focus:ring-1 focus:ring-emerald-500"
                  >
                    {MONEDA_OPTIONS.map((opt) => (
                      <option key={opt} value={opt}>{opt}</option>
                    ))}
                  </select>
                </div>
              </div>
            </div>

            {/* Toggles */}
            <div className="mt-6 flex flex-wrap gap-6">
              <label className="flex items-center gap-3 cursor-pointer">
                <input
                  type="checkbox"
                  checked={esDestacado}
                  onChange={(e) => setEsDestacado(e.target.checked)}
                  className="w-5 h-5 rounded border-slate-600 bg-slate-700 text-emerald-500 focus:ring-emerald-500 focus:ring-offset-slate-800"
                />
                <span className="text-sm text-slate-200 font-medium">Es Destacado</span>
              </label>
              <label className="flex items-center gap-3 cursor-pointer">
                <input
                  type="checkbox"
                  checked={esActivo}
                  onChange={(e) => setEsActivo(e.target.checked)}
                  className="w-5 h-5 rounded border-slate-600 bg-slate-700 text-emerald-500 focus:ring-emerald-500 focus:ring-offset-slate-800"
                />
                <span className="text-sm text-slate-200 font-medium">Activo</span>
              </label>
            </div>
          </section>

          {/* ═══ SECCIÓN: Descripción Larga (Rich Text) ════════ */}
          <section className="bg-slate-800 rounded-2xl border border-slate-700 p-6 sm:p-8">
            <h2 className="text-lg font-bold text-slate-100 mb-6 flex items-center gap-2">
              <span className="flex h-7 w-7 items-center justify-center rounded-full bg-emerald-500/20 text-emerald-400 text-sm font-bold">
                3
              </span>
              Descripción Larga
            </h2>
            <RichTextEditor
              value={descripcionLarga}
              onChange={setDescripcionLarga}
            />
          </section>

          {/* ═══ SECCIÓN: Imagen Principal ═════════════════════ */}
          <section className="bg-slate-800 rounded-2xl border border-slate-700 p-6 sm:p-8">
            <h2 className="text-lg font-bold text-slate-100 mb-6 flex items-center gap-2">
              <span className="flex h-7 w-7 items-center justify-center rounded-full bg-emerald-500/20 text-emerald-400 text-sm font-bold">
                4
              </span>
              Imagen Principal
            </h2>
            <ImageUploader
              images={galleryImages}
              onImagesChange={setGalleryImages}
              folder="samaipata/itinerarios"
              maxFiles={1}
              onError={(msg) => toast.error(msg)}
            />
          </section>

          {/* ═══ SECCIÓN: Items del Itinerario ═════════════════ */}
          <section className="bg-slate-800 rounded-2xl border border-slate-700 p-6 sm:p-8">
            <div className="flex items-center justify-between mb-6">
              <h2 className="text-lg font-bold text-slate-100 flex items-center gap-2">
                <span className="flex h-7 w-7 items-center justify-center rounded-full bg-emerald-500/20 text-emerald-400 text-sm font-bold">
                  5
                </span>
                Actividades del Itinerario
              </h2>
              <button
                type="button"
                onClick={addItem}
                className="flex items-center gap-1.5 px-3 py-1.5 bg-emerald-600 hover:bg-emerald-700 text-white text-sm rounded-lg transition-colors"
              >
                <Plus size={16} /> Añadir Actividad
              </button>
            </div>

            {items.length === 0 && (
              <p className="text-sm text-slate-500 text-center py-8">
                No hay actividades. Haz clic en "Añadir Actividad" para agregar la primera.
              </p>
            )}

            <div className="space-y-4">
              {items.map((item, index) => (
                <div
                  key={index}
                  className="bg-slate-700/50 rounded-xl border border-slate-600/50 p-4 relative"
                >
                  {/* Header del item con orden y botón eliminar */}
                  <div className="flex items-center gap-2 mb-3 pb-3 border-b border-slate-600/50">
                    <GripVertical size={16} className="text-slate-500 flex-shrink-0" />
                    <span className="text-xs font-bold text-slate-400 uppercase tracking-wider">
                      Actividad #{index + 1}
                    </span>
                    <button
                      type="button"
                      onClick={() => removeItem(index)}
                      className="ml-auto p-1.5 text-red-400 hover:bg-red-500/10 rounded-lg transition-colors"
                      title="Eliminar actividad"
                    >
                      <Trash2 size={16} />
                    </button>
                  </div>

                  <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-4 gap-4">
                    {/* Día Número */}
                    <div>
                      <label className="block text-xs font-medium text-slate-400 mb-1">Día N°</label>
                      <input
                        type="number"
                        min={1}
                        value={item.diaNumero}
                        onChange={(e) => updateItem(index, 'diaNumero', parseInt(e.target.value) || 1)}
                        className="w-full px-3 py-2 bg-slate-700 border border-slate-600 rounded-lg text-slate-200 text-sm focus:outline-none focus:border-emerald-500"
                      />
                    </div>

                    {/* Orden */}
                    <div>
                      <label className="block text-xs font-medium text-slate-400 mb-1">Orden</label>
                      <input
                        type="number"
                        min={0}
                        value={item.orden}
                        onChange={(e) => updateItem(index, 'orden', parseInt(e.target.value) || 0)}
                        className="w-full px-3 py-2 bg-slate-700 border border-slate-600 rounded-lg text-slate-200 text-sm focus:outline-none focus:border-emerald-500"
                      />
                    </div>

                    {/* Título */}
                    <div className="md:col-span-2">
                      <label className="block text-xs font-medium text-slate-400 mb-1">
                        Título <span className="text-red-400">*</span>
                      </label>
                      <input
                        type="text"
                        value={item.titulo}
                        onChange={(e) => updateItem(index, 'titulo', e.target.value)}
                        required
                        className="w-full px-3 py-2 bg-slate-700 border border-slate-600 rounded-lg text-slate-200 text-sm focus:outline-none focus:border-emerald-500"
                        placeholder="Ej: Visita al Fuerte"
                      />
                    </div>

                    {/* Atractivo relacionado */}
                    <div className="md:col-span-2">
                      <label className="block text-xs font-medium text-slate-400 mb-1">
                        Atractivo Relacionado
                      </label>
                      <select
                        value={item.atractivoId ?? ''}
                        onChange={(e) => updateItem(index, 'atractivoId', e.target.value || undefined)}
                        className="w-full px-3 py-2 bg-slate-700 border border-slate-600 rounded-lg text-slate-200 text-sm focus:outline-none focus:border-emerald-500"
                      >
                        <option value="">— Sin atractivo —</option>
                        {atractivosList.map((a) => (
                          <option key={a.id} value={a.id}>
                            {a.nombre}
                          </option>
                        ))}
                      </select>
                    </div>

                    {/* Notas */}
                    <div className="md:col-span-4">
                      <label className="block text-xs font-medium text-slate-400 mb-1">Notas</label>
                      <input
                        type="text"
                        value={item.notas ?? ''}
                        onChange={(e) => updateItem(index, 'notas', e.target.value)}
                        className="w-full px-3 py-2 bg-slate-700 border border-slate-600 rounded-lg text-slate-200 text-sm focus:outline-none focus:border-emerald-500"
                        placeholder="Ej: Llevar repelente, agua y cámara"
                      />
                    </div>
                  </div>
                </div>
              ))}
            </div>
          </section>

          {/* ═══ Botones de acción ══════════════════════════════ */}
          <div className="flex gap-4 pt-4">
            <button
              type="button"
              onClick={() => navigate('/itinerarios')}
              className="flex-1 px-6 py-3 border border-slate-600 rounded-xl font-bold text-slate-300 hover:bg-slate-700 transition-colors"
            >
              Cancelar
            </button>
            <button
              type="submit"
              disabled={saving}
              className="flex-1 px-6 py-3 bg-emerald-600 text-white rounded-xl font-bold hover:bg-emerald-700 flex items-center justify-center gap-2 disabled:opacity-50 transition-all shadow-lg shadow-emerald-900/20"
            >
              {saving ? <Loader2 className="animate-spin" size={20} /> : <Save size={20} />}
              {saving ? 'Guardando...' : isEditing ? 'Actualizar Itinerario' : 'Crear Itinerario'}
            </button>
          </div>
        </form>
      </div>
    </Layout>
  );
}
