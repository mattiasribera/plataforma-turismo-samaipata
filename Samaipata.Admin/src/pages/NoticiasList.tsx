import { useState } from 'react';
import { useNavigate, useSearchParams } from 'react-router-dom';
import { Layout } from '../components/Layout';
import { Plus, Edit, Trash2, Newspaper } from 'lucide-react';
import type { Noticia } from '../types';
import { ConfirmDialog } from '../components/shared/ConfirmDialog';
import { DataTable, type ColumnDef } from '../components/ui/DataTable';
import { useNoticias, useDeleteNoticia } from '../hooks/queries/useNoticias';
import { toast } from 'sonner';

const ESTADO_BADGE: Record<string, string> = {
  Publicado: 'bg-emerald-500/10 text-emerald-400 border border-emerald-500/20',
  Borrador: 'bg-amber-500/10 text-amber-400 border border-amber-500/20',
};

export function NoticiasList() {
  const navigate = useNavigate();
  const [searchParams, setSearchParams] = useSearchParams();
  const page = parseInt(searchParams.get('page') || '1');
  const pageSize = parseInt(searchParams.get('pageSize') || '10');
  const { data: pagedData, isLoading, isError } = useNoticias({ page, pageSize });
  const deleteMutation = useDeleteNoticia();
  const [isConfirmOpen, setIsConfirmOpen] = useState(false);
  const [itemToDelete, setItemToDelete] = useState<{ id: string; titulo: string } | null>(null);

  const handlePageChange = (newPage: number) => setSearchParams({ page: String(newPage), pageSize: String(pageSize) });

  const confirmDelete = async () => {
    if (!itemToDelete) return;
    try { await deleteMutation.mutateAsync(itemToDelete.id); toast.success('Noticia eliminada'); setIsConfirmOpen(false); setItemToDelete(null); }
    catch (err: unknown) { const errMsg = err instanceof Error && 'response' in err ? (err as { response?: { data?: { message?: string } } }).response?.data?.message || err.message : String(err); toast.error(errMsg || 'Error'); }
  };

  const columns: ColumnDef<Noticia>[] = [
    { header: 'Título', accessor: (n) => (
      <div className="flex items-center gap-3">
        <div className="p-2 bg-emerald-500/10 rounded-lg text-emerald-400">
          <Newspaper size={20} />
        </div>
        <div>
          <p className="font-bold text-slate-100">{n.titulo}</p>
          <p className="text-xs text-slate-500">{n.resumen ? n.resumen.slice(0, 80) + (n.resumen.length > 80 ? '...' : '') : 'Sin resumen'}</p>
        </div>
      </div>
    )},
    { header: 'Estado', accessor: (n) => (
      <span className={`inline-flex px-2.5 py-0.5 rounded-full text-[10px] font-black uppercase tracking-widest ${ESTADO_BADGE[n.estado] || 'bg-slate-700/50 text-slate-300 border border-slate-600'}`}>{n.estado}</span>
    )},
    { header: 'Fecha Evento', accessor: (n) => (
      <span className="text-sm text-slate-300">{n.fechaEvento ? new Date(n.fechaEvento).toLocaleDateString('es-BO') : '-'}</span>
    )},
    { header: 'Creado', accessor: (n) => (
      <span className="text-sm text-slate-400">{new Date(n.createdAt).toLocaleDateString('es-BO')}</span>
    )},
    { header: 'Acciones', className: 'text-right', accessor: (n) => (
      <div className="flex justify-end gap-2">
        <button onClick={() => navigate(`/noticias/editar/${n.id}`)} className="p-2 text-blue-400 hover:bg-blue-500/10 rounded-lg transition-colors border border-transparent hover:border-blue-500/20" title="Editar"><Edit size={18} /></button>
        <button onClick={() => { setItemToDelete({ id: n.id, titulo: n.titulo }); setIsConfirmOpen(true); }} className="p-2 text-red-400 hover:bg-red-500/10 rounded-lg transition-colors border border-transparent hover:border-red-500/20" title="Eliminar"><Trash2 size={18} /></button>
      </div>
    )},
  ];

  return (
    <Layout>
      <div className="max-w-6xl mx-auto">
        <div className="flex justify-between items-center mb-8">
          <h1 className="text-3xl font-bold text-slate-100">Noticias</h1>
          <button onClick={() => navigate('/noticias/nueva')} className="bg-green-600 hover:bg-green-700 text-white px-4 py-2 rounded-lg flex items-center gap-2"><Plus size={20} /> Nueva Noticia</button>
        </div>
        <DataTable columns={columns} data={pagedData?.items ?? []} isLoading={isLoading} isError={isError} errorMessage="Error al cargar noticias" emptyMessage="No hay noticias disponibles" keyExtractor={(n) => n.id} totalPages={pagedData?.metadata.totalPages} currentPage={pagedData?.metadata.currentPage} onPageChange={handlePageChange} />
        <div className="mt-4 text-sm text-slate-400">{pagedData && `${pagedData.metadata.totalCount} registros`}</div>
        <ConfirmDialog isOpen={isConfirmOpen} title="Eliminar Noticia" message={`¿Estás seguro de eliminar '${itemToDelete?.titulo}'?`} confirmLabel="Eliminar" onConfirm={confirmDelete} onCancel={() => setIsConfirmOpen(false)} />
      </div>
    </Layout>
  );
}
