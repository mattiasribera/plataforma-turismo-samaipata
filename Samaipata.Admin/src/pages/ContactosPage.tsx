import { useState, useEffect } from 'react';
import { Layout } from '../components/Layout';
import { ConfirmDialog } from '../components/shared/ConfirmDialog';
import { toast } from 'sonner';
import {
  Users, Mail, Phone, MessageSquare, Search, Trash2, Calendar,
} from 'lucide-react';
import { DataTable, type ColumnDef } from '../components/ui/DataTable';
import { useContactos, useDeleteContacto, type ContactoItem } from '../hooks/queries/useContactos';

export function ContactosPage() {
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState('');
  const [debouncedSearch, setDebouncedSearch] = useState('');
  const pageSize = 20;
  const { data, isLoading, isError } = useContactos(page, pageSize, debouncedSearch || undefined);
  const deleteMutation = useDeleteContacto();
  const [contactoToDelete, setContactoToDelete] = useState<ContactoItem | null>(null);
  const contactos = data?.data ?? [];
  const total = data?.total ?? 0;
  const totalPages = Math.ceil(total / pageSize);

  useEffect(() => {
    const timer = setTimeout(() => setDebouncedSearch(search), 400);
    return () => clearTimeout(timer);
  }, [search]);

  const confirmDelete = async () => {
    if (!contactoToDelete) return;
    const id = contactoToDelete.id;
    setContactoToDelete(null);
    try {
      await deleteMutation.mutateAsync(id);
      toast.success('Contacto eliminado');
    } catch {
      toast.error('Error eliminando');
    }
  };

  const columns: ColumnDef<ContactoItem>[] = [
    { header: 'Nombre', accessor: (c) => (
      <div className="flex items-center gap-2"><Users className="w-3.5 h-3.5 text-slate-500" /><span className="text-slate-200 font-medium">{c.nombre}</span></div>
    )},
    { header: 'Email', accessor: (c) => (
      <div className="flex items-center gap-1.5 text-slate-300"><Mail className="w-3 h-3 text-slate-500" />{c.email}</div>
    )},
    { header: 'Teléfono', accessor: (c) => c.telefono ? (
      <div className="flex items-center gap-1.5 text-slate-300"><Phone className="w-3 h-3 text-slate-500" />{c.telefono}</div>
    ) : <span className="text-slate-600">—</span>},
    { header: 'Mensaje', accessor: (c) => c.mensaje ? (
      <span className="text-sm text-slate-400 truncate max-w-[200px] block">{c.mensaje}</span>
    ) : <span className="text-slate-600">—</span>},
    { header: 'Fecha', accessor: (c) => <span className="text-xs text-slate-500">{new Date(c.fecha).toLocaleDateString('es-BO')}</span>},
    { header: 'Acciones', className: 'text-right', accessor: (c) => (
      <button onClick={() => setContactoToDelete(c)} className="p-1.5 rounded-lg hover:bg-red-500/10 text-slate-500 hover:text-red-400 transition-colors" title="Eliminar"><Trash2 className="w-3.5 h-3.5" /></button>
    )},
  ];

  return (
    <Layout>
      <div className="max-w-7xl mx-auto space-y-6">
        <div className="flex items-start justify-between">
          <div>
            <h1 className="text-2xl font-bold text-slate-100 flex items-center gap-3"><Users className="w-7 h-7 text-emerald-400" />Contactos</h1>
            <p className="text-sm text-slate-400 mt-1">Personas interesadas en Samaipata — {total} total</p>
          </div>
        </div>

        <div className="relative">
          <Search className="absolute left-3 top-1/2 -translate-y-1/2 w-4 h-4 text-slate-500" />
          <input type="text" value={search} onChange={e => { setSearch(e.target.value); setPage(1); }} placeholder="Buscar por nombre o email..." className="w-full pl-10 pr-4 py-2.5 bg-slate-800 border border-slate-700 rounded-xl text-sm text-slate-200 placeholder:text-slate-500 focus:outline-none focus:ring-2 focus:ring-emerald-500/50 focus:border-emerald-500" />
        </div>

        <DataTable columns={columns} data={contactos} isLoading={isLoading} isError={isError} errorMessage="Error cargando contactos" emptyMessage="No hay contactos registrados" keyExtractor={(c) => c.id} totalPages={totalPages} currentPage={page} onPageChange={setPage} />
      </div>
      <ConfirmDialog
        isOpen={contactoToDelete !== null}
        title="Eliminar contacto"
        message={`¿Eliminar el contacto de "${contactoToDelete?.nombre ?? ''}"? Esta acción no se puede deshacer.`}
        confirmLabel="Eliminar"
        onConfirm={() => void confirmDelete()}
        onCancel={() => setContactoToDelete(null)}
      />
    </Layout>
  );
}
