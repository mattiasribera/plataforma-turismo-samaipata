import { useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { Layout } from '../components/Layout';
import { ConfirmDialog } from '../components/shared/ConfirmDialog';
import {
  Star,
  Eye,
  EyeOff,
  ChevronLeft,
  ChevronRight,
  Loader2,
  MessageSquare,
  MapPin,
  CheckCircle2,
  XCircle,
  Filter,
  Trash2,
} from 'lucide-react';
import type { ResenaAdmin } from '../types';
import { toast } from 'sonner';
import { useResenas, useToggleResena, useDeleteResena } from '../hooks/queries/useResenas';

function formatDate(dateStr: string) {
  return new Date(dateStr).toLocaleDateString('es-ES', {
    year: 'numeric',
    month: 'short',
    day: 'numeric',
  });
}

export function ModeracionResenas() {
  const [searchParams, setSearchParams] = useSearchParams();
  const [resenaToDelete, setResenaToDelete] = useState<ResenaAdmin | null>(null);
  const page = parseInt(searchParams.get('page') || '1');
  const pageSize = 15;
  const estadoFilter = searchParams.get('estado') || 'todas';

  const { data, isLoading: loading, isError } = useResenas(page, estadoFilter);
  const toggleResena = useToggleResena();
  const deleteResenaMut = useDeleteResena();
  const [toggling, setToggling] = useState<Set<string>>(new Set());
  const [deleting, setDeleting] = useState<Set<string>>(new Set());

  const handleToggle = async (resena: ResenaAdmin) => {
    const newStatus = !resena.esAprobada;
    setToggling((prev) => new Set(prev).add(resena.id));
    try {
      await toggleResena.mutateAsync({ id: resena.id, aprobada: newStatus });
      toast.success(newStatus ? 'Reseña aprobada' : 'Reseña ocultada');
    } catch {
      toast.error('Error al actualizar');
    } finally {
      setToggling((prev) => {
        const next = new Set(prev);
        next.delete(resena.id);
        return next;
      });
    }
  };

  const handleDelete = async (resena: ResenaAdmin) => {
    setResenaToDelete(null);
    setDeleting((prev) => new Set(prev).add(resena.id));
    try {
      await deleteResenaMut.mutateAsync(resena.id);
      toast.success('Reseña eliminada');
    } catch {
      toast.error('Error al eliminar');
    } finally {
      setDeleting((prev) => {
        const next = new Set(prev);
        next.delete(resena.id);
        return next;
      });
    }
  };

  const handleFilterChange = (estado: string) => {
    const params = new URLSearchParams();
    params.set('page', '1');
    if (estado !== 'todas') params.set('estado', estado);
    setSearchParams(params);
  };

  return (
    <Layout>
      <div className="max-w-7xl mx-auto">
        {/* Header */}
        <div className="flex flex-col sm:flex-row justify-between items-start sm:items-center gap-4 mb-8">
          <div>
            <h1 className="text-3xl font-bold text-slate-100 flex items-center gap-3">
              <MessageSquare className="w-8 h-8 text-emerald-400" />
              Moderación de Reseñas
            </h1>
            <p className="text-slate-400 mt-1">
              {data?.metadata.totalCount ?? 0} reseñas en total
            </p>
          </div>

          {/* Filter Pills */}
          <div className="flex items-center gap-2 bg-slate-800 rounded-lg p-1">
            <Filter className="w-4 h-4 text-slate-500 ml-2" />
            {[
              { key: 'todas', label: 'Todas' },
              { key: 'aprobada', label: 'Aprobadas' },
              { key: 'oculta', label: 'Ocultas' },
            ].map((f) => (
              <button
                key={f.key}
                onClick={() => handleFilterChange(f.key)}
                className={`px-3 py-1.5 rounded-md text-sm font-medium transition-colors ${
                  estadoFilter === f.key
                    ? 'bg-emerald-600 text-white'
                    : 'text-slate-400 hover:text-slate-200 hover:bg-slate-700'
                }`}
              >
                {f.label}
              </button>
            ))}
          </div>
        </div>

        {/* Table */}
        <div className="bg-slate-800 rounded-xl shadow-md overflow-hidden">
          {loading ? (
            <div className="flex items-center justify-center py-20">
              <Loader2 className="w-8 h-8 animate-spin text-emerald-400" />
              <span className="ml-3 text-slate-400">Cargando reseñas...</span>
            </div>
          ) : !data || data.items.length === 0 ? (
            <div className="text-center py-20">
              <MessageSquare className="w-12 h-12 mx-auto text-slate-600 mb-3" />
              <p className="text-slate-400 text-lg">No hay reseñas para mostrar</p>
            </div>
          ) : (
            <>
              <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
                  {data.items.map((resena) => (
                    <div
                      key={resena.id}
                      className={`bg-slate-800 rounded-xl border p-4 transition-all ${
                        resena.esAprobada 
                          ? 'border-slate-700 hover:border-emerald-500/50' 
                          : 'border-red-500/20 opacity-70'
                      }`}
                    >
                      {/* Header: Autor + Rating */}
                      <div className="flex items-start justify-between mb-3">
                        <div className="flex-1 min-w-0">
                          <div className="flex items-center gap-2">
                            <span className="font-medium text-slate-200 truncate">
                              {resena.nombreAutor}
                            </span>
                            {resena.paisOrigen && (
                              <span className="text-xs text-slate-500">
                                🇧🇴 {resena.paisOrigen}
                              </span>
                            )}
                          </div>
                          <div className="text-xs text-slate-500 mt-1">
                            {formatDate(resena.fechaResena)}
                          </div>
                        </div>
                        <div className="flex items-center gap-0.5 shrink-0">
                          {[1, 2, 3, 4, 5].map((star) => (
                            <Star
                              key={star}
                              className={`w-4 h-4 ${
                                star <= resena.puntuacion
                                  ? 'fill-amber-400 text-amber-400'
                                  : 'text-slate-600'
                              }`}
                            />
                          ))}
                        </div>
                      </div>

                      {/* Atractivo */}
                      <div className="flex items-center gap-1.5 text-sm text-slate-400 mb-3">
                        <MapPin className="w-3.5 h-3.5 text-emerald-400 shrink-0" />
                        <span className="truncate">
                          {resena.nombreAtractivo}
                        </span>
                      </div>

                      {/* Comentario */}
                      <p className="text-sm text-slate-300 leading-relaxed mb-4 line-clamp-3">
                        {resena.comentario}
                      </p>

                      {/* Footer: Estado + Acciones */}
                      <div className="flex items-center justify-between pt-3 border-t border-slate-700">
                        {resena.esAprobada ? (
                          <span className="inline-flex items-center gap-1 px-2.5 py-1 rounded-full text-xs font-medium bg-emerald-500/10 text-emerald-400 border border-emerald-500/20">
                            <CheckCircle2 className="w-3 h-3" />
                            Aprobada
                          </span>
                        ) : (
                          <span className="inline-flex items-center gap-1 px-2.5 py-1 rounded-full text-xs font-medium bg-red-500/10 text-red-400 border border-red-500/20">
                            <XCircle className="w-3 h-3" />
                            Oculta
                          </span>
                        )}
                        <div className="flex items-center gap-1.5">
                          <button
                            onClick={() => handleToggle(resena)}
                            disabled={toggling.has(resena.id) || deleting.has(resena.id)}
                            className={`inline-flex items-center gap-1 px-2.5 py-1 rounded-lg text-xs font-medium transition-all ${
                              resena.esAprobada
                                ? 'bg-red-500/10 text-red-400 hover:bg-red-500/20 border border-red-500/20'
                                : 'bg-emerald-500/10 text-emerald-400 hover:bg-emerald-500/20 border border-emerald-500/20'
                            } disabled:opacity-50 disabled:cursor-not-allowed`}
                          >
                            {toggling.has(resena.id) ? (
                              <Loader2 className="w-3 h-3 animate-spin" />
                            ) : resena.esAprobada ? (
                              <EyeOff className="w-3 h-3" />
                            ) : (
                              <Eye className="w-3 h-3" />
                            )}
                          </button>
                          <button
                            onClick={() => setResenaToDelete(resena)}
                            disabled={deleting.has(resena.id) || toggling.has(resena.id)}
                            className="inline-flex items-center gap-1 px-2.5 py-1 rounded-lg text-xs font-medium bg-red-600/10 text-red-400 hover:bg-red-600/20 border border-red-600/20 transition-all disabled:opacity-50 disabled:cursor-not-allowed"
                          >
                            {deleting.has(resena.id) ? (
                              <Loader2 className="w-3 h-3 animate-spin" />
                            ) : (
                              <Trash2 className="w-3 h-3" />
                            )}
                          </button>
                        </div>
                      </div>
                    </div>
                  ))}
                </div>

              {/* Pagination */}
              {data.metadata.totalPages > 1 && (
                <div className="bg-slate-700 px-6 py-4 border-t border-slate-600 flex items-center justify-between">
                  <p className="text-sm text-slate-400">
                    Página {data.metadata.currentPage} de {data.metadata.totalPages}{' '}
                    ({data.metadata.totalCount} reseñas)
                  </p>
                  <div className="flex items-center gap-2">
                    <button
                      onClick={() =>
                        setSearchParams({
                          page: (data.metadata.currentPage - 1).toString(),
                          ...(estadoFilter !== 'todas' ? { estado: estadoFilter } : {}),
                        })
                      }
                      disabled={!data.metadata.hasPrevious}
                      className="p-2 rounded-lg bg-slate-600 hover:bg-slate-500 disabled:opacity-30 disabled:cursor-not-allowed transition-colors"
                    >
                      <ChevronLeft className="w-4 h-4 text-slate-300" />
                    </button>
                    <button
                      onClick={() =>
                        setSearchParams({
                          page: (data.metadata.currentPage + 1).toString(),
                          ...(estadoFilter !== 'todas' ? { estado: estadoFilter } : {}),
                        })
                      }
                      disabled={!data.metadata.hasNext}
                      className="p-2 rounded-lg bg-slate-600 hover:bg-slate-500 disabled:opacity-30 disabled:cursor-not-allowed transition-colors"
                    >
                      <ChevronRight className="w-4 h-4 text-slate-300" />
                    </button>
                  </div>
                </div>
              )}
            </>
          )}
        </div>
      </div>
      <ConfirmDialog
        isOpen={resenaToDelete !== null}
        title="Eliminar reseña"
        message={`¿Eliminar permanentemente la reseña de "${resenaToDelete?.nombreAutor ?? ''}"? Esta acción no se puede deshacer.`}
        confirmLabel="Eliminar"
        onConfirm={() => { if (resenaToDelete) void handleDelete(resenaToDelete); }}
        onCancel={() => setResenaToDelete(null)}
      />
    </Layout>
  );
}
