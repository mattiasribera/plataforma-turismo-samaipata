import { useState, useEffect } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { Layout } from '../components/Layout';
import { Save, ArrowLeft, Loader2, AlertTriangle, Phone, MapPin, Info, Building2, Car, Users, Bus } from 'lucide-react';
import { api } from '../services/api-client';
import type { DatoUtil } from '../types';
import { toast } from 'sonner';

const ICONOS_PREDEFINIDOS = [
  { value: '🚨', label: 'Emergencia', icon: AlertTriangle },
  { value: '🏥', label: 'Hospital', icon: Building2 },
  { value: '👮', label: 'Policía', icon: Users },
  { value: '💊', label: 'Farmacia', icon: Info },
  { value: '📞', label: 'Teléfono', icon: Phone },
  { value: '📍', label: 'Ubicación', icon: MapPin },
  { value: '🚌', label: 'Transporte', icon: Bus },
  { value: '🚗', label: 'Vehículo', icon: Car },
  { value: 'ℹ️', label: 'Información', icon: Info },
];

const CATEGORIAS_PREDEFINIDAS = [
  { value: 'Hospital', label: 'Hospital' },
  { value: 'Policía', label: 'Policía' },
  { value: 'Farmacia', label: 'Farmacia' },
  { value: 'Emergencia', label: 'Emergencia' },
  { value: 'Transporte', label: 'Transporte' },
  { value: 'Información', label: 'Información' },
  { value: 'Otro', label: 'Otro' },
];

