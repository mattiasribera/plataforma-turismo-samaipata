import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { Layout } from '../components/Layout';
import { Plus, Edit, Trash2, MapPin, GitMerge } from 'lucide-react';
import type { Ubicacion } from '../types';
import { ConfirmDialog } from '../components/shared/ConfirmDialog';
import { UbicacionMergeDialog } from '../components/UbicacionMergeDialog';
import { DataTable, type ColumnDef } from '../components/ui/DataTable';
import { useUbicaciones, useDeleteUbicacion } from '../hooks/queries/useUbicaciones';
import { toast } from 'sonner';

export function UbicacionesList() {
  const navigate = useNavigate();
  const { data: ubicaciones = [], isLoading, isError } = useUbicaciones();
  const deleteMutation = useDeleteUbicacion();

  const [isConfirmOpen, setIsConfirmOpen] = useState(false);
  const [itemToDelete, setItemToDelete] = useState<{ id: string; nombre: string } | null>(null);
  const [isMergeOpen, setIsMergeOpen] = useState(false);
  const [itemToMerge, setItemToMerge] = useState<{ id: string; nombre: string } | null>(null);
  const [merging, setMerging] = useState(false);

  const confirmDelete = async () => {
    if (!itemToDelete) return;
    try {
      await deleteMutation.mutateAsync(itemToDelete.id);
      setIsConfirmOpen(false); setItemToDelete(null);
      toast.success('Ubicación eliminada correctamente');
    } catch (err: unknown) {
      const msg = err instanceof Error && 'response' in err
        ? (err as { response?: { data?: { message?: string } } }).response?.data?.message || err.message
        : String(err);
      if (msg.includes('DEPENDENCIES_EXIST')) {
        toast.error('No se puede eliminar: tiene atractivos o servicios asociados. Usa "Fusionar" primero.');
      } else {
        toast.error(msg || 'Error al eliminar');
      }
      setIsConfirmOpen(false);
    }
  };

  const confirmMerge = async (targetId: string) => {
    if (!itemToMerge) return;
    setMerging(true);
    try {
      const api = (await import('../services/api-client')).api;
      await api.ubicaciones.mover(itemToMerge.id, targetId);
      await deleteMutation.mutateAsync(itemToMerge.id);
      setIsMergeOpen(false); setItemToMerge(null);
      toast.success('Ubicación fusionada y eliminada');
    } catch (err: unknown) {
      const errMsg = err instanceof Error && 'response' in err ? (err as { response?: { data?: { message?: string } } }).response?.data?.message || err.message : String(err);
      toast.error(errMsg || 'Error al fusionar');
    }
  }

  const columns: ColumnDef<Ubicacion>[] = [
    { header: 'Nombre', accessor: (u) => (
      <div className="flex items-center gap-3"><MapPin className="text-purple-400" size={20} /><p className="font-medium text-slate-100">{u.nombre}</p></div>
    )},
    { header: 'Dirección', accessor: (u) => <span className="text-sm text-slate-400">{u.direccion || 'No especificada'}</span> },
    { header: 'Coordenadas', accessor: (u) => <span className="text-sm text-slate-500 font-mono">{u.latitud}, {u.longitud}</span> },
    { header: 'Acciones', className: 'text-right', accessor: (u) => (
      <div className="flex justify-end gap-1">
        <button onClick={() => navigate(`/ubicaciones/editar/${u.id}`)} className="p-2 text-blue-400 hover:bg-blue-500/10 rounded-lg transition-colors border border-transparent hover:border-blue-500/20" title="Editar"><Edit size={18} /></button>
        <button onClick={() => { setItemToMerge({ id: u.id, nombre: u.nombre }); setIsMergeOpen(true); }} className="p-2 text-purple-400 hover:bg-purple-500/10 rounded-lg transition-colors border border-transparent hover:border-purple-500/20" title="Fusionar"><GitMerge size={18} /></button>
        <button onClick={() => { setItemToDelete({ id: u.id, nombre: u.nombre }); setIsConfirmOpen(true); }} className="p-2 text-red-400 hover:bg-red-500/10 rounded-lg transition-colors border border-transparent hover:border-red-500/20" title="Eliminar"><Trash2 size={18} /></button>
      </div>
    )},
  ];

  return (
    <Layout>
      <div className="max-w-6xl mx-auto">
        <div className="flex justify-between items-center mb-8">
          <h1 className="text-3xl font-bold text-slate-100">Ubicaciones Geográficas</h1>
          <button onClick={() => navigate('/ubicaciones/nueva')} className="bg-green-600 hover:bg-green-700 text-white px-4 py-2 rounded-lg flex items-center gap-2"><Plus size={20} /> Nueva Ubicación</button>
        </div>
        <DataTable columns={columns} data={ubicaciones} isLoading={isLoading} isError={isError} errorMessage="Error al cargar ubicaciones" emptyMessage="No hay ubicaciones registradas" keyExtractor={(u) => u.id} />
        <div className="mt-4 text-sm text-slate-400">Total de ubicaciones: {ubicaciones.length}</div>
        <ConfirmDialog isOpen={isConfirmOpen} title="Eliminar Ubicación" message={`¿Estás seguro de eliminar '${itemToDelete?.nombre}'?`} confirmLabel="Eliminar" onConfirm={confirmDelete} onCancel={() => setIsConfirmOpen(false)} />
        <UbicacionMergeDialog isOpen={isMergeOpen} ubicacionSource={itemToMerge} ubicaciones={ubicaciones} onMerge={confirmMerge} onCancel={() => setIsMergeOpen(false)} isLoading={merging} />
      </div>
    </Layout>
  );
}
