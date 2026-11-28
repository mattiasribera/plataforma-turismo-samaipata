import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { Layout } from '../components/Layout';
import { Plus, Edit, Trash2, Route } from 'lucide-react';
import type { Itinerario } from '../types';
import { ConfirmDialog } from '../components/shared/ConfirmDialog';
import { DataTable, type ColumnDef } from '../components/ui/DataTable';
import { useItinerarios, useDeleteItinerario } from '../hooks/queries/useItinerarios';
import { toast } from 'sonner';
import { useAuthStore } from '../lib/api/useAuthStore';

const ITEMS_PER_PAGE = 10;

function getErrorMsg(err: unknown, fallback: string): string {
  if (err instanceof Error) return err.message;
  if (typeof err === 'object' && err !== null) {
    const withResp = err as { response?: { data?: { message?: string } }; message?: string };
    return withResp.response?.data?.message || withResp.message || fallback;
  }
  return fallback;
}

const DIFICULTAD_COLORS: Record<string, string> = {
  Fácil: 'bg-emerald-500/10 text-emerald-400 border-emerald-500/30',
  Media: 'bg-amber-500/10 text-amber-400 border-amber-500/30',
  Difícil: 'bg-red-500/10 text-red-400 border-red-500/30',
  Experto: 'bg-purple-500/10 text-purple-400 border-purple-500/30',
};

export function ItinerariosList() {
  const navigate = useNavigate();
  const userRole = useAuthStore.getState().user?.rol;
  const canDelete = userRole === 'SuperAdmin' || userRole === 'Editor';

  const [currentPage, setCurrentPage] = useState(1);
  const { data: pagedResult, isLoading, isError } = useItinerarios(currentPage, ITEMS_PER_PAGE);
  const deleteMutation = useDeleteItinerario();
  const [isConfirmOpen, setIsConfirmOpen] = useState(false);
  const [itemToDelete, setItemToDelete] = useState<{ id: string; titulo: string } | null>(null);

  const itinerarios = pagedResult?.items ?? [];
  const totalPages = pagedResult?.metadata?.totalPages ?? 1;
  const totalCount = pagedResult?.metadata?.totalCount ?? 0;

  const confirmDelete = async () => {
    if (!itemToDelete) return;
    try {
      await deleteMutation.mutateAsync(itemToDelete.id);
      toast.success('Itinerario eliminado correctamente');
      setIsConfirmOpen(false);
      setItemToDelete(null);
    } catch (err: unknown) {
      toast.error(getErrorMsg(err, 'Error al eliminar'));
    }
  };

  const columns: ColumnDef<Itinerario>[] = [
    { header: 'Título', accessor: (i) => (
      <div className="flex items-center gap-3">
        <div className="p-2 bg-emerald-500/10 rounded-lg text-emerald-400">
          <Route size={20} />
        </div>
        <div>
          <p className="font-bold text-slate-100">{i.titulo}</p>
          <p className="text-xs text-slate-500 font-mono">/{i.slug}</p>
        </div>
      </div>
    )},
    { header: 'Dificultad', accessor: (i) => (
      <span className={`inline-flex px-2.5 py-0.5 rounded-full text-[11px] font-bold uppercase tracking-wider border ${DIFICULTAD_COLORS[i.dificultad ?? ''] || 'bg-slate-700/50 text-slate-300 border-slate-600'}`}>
        {i.dificultad || '—'}
      </span>
    )},
    { header: 'Duración', accessor: (i) => {
      const partes: string[] = [];
      if (i.duracionDias) partes.push(`${i.duracionDias}d`);
      if (i.duracionHoras) partes.push(`${i.duracionHoras}h`);
      return <span className="text-sm text-slate-300">{partes.join(' ') || '—'}</span>;
    }},
    { header: 'Presupuesto', accessor: (i) => (
      <span className="text-sm text-slate-300">
        {i.presupuestoAproximado != null
          ? `${Number(i.presupuestoAproximado).toLocaleString()} ${i.moneda}`
          : '—'}
      </span>
    )},
    { header: 'Destacado', accessor: (i) => (
      <span className={`inline-flex px-2.5 py-0.5 rounded-full text-[10px] font-black uppercase tracking-widest ${i.esDestacado ? 'bg-amber-500/10 text-amber-400 border border-amber-500/20' : 'bg-slate-700/30 text-slate-500 border border-slate-600/30'}`}>
        {i.esDestacado ? '★ Sí' : 'No'}
      </span>
    )},
    { header: 'Activo', accessor: (i) => (
      <span className={`inline-flex px-2.5 py-0.5 rounded-full text-[10px] font-black uppercase tracking-widest ${i.esActivo ? 'bg-emerald-500/10 text-emerald-400 border border-emerald-500/20' : 'bg-red-500/10 text-red-400 border border-red-500/20'}`}>
        {i.esActivo ? 'Activo' : 'Inactivo'}
      </span>
    )},
    { header: 'Acciones', className: 'text-right', accessor: (i) => (
      <div className="flex justify-end gap-2">
        <button
          onClick={() => navigate(`/itinerarios/editar/${i.id}`)}
          className="p-2 text-blue-400 hover:bg-blue-500/10 rounded-lg transition-colors border border-transparent hover:border-blue-500/20"
          title="Editar"
        >
          <Edit size={18} />
        </button>
        {canDelete && (
          <button
            onClick={() => { setItemToDelete({ id: i.id, titulo: i.titulo }); setIsConfirmOpen(true); }}
            className="p-2 text-red-400 hover:bg-red-500/10 rounded-lg transition-colors border border-transparent hover:border-red-500/20"
            title="Eliminar"
          >
            <Trash2 size={18} />
          </button>
        )}
      </div>
    )},
  ];

  return (
    <Layout>
      <div className="max-w-6xl mx-auto">
        <div className="flex justify-between items-center mb-8">
          <h1 className="text-3xl font-bold text-slate-100">Itinerarios Turísticos</h1>
          <button
            onClick={() => navigate('/itinerarios/nuevo')}
            className="bg-emerald-600 hover:bg-emerald-700 text-white px-4 py-2 rounded-lg flex items-center gap-2 transition-colors"
          >
            <Plus size={20} /> Nuevo Itinerario
          </button>
        </div>

        <DataTable
          columns={columns}
          data={itinerarios}
          isLoading={isLoading}
          isError={isError}
          errorMessage="Error al cargar itinerarios"
          emptyMessage="No hay itinerarios disponibles"
          keyExtractor={(i) => i.id}
          totalPages={totalPages}
          currentPage={currentPage}
          onPageChange={setCurrentPage}
        />

        <div className="mt-4 text-sm text-slate-400">
          {totalCount > 0 && `${totalCount} registros`}
        </div>

        <ConfirmDialog
          isOpen={isConfirmOpen}
          title="Eliminar Itinerario"
          message={`¿Estás seguro de que deseas eliminar '${itemToDelete?.titulo}'? Esta acción es reversible (soft delete).`}
          confirmLabel="Eliminar"
          onConfirm={confirmDelete}
          onCancel={() => setIsConfirmOpen(false)}
        />
      </div>
    </Layout>
  );
}
