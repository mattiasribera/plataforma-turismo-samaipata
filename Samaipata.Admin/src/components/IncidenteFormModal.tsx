import { useState, useEffect } from 'react';
import { X, Loader2 } from 'lucide-react';
import { CloudinaryMediaSelector } from './media/CloudinaryMediaSelector';
import { getThumbnailUrl } from '../utils/cloudinaryHelper';
import { TIPO_LABELS, NIVEL_LABELS, NIVEL_EMOJI } from '../services/incidenteService';
import { useFieldErrors } from '../hooks/useFieldErrors';
import { UbicacionPicker } from './UbicacionPicker';
import type { ApiErrorResponse } from '../types';
import type { IncidenteProperties } from '../services/incidenteService';

export interface FormData {
  titulo: string;
  descripcion: string;
  tipo: string;
  nivel: number;
  latitud: string;
  longitud: string;
  fechaInicio: string;
  fechaFin: string;
  fotoUrl: string;
}

interface Props {
  open: boolean;
  initialCoords?: { lng: number; lat: number };
  initialData?: IncidenteProperties;
  onSubmit: (data: FormData) => Promise<void>;
  onClose: () => void;
}

const TIPOS = ['derrumbe', 'accidente', 'inundacion', 'obras', 'animal', 'nieve', 'otro'];

const NIVELES = [
  { valor: 1, label: NIVEL_LABELS[1], emoji: NIVEL_EMOJI[1] },
  { valor: 2, label: NIVEL_LABELS[2], emoji: NIVEL_EMOJI[2] },
  { valor: 3, label: NIVEL_LABELS[3], emoji: NIVEL_EMOJI[3] },
];

function nowLocal(): string {
  const d = new Date();
  d.setMinutes(d.getMinutes() - d.getTimezoneOffset());
  return d.toISOString().slice(0, 16);
}

function coordsToLocal(iso: string): string {
  if (!iso) return '';
  const d = new Date(iso);
  d.setMinutes(d.getMinutes() - d.getTimezoneOffset());
  return d.toISOString().slice(0, 16);
}

type IncidenteTipo = 'derrumbe' | 'accidente' | 'inundacion' | 'obras' | 'animal' | 'nieve' | 'otro';
const TIPO_EMOJI: Record<IncidenteTipo, string> = {
  derrumbe: '🪨',
  accidente: '💥',
  inundacion: '🌊',
  obras: '🚧',
  animal: '🐄',
  nieve: '❄️',
  otro: '⚠️',
};

