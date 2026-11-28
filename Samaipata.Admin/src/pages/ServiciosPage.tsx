import { useState } from 'react';
import { useNavigate, useSearchParams } from 'react-router-dom';
import { Layout } from '../components/Layout';
import { Plus, Edit, Trash2, Store } from 'lucide-react';
import type { Servicio } from '../types';
import { ConfirmDialog } from '../components/shared/ConfirmDialog';
import { DataTable, type ColumnDef } from '../components/ui/DataTable';
import { useServicios, useDeleteServicio } from '../hooks/queries/useServicios';
import { toast } from 'sonner';

export function ServiciosPage() {
  const navigate = useNavigate();
  const [searchParams, setSearchParams] = useSearchParams();
  const page = parseInt(searchParams.get('page') || '1');
  const pageSize = parseInt(searchParams.get('pageSize') || '10');
  const { data: pagedData, isLoading, isError } = useServicios({ page, pageSize });
  const deleteMutation = useDeleteServicio();
  const [isConfirmOpen, setIsConfirmOpen] = useState(false);
  const [itemToDelete, setItemToDelete] = useState<{ id: string; nombre: string } | null>(null);

  const handlePageChange = (newPage: number) => setSearchParams({ page: String(newPage), pageSize: String(pageSize) });

  const confirmDelete = async () => {
    if (!itemToDelete) return;
    try { await deleteMutation.mutateAsync(itemToDelete.id); toast.success('Servicio eliminado correctamente'); setIsConfirmOpen(false); setItemToDelete(null); }
    catch (err: unknown) { const errMsg = err instanceof Error && 'response' in err ? (err as { response?: { data?: { message?: string } } }).response?.data?.message || err.message : String(err); toast.error(errMsg || 'Error al eliminar'); }
  };

  const columns: ColumnDef<Servicio>[] = [
    { header: 'Nombre', accessor: (s) => (
      <div className="flex items-center gap-3">
        <div className="p-2 bg-blue-500/10 rounded-lg text-blue-400"><Store size={20} /></div>
        <div><p className="font-bold text-slate-100">{s.nombre}</p><p className="text-xs text-slate-400">{s.direccion || s.ubicacion?.nombre || 'Sin ubicación'}</p></div>
      </div>
    )},
    { header: 'Categoría', accessor: (s) => (
      <div className="flex flex-col"><span className="text-sm text-slate-100 font-medium">{s.categoriaNombre || s.categoria?.nombre || '-'}</span><span className="text-[10px] text-gray-400 font-bold uppercase">{s.subcategoria || 'General'}</span></div>
    )},
    { header: 'Precio', accessor: (s) => {
      if (!s.precioDesde && !s.precioHasta) return <span className="text-sm text-slate-300">Consultar</span>;
      const m = s.moneda || 'BOB';
      return <span className="text-sm text-slate-300 font-bold">{s.precioDesde && s.precioHasta ? `${m} ${s.precioDesde} - ${s.precioHasta}` : `${m} ${s.precioDesde || s.precioHasta}`}</span>;
    }},
    { header: 'Estado', accessor: (s) => (
      <span className={`inline-flex px-2.5 py-0.5 rounded-full text-[10px] font-black uppercase tracking-widest ${s.esActivo ? 'bg-emerald-500/10 text-emerald-400 border border-emerald-500/20' : 'bg-red-500/10 text-red-400 border border-red-500/20'}`}>{s.esActivo ? 'Activo' : 'Inactivo'}</span>
    )},
    { header: 'Acciones', className: 'text-right', accessor: (s) => (
      <div className="flex justify-end gap-2">
        <button onClick={() => navigate(`/servicios/editar/${s.id}`)} className="p-2 text-blue-400 hover:bg-blue-500/10 rounded-lg transition-colors border border-transparent hover:border-blue-500/20" title="Editar"><Edit size={18} /></button>
        <button onClick={() => { setItemToDelete({ id: s.id, nombre: s.nombre }); setIsConfirmOpen(true); }} className="p-2 text-red-400 hover:bg-red-500/10 rounded-lg transition-colors border border-transparent hover:border-red-500/20" title="Eliminar"><Trash2 size={18} /></button>
      </div>
    )},
  ];

  return (
    <Layout>
      <div className="max-w-6xl mx-auto">
        <div className="flex justify-between items-center mb-8">
          <h1 className="text-3xl font-bold text-slate-100">Servicios Locales</h1>
          <button onClick={() => navigate('/servicios/nuevo')} className="bg-green-600 hover:bg-green-700 text-white px-4 py-2 rounded-lg flex items-center gap-2"><Plus size={20} /> Nuevo Servicio</button>
        </div>
        <DataTable columns={columns} data={pagedData?.items ?? []} isLoading={isLoading} isError={isError} errorMessage="Error al cargar servicios" emptyMessage="No hay servicios disponibles" keyExtractor={(s) => s.id} totalPages={pagedData?.metadata.totalPages} currentPage={pagedData?.metadata.currentPage} onPageChange={handlePageChange} />
        <div className="mt-4 text-sm text-slate-400">{pagedData && `${pagedData.metadata.totalCount} registros`}</div>
        <ConfirmDialog isOpen={isConfirmOpen} title="Eliminar Servicio" message={`¿Estás seguro de que deseas eliminar '${itemToDelete?.nombre}'?`} confirmLabel="Eliminar" onConfirm={confirmDelete} onCancel={() => setIsConfirmOpen(false)} />
      </div>
    </Layout>
  );
}
