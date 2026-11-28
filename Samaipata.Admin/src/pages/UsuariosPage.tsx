import { useState } from 'react';
import { Layout } from '../components/Layout';
import { Shield, Pencil, Trash2, Plus, X, Loader2 } from 'lucide-react';
import { userService } from '../services/userService';
import type { Usuario } from '../types';
import { useAuthStore } from '../lib/api/useAuthStore';
import { ConfirmDialog } from '../components/shared/ConfirmDialog';
import { DataTable, type ColumnDef } from '../components/ui/DataTable';
import { useUsuarios, useDeleteUsuario } from '../hooks/queries/useUsuarios';
import { toast } from 'sonner';

const ROLES = ['Viewer', 'Editor', 'SuperAdmin'] as const;
const ROL_STYLES: Record<string, string> = {
  SuperAdmin: 'bg-purple-500/20 text-purple-300 border-purple-500/30',
  Editor: 'bg-blue-500/20 text-blue-300 border-blue-500/30',
  Viewer: 'bg-slate-500/20 text-slate-300 border-slate-500/30',
};

export function UsuariosPage() {
  const { data: usuarios = [], isLoading, isError, refetch } = useUsuarios();
  const deleteMutation = useDeleteUsuario();

  const [isModalOpen, setIsModalOpen] = useState(false);
  const [editingUser, setEditingUser] = useState<Usuario | null>(null);
  const [saving, setSaving] = useState(false);

  const [form, setForm] = useState({
    email: '',
    nombre: '',
    rol: 'Editor' as string,
    esActivo: true,
    password: '',
  });

  const [isConfirmOpen, setIsConfirmOpen] = useState(false);
  const [userToDelete, setUserToDelete] = useState<Usuario | null>(null);

  const { user } = useAuthStore();
  const currentUserEmail = user?.email ?? '';
  const currentUserRol = user?.rol ?? '';
  const isViewer = currentUserRol === 'Viewer';
  const isSuperAdmin = currentUserRol === 'SuperAdmin';

  const openCreate = () => {
    setEditingUser(null);
    setForm({ email: '', nombre: '', rol: 'Editor', esActivo: true, password: '' });
    setIsModalOpen(true);
  };

  const openEdit = (user: Usuario) => {
    setEditingUser(user);
    setForm({
      email: user.email,
      nombre: user.nombre,
      rol: user.rol,
      esActivo: user.esActivo,
      password: '',
    });
    setIsModalOpen(true);
  };

  const closeModal = () => {
    setIsModalOpen(false);
    setEditingUser(null);
  };

  const handleSave = async (e: React.FormEvent) => {
    e.preventDefault();
    setSaving(true);

    try {
      if (editingUser) {
        const updateData: Partial<Usuario> & { nuevaPassword?: string } = {
          nombre: form.nombre,
          rol: form.rol,
          esActivo: form.esActivo,
        };
        if (form.password) updateData.nuevaPassword = form.password;
        await userService.update(editingUser.id, updateData);
        toast.success('Usuario actualizado correctamente');
      } else {
        await userService.create({
          email: form.email,
          nombre: form.nombre,
          rol: form.rol,
          esActivo: form.esActivo,
          password: form.password,
        });
        toast.success('Usuario creado correctamente');
      }
      closeModal();
      refetch();
    } catch (err) {
      toast.error(err.response?.data?.message || 'Error al guardar usuario');
    } finally {
      setSaving(false);
    }
  };

  const columns: ColumnDef<Usuario>[] = [
    { header: 'Nombre', accessor: (user) => {
      const isSelf = user.email === currentUserEmail;
      return (
        <div className="flex items-center gap-3">
          <div className="w-8 h-8 rounded-full bg-emerald-500/20 flex items-center justify-center text-emerald-400 font-semibold text-xs">{user.nombre?.charAt(0)?.toUpperCase()}</div>
          <span className="text-slate-200 font-medium">{user.nombre}{isSelf && <span className="ml-2 text-xs text-slate-500">(tú)</span>}</span>
        </div>
      );
    }},
    { header: 'Email', accessor: (user) => <span className="text-slate-400">{user.email}</span> },
    { header: 'Rol', accessor: (user) => (
      <span className={`px-2 py-1 rounded-lg text-xs font-medium border ${ROL_STYLES[user.rol] || 'bg-slate-500/20 text-slate-300 border-slate-500/30'}`}>{user.rol}</span>
    )},
    { header: 'Último Login', accessor: (user) => (
      <span className="text-slate-400">{user.lastLoginAt ? new Date(user.lastLoginAt).toLocaleDateString('es-BO', { day: '2-digit', month: 'short', year: 'numeric' }) : 'Nunca'}</span>
    )},
    { header: 'Estado', accessor: (user) => (
      <span className={`px-2 py-1 rounded-lg text-xs font-medium ${user.esActivo ? 'bg-emerald-500/20 text-emerald-300' : 'bg-red-500/20 text-red-300'}`}>{user.esActivo ? 'Activo' : 'Inactivo'}</span>
    )},
    ...(!isViewer ? [{
      header: 'Acciones', className: 'text-right' as const, accessor: (user: Usuario) => {
        const isSelf = user.email === currentUserEmail;
        return (
          <div className="flex justify-end gap-2">
            <button onClick={() => openEdit(user)} className="p-2 hover:bg-white/10 rounded-lg text-slate-400 hover:text-white transition-colors" title="Editar"><Pencil size={15} /></button>
            {!isSelf && isSuperAdmin && <button onClick={() => requestDelete(user)} className="p-2 hover:bg-red-500/10 rounded-lg text-slate-400 hover:text-red-400 transition-colors" title="Eliminar"><Trash2 size={15} /></button>}
          </div>
        );
      },
    }] : []),
  ];

  const requestDelete = (user: Usuario) => {
    setUserToDelete(user);
    setIsConfirmOpen(true);
  };

  const confirmDelete = async () => {
    if (!userToDelete) return;
    try {
      await deleteMutation.mutateAsync(userToDelete.id);
      toast.success('Usuario eliminado');
    } catch (err) {
      toast.error(err?.response?.data?.message || 'Error al eliminar usuario');
    } finally {
      setIsConfirmOpen(false);
      setUserToDelete(null);
    }
  };

  return (
    <Layout>
      <div className="mb-6 flex items-center justify-between">
        <div className="flex items-center gap-3">
          <div className="p-2 bg-purple-500/20 rounded-xl">
            <Shield size={20} className="text-purple-400" />
          </div>
          <div>
            <h1 className="text-2xl font-bold text-white">Gestión de Usuarios</h1>
            <p className="text-sm text-slate-400 mt-0.5">
              {usuarios.length} usuario(s) registrado(s)
            </p>
          </div>
        </div>
        {!isViewer && (
          <button
            onClick={openCreate}
            className="flex items-center gap-2 px-4 py-2 bg-emerald-600 hover:bg-emerald-700 text-white rounded-xl transition-colors text-sm font-medium"
          >
            <Plus size={16} />
            Nuevo Usuario
          </button>
        )}
      </div>

      <DataTable
        columns={columns}
        data={usuarios}
        isLoading={isLoading}
        isError={isError}
        errorMessage="Error al cargar usuarios"
        emptyMessage="No hay usuarios registrados"
        keyExtractor={(u) => u.id}
      />

      {/* Modal de creación/edición */}
      {isModalOpen && (
        <div className="fixed inset-0 bg-black/60 backdrop-blur-sm flex items-center justify-center z-50 p-4">
          <div className="bg-slate-800 border border-slate-700 rounded-2xl w-full max-w-md shadow-2xl">
            <div className="flex items-center justify-between p-5 border-b border-slate-700">
              <h2 className="text-lg font-semibold text-white">
                {editingUser ? 'Editar Usuario' : 'Nuevo Usuario'}
              </h2>
              <button onClick={closeModal} className="p-1 hover:bg-white/10 rounded-lg text-slate-400 hover:text-white transition-colors">
                <X size={18} />
              </button>
            </div>

            <form onSubmit={handleSave} className="p-5 space-y-4">
              {!editingUser && (
                <div>
                  <label className="block text-sm font-medium text-slate-300 mb-2">Email</label>
                  <input
                    type="email"
                    required
                    value={form.email}
                    onChange={(e) => setForm({ ...form, email: e.target.value })}
                    className="w-full px-4 py-2 bg-white/5 border border-slate-600 rounded-xl text-white focus:ring-2 focus:ring-emerald-500 focus:outline-none"
                    placeholder="usuario@samaipata.travel"
                  />
                </div>
              )}

              <div>
                <label className="block text-sm font-medium text-slate-300 mb-2">Nombre</label>
                <input
                  type="text"
                  required
                  value={form.nombre}
                  onChange={(e) => setForm({ ...form, nombre: e.target.value })}
                  className="w-full px-4 py-2 bg-white/5 border border-slate-600 rounded-xl text-white focus:ring-2 focus:ring-emerald-500 focus:outline-none"
                  placeholder="Nombre completo"
                />
              </div>

              <div>
                <label className="block text-sm font-medium text-slate-300 mb-2">Rol</label>
                <select
                  value={form.rol}
                  onChange={(e) => setForm({ ...form, rol: e.target.value })}
                  className="w-full px-4 py-2 bg-white/5 border border-slate-600 rounded-xl text-white focus:ring-2 focus:ring-emerald-500 focus:outline-none"
                >
                  {ROLES.map((r) => (
                    <option key={r} value={r} className="bg-slate-800">{r}</option>
                  ))}
                </select>
              </div>

              <div className="flex items-center gap-3 p-4 bg-slate-900 rounded-xl border border-slate-700">
                <input
                  type="checkbox"
                  id="esActivo"
                  checked={form.esActivo}
                  onChange={(e) => setForm({ ...form, esActivo: e.target.checked })}
                  className="w-4 h-4 text-emerald-600 border-stone-300 rounded focus:ring-emerald-500"
                />
                <label htmlFor="esActivo" className="text-sm text-slate-300 cursor-pointer">Usuario Activo</label>
              </div>

              <div>
                <label className="block text-sm font-medium text-slate-300 mb-2">
                  {editingUser ? 'Nueva Contraseña (opcional)' : 'Contraseña'}
                </label>
                <input
                  type="password"
                  required={!editingUser}
                  value={form.password}
                  onChange={(e) => setForm({ ...form, password: e.target.value })}
                  className="w-full px-4 py-2 bg-white/5 border border-slate-600 rounded-xl text-white focus:ring-2 focus:ring-emerald-500 focus:outline-none"
                  placeholder={editingUser ? 'Dejar vacío para no cambiar' : 'Mínimo 6 caracteres'}
                />
              </div>

              <div className="flex justify-end gap-3 pt-2">
                <button
                  type="button"
                  onClick={closeModal}
                  className="px-5 py-2 border border-slate-600 rounded-xl text-slate-300 hover:bg-slate-700 transition-colors text-sm"
                >
                  Cancelar
                </button>
                <button
                  type="submit"
                  disabled={saving}
                  className="px-5 py-2 bg-emerald-600 hover:bg-emerald-700 disabled:opacity-50 text-white rounded-xl transition-colors text-sm font-medium flex items-center gap-2"
                >
                  {saving ? <Loader2 size={15} className="animate-spin" /> : null}
                  {editingUser ? 'Guardar Cambios' : 'Crear Usuario'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      <ConfirmDialog
        isOpen={isConfirmOpen}
        title="Eliminar Usuario"
        message={`¿Estás seguro de eliminar a "${userToDelete?.nombre}"? Esta acción no se puede deshacer.`}
        confirmLabel="Eliminar"
        isDestructive={true}
        onConfirm={confirmDelete}
        onCancel={() => { setIsConfirmOpen(false); setUserToDelete(null); }}
      />
    </Layout>
  );
}
