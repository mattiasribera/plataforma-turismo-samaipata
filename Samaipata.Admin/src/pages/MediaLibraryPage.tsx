import { useState, useCallback, useEffect, useRef } from 'react';
import { Layout } from '../components/Layout';
import { ConfirmDialog } from '../components/shared/ConfirmDialog';
import type { CloudinaryMediaAsset } from '../components/media/CloudinaryMediaSelector';
import { getThumbnailUrl } from '../utils/cloudinaryHelper';
import {
  Image, Copy, X, Check, FolderOpen, Loader2, Upload, Trash2, RefreshCw,
  ChevronLeft, ChevronRight, Search, Grid, List, SlidersHorizontal,
  ExternalLink, ChevronDown, CheckSquare, Square
} from 'lucide-react';
import { toast } from 'sonner';
import apiClient from '../lib/api/axios-client';

interface MediaAsset {
  publicId: string;
  url: string;
  format?: string;
  width?: number;
  height?: number;
  bytes?: number;
  createdAt?: string;
  tags?: string[];
}

interface SearchResponse {
  assets: MediaAsset[];
  totalCount: number;
  nextCursor: string | null;
}

type ViewMode = 'grid' | 'list';
type SortBy = 'created_at' | 'public_id' | 'bytes';

function formatBytes(bytes: number): string {
  if (bytes === 0) return '0 B';
  const k = 1024;
  const sizes = ['B', 'KB', 'MB', 'GB'];
  const i = Math.floor(Math.log(bytes) / Math.log(k));
  return parseFloat((bytes / Math.pow(k, i)).toFixed(1)) + ' ' + sizes[i];
}

function formatDate(dateStr?: string): string {
  if (!dateStr) return '—';
  return new Date(dateStr).toLocaleDateString('es-BO', { day: '2-digit', month: 'short', year: 'numeric' });
}

