import { useState, useEffect } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { Layout } from '../components/Layout';
import { Save, ArrowLeft, Loader2, MapPin } from 'lucide-react';
import { api } from '../services/api-client';
import type { Ubicacion } from '../types';
import { toast } from 'sonner';

export function UbicacionForm() {
  const navigate = useNavigate();
  const { id } = useParams<{ id?: string }>();
  const isEditing = Boolean(id);

  const [loading, setLoading] = useState(false);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const [formData, setFormData] = useState<Partial<Ubicacion>>({
    nombre: undefined,
    latitud: undefined,
    longitud: undefined,
    direccion: undefined
  });

  useEffect(() => {
    if (id) {
      setLoading(true);
      api.ubicaciones
        .getById(id)
        .then((data) => setFormData(data))
        .catch(() => setError('Error cargando la ubicación'))
        .finally(() => setLoading(false));
    }
  }, [id]);

  const handleChange = (e: React.ChangeEvent<HTMLInputElement | HTMLTextAreaElement>) => {
    const { name, value, type } = e.target;
    if (type === 'number') {
      setFormData((prev) => ({ ...prev, [name]: value === '' ? undefined : Number(value) }));
    } else {
      setFormData((prev) => ({ ...prev, [name]: value }));
    }
  };

  const validateCoords = () => {
    const { latitud, longitud } = formData;
    if (latitud === undefined || longitud === undefined) return false;
    if (latitud < -90 || latitud > 90) {
      toast.error('La latitud debe estar entre -90 y 90');
      return false;
    }
    if (longitud < -180 || longitud > 180) {
      toast.error('La longitud debe estar entre -180 y 180');
      return false;
    }
    return true;
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!validateCoords()) return;
    
    setSaving(true);
    setError(null);

    const dataToSend = {
      ...formData,
      latitud: Number(formData.latitud),
      longitud: Number(formData.longitud)
    };

    try {
      if (isEditing && id) {
        await api.ubicaciones.update(id, dataToSend);
        toast.success('Ubicación actualizada correctamente');
      } else {
        await api.ubicaciones.create(dataToSend);
        toast.success('Ubicación creada correctamente');
      }
      navigate('/ubicaciones');
    } catch (err: unknown) {
      const errorMsg = err instanceof Error && 'response' in err
        ? (err as { response?: { data?: { message?: string } } }).response?.data?.message || err.message
        : String(err);
      setError(errorMsg);
      toast.error(errorMsg);
    } finally {
      setSaving(false);
    }
  };

  if (loading) {
    return (
      <Layout>
        <div className="flex items-center justify-center h-64">
          <Loader2 className="animate-spin text-green-600" size={40} />
        </div>
      </Layout>
    );
  }

  return (
    <Layout>
      <div className="max-w-2xl mx-auto mb-10">
        <div className="flex items-center gap-4 mb-8">
          <button onClick={() => navigate('/ubicaciones')} className="p-2 hover:bg-slate-700 rounded-full">
            <ArrowLeft size={24} className="text-slate-400" />
          </button>
          <h1 className="text-3xl font-bold text-slate-100">
            {isEditing ? 'Editar Ubicación' : 'Nueva Ubicación'}
          </h1>
        </div>

        {error && (
          <div className="bg-red-500/10 border border-red-500/20 text-red-400 px-4 py-3 rounded-lg mb-6">
            {error}
          </div>
        )}

        <form onSubmit={handleSubmit} className="bg-slate-800 rounded-xl shadow-md p-8">
          <div className="space-y-6">
            <div>
              <label htmlFor="ubicacion-nombre" className="block text-sm font-medium text-slate-300 mb-2">Nombre del Lugar / Región <span className="text-red-500">*</span></label>
              <input
                id="ubicacion-nombre"
                type="text"
                name="nombre"
                value={formData.nombre || ''}
                onChange={handleChange}
                required
                className="w-full px-4 py-2 border border-slate-600 rounded-lg focus:ring-2 focus:ring-green-500"
                placeholder="Ej: Casco Viejo, Samaipata"
              />
            </div>

            <div className="grid grid-cols-2 gap-4">
              <div>
                <label htmlFor="ubicacion-latitud" className="block text-sm font-medium text-slate-300 mb-2">Latitud <span className="text-red-500">*</span></label>
                <div className="relative">
                  <div className="absolute inset-y-0 left-0 pl-3 flex items-center pointer-events-none">
                     <MapPin size={16} className="text-slate-500" />
                  </div>
                  <input
                    id="ubicacion-latitud"
                    type="number"
                    name="latitud"
                    step="any"
                    value={formData.latitud ?? ''}
                    onChange={handleChange}
                    required
                    className="w-full pl-10 px-4 py-2 border border-slate-600 rounded-lg focus:ring-2 focus:ring-green-500"
                    placeholder="-18.176..."
                  />
                </div>
              </div>
              <div>
                <label htmlFor="ubicacion-longitud" className="block text-sm font-medium text-slate-300 mb-2">Longitud <span className="text-red-500">*</span></label>
                <input
                  id="ubicacion-longitud"
                  type="number"
                  name="longitud"
                  step="any"
                  value={formData.longitud ?? ''}
                  onChange={handleChange}
                  required
                  className="w-full px-4 py-2 border border-slate-600 rounded-lg focus:ring-2 focus:ring-green-500"
                  placeholder="-63.874..."
                />
              </div>
            </div>

            <div>
              <label className="block text-sm font-medium text-slate-300 mb-2">Dirección Física</label>
              <textarea
                name="direccion"
                value={formData.direccion || ''}
                onChange={handleChange}
                rows={2}
                className="w-full px-4 py-2 border border-slate-600 rounded-lg focus:ring-2 focus:ring-green-500"
                placeholder="Ej: Av. Bolívar esq. Sucre"
              />
            </div>

          </div>

          <div className="mt-8 flex justify-end gap-4 border-t pt-6">
            <button
              type="button"
              onClick={() => navigate('/ubicaciones')}
              className="px-6 py-2 border border-slate-600 rounded-lg text-slate-300 hover:bg-slate-700 transition-colors"
            >
              Cancelar
            </button>
            <button
              type="submit"
              disabled={saving}
              className="px-6 py-2 bg-green-600 text-white rounded-lg hover:bg-green-700 disabled:opacity-50 transition-colors flex items-center gap-2"
            >
              {saving ? <Loader2 className="animate-spin" size={18} /> : <Save size={18} />}
              {isEditing ? 'Guardar Cambios' : 'Crear Ubicación'}
            </button>
          </div>
        </form>
      </div>
    </Layout>
  );
}