export function IncidenteFormModal({ open, initialCoords, initialData, onSubmit, onClose }: Props) {
  const isEditing = !!initialData;

  const [form, setForm] = useState<FormData>({
    titulo: '',
    descripcion: '',
    tipo: 'derrumbe',
    nivel: 2,
    latitud: initialCoords?.lat.toFixed(6) ?? '',
    longitud: initialCoords?.lng.toFixed(6) ?? '',
    fechaInicio: nowLocal(),
    fechaFin: '',
    fotoUrl: '',
  });

  const [errors, setErrors] = useState<Partial<Record<keyof FormData, string>>>({});
  const [apiError, setApiError] = useState<ApiErrorResponse | null>(null);
  const [saving, setSaving] = useState(false);
  const fieldErrors = useFieldErrors(apiError);

  useEffect(() => {
    if (!open) return;
    if (initialData) {
      setForm({
        titulo: initialData.titulo,
        descripcion: initialData.descripcion,
        tipo: initialData.tipo,
        nivel: initialData.nivel,
        latitud: initialData.latitud.toFixed(6),
        longitud: initialData.longitud.toFixed(6),
        fechaInicio: coordsToLocal(initialData.fechaInicio),
        fechaFin: coordsToLocal(initialData.fechaFin ?? ''),
        fotoUrl: initialData.fotoUrl ?? '',
      });
    } else if (initialCoords) {
      setForm(f => ({
        ...f,
        latitud: initialCoords.lat.toFixed(6),
        longitud: initialCoords.lng.toFixed(6),
        fechaInicio: nowLocal(),
      }));
    }
    setErrors({});
  }, [open, initialCoords, initialData]);

  if (!open) return null;

  function validate(): boolean {
    const e: Partial<Record<keyof FormData, string>> = {};

    if (!form.titulo.trim()) e.titulo = 'El título es obligatorio';
    if (!form.descripcion.trim()) e.descripcion = 'La descripción es obligatoria';
    if (!form.latitud || isNaN(parseFloat(form.latitud))) e.latitud = 'Latitud inválida';
    if (!form.longitud || isNaN(parseFloat(form.longitud))) e.longitud = 'Longitud inválida';
    const lat = parseFloat(form.latitud);
    const lng = parseFloat(form.longitud);
    if (!isNaN(lat) && (lat < -90 || lat > 90)) e.latitud = 'Latitud debe estar entre -90 y 90';
    if (!isNaN(lng) && (lng < -180 || lng > 180)) e.longitud = 'Longitud debe estar entre -180 y 180';
    if (!form.fechaInicio) e.fechaInicio = 'La fecha de inicio es obligatoria';

    setErrors(e);
    return Object.keys(e).length === 0;
  }

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    if (!validate()) return;
    setApiError(null);
    setSaving(true);

    try {
      const payload = {
        titulo: form.titulo.trim(),
        descripcion: form.descripcion.trim(),
        tipo: form.tipo,
        nivel: form.nivel,
        latitud: parseFloat(form.latitud),
        longitud: parseFloat(form.longitud),
        fechaInicio: new Date(form.fechaInicio).toISOString(),
        ...(form.fechaFin ? { fechaFin: new Date(form.fechaFin).toISOString() } : {}),
        ...(form.fotoUrl ? { fotoUrl: form.fotoUrl } : {}),
      };
      await onSubmit(payload as unknown as FormData);
      onClose();
    } catch (err: unknown) {
      if (err && typeof err === 'object' && 'apiError' in err) {
        setApiError((err as { apiError: ApiErrorResponse }).apiError);
      } else {
        setErrors({ descripcion: err instanceof Error ? err.message : 'Error al guardar' });
      }
    } finally {
      setSaving(false);
    }
  }

  function set(field: keyof FormData, value: string | number) {
    setForm(f => ({ ...f, [field]: value }));
    if (errors[field]) setErrors(e => ({ ...e, [field]: undefined }));
  }

  function handleCoordChange(lat: number, lng: number) {
    setForm(f => ({ ...f, latitud: lat.toFixed(6), longitud: lng.toFixed(6) }));
    if (errors.latitud || errors.longitud) {
      setErrors(e => ({ ...e, latitud: undefined, longitud: undefined }));
    }
  }

  useEffect(() => {
    if (!open) return;
    const handler = (e: KeyboardEvent) => {
      if (e.key === 'Escape') onClose();
    };
    document.addEventListener('keydown', handler);
    return () => document.removeEventListener('keydown', handler);
  }, [open, onClose]);

  return (
    <div
      className="fixed inset-0 z-50 flex items-center justify-center p-4"
      role="dialog"
      aria-modal="true"
      aria-labelledby="inc-dialog-title"
    >
      <div className="absolute inset-0 bg-black/60 backdrop-blur-sm" onClick={onClose} />

      <div className="relative w-full max-w-2xl bg-slate-800 border border-slate-700 rounded-2xl shadow-2xl overflow-hidden">
        {/* Header */}
        <div className="flex items-center justify-between px-6 py-4 border-b border-slate-700">
          <div>
            <h2 id="inc-dialog-title" className="text-lg font-bold text-slate-100">
              {isEditing ? 'Editar Incidente' : 'Nuevo Incidente'}
            </h2>
            {initialCoords && !isEditing && (
              <p className="text-xs text-emerald-400 mt-0.5">
                📍 {parseFloat(form.latitud).toFixed(4)}°, {parseFloat(form.longitud).toFixed(4)}°
              </p>
            )}
            {isEditing && (
              <p className="text-xs text-slate-500 mt-0.5">
                {initialData?.isManual ? '🔒 Incidente manual' : '🤖 Incidente ABC'}
              </p>
            )}
          </div>
          <button
            onClick={onClose}
            aria-label="Cerrar"
            className="p-2 rounded-lg text-slate-400 hover:text-slate-200 hover:bg-slate-700 transition-colors"
          >
            <X className="w-5 h-5" />
          </button>
        </div>

        {/* Global API Error Banner */}
        {fieldErrors.globalError && fieldErrors.any === false && (
          <div className="mx-6 mt-2 bg-red-500/10 border border-red-500/20 text-red-400 px-4 py-2 rounded-xl text-sm">
            {fieldErrors.globalError}
          </div>
        )}

        {/* Form */}
        <form onSubmit={handleSubmit} className="p-6 space-y-5">
          {/* Título */}
          <div>
            <label htmlFor="inc-titulo" className="block text-xs font-semibold text-slate-300 mb-1.5">
              Título <span className="text-red-400">*</span>
            </label>
            <input
              id="inc-titulo"
              type="text"
              value={form.titulo}
              onChange={e => set('titulo', e.target.value)}
              placeholder="Ej: Derrumbe parcial en Km 86"
              className={`w-full px-3 py-2 bg-slate-900 border rounded-lg text-sm text-slate-200 
                placeholder:text-slate-600 focus:outline-none focus:ring-1 resize-none
                ${errors.titulo ? 'border-red-500 focus:border-red-500' : 'border-slate-600 focus:border-emerald-500 focus:ring-emerald-500/20'}`}
            />
            {errors.titulo && <p className="text-xs text-red-400 mt-1">{errors.titulo}</p>}
            {fieldErrors.getFieldError('Evento') && <p className="text-xs text-red-400 mt-1">{fieldErrors.getFieldError('Evento')}</p>}
          </div>

          {/* Tipo + Nivel */}
          <div className="grid grid-cols-2 gap-4">
            <div>
              <label className="block text-xs font-semibold text-slate-300 mb-1.5" id="inc-tipo-label">Tipo</label>
              <div className="grid grid-cols-4 gap-1.5">
                {TIPOS.map(t => (
                  <button
                    key={t}
                    type="button"
                    onClick={() => set('tipo', t)}
                    title={TIPO_LABELS[t]}
                    className={`flex flex-col items-center gap-0.5 py-2 rounded-lg border text-xs font-medium transition-all
                      ${form.tipo === t
                        ? 'bg-emerald-500/20 border-emerald-500 text-emerald-300'
                        : 'bg-slate-900 border-slate-700 text-slate-400 hover:border-slate-600'
                      }`}
                  >
                    <span>{TIPO_EMOJI[t as IncidenteTipo] ?? '⚠️'}</span>
                    <span className="hidden sm:inline text-[9px] leading-tight text-center px-0.5">
                      {TIPO_LABELS[t].split(' ')[0]}
                    </span>
                  </button>
                ))}
              </div>
            </div>

            <div>
              <label className="block text-xs font-semibold text-slate-300 mb-1.5">Nivel</label>
              <div className="flex flex-col gap-1.5">
                {NIVELES.map(n => (
                  <button
                    key={n.valor}
                    type="button"
                    onClick={() => set('nivel', n.valor)}
                    className={`flex items-center gap-2 py-2 px-3 rounded-lg border text-xs font-bold transition-all text-left
                      ${form.nivel === n.valor
                        ? n.valor === 1 ? 'bg-blue-500/20 border-blue-500 text-blue-300'
                        : n.valor === 2 ? 'bg-yellow-500/20 border-yellow-500 text-yellow-300'
                        : 'bg-red-500/20 border-red-500 text-red-300'
                        : 'bg-slate-900 border-slate-700 text-slate-400 hover:border-slate-600'
                      }`}
                  >
                    <span>{n.emoji}</span>
                    <span>{n.label}</span>
                  </button>
                ))}
              </div>
              {fieldErrors.getFieldError('NivelAlerta') && <p className="text-xs text-red-400 mt-1">{fieldErrors.getFieldError('NivelAlerta')}</p>}
            </div>
          </div>

          {/* Descripción */}
          <div>
            <label className="block text-xs font-semibold text-slate-300 mb-1.5">
              Descripción <span className="text-red-400">*</span>
            </label>
            <textarea
              value={form.descripcion}
              onChange={e => set('descripcion', e.target.value)}
              rows={3}
              placeholder="Describe el incidente con detalle (ubicación exacta, vehículos afectados, tiempo estimado de resolución...)"
              className={`w-full px-3 py-2.5 bg-slate-900 border rounded-lg text-sm text-slate-200 
                placeholder:text-slate-600 focus:outline-none focus:ring-1 resize-none
                ${errors.descripcion ? 'border-red-500 focus:border-red-500' : 'border-slate-600 focus:border-emerald-500 focus:ring-emerald-500/20'}`}
            />
            {errors.descripcion && <p className="text-xs text-red-400 mt-1">{errors.descripcion}</p>}
            {fieldErrors.getFieldError('Descripcion') && <p className="text-xs text-red-400 mt-1">{fieldErrors.getFieldError('Descripcion')}</p>}
          </div>

          {/* Foto del incidente */}
          <div>
            <label className="block text-xs font-semibold text-slate-300 mb-1.5">
              Foto del Incidente
            </label>
            <div className="flex items-center gap-4">
              <CloudinaryMediaSelector
                buttonText="Seleccionar de Biblioteca"
                uploadButtonText="Subir Nueva Foto"
                folder="samaipata/incidentes"
                allowUpload={true}
                onImageSelected={(url) => set('fotoUrl', url)}
              />
              {form.fotoUrl && (
                <div className="relative w-16 h-16 rounded-lg overflow-hidden border border-slate-600">
                  <img src={getThumbnailUrl(form.fotoUrl)} alt="-preview" className="w-full h-full object-cover" />
                  <button
                    type="button"
                    onClick={() => set('fotoUrl', '')}
                    className="absolute top-0 right-0 bg-red-500 text-white text-xs px-1"
                  >
                    ×
                  </button>
                </div>
              )}
            </div>
            {form.fotoUrl && (
              <input type="hidden" value={form.fotoUrl} name="fotoUrl" />
            )}
          </div>

          {/* Ubicación — Mapa interactivo con pin arrastrable */}
          <div>
            <label className="block text-xs font-semibold text-slate-300 mb-1.5">
              Ubicación <span className="text-red-400">*</span>
            </label>
            <UbicacionPicker
              latitud={parseFloat(form.latitud) || 0}
              longitud={parseFloat(form.longitud) || 0}
              onChange={handleCoordChange}
              height="300px"
            />
            {errors.latitud && <p className="text-xs text-red-400 mt-1">{errors.latitud}</p>}
          </div>

          {/* Fechas */}
          <div className="grid grid-cols-2 gap-4">
            <div>
              <label className="block text-xs font-semibold text-slate-300 mb-1.5">
                Inicio <span className="text-red-400">*</span>
              </label>
              <input
                type="datetime-local"
                value={form.fechaInicio}
                onChange={e => set('fechaInicio', e.target.value)}
                className={`w-full px-3 py-2 bg-slate-900 border rounded-lg text-sm text-slate-200 
                  focus:outline-none focus:ring-1
                  ${errors.fechaInicio ? 'border-red-500 focus:border-red-500' : 'border-slate-600 focus:border-emerald-500 focus:ring-emerald-500/20'}`}
              />
              {errors.fechaInicio && <p className="text-xs text-red-400 mt-1">{errors.fechaInicio}</p>}
            </div>
            <div>
              <label className="block text-xs font-semibold text-slate-300 mb-1.5">
                Fin <span className="text-slate-600 font-normal">(opcional)</span>
              </label>
              <input
                type="datetime-local"
                value={form.fechaFin}
                onChange={e => set('fechaFin', e.target.value)}
                className="w-full px-3 py-2 bg-slate-900 border border-slate-600 rounded-lg text-sm text-slate-200 
                  focus:outline-none focus:border-emerald-500 focus:ring-1 focus:ring-emerald-500/20"
              />
            </div>
          </div>

          {/* Actions */}
          <div className="flex items-center justify-end gap-3 pt-2 border-t border-slate-700">
            <button
              type="button"
              onClick={onClose}
              className="px-4 py-2 text-sm font-medium text-slate-400 hover:text-slate-200 transition-colors"
            >
              Cancelar
            </button>
            <button
              type="submit"
              disabled={saving}
              className="flex items-center gap-2 px-5 py-2.5 bg-emerald-600 hover:bg-emerald-500 
                disabled:opacity-50 text-white text-sm font-bold rounded-xl transition-colors"
            >
              {saving ? (
                <><Loader2 className="w-4 h-4 animate-spin" />Guardando...</>
              ) : (
                <>{isEditing ? 'Actualizar' : 'Crear Incidente'}</>
              )}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}