export function DatosUtilesForm() {
  const navigate = useNavigate();
  const { id } = useParams<{ id?: string }>();
  const isEditing = Boolean(id);

  const [loading, setLoading] = useState(false);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const [formData, setFormData] = useState<Partial<DatoUtil>>({
    titulo: '',
    categoria: '',
    valor: '',
    descripcion: '',
    icono: '',
    esActivo: true,
    esEmergencia: false,
    ordenDisplay: 0,
  });

  useEffect(() => {
    if (id) {
      setLoading(true);
      api.datosUtiles
        .getById(id)
        .then((dato) => {
          setFormData(dato);
        })
        .catch(() => setError('Error cargando dato útil'))
        .finally(() => setLoading(false));
    }
  }, [id]);

  const handleChange = (
    e: React.ChangeEvent<HTMLInputElement | HTMLTextAreaElement | HTMLSelectElement>
  ) => {
    const { name, value, type } = e.target;

    if (type === 'checkbox') {
      setFormData((prev) => ({
        ...prev,
        [name]: (e.target as HTMLInputElement).checked,
      }));
    } else {
      setFormData((prev) => ({
        ...prev,
        [name]: value,
      }));
    }
  };

  const handleIconSelect = (icono: string) => {
    setFormData((prev) => ({ ...prev, icono }));
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setSaving(true);
    setError(null);

    try {
      if (isEditing && id) {
        await api.datosUtiles.update(id, formData);
        toast.success('Dato útil actualizado correctamente');
      } else {
        await api.datosUtiles.create(formData);
        toast.success('Dato útil creado correctamente');
      }
      navigate('/datosutiles');
    } catch (err: unknown) {
      const errorMsg = err instanceof Error && 'response' in err
        ? (err as { response?: { data?: { message?: string } } }).response?.data?.message || err.message
        : String(err);
      setError(errorMsg);
      toast.error(errorMsg);
      setSaving(false);
    }
  }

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
      <div className="max-w-3xl mx-auto">
        <div className="flex items-center gap-4 mb-8">
          <button
            onClick={() => navigate('/datosutiles')}
            className="p-3 hover:bg-slate-700 rounded-full touch-manipulation"
          >
            <ArrowLeft size={28} className="text-slate-400" />
          </button>
          <h1 className="text-3xl font-bold text-slate-100">
            {isEditing ? 'Editar Dato Útil' : 'Nuevo Dato Útil'}
          </h1>
        </div>

        {error && (
          <div className="bg-red-500/10 border border-red-500/20 text-red-400 px-4 py-3 rounded-lg mb-6 text-lg">
            {error}
          </div>
        )}

        <form onSubmit={handleSubmit} className="bg-slate-800 rounded-xl shadow-md p-6 md:p-8">
          <div className="space-y-6">
            {/* Título */}
            <div>
              <label className="block text-lg font-medium text-slate-300 mb-2">
                Título <span className="text-red-500">*</span>
              </label>
              <input
                type="text"
                name="titulo"
                value={formData.titulo || ''}
                onChange={handleChange}
                required
                className="w-full px-4 py-3 text-lg border border-slate-600 rounded-lg focus:ring-2 focus:ring-green-500 focus:border-transparent bg-slate-700 text-slate-100"
                placeholder="Ej: Hospital San Juan de Dios"
              />
            </div>

            {/* Categoría */}
            <div>
              <label className="block text-lg font-medium text-slate-300 mb-2">
                Categoría <span className="text-red-500">*</span>
              </label>
              <div className="grid grid-cols-2 sm:grid-cols-3 md:grid-cols-4 gap-3">
                {CATEGORIAS_PREDEFINIDAS.map((cat) => (
                  <button
                    key={cat.value}
                    type="button"
                    onClick={() => setFormData((prev) => ({ ...prev, categoria: cat.value }))}
                    className={`p-3 rounded-lg border-2 text-base font-medium transition-all touch-manipulation
                      ${formData.categoria === cat.value
                        ? 'border-green-500 bg-green-500/20 text-green-400'
                        : 'border-slate-600 bg-slate-700/50 text-slate-300 hover:border-slate-500'
                      }`}
                  >
                    {cat.label}
                  </button>
                ))}
              </div>
              <input
                type="text"
                name="categoria"
                value={formData.categoria || ''}
                onChange={handleChange}
                className="w-full mt-3 px-4 py-3 text-lg border border-slate-600 rounded-lg focus:ring-2 focus:ring-green-500 focus:border-transparent bg-slate-700 text-slate-100"
                placeholder="O escribe una categoría personalizada..."
              />
            </div>

            {/* Selector de Icono */}
            <div>
              <label className="block text-lg font-medium text-slate-300 mb-2">
                Icono
              </label>
              <div className="grid grid-cols-5 sm:grid-cols-5 md:grid-cols-9 gap-2">
                {ICONOS_PREDEFINIDOS.map((icon) => (
                  <button
                    key={icon.value}
                    type="button"
                    onClick={() => handleIconSelect(icon.value)}
                    className={`p-3 rounded-lg border-2 text-2xl transition-all touch-manipulation
                      ${formData.icono === icon.value
                        ? 'border-green-500 bg-green-500/20 scale-110'
                        : 'border-slate-600 bg-slate-700/50 hover:border-slate-500'
                      }`}
                    title={icon.label}
                  >
                    {icon.value}
                  </button>
                ))}
              </div>
            </div>

            {/* Valor */}
            <div>
              <label className="block text-lg font-medium text-slate-300 mb-2">
                Valor / Contacto <span className="text-red-500">*</span>
              </label>
              <input
                type="text"
                name="valor"
                value={formData.valor || ''}
                onChange={handleChange}
                required
                className="w-full px-4 py-3 text-lg border border-slate-600 rounded-lg focus:ring-2 focus:ring-green-500 focus:border-transparent bg-slate-700 text-slate-100"
                placeholder="Ej: +591 77777777, Lun-Vie 8:00-18:00"
              />
              <p className="text-sm text-gray-500 mt-1">
                Puede ser un teléfono, horario, dirección o cualquier información útil.
              </p>
            </div>

            {/* Descripción */}
            <div>
              <label className="block text-lg font-medium text-slate-300 mb-2">
                Descripción (opcional)
              </label>
              <textarea
                name="descripcion"
                value={formData.descripcion || ''}
                onChange={handleChange}
                rows={3}
                className="w-full px-4 py-3 text-lg border border-slate-600 rounded-lg focus:ring-2 focus:ring-green-500 focus:border-transparent bg-slate-700 text-slate-100"
                placeholder="Información adicional sobre este dato útil..."
              />
            </div>

            {/* Es Emergencia - Toggle grande para tablet */}
            <div className="flex items-center gap-4 p-4 bg-slate-700/50 rounded-lg">
              <input
                type="checkbox"
                id="esEmergencia"
                name="esEmergencia"
                checked={formData.esEmergencia}
                onChange={handleChange}
                className="w-6 h-6 text-green-600 border-slate-600 rounded cursor-pointer"
              />
              <label htmlFor="esEmergencia" className="text-lg font-medium text-slate-200 cursor-pointer">
                Es contacto de emergencia
              </label>
            </div>

            {/* Orden de Visualización */}
            <div className="flex items-center gap-4 p-4 bg-slate-700/50 rounded-lg">
              <label className="text-lg font-medium text-slate-200">
                Orden de prioridad
              </label>
              <div className="flex items-center gap-2 ml-auto">
                <button
                  type="button"
                  onClick={() => setFormData((prev) => ({ 
                    ...prev, 
                    ordenDisplay: Math.max(0, (prev.ordenDisplay || 0) - 1) 
                  }))}
                  className="w-12 h-12 rounded-lg bg-slate-600 hover:bg-slate-500 text-white text-2xl font-bold flex items-center justify-center touch-manipulation"
                >
                  -
                </button>
                <span className="w-16 text-center text-2xl font-bold text-green-400">
                  {formData.ordenDisplay || 0}
                </span>
                <button
                  type="button"
                  onClick={() => setFormData((prev) => ({ 
                    ...prev, 
                    ordenDisplay: (prev.ordenDisplay || 0) + 1 
                  }))}
                  className="w-12 h-12 rounded-lg bg-slate-600 hover:bg-slate-500 text-white text-2xl font-bold flex items-center justify-center touch-manipulation"
                >
                  +
                </button>
              </div>
              <p className="text-xs text-gray-500 ml-2">
                Números menores aparecen primero
              </p>
            </div>

            {/* Estado - Toggle */}
            <div className="flex items-center gap-4 p-4 bg-slate-700/50 rounded-lg">
              <input
                type="checkbox"
                id="esActivo"
                name="esActivo"
                checked={formData.esActivo}
                onChange={handleChange}
                className="w-6 h-6 text-green-600 border-slate-600 rounded cursor-pointer"
              />
              <label htmlFor="esActivo" className="text-lg font-medium text-slate-200 cursor-pointer">
                Dato Activo (visible en el portal)
              </label>
            </div>
          </div>

          <div className="flex gap-4 mt-8">
            <button
              type="button"
              onClick={() => navigate('/datosutiles')}
              className="px-8 py-4 text-lg border border-slate-600 rounded-xl text-slate-300 hover:bg-slate-700 transition-colors touch-manipulation"
            >
              Cancelar
            </button>
            <button
              type="submit"
              disabled={saving}
              className="flex-1 px-8 py-4 text-lg bg-green-600 text-white rounded-xl hover:bg-green-700 flex items-center justify-center gap-3 disabled:opacity-50 touch-manipulation"
            >
              {saving ? <Loader2 className="animate-spin" size={24} /> : <Save size={24} />}
              {saving ? 'Guardando...' : 'Guardar Dato Útil'}
            </button>
          </div>
        </form>
      </div>
    </Layout>
  );
}