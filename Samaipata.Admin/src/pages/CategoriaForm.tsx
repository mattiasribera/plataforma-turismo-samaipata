import { useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { Layout } from '../components/Layout';
import { Save, ArrowLeft, Loader2 } from 'lucide-react';
import { useCategoriaById, useCreateCategoria, useUpdateCategoria } from '../hooks/queries/useCategorias';
import type { Categoria } from '../types';
import { toast } from 'sonner';

export function CategoriaForm() {
  const navigate = useNavigate();
  const { id } = useParams<{ id?: string }>();
  const isEditing = Boolean(id);

  const { data: categoria, isLoading, isError, error: fetchError } = useCategoriaById(id!);
  const createCategoria = useCreateCategoria();
  const updateCategoria = useUpdateCategoria();

  const [formData, setFormData] = useState<Partial<Categoria> | null>(null);

  const saving = createCategoria.isPending || updateCategoria.isPending;

  const resolved = formData ?? categoria ?? {
    nombre: '', slug: '', tipo: 'Atractivo' as const, color: '#10b981', icono: '', ordenDisplay: 0,
  };

  if (isLoading) {
    return (
      <Layout>
        <div className="flex items-center justify-center h-64">
          <Loader2 className="animate-spin text-green-600" size={40} />
        </div>
      </Layout>
    );
  }

  if (isError) {
    return (
      <Layout>
        <div className="bg-red-500/10 border border-red-500/20 text-red-400 px-4 py-3 rounded-lg mb-6">
          {fetchError instanceof Error ? fetchError.message : 'Error cargando la categoría'}
        </div>
      </Layout>
    );
  }

  if (isEditing && !formData && categoria) {
    setFormData(categoria);
  }

  const handleChange = (e: React.ChangeEvent<HTMLInputElement | HTMLSelectElement>) => {
    const { name, value, type } = e.target;
    setFormData((prev) => {
      const base = prev ?? categoria!;
      const slug = name === 'nombre' && !isEditing
        ? value.toLowerCase().replace(/\s+/g, '-').replace(/[^\w-]+/g, '')
        : base.slug;
      return {
        ...base,
        [name]: type === 'number' ? (value === '' ? 0 : Number(value)) : value,
        ...(name === 'nombre' && !isEditing ? { slug } : {}),
      };
    });
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    const data = formData ?? categoria!;
    try {
      if (isEditing && id) {
        await updateCategoria.mutateAsync({ id, data });
        toast.success('Categoría actualizada correctamente');
      } else {
        await createCategoria.mutateAsync(data);
        toast.success('Categoría creada correctamente');
      }
      navigate('/categorias');
    } catch (err: unknown) {
      const errMsg = err instanceof Error && 'response' in err ? (err as { response?: { data?: { message?: string } } }).response?.data?.message || err.message : String(err);
      toast.error(errMsg || 'Error al guardar.');
    }
  }

  return (
    <Layout>
       <div className="max-w-2xl mx-auto mb-10">
        <div className="flex items-center gap-4 mb-8">
          <button onClick={() => navigate('/categorias')} className="p-2 hover:bg-slate-700 rounded-full">
            <ArrowLeft size={24} className="text-slate-400" />
          </button>
          <h1 className="text-3xl font-bold text-slate-100">
            {isEditing ? 'Editar Categoría' : 'Nueva Categoría'}
          </h1>
        </div>

        {createCategoria.isError && (
          <div className="bg-red-500/10 border border-red-500/20 text-red-400 px-4 py-3 rounded-lg mb-6">
            {createCategoria.error?.message}
          </div>
        )}

        <form onSubmit={handleSubmit} className="bg-slate-800 rounded-xl shadow-md p-8">
          <div className="space-y-6">
            <div className="grid grid-cols-2 gap-4">
              <div>
                <label className="block text-sm font-medium text-slate-300 mb-2">Nombre de Categoría <span className="text-red-500">*</span></label>
                <input
                  type="text"
                  name="nombre"
                  value={resolved.nombre || ''}
                  onChange={handleChange}
                  required
                  className="w-full px-4 py-2 border border-slate-600 rounded-lg focus:ring-2 focus:ring-green-500"
                  placeholder="Ej: Naturaleza"
                />
              </div>
              <div>
                <label className="block text-sm font-medium text-slate-300 mb-2">Slug (Automático)</label>
                <input
                  type="text"
                  name="slug"
                  value={resolved.slug || ''}
                  onChange={handleChange}
                  required
                  className="w-full px-4 py-2 border border-slate-700 bg-slate-900 rounded-lg text-slate-400 font-mono text-sm"
                  placeholder="ej-naturaleza"
                />
              </div>
            </div>

            <div>
              <label className="block text-sm font-bold text-slate-100 mb-3">Tipo de Contenido <span className="text-red-500">*</span></label>
              <div className="flex gap-4 p-4 bg-slate-900 rounded-xl border border-slate-700">
                <label className={`flex-1 flex justify-center cursor-pointer items-center border-2 rounded-lg py-3 px-4 transition-all ${resolved.tipo === 'Atractivo' ? 'bg-emerald-500/10 border-emerald-500 text-emerald-400 font-bold' : 'bg-slate-800 border-transparent text-slate-500 hover:border-slate-700'}`}>
                  <input type="radio" name="tipo" value="Atractivo" checked={resolved.tipo === 'Atractivo'} onChange={handleChange} className="sr-only" />
                  ⛰️ Atractivo Turístico
                </label>
                <label className={`flex-1 flex justify-center cursor-pointer items-center border-2 rounded-lg py-3 px-4 transition-all ${resolved.tipo === 'Servicio' ? 'bg-blue-500/10 border-blue-500 text-blue-400 font-bold' : 'bg-slate-800 border-transparent text-slate-500 hover:border-slate-700'}`}>
                  <input type="radio" name="tipo" value="Servicio" checked={resolved.tipo === 'Servicio'} onChange={handleChange} className="sr-only" />
                  ☕ Servicio Local
                </label>
              </div>
            </div>

            <div className="grid grid-cols-2 gap-4 border-t border-slate-700 pt-6">
              <div>
                <label className="block text-sm font-medium text-slate-300 mb-2">Ícono (Nombre opcional)</label>
                <input type="text" name="icono" value={resolved.icono || ''} onChange={handleChange}
                  className="w-full px-4 py-2 border border-slate-600 rounded-lg focus:ring-2 focus:ring-green-500" placeholder="Ej: Mountain, Utensils" />
              </div>
              <div>
                <label className="block text-sm font-medium text-slate-300 mb-2">Color HEX para Frontend</label>
                <div className="flex gap-2">
                  <input type="color" name="color" value={resolved.color || '#10b981'} onChange={handleChange}
                    className="w-12 h-10 border-0 rounded-lg cursor-pointer" />
                  <input type="text" name="color" value={resolved.color || '#10b981'} onChange={handleChange}
                    className="flex-1 px-4 py-2 border border-slate-600 rounded-lg focus:ring-2 focus:ring-green-500 font-mono text-sm uppercase" maxLength={7} />
                </div>
              </div>
            </div>

            <div>
              <label className="block text-sm font-medium text-slate-300 mb-2">Orden de Visualización (#)</label>
              <input type="number" name="ordenDisplay" min="0" value={resolved.ordenDisplay} onChange={handleChange}
                className="w-32 px-4 py-2 border border-slate-600 rounded-lg focus:ring-2 focus:ring-green-500" />
            </div>
          </div>

          <div className="mt-8 flex justify-end gap-4 border-t pt-6">
            <button type="button" onClick={() => navigate('/categorias')}
              className="px-6 py-2 border border-slate-600 rounded-lg text-slate-300 hover:bg-slate-700 transition-colors">
              Cancelar
            </button>
            <button type="submit" disabled={saving}
              className="px-6 py-2 bg-green-600 text-white rounded-lg hover:bg-green-700 disabled:opacity-50 transition-colors flex items-center gap-2">
              {saving ? <Loader2 className="animate-spin" size={18} /> : <Save size={18} />}
              {isEditing ? 'Guardar Cambios' : 'Crear Categoría'}
            </button>
          </div>
        </form>
       </div>
    </Layout>
  );
}
