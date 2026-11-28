import { useState } from 'react';
import { useNavigate, useSearchParams } from 'react-router-dom';
import { Layout } from '../components/Layout';
import { Plus, Edit, Trash2, FileText } from 'lucide-react';
import type { DatoUtil } from '../types';
import { ConfirmDialog } from '../components/shared/ConfirmDialog';
import { DataTable, type ColumnDef } from '../components/ui/DataTable';
import { useDatosUtiles, useDeleteDatoUtil } from '../hooks/queries/useDatosUtiles';
import { toast } from 'sonner';

export function DatosUtilesList() {
  const navigate = useNavigate();
  const [searchParams, setSearchParams] = useSearchParams();
  const page = parseInt(searchParams.get('page') || '1');
  const pageSize = parseInt(searchParams.get('pageSize') || '10');
  const { data: pagedData, isLoading, isError } = useDatosUtiles({ page, pageSize });
  const deleteMutation = useDeleteDatoUtil();
  const [isConfirmOpen, setIsConfirmOpen] = useState(false);
  const [itemToDelete, setItemToDelete] = useState<{ id: string; nombre: string } | null>(null);

  const handlePageChange = (newPage: number) => setSearchParams({ page: String(newPage), pageSize: String(pageSize) });

  const confirmDelete = async () => {
    if (!itemToDelete) return;
    try { await deleteMutation.mutateAsync(itemToDelete.id); toast.success('Dato útil eliminado'); setIsConfirmOpen(false); setItemToDelete(null); }
    catch (err: any) { toast.error(err?.response?.data?.message || err?.message || 'Error'); }
  };

  const columns: ColumnDef<DatoUtil>[] = [
    { header: 'Icono', accessor: (d) => <span className="text-2xl">{d.icono || '📍'}</span> },
    { header: 'Título', accessor: (d) => (
      <div className="flex items-center gap-3">
        <div className="p-2 bg-orange-500/10 rounded-lg text-orange-400"><FileText size={20} /></div>
        <div><p className="font-bold text-slate-100">{d.titulo}</p><p className="text-xs text-slate-400">{d.descripcion || 'Sin descripción'}</p></div>
      </div>
    )},
    { header: 'Categoría', accessor: (d) => <span className="bg-orange-500/10 text-orange-400 px-2 py-1 rounded text-[10px] font-black uppercase border border-orange-500/20">{d.categoria || 'General'}</span> },
    { header: 'Orden', accessor: (d) => <span className="bg-slate-600 text-slate-200 px-2 py-1 rounded text-sm font-bold">{d.ordenDisplay}</span> },
    { header: 'Valor', accessor: (d) => <span className="text-sm font-mono text-slate-300 bg-slate-700/30">{d.valor || '-'}</span> },
    { header: 'Estado', accessor: (d) => (
      <span className={`inline-flex px-2.5 py-0.5 rounded-full text-[10px] font-black uppercase tracking-widest ${d.esActivo ? 'bg-emerald-500/10 text-emerald-400 border border-emerald-500/20' : 'bg-red-500/10 text-red-400 border border-red-500/20'}`}>{d.esActivo ? 'Activo' : 'Inactivo'}</span>
    )},
    { header: 'Acciones', className: 'text-right', accessor: (d) => (
      <div className="flex justify-end gap-2">
        <button onClick={() => navigate(`/datosutiles/editar/${d.id}`)} className="p-2 text-blue-400 hover:bg-blue-500/10 rounded-lg transition-colors border border-transparent hover:border-blue-500/20" title="Editar"><Edit size={18} /></button>
        <button onClick={() => { setItemToDelete({ id: d.id, nombre: d.titulo }); setIsConfirmOpen(true); }} className="p-2 text-red-400 hover:bg-red-500/10 rounded-lg transition-colors border border-transparent hover:border-red-500/20" title="Eliminar"><Trash2 size={18} /></button>
      </div>
    )},
  ];

  return (
    <Layout>
      <div className="max-w-6xl mx-auto">
        <div className="flex justify-between items-center mb-8">
          <h1 className="text-3xl font-bold text-slate-100">Datos Útiles</h1>
          <button onClick={() => navigate('/datosutiles/nuevo')} className="bg-green-600 hover:bg-green-700 text-white px-4 py-2 rounded-lg flex items-center gap-2"><Plus size={20} /> Nuevo Dato</button>
        </div>
        <DataTable columns={columns} data={pagedData?.items ?? []} isLoading={isLoading} isError={isError} errorMessage="Error al cargar datos útiles" emptyMessage="No hay datos útiles disponibles" keyExtractor={(d) => d.id} totalPages={pagedData?.metadata.totalPages} currentPage={pagedData?.metadata.currentPage} onPageChange={handlePageChange} />
        <div className="mt-4 text-sm text-slate-400">{pagedData && `${pagedData.metadata.totalCount} registros`}</div>
        <ConfirmDialog isOpen={isConfirmOpen} title="Eliminar Dato Útil" message={`¿Estás seguro de eliminar '${itemToDelete?.nombre}'?`} confirmLabel="Eliminar" onConfirm={confirmDelete} onCancel={() => setIsConfirmOpen(false)} />
      </div>
    </Layout>
  );
}
