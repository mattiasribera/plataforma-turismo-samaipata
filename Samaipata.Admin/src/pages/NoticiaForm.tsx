import { useState, useEffect } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { Layout } from '../components/Layout';
import { Save, ArrowLeft, Loader2 } from 'lucide-react';
import { api } from '../services/api-client';
import type { Noticia, GaleriaImagen } from '../types';
import { useNoticiaById } from '../hooks/queries/useNoticias';
import { toast } from 'sonner';
import { RichTextEditor } from '../components/RichTextEditor';
import { ImageUploader } from '../components/ImageUploader';

export function NoticiaForm() {
  const navigate = useNavigate();
  const { id } = useParams<{ id?: string }>();
  const isEditing = Boolean(id);

  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [galleryImages, setGalleryImages] = useState<GaleriaImagen[]>([]);

  const [formData, setFormData] = useState<Partial<Noticia>>({
    titulo: '',
    resumen: '',
    contenidoHtml: '',
    fechaEvento: undefined,
    estado: 'Borrador',
    imagenPrincipalUrl: undefined,
    imagenPrincipalPublicId: undefined,
  });

  const { data: noticiaEdit, isLoading: loadingEdit } = useNoticiaById(id!);

  useEffect(() => {
    if (noticiaEdit) {
      setFormData(noticiaEdit);
      if (noticiaEdit.imagenPrincipalUrl) {
        setGalleryImages([{
          id: 'existing-main',
          url: noticiaEdit.imagenPrincipalUrl,
          publicId: noticiaEdit.imagenPrincipalPublicId,
          orden: 0,
          esPrincipal: true,
        }]);
      }
    }
  }, [noticiaEdit]);

  const handleChange = (e: React.ChangeEvent<HTMLInputElement | HTMLTextAreaElement | HTMLSelectElement>) => {
    const { name, value, type } = e.target;
    if (type === 'checkbox') {
      setFormData((prev) => ({ ...prev, [name]: (e.target as HTMLInputElement).checked }));
    } else if (name === 'titulo' && !isEditing) {
      const slug = value.toLowerCase().replace(/\s+/g, '-').replace(/[^\w-]+/g, '');
      setFormData((prev) => ({ ...prev, titulo: value, slug }));
    } else {
      setFormData((prev) => ({ ...prev, [name]: value }));
    }
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setSaving(true);
    setError(null);

    const cleanImages = galleryImages.filter(img => !img.id?.startsWith('pending-'));
    const mainImage = cleanImages[0];

    const dataToSend = {
      ...formData,
      titulo: formData.titulo?.trim(),
      resumen: formData.resumen?.trim() || undefined,
      contenidoHtml: formData.contenidoHtml || '',
      fechaEvento: formData.fechaEvento || undefined,
      estado: formData.estado || 'Borrador',
      imagenPrincipalUrl: mainImage?.url || undefined,
      imagenPrincipalPublicId: mainImage?.publicId || undefined,
    };

    localStorage.setItem('sai_noticia_draft', JSON.stringify(dataToSend));

    try {
      if (isEditing && id) {
        await api.noticias.update(id, dataToSend);
        toast.success('Noticia actualizada', { description: `"${dataToSend.titulo}" se ha actualizado.` });
      } else {
        await api.noticias.create(dataToSend);
        toast.success('Noticia creada', { description: `"${dataToSend.titulo}" ya está disponible.` });
      }
      localStorage.removeItem('sai_noticia_draft');
      navigate('/noticias');
    } catch (err: unknown) {
      const errorMsg = err instanceof Error && 'response' in err
        ? (err as { response?: { data?: { message?: string } } }).response?.data?.message || err.message
        : String(err);
      setError(errorMsg);
      toast.error('Error al guardar. Tus datos están respaldados como borrador.', {
        description: errorMsg,
        duration: 5000,
      });
      setSaving(false);
    }
  };

  if (loadingEdit) return <Layout><div className="flex items-center justify-center h-64"><Loader2 className="animate-spin text-green-600" size={40} /></div></Layout>;

  return (
    <Layout>
      <div className="max-w-3xl mx-auto mb-10">
        <div className="flex items-center gap-4 mb-8">
          <button onClick={() => navigate('/noticias')} className="p-3 hover:bg-slate-700 rounded-full">
            <ArrowLeft size={28} className="text-slate-400" />
          </button>
          <h1 className="text-3xl font-bold text-slate-100">{isEditing ? 'Editar Noticia' : 'Nueva Noticia'}</h1>
        </div>

        {error && <div className="bg-red-500/10 border border-red-500/20 text-red-400 px-4 py-3 rounded-lg mb-6">{error}</div>}

        <form onSubmit={handleSubmit} className="bg-slate-800 rounded-xl shadow-md p-6 md:p-8 space-y-6">

          <div>
            <label className="block text-sm font-semibold text-slate-200 mb-3">Título <span className="text-red-400">*</span></label>
            <input type="text" name="titulo" value={formData.titulo || ''} onChange={handleChange} required className="w-full px-4 py-2.5 bg-slate-700 border border-slate-600 rounded-xl text-slate-200 text-sm placeholder:text-slate-500 focus:outline-none focus:border-emerald-500 focus:ring-1 focus:ring-emerald-500" placeholder="Título de la noticia" />
          </div>

          <div>
            <label className="block text-sm font-semibold text-slate-200 mb-3">Resumen</label>
            <textarea name="resumen" value={formData.resumen || ''} onChange={handleChange} maxLength={300} rows={3} className="w-full px-4 py-2.5 bg-slate-700 border border-slate-600 rounded-xl text-slate-200 text-sm placeholder:text-slate-500 focus:outline-none focus:border-emerald-500 focus:ring-1 focus:ring-emerald-500 resize-none" placeholder="Resumen breve (máx. 300 caracteres)" />
            <p className="text-xs text-slate-500 mt-1">{300 - (formData.resumen?.length || 0)} caracteres restantes</p>
          </div>

          <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
            <div>
              <label className="block text-sm font-semibold text-slate-200 mb-3">Fecha del Evento</label>
              <input type="date" name="fechaEvento" value={formData.fechaEvento || ''} onChange={handleChange} className="w-full px-4 py-2.5 bg-slate-700 border border-slate-600 rounded-xl text-slate-200 text-sm focus:outline-none focus:border-emerald-500 focus:ring-1 focus:ring-emerald-500" />
              <p className="text-xs text-slate-500 mt-1">Opcional. Si es un evento próximo se mostrará destacado.</p>
            </div>
            <div>
              <label className="block text-sm font-semibold text-slate-200 mb-3">Estado <span className="text-red-400">*</span></label>
              <select name="estado" value={formData.estado || 'Borrador'} onChange={handleChange} className="w-full px-4 py-2.5 bg-slate-700 border border-slate-600 rounded-xl text-slate-200 text-sm focus:outline-none focus:border-emerald-500 focus:ring-1 focus:ring-emerald-500">
                <option value="Borrador">Borrador</option>
                <option value="Publicado">Publicado</option>
              </select>
            </div>
          </div>

          <div>
            <label className="block text-sm font-semibold text-slate-200 mb-3">Imagen Principal</label>
            <ImageUploader
              images={galleryImages}
              onImagesChange={setGalleryImages}
              folder="samaipata/noticias"
              maxFiles={1}
              onError={(msg) => toast.error(msg)}
            />
          </div>

          <div>
            <label className="block text-sm font-semibold text-slate-200 mb-3">Contenido <span className="text-red-400">*</span></label>
            <RichTextEditor
              value={formData.contenidoHtml || ''}
              onChange={(val) => setFormData((prev) => ({ ...prev, contenidoHtml: val }))}
            />
          </div>

          <div className="flex gap-4 pt-6 border-t border-slate-700">
            <button type="button" onClick={() => navigate('/noticias')} className="flex-1 px-6 py-3 border border-slate-600 rounded-xl font-bold text-slate-300 hover:bg-slate-700 transition-colors">Cancelar</button>
            <button type="submit" disabled={saving} className="flex-1 px-6 py-3 bg-green-600 text-white rounded-xl font-bold hover:bg-green-700 flex items-center justify-center gap-2 disabled:opacity-50 transition-all shadow-lg shadow-green-900/20">
              {saving ? <Loader2 className="animate-spin" size={20} /> : <Save size={20} />}
              {saving ? 'Guardando...' : 'Guardar Noticia'}
            </button>
          </div>
        </form>
      </div>
    </Layout>
  );
}