export function MediaLibraryPage() {
  const [selectedMedia, setSelectedMedia] = useState<MediaAsset | null>(null);
  const [selectedIds, setSelectedIds] = useState<Set<string>>(new Set());
  // Pending deletion awaiting ConfirmDialog: one asset by publicId, or the current selection.
  const [deleteTarget, setDeleteTarget] = useState<{ kind: 'single'; id: string } | { kind: 'bulk' } | null>(null);
  const [copied, setCopied] = useState(false);
  const [assets, setAssets] = useState<MediaAsset[]>([]);
  const [loading, setLoading] = useState(true);
  const [totalCount, setTotalCount] = useState(0);
  const [folder, setFolder] = useState('');
  const [cursor, setCursor] = useState<string | null>(null);
  const [prevCursors, setPrevCursors] = useState<string[]>([]);
  const [folders, setFolders] = useState<string[]>([]);
  const [viewMode, setViewMode] = useState<ViewMode>('grid');
  const [searchQuery, setSearchQuery] = useState('');
  const [sortBy, setSortBy] = useState<SortBy>('created_at');
  const [showSort, setShowSort] = useState(false);
  const [uploading, setUploading] = useState(false);
  const [uploadProgress, setUploadProgress] = useState(0);
  const [isDragging, setIsDragging] = useState(false);
  const [newTag, setNewTag] = useState('');
  const [allTags, setAllTags] = useState<string[]>([]);
  const fileInputRef = useRef<HTMLInputElement>(null);

  const fetchAssets = useCallback(async (folderPath: string, nextCursor?: string | null) => {
    setLoading(true);
    try {
      const params = new URLSearchParams({ maxResults: '24' });
      if (folderPath) params.set('folder', folderPath);
      if (nextCursor) params.set('nextCursor', nextCursor);
      if (searchQuery) params.set('query', searchQuery);
      const responseData = await apiClient.get<SearchResponse>(`/v1/media/search?${params}`) as unknown as SearchResponse;
      setAssets(responseData.assets || []);
      setTotalCount(responseData.totalCount || 0);
      setCursor(responseData.nextCursor || null);
    } catch { setAssets([]); }
    finally { setLoading(false); }
  }, [searchQuery]);

  const fetchFolders = useCallback(async () => {
    try { const data = await apiClient.get('/v1/media/folders') as unknown as string[]; setFolders(data || []); }
    catch {}
  }, []);

  useEffect(() => { fetchAssets(folder); fetchFolders(); }, [fetchAssets, fetchFolders, folder]);

  useEffect(() => {
    apiClient.get('/v1/media/tags').then(data => setAllTags(data as unknown as string[])).catch(() => {});
  }, []);

  const addTag = async (tag: string) => {
    if (!selectedMedia || !tag.trim()) return;
    try {
      await apiClient.post('/v1/media/tags', { publicId: selectedMedia.publicId, tags: [tag.trim()] });
      toast.success(`Tag "${tag}" agregado`);
      setSelectedMedia(prev => prev ? { ...prev, tags: [...(prev.tags || []), tag.trim()] } : null);
      setAssets(prev => prev.map(a => a.publicId === selectedMedia.publicId ? { ...a, tags: [...(a.tags || []), tag.trim()] } : a));
      setNewTag('');
      apiClient.get('/v1/media/tags').then(data => setAllTags(data as unknown as string[])).catch(() => {});
    } catch { toast.error('Error al agregar tag'); }
  };

  const removeTag = async (tag: string) => {
    if (!selectedMedia) return;
    try {
      await apiClient.delete('/v1/media/tags', { data: { publicId: selectedMedia.publicId, tags: [tag] } });
      toast.success(`Tag "${tag}" eliminado`);
      setSelectedMedia(prev => prev ? { ...prev, tags: (prev.tags || []).filter(t => t !== tag) } : null);
      setAssets(prev => prev.map(a => a.publicId === selectedMedia.publicId ? { ...a, tags: (a.tags || []).filter(t => t !== tag) } : a));
    } catch { toast.error('Error al eliminar tag'); }
  };
  useEffect(() => { const t = setTimeout(() => fetchAssets(folder), 300); return () => clearTimeout(t); }, [searchQuery]);

  const handleUpload = useCallback(async (files: FileList | File[]) => {
    const fileArray = Array.from(files);
    if (!fileArray.length) return;
    setUploading(true); setUploadProgress(0);
    for (let i = 0; i < fileArray.length; i++) {
      const file = fileArray[i];
      const fd = new FormData();
      fd.append('file', file);
      fd.append('folder', folder || 'samaipata/media');
      try {
        await apiClient.post('/v1/media/upload', fd, {
          headers: { 'Content-Type': 'multipart/form-data' },
          onUploadProgress: (pe) => {
            const pct = fileArray.length === 1 ? (pe.loaded / (pe.total || 1)) * 100 : Math.round(((i + (pe.loaded / (pe.total || 1))) / fileArray.length) * 100);
            setUploadProgress(Math.round(pct));
          },
        });
      } catch { toast.error(`Error subiendo ${file.name}`); }
    }
    setUploading(false); setUploadProgress(0);
    toast.success(`${fileArray.length} archivo(s) subido(s)`);
    fetchAssets(folder);
  }, [folder, fetchAssets]);

  const handleDragOver = (e: React.DragEvent) => { e.preventDefault(); setIsDragging(true); };
  const handleDragLeave = () => setIsDragging(false);
  const handleDrop = (e: React.DragEvent) => { e.preventDefault(); setIsDragging(false); if (e.dataTransfer.files.length) handleUpload(e.dataTransfer.files); };

  const toggleSelect = (id: string, e: React.MouseEvent) => {
    e.stopPropagation();
    setSelectedIds(prev => { const n = new Set(prev); n.has(id) ? n.delete(id) : n.add(id); return n; });
  };
  const selectAll = () => setSelectedIds(new Set(assets.map(a => a.publicId)));
  const clearSelection = () => setSelectedIds(new Set());

  const handleBulkDelete = () => {
    if (selectedIds.size) setDeleteTarget({ kind: 'bulk' });
  };

  const performBulkDelete = async () => {
    let deleted = 0;
    for (const id of selectedIds) { try { await apiClient.delete(`/v1/media/${id}`); deleted++; } catch {} }
    toast.success(`${deleted} eliminada(s)`);
    setAssets(p => p.filter(a => !selectedIds.has(a.publicId)));
    setTotalCount(p => p - deleted);
    clearSelection();
  };

  const handleDelete = (id: string) => setDeleteTarget({ kind: 'single', id });

  const performDelete = async (id: string) => {
    try { await apiClient.delete(`/v1/media/${id}`); toast.success('Eliminada'); setAssets(p => p.filter(a => a.publicId !== id)); setTotalCount(p => p - 1); if (selectedMedia?.publicId === id) setSelectedMedia(null); }
    catch { toast.error('Error'); }
  };

  const confirmDelete = () => {
    const target = deleteTarget;
    setDeleteTarget(null);
    if (!target) return;
    if (target.kind === 'bulk') void performBulkDelete();
    else void performDelete(target.id);
  };

  const deleteMessage = deleteTarget?.kind === 'bulk'
    ? `¿Eliminar ${selectedIds.size} imagen(es) seleccionada(s)? Esta acción no se puede deshacer.`
    : `¿Eliminar la imagen "${deleteTarget?.id.split('/').pop() ?? ''}"? Esta acción no se puede deshacer.`;

  const sorted = [...assets].sort((a, b) => sortBy === 'bytes' ? (b.bytes || 0) - (a.bytes || 0) : sortBy === 'public_id' ? a.publicId.localeCompare(b.publicId) : 0);

  return (
    <Layout>
      <div className="min-h-screen" onDragOver={handleDragOver} onDragLeave={handleDragLeave} onDrop={handleDrop}>
        {/* Drop overlay */}
        {isDragging && (
          <div className="fixed inset-0 z-50 flex items-center justify-center bg-emerald-500/10 backdrop-blur-sm pointer-events-none">
            <div className="bg-slate-800 rounded-2xl p-10 shadow-2xl border-2 border-dashed border-emerald-400 text-center">
              <Upload className="w-14 h-14 text-emerald-400 mx-auto mb-4" />
              <p className="text-xl font-semibold text-slate-100">Soltá los archivos aquí</p>
              <p className="text-sm text-slate-400 mt-2">Se subirán automáticamente</p>
            </div>
          </div>
        )}

        <div className="p-6 space-y-5">
          {/* Header */}
          <div className="flex items-center justify-between">
            <div>
              <h1 className="text-2xl font-bold text-slate-100">Biblioteca de Medios</h1>
              <p className="text-sm text-slate-400 mt-1">{totalCount} archivos en Cloudinary</p>
            </div>
            <div className="flex items-center gap-2">
              {selectedIds.size > 0 && (
                <>
                  <span className="text-sm text-slate-400">{selectedIds.size} seleccionados</span>
                  <button onClick={handleBulkDelete} className="px-3 py-2 bg-red-500/20 hover:bg-red-500/30 text-red-400 rounded-lg flex items-center gap-1.5 text-sm transition-colors">
                    <Trash2 className="w-4 h-4" /> Eliminar
                  </button>
                  <button onClick={clearSelection} className="px-3 py-2 bg-slate-700/50 hover:bg-slate-700 rounded-lg text-sm text-slate-300 transition-colors">
                    Cancelar
                  </button>
                </>
              )}
              <button onClick={() => fetchAssets(folder)} className="p-2 bg-slate-800 hover:bg-slate-700 rounded-lg text-slate-400 hover:text-slate-200 transition-colors" title="Actualizar">
                <RefreshCw className="w-4 h-4" />
              </button>
              <label className="px-4 py-2 bg-emerald-600 hover:bg-emerald-500 text-white rounded-lg flex items-center gap-2 transition-colors cursor-pointer text-sm font-medium shadow-lg shadow-emerald-500/20">
                <Upload className="w-4 h-4" /> Subir
                <input ref={fileInputRef} type="file" multiple accept="image/*" className="hidden" onChange={e => e.target.files && handleUpload(e.target.files)} />
              </label>
            </div>
          </div>

          {/* Upload progress */}
          {uploading && (
            <div className="bg-emerald-500/10 border border-emerald-500/20 rounded-xl p-3">
              <div className="flex items-center gap-2 mb-2">
                <Loader2 className="w-4 h-4 animate-spin text-emerald-400" />
                <span className="text-sm text-emerald-300 font-medium">Subiendo... {uploadProgress}%</span>
              </div>
              <div className="w-full bg-slate-700 rounded-full h-1.5">
                <div className="bg-emerald-500 h-1.5 rounded-full transition-all duration-300" style={{ width: `${uploadProgress}%` }} />
              </div>
            </div>
          )}

          {/* Toolbar */}
          <div className="flex items-center gap-3 flex-wrap">
            {/* Search */}
            <div className="relative flex-1 min-w-[200px] max-w-md">
              <Search className="absolute left-3 top-1/2 -translate-y-1/2 w-4 h-4 text-slate-500" />
              <input type="text" value={searchQuery} onChange={e => setSearchQuery(e.target.value)}
                placeholder="Buscar archivos..."
                className="w-full pl-10 pr-4 py-2.5 text-sm bg-slate-800 border border-slate-700 rounded-xl text-slate-200 placeholder:text-slate-500 focus:outline-none focus:ring-2 focus:ring-emerald-500/50 focus:border-emerald-500 transition-all" />
              {searchQuery && (
                <button onClick={() => setSearchQuery('')} className="absolute right-3 top-1/2 -translate-y-1/2 text-slate-500 hover:text-slate-300">
                  <X className="w-4 h-4" />
                </button>
              )}
            </div>

            {/* View toggle */}
            <div className="flex bg-slate-800 rounded-lg p-0.5 border border-slate-700">
              <button onClick={() => setViewMode('grid')}
                className={`p-2 rounded-md transition-all ${viewMode === 'grid' ? 'bg-emerald-600 text-white shadow-sm' : 'text-slate-400 hover:text-slate-200'}`}>
                <Grid className="w-4 h-4" />
              </button>
              <button onClick={() => setViewMode('list')}
                className={`p-2 rounded-md transition-all ${viewMode === 'list' ? 'bg-emerald-600 text-white shadow-sm' : 'text-slate-400 hover:text-slate-200'}`}>
                <List className="w-4 h-4" />
              </button>
            </div>

            {/* Sort */}
            <div className="relative">
              <button onClick={() => setShowSort(!showSort)}
                className="flex items-center gap-1.5 px-3 py-2 text-sm bg-slate-800 border border-slate-700 hover:border-slate-600 rounded-lg text-slate-300 transition-colors">
                <SlidersHorizontal className="w-4 h-4" /> Ordenar <ChevronDown className="w-3 h-3" />
              </button>
              {showSort && (
                <div className="absolute right-0 top-full mt-1 bg-slate-800 border border-slate-700 rounded-xl shadow-xl z-10 py-1 min-w-[150px]">
                  {([['created_at', 'Fecha'], ['public_id', 'Nombre'], ['bytes', 'Tamaño']] as [SortBy, string][]).map(([val, label]) => (
                    <button key={val} onClick={() => { setSortBy(val); setShowSort(false); }}
                      className={`w-full text-left px-4 py-2 text-sm hover:bg-slate-700 transition-colors ${sortBy === val ? 'text-emerald-400 font-medium' : 'text-slate-300'}`}>
                      {label}
                    </button>
                  ))}
                </div>
              )}
            </div>

            {/* Select all */}
            {assets.length > 0 && (
              <button onClick={selectedIds.size === assets.length ? clearSelection : selectAll}
                className="flex items-center gap-1.5 px-3 py-2 text-sm text-slate-400 hover:text-slate-200 hover:bg-slate-800 rounded-lg transition-colors border border-transparent hover:border-slate-700">
                {selectedIds.size === assets.length ? <CheckSquare className="w-4 h-4 text-emerald-400" /> : <Square className="w-4 h-4" />}
                Seleccionar
              </button>
            )}
          </div>

          {/* Folder tabs */}
          <div className="flex items-center gap-2 overflow-x-auto pb-1">
            <button onClick={() => { setFolder(''); setPrevCursors([]); }}
              className={`px-4 py-2 text-sm font-medium rounded-xl whitespace-nowrap transition-all ${!folder ? 'bg-emerald-600 text-white shadow-lg shadow-emerald-500/20' : 'bg-slate-800 text-slate-400 hover:bg-slate-700 hover:text-slate-200 border border-slate-700'}`}>
              Todas
            </button>
            {folders.map(f => (
              <button key={f} onClick={() => { setFolder(f); setPrevCursors([]); }}
                className={`px-4 py-2 text-sm font-medium rounded-xl whitespace-nowrap transition-all flex items-center gap-1.5 ${folder === f ? 'bg-emerald-600 text-white shadow-lg shadow-emerald-500/20' : 'bg-slate-800 text-slate-400 hover:bg-slate-700 hover:text-slate-200 border border-slate-700'}`}>
                <FolderOpen className="w-3.5 h-3.5" />
                {f.replace('samaipata/', '')}
              </button>
            ))}
          </div>

          {/* Gallery */}
          {loading ? (
            <div className="flex items-center justify-center min-h-[400px]">
              <div className="text-center">
                <Loader2 className="w-10 h-10 animate-spin text-emerald-500 mx-auto mb-3" />
                <p className="text-sm text-slate-400">Cargando biblioteca...</p>
              </div>
            </div>
          ) : sorted.length === 0 ? (
            <div className="flex flex-col items-center justify-center min-h-[400px]">
              <div className="w-20 h-20 rounded-2xl bg-slate-800 flex items-center justify-center mb-4">
                <Image className="w-10 h-10 text-slate-600" />
              </div>
              <p className="text-lg font-medium text-slate-300 mb-1">No hay imágenes</p>
              <p className="text-sm text-slate-500 mb-5">
                {searchQuery ? 'Sin resultados para tu búsqueda' : 'Arrastrá archivos o hacé click en Subir'}
              </p>
              {!searchQuery && (
                <label className="px-5 py-2.5 bg-emerald-600 hover:bg-emerald-500 text-white rounded-xl cursor-pointer flex items-center gap-2 transition-colors font-medium shadow-lg shadow-emerald-500/20">
                  <Upload className="w-4 h-4" /> Subir primera imagen
                  <input type="file" multiple accept="image/*" className="hidden" onChange={e => e.target.files && handleUpload(e.target.files)} />
                </label>
              )}
            </div>
          ) : viewMode === 'grid' ? (
            <div className="grid grid-cols-2 sm:grid-cols-3 md:grid-cols-4 lg:grid-cols-5 xl:grid-cols-6 gap-3">
              {sorted.map(asset => {
                const sel = selectedIds.has(asset.publicId);
                return (
                  <div key={asset.publicId}
                    className={`relative aspect-square rounded-xl overflow-hidden bg-slate-800 group cursor-pointer transition-all duration-200 border ${sel ? 'border-emerald-500 ring-2 ring-emerald-500/30' : 'border-slate-700 hover:border-slate-600'}`}
                    onClick={() => setSelectedMedia(asset)}>
                    <img src={getThumbnailUrl(asset.url, 250)} alt={asset.publicId}
                      className="w-full h-full object-cover" loading="lazy" />
                    {/* Hover overlay */}
                    <div className="absolute inset-0 bg-gradient-to-t from-black/80 via-black/20 to-transparent opacity-0 group-hover:opacity-100 transition-opacity duration-200" />
                    {/* Bottom info */}
                    <div className="absolute bottom-0 left-0 right-0 p-3 opacity-0 group-hover:opacity-100 transition-opacity duration-200">
                      <p className="text-white text-xs font-medium truncate">{asset.publicId.split('/').pop()}</p>
                      <div className="flex items-center gap-1.5 mt-1 flex-wrap">
                        {asset.format && <span className="px-1.5 py-0.5 text-[10px] font-medium bg-white/10 rounded text-white/70 uppercase">{asset.format}</span>}
                        {asset.bytes && <span className="text-[10px] text-white/50">{formatBytes(asset.bytes)}</span>}
                        {(asset.tags || []).slice(0, 2).map(tag => (
                          <span key={tag} className="px-1.5 py-0.5 text-[10px] bg-emerald-500/30 text-emerald-300 rounded">{tag}</span>
                        ))}
                        {(asset.tags || []).length > 2 && (
                          <span className="text-[10px] text-white/50">+{(asset.tags || []).length - 2}</span>
                        )}
                      </div>
                    </div>
                    {/* Checkbox */}
                    <button onClick={e => toggleSelect(asset.publicId, e)}
                      className={`absolute top-2.5 left-2.5 w-6 h-6 rounded-lg flex items-center justify-center transition-all border ${sel ? 'bg-emerald-500 border-emerald-400 text-white' : 'bg-black/40 border-white/20 text-white/70 opacity-0 group-hover:opacity-100 backdrop-blur-sm'}`}>
                      {sel ? <Check className="w-3.5 h-3.5" /> : <Square className="w-3.5 h-3.5" />}
                    </button>
                    {/* Quick actions */}
                    <div className="absolute top-2.5 right-2.5 flex gap-1.5 opacity-0 group-hover:opacity-100 transition-opacity">
                      <button onClick={e => { e.stopPropagation(); window.open(asset.url, '_blank'); }}
                        className="w-7 h-7 bg-black/50 hover:bg-black/70 text-white rounded-lg flex items-center justify-center backdrop-blur-sm transition-colors">
                        <ExternalLink className="w-3.5 h-3.5" />
                      </button>
                      <button onClick={e => { e.stopPropagation(); handleDelete(asset.publicId); }}
                        className="w-7 h-7 bg-red-500/80 hover:bg-red-500 text-white rounded-lg flex items-center justify-center transition-colors">
                        <Trash2 className="w-3.5 h-3.5" />
                      </button>
                    </div>
                  </div>
                );
              })}
            </div>
          ) : (
            /* List view */
            <div className="bg-slate-800/50 rounded-xl border border-slate-700 overflow-hidden">
              <table className="w-full">
                <thead>
                  <tr className="border-b border-slate-700">
                    <th className="text-left px-4 py-3 text-xs font-semibold text-slate-400 uppercase tracking-wider">Archivo</th>
                    <th className="text-left px-4 py-3 text-xs font-semibold text-slate-400 uppercase tracking-wider hidden md:table-cell">Formato</th>
                    <th className="text-left px-4 py-3 text-xs font-semibold text-slate-400 uppercase tracking-wider hidden lg:table-cell">Tamaño</th>
                    <th className="text-left px-4 py-3 text-xs font-semibold text-slate-400 uppercase tracking-wider hidden lg:table-cell">Dimensiones</th>
                    <th className="text-left px-4 py-3 text-xs font-semibold text-slate-400 uppercase tracking-wider hidden xl:table-cell">Fecha</th>
                    <th className="text-right px-4 py-3 text-xs font-semibold text-slate-400 uppercase tracking-wider">Acciones</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-700/50">
                  {sorted.map(asset => (
                    <tr key={asset.publicId}
                      className={`hover:bg-slate-700/30 cursor-pointer transition-colors ${selectedIds.has(asset.publicId) ? 'bg-emerald-500/5' : ''}`}
                      onClick={() => setSelectedMedia(asset)}>
                      <td className="px-4 py-3">
                        <div className="flex items-center gap-3">
                          <button onClick={e => toggleSelect(asset.publicId, e)} className="flex-shrink-0">
                            {selectedIds.has(asset.publicId) ?
                              <CheckSquare className="w-4 h-4 text-emerald-400" /> :
                              <Square className="w-4 h-4 text-slate-600" />}
                          </button>
                          <img src={getThumbnailUrl(asset.url, 40)} alt=""
                            className="w-10 h-10 rounded-lg object-cover bg-slate-700" />
                          <div className="min-w-0">
                            <p className="text-sm font-medium text-slate-200 truncate">{asset.publicId.split('/').pop()}</p>
                            <p className="text-xs text-slate-500 truncate">{asset.publicId}</p>
                          </div>
                        </div>
                      </td>
                      <td className="px-4 py-3 hidden md:table-cell">
                        <div className="flex items-center gap-2">
                          <span className="px-2 py-0.5 text-xs font-medium bg-slate-700 text-slate-300 rounded-md uppercase">
                            {asset.format || '?'}
                          </span>
                          {(asset.tags || []).slice(0, 2).map(tag => (
                            <span key={tag} className="px-1.5 py-0.5 text-[10px] bg-emerald-500/10 text-emerald-400 rounded">{tag}</span>
                          ))}
                          {(asset.tags || []).length > 2 && (
                            <span className="text-[10px] text-slate-500">+{(asset.tags || []).length - 2}</span>
                          )}
                        </div>
                      </td>
                      <td className="px-4 py-3 hidden lg:table-cell text-sm text-slate-400">{formatBytes(asset.bytes || 0)}</td>
                      <td className="px-4 py-3 hidden lg:table-cell text-sm text-slate-400">
                        {asset.width && asset.height ? `${asset.width}×${asset.height}` : '—'}
                      </td>
                      <td className="px-4 py-3 hidden xl:table-cell text-sm text-slate-400">{formatDate(asset.createdAt)}</td>
                      <td className="px-4 py-3 text-right">
                        <div className="flex items-center justify-end gap-1">
                          <button onClick={e => { e.stopPropagation(); navigator.clipboard.writeText(asset.url); toast.success('URL copiada'); }}
                            className="p-1.5 hover:bg-slate-700 rounded-lg transition-colors" title="Copiar URL">
                            <Copy className="w-3.5 h-3.5 text-slate-500" />
                          </button>
                          <button onClick={e => { e.stopPropagation(); window.open(asset.url, '_blank'); }}
                            className="p-1.5 hover:bg-slate-700 rounded-lg transition-colors" title="Abrir">
                            <ExternalLink className="w-3.5 h-3.5 text-slate-500" />
                          </button>
                          <button onClick={e => { e.stopPropagation(); handleDelete(asset.publicId); }}
                            className="p-1.5 hover:bg-red-500/10 rounded-lg transition-colors" title="Eliminar">
                            <Trash2 className="w-3.5 h-3.5 text-red-400/60 hover:text-red-400" />
                          </button>
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}

          {/* Pagination */}
          {!loading && sorted.length > 0 && (
            <div className="flex items-center justify-between pt-2">
              <button onClick={() => { const p = [...prevCursors]; p.pop(); setPrevCursors(p); fetchAssets(folder, p.length ? p[p.length - 1] : null); }}
                disabled={!prevCursors.length}
                className="px-4 py-2 text-sm bg-slate-800 border border-slate-700 hover:border-slate-600 disabled:opacity-30 disabled:border-slate-800 rounded-lg flex items-center gap-1 transition-colors text-slate-300">
                <ChevronLeft className="w-4 h-4" /> Anterior
              </button>
              <span className="text-sm text-slate-500">{sorted.length} de {totalCount}</span>
              <button onClick={() => { setPrevCursors(p => [...p, cursor!]); fetchAssets(folder, cursor); }}
                disabled={!cursor}
                className="px-4 py-2 text-sm bg-slate-800 border border-slate-700 hover:border-slate-600 disabled:opacity-30 disabled:border-slate-800 rounded-lg flex items-center gap-1 transition-colors text-slate-300">
                Siguiente <ChevronRight className="w-4 h-4" />
              </button>
            </div>
          )}
        </div>

        {/* Detail panel */}
        {selectedMedia && (
          <div className="fixed inset-y-0 right-0 w-full sm:w-[400px] bg-slate-900 border-l border-slate-700 shadow-2xl z-40 flex flex-col">
            <div className="flex items-center justify-between px-5 py-4 border-b border-slate-700">
              <h3 className="font-semibold text-slate-100">Detalle</h3>
              <button onClick={() => setSelectedMedia(null)} className="p-1.5 hover:bg-slate-800 rounded-lg transition-colors">
                <X className="w-5 h-5 text-slate-400" />
              </button>
            </div>
            <div className="flex-1 overflow-y-auto p-5 space-y-5">
              {/* Preview */}
              <div className="aspect-video bg-slate-800 rounded-xl overflow-hidden border border-slate-700">
                <img src={getThumbnailUrl(selectedMedia.url, 800)} alt={selectedMedia.publicId} className="w-full h-full object-contain" />
              </div>

              {/* Name */}
              <div>
                <label className="text-[10px] font-semibold text-slate-500 uppercase tracking-wider">Nombre</label>
                <p className="text-sm text-slate-200 font-medium mt-1 break-all">{selectedMedia.publicId.split('/').pop()}</p>
              </div>

              {/* Public ID */}
              <div>
                <label className="text-[10px] font-semibold text-slate-500 uppercase tracking-wider">Public ID</label>
                <p className="text-xs text-slate-400 font-mono mt-1 break-all bg-slate-800 p-2.5 rounded-lg border border-slate-700">{selectedMedia.publicId}</p>
              </div>

              {/* Metadata grid */}
              <div className="grid grid-cols-2 gap-3">
                {[
                  ['Dimensiones', selectedMedia.width && selectedMedia.height ? `${selectedMedia.width} × ${selectedMedia.height}` : '—'],
                  ['Formato', selectedMedia.format?.toUpperCase() || '—'],
                  ['Tamaño', formatBytes(selectedMedia.bytes || 0)],
                  ['Fecha', formatDate(selectedMedia.createdAt)],
                ].map(([label, value]) => (
                  <div key={label} className="bg-slate-800 rounded-lg p-3 border border-slate-700">
                    <label className="text-[10px] font-semibold text-slate-500 uppercase tracking-wider">{label}</label>
                    <p className="text-sm text-slate-200 mt-1 font-medium">{value}</p>
                  </div>
                ))}
              </div>

              {/* URL */}
              <div>
                <label className="text-[10px] font-semibold text-slate-500 uppercase tracking-wider">URL</label>
                <div className="flex gap-2 mt-1">
                  <input type="text" readOnly value={selectedMedia.url}
                    className="flex-1 px-3 py-2 text-xs bg-slate-800 border border-slate-700 rounded-lg text-slate-400 font-mono truncate" />
                  <button onClick={async () => { await navigator.clipboard.writeText(selectedMedia.url); setCopied(true); setTimeout(() => setCopied(false), 2000); }}
                    className="px-3 py-2 bg-emerald-600 hover:bg-emerald-500 text-white rounded-lg flex items-center gap-1.5 transition-colors flex-shrink-0 text-xs font-medium">
                    {copied ? <Check className="w-4 h-4" /> : <Copy className="w-4 h-4" />}
                    {copied ? 'Listo' : 'Copiar'}
                  </button>
                </div>
              </div>

              {/* Tags */}
              <div>
                <label className="text-[10px] font-semibold text-slate-500 uppercase tracking-wider">Tags</label>
                <div className="mt-2 flex flex-wrap gap-1.5">
                  {(selectedMedia.tags || []).map(tag => (
                    <span key={tag} className="inline-flex items-center gap-1 px-2.5 py-1 bg-emerald-500/10 border border-emerald-500/20 text-emerald-400 text-xs font-medium rounded-lg">
                      {tag}
                      <button onClick={() => removeTag(tag)} className="hover:text-emerald-200 transition-colors">
                        <X className="w-3 h-3" />
                      </button>
                    </span>
                  ))}
                </div>
                <div className="flex gap-2 mt-2">
                  <input type="text" value={newTag} onChange={e => setNewTag(e.target.value)}
                    placeholder="Agregar tag..."
                    className="flex-1 px-3 py-1.5 text-xs bg-slate-800 border border-slate-700 rounded-lg text-slate-300 placeholder:text-slate-600 focus:outline-none focus:ring-1 focus:ring-emerald-500"
                    onKeyDown={e => { if (e.key === 'Enter') addTag(newTag); }} />
                  <button onClick={() => addTag(newTag)}
                    className="px-3 py-1.5 bg-emerald-600 hover:bg-emerald-500 text-white text-xs font-medium rounded-lg transition-colors">
                    + Agregar
                  </button>
                </div>
                {allTags.length > 0 && (
                  <div className="mt-2 flex flex-wrap gap-1">
                    {allTags.filter(t => !(selectedMedia.tags || []).includes(t)).slice(0, 8).map(tag => (
                      <button key={tag} onClick={() => addTag(tag)}
                        className="px-2 py-0.5 bg-slate-800 hover:bg-slate-700 text-slate-400 text-[10px] rounded-md transition-colors border border-slate-700">
                        + {tag}
                      </button>
                    ))}
                  </div>
                )}
              </div>

              {/* Actions */}
              <div className="flex gap-2 pt-1">
                <a href={selectedMedia.url} target="_blank" rel="noopener noreferrer"
                  className="flex-1 px-4 py-2.5 bg-slate-800 hover:bg-slate-700 border border-slate-700 text-slate-300 rounded-lg flex items-center justify-center gap-2 text-sm transition-colors">
                  <ExternalLink className="w-4 h-4" /> Abrir
                </a>
                <button onClick={() => handleDelete(selectedMedia.publicId)}
                  className="px-4 py-2.5 bg-red-500/10 hover:bg-red-500/20 border border-red-500/20 text-red-400 rounded-lg flex items-center justify-center gap-2 text-sm transition-colors">
                  <Trash2 className="w-4 h-4" /> Eliminar
                </button>
              </div>
            </div>
          </div>
        )}
      </div>
      <ConfirmDialog
        isOpen={deleteTarget !== null}
        title={deleteTarget?.kind === 'bulk' ? 'Eliminar imágenes' : 'Eliminar imagen'}
        message={deleteMessage}
        confirmLabel="Eliminar"
        onConfirm={confirmDelete}
        onCancel={() => setDeleteTarget(null)}
      />
    </Layout>
  );
}
