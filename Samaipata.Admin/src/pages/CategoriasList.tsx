import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { Layout } from '../components/Layout';
import { Plus, Edit, Trash2, Tag } from 'lucide-react';
import type { Categoria } from '../types';
import { ConfirmDialog } from '../components/shared/ConfirmDialog';
import { DataTable, type ColumnDef } from '../components/ui/DataTable';
import { useCategorias, useDeleteCategoria } from '../hooks/queries/useCategorias';
import { toast } from 'sonner';

export function CategoriasList() {
  const navigate = useNavigate();
  const { data: categorias = [], isLoading, isError } = useCategorias();
  const deleteMutation = useDeleteCategoria();

  const [isConfirmOpen, setIsConfirmOpen] = useState(false);
  const [itemToDelete, setItemToDelete] = useState<{ id: string; nombre: string } | null>(null);

  const requestDelete = (id: string, nombre: string) => {
    setItemToDelete({ id, nombre });
    setIsConfirmOpen(true);
  };

  const confirmDelete = async () => {
    if (!itemToDelete) return;
    try {
      await deleteMutation.mutateAsync(itemToDelete.id);
      setIsConfirmOpen(false);
      setItemToDelete(null);
      toast.success('Categoría eliminada correctamente');
    } catch (err: unknown) {
      const errMsg = err instanceof Error && 'response' in err ? (err as { response?: { data?: { message?: string } } }).response?.data?.message || err.message : String(err);
      toast.error(errMsg || 'Error al eliminar');
      setIsConfirmOpen(false);
    }
  }

  const columns: ColumnDef<Categoria>[] = [
    {
      header: 'Nombre',
      accessor: (c) => (
        <div className="flex items-center gap-3">
          <Tag className="text-gray-400" size={20} />
          <div>
            <p className="font-medium text-slate-100">{c.nombre}</p>
            <p className="text-sm text-slate-400">Slug: {c.slug}</p>
          </div>
        </div>
      ),
    },
    {
      header: 'Tipo',
      accessor: (c) => (
        <span className={`px-2 py-1 rounded text-xs font-semibold ${c.tipo === 'Atractivo' ? 'bg-emerald-500/10 text-emerald-400 border border-emerald-500/20' : 'bg-blue-500/10 text-blue-400 border border-blue-500/20'}`}>
          {c.tipo || 'Sin Tipo'}
        </span>
      ),
    },
    {
      header: 'Color',
      accessor: (c) => (
        <div className="flex items-center gap-2 text-slate-400 font-mono text-xs">
          {c.color && <div className="w-4 h-4 rounded-full" style={{ backgroundColor: c.color }} />}
          {c.color || 'Ninguno'}
        </div>
      ),
    },
    {
      header: 'Orden',
      accessor: (c) => <span className="text-slate-300 text-sm">#{c.ordenDisplay}</span>,
    },
    {
      header: 'Acciones',
      className: 'text-right',
      accessor: (c) => (
        <div className="flex justify-end gap-1">
          <button
            onClick={() => navigate(`/categorias/editar/${c.id}`)}
            className="p-2 text-blue-400 hover:bg-blue-500/10 rounded-lg transition-colors border border-transparent hover:border-blue-500/20"
            title="Editar"
          >
            <Edit size={18} />
          </button>
          <button
            onClick={() => requestDelete(c.id, c.nombre)}
            className="p-2 text-red-400 hover:bg-red-500/10 rounded-lg transition-colors border border-transparent hover:border-red-500/20"
            title="Eliminar"
          >
            <Trash2 size={18} />
          </button>
        </div>
      ),
    },
  ];

  return (
    <Layout>
      <div className="max-w-6xl mx-auto">
        <div className="flex justify-between items-center mb-8">
          <h1 className="text-3xl font-bold text-slate-100">Categorías de la App</h1>
          <button
            onClick={() => navigate('/categorias/nueva')}
            className="bg-green-600 hover:bg-green-700 text-white px-4 py-2 rounded-lg flex items-center gap-2"
          >
            <Plus size={20} />
            Nueva Categoría
          </button>
        </div>

        <DataTable
          columns={columns}
          data={categorias}
          isLoading={isLoading}
          isError={isError}
          errorMessage="Error al cargar categorías"
          emptyMessage="No hay categorías registradas"
          keyExtractor={(c) => c.id}
        />

        <div className="mt-4 text-sm text-slate-400">
          Total de categorías: {categorias.length}
        </div>

        <ConfirmDialog
          isOpen={isConfirmOpen}
          title="Eliminar Categoría"
          message={`¿Estás seguro de que deseas eliminar la categoría '${itemToDelete?.nombre}'? Los registros vinculados no se eliminarán pero quedarán "Sin categoría".`}
          confirmLabel="Eliminar"
          onConfirm={confirmDelete}
          onCancel={() => setIsConfirmOpen(false)}
        />
      </div>
    </Layout>
  );
}
