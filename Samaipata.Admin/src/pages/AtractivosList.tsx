import { useState } from 'react';
import { useNavigate, useSearchParams } from 'react-router-dom';
import { Layout } from '../components/Layout';
import { Plus, Edit, Trash2, MapPin } from 'lucide-react';
import type { Atractivo } from '../types';
import { ConfirmDialog } from '../components/shared/ConfirmDialog';
import { DataTable, type ColumnDef } from '../components/ui/DataTable';
import { useAtractivos, useDeleteAtractivo } from '../hooks/queries/useAtractivos';
import { toast } from 'sonner';
import { useAuthStore } from '../lib/api/useAuthStore';

export function AtractivosList() {
  const navigate = useNavigate();
  const [searchParams, setSearchParams] = useSearchParams();
  const userRole = useAuthStore.getState().user?.rol;
  const canDelete = userRole === 'SuperAdmin';
  const page = parseInt(searchParams.get('page') || '1');
  const pageSize = parseInt(searchParams.get('pageSize') || '10');
  const { data: pagedData, isLoading, isError } = useAtractivos({ page, pageSize });
  const deleteMutation = useDeleteAtractivo();
  const [isConfirmOpen, setIsConfirmOpen] = useState(false);
  const [itemToDelete, setItemToDelete] = useState<{ id: string; nombre: string } | null>(null);

  const handlePageChange = (newPage: number) => setSearchParams({ page: String(newPage), pageSize: String(pageSize) });

  const confirmDelete = async () => {
    if (!itemToDelete) return;
    try {
      await deleteMutation.mutateAsync(itemToDelete.id);
      toast.success('Atractivo eliminado correctamente');
      setIsConfirmOpen(false);
      setItemToDelete(null);
    } catch (err: unknown) {
      const errMsg = err instanceof Error && 'response' in err ? (err as { response?: { data?: { message?: string } } }).response?.data?.message || err.message : String(err);
      toast.error(errMsg || 'Error al eliminar');
    }
  }

  const columns: ColumnDef<Atractivo>[] = [
    { header: 'Nombre', accessor: (a) => (
      <div className="flex items-center gap-3">
        <div className="p-2 bg-green-500/10 rounded-lg text-green-400"><MapPin size={20} /></div>
        <div><p className="font-bold text-slate-100">{a.nombre}</p><p className="text-xs text-slate-400">{a.categoria?.nombre || 'Sin categoría'}</p></div>
      </div>
    )},
    { header: 'Ubicación', accessor: (a) => <span className="text-sm text-slate-300">{a.ubicacion?.nombre || 'Sin ubicación'}</span> },
    { header: 'Tipo', accessor: (a) => <span className="bg-slate-700/50 text-slate-300 px-2 py-1 rounded text-[11px] font-bold uppercase border border-slate-600">{a.dificultad || 'General'}</span> },
    { header: 'Estado', accessor: (a) => (
      <span className={`inline-flex px-2.5 py-0.5 rounded-full text-[10px] font-black uppercase tracking-widest ${a.esActivo ? 'bg-emerald-500/10 text-emerald-400 border border-emerald-500/20' : 'bg-red-500/10 text-red-400 border border-red-500/20'}`}>
        {a.esActivo ? 'Activo' : 'Inactivo'}
      </span>
    )},
    { header: 'Acciones', className: 'text-right', accessor: (a) => (
      <div className="flex justify-end gap-2">
        <button onClick={() => navigate(`/atractivos/editar/${a.id}`)} className="p-2 text-blue-400 hover:bg-blue-500/10 rounded-lg transition-colors border border-transparent hover:border-blue-500/20" title="Editar"><Edit size={18} /></button>
        {canDelete && <button onClick={() => { setItemToDelete({ id: a.id, nombre: a.nombre }); setIsConfirmOpen(true); }} className="p-2 text-red-400 hover:bg-red-500/10 rounded-lg transition-colors border border-transparent hover:border-red-500/20" title="Eliminar"><Trash2 size={18} /></button>}
      </div>
    )},
  ];

  return (
    <Layout>
      <div className="max-w-6xl mx-auto">
        <div className="flex justify-between items-center mb-8">
          <h1 className="text-3xl font-bold text-slate-100">Atractivos Turísticos</h1>
          <button onClick={() => navigate('/atractivos/nuevo')} className="bg-green-600 hover:bg-green-700 text-white px-4 py-2 rounded-lg flex items-center gap-2"><Plus size={20} /> Nuevo Atractivo</button>
        </div>

        <DataTable
          columns={columns}
          data={pagedData?.items ?? []}
          isLoading={isLoading}
          isError={isError}
          errorMessage="Error al cargar atractivos"
          emptyMessage="No hay atractivos disponibles"
          keyExtractor={(a) => a.id}
          totalPages={pagedData?.metadata.totalPages}
          currentPage={pagedData?.metadata.currentPage}
          onPageChange={handlePageChange}
        />

        <div className="mt-4 text-sm text-slate-400">
          {pagedData && `${pagedData.metadata.totalCount} registros`}
        </div>

        <ConfirmDialog isOpen={isConfirmOpen} title="Eliminar Atractivo" message={`¿Estás seguro de que deseas eliminar '${itemToDelete?.nombre}'?`} confirmLabel="Eliminar" onConfirm={confirmDelete} onCancel={() => setIsConfirmOpen(false)} />
      </div>
    </Layout>
  );
}
