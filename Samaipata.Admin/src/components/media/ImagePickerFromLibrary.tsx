import { useState, useCallback, useEffect, useId, useMemo, useRef } from 'react';
import { X, Check, Loader2, FolderOpen, Search, ImageOff, RefreshCw } from 'lucide-react';
import { getThumbnailUrl } from '../../utils/cloudinaryHelper';
import apiClient from '../../lib/api/axios-client';

interface MediaAsset {
  publicId: string;
  url: string;
  format?: string;
  width?: number;
  height?: number;
}

interface SearchResponse {
  assets: MediaAsset[];
  totalCount: number;
  nextCursor: string | null;
}

interface Props {
  onSelect: (url: string, publicId: string) => void;
  currentUrl?: string;
  /**
   * Folder of the section using the picker. Images from it are listed first.
   * It is NOT sent to the API: its `folder=<path>/*` search expression is an
   * exact match in Cloudinary, so any folder filter returned no images.
   */
  folder?: string;
  buttonText?: string;
}

const PAGE_SIZE = 30;

const nombreVisible = (publicId: string) => publicId.split('/').pop() || publicId;

export function ImagePickerFromLibrary({ onSelect, currentUrl, folder, buttonText = 'Seleccionar de Biblioteca' }: Props) {
  const [open, setOpen] = useState(false);
  const [assets, setAssets] = useState<MediaAsset[]>([]);
  const [nextCursor, setNextCursor] = useState<string | null>(null);
  const [loading, setLoading] = useState(false);
  const [loadError, setLoadError] = useState(false);
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [search, setSearch] = useState('');
  const triggerRef = useRef<HTMLButtonElement>(null);
  const searchRef = useRef<HTMLInputElement>(null);
  const titleId = useId();

  const fetchAssets = useCallback(async (cursor: string | null) => {
    setLoading(true);
    setLoadError(false);
    try {
      const params = new URLSearchParams({ maxResults: String(PAGE_SIZE) });
      if (cursor) params.set('nextCursor', cursor);
      // The axios interceptor already unwraps response.data.
      const data = await apiClient.get<SearchResponse>(`/v1/media/search?${params}`) as unknown as SearchResponse;
      const nuevos = data?.assets ?? [];
      setAssets(prev => (cursor ? [...prev, ...nuevos] : nuevos));
      setNextCursor(data?.nextCursor ?? null);
    } catch {
      if (!cursor) setAssets([]);
      setLoadError(true);
    } finally {
      setLoading(false);
    }
  }, []);

  const abrir = () => {
    setOpen(true);
    void fetchAssets(null);
  };

  const cerrar = useCallback(() => {
    setOpen(false);
    setSelectedId(null);
    setSearch('');
    triggerRef.current?.focus();
  }, []);

  useEffect(() => {
    if (!open) return;
    searchRef.current?.focus();
    const onKey = (e: KeyboardEvent) => { if (e.key === 'Escape') cerrar(); };
    document.addEventListener('keydown', onKey);
    return () => document.removeEventListener('keydown', onKey);
  }, [open, cerrar]);

  const visibles = useMemo(() => {
    const term = search.trim().toLowerCase();
    const filtrados = term ? assets.filter(a => a.publicId.toLowerCase().includes(term)) : assets;
    if (!folder) return filtrados;
    // Stable sort: images from this section's folder first, then the rest.
    const prefijo = `${folder}/`;
    return [...filtrados].sort((a, b) => Number(b.publicId.startsWith(prefijo)) - Number(a.publicId.startsWith(prefijo)));
  }, [assets, search, folder]);

  const handleConfirm = () => {
    const asset = assets.find(a => a.publicId === selectedId);
    if (asset) {
      onSelect(asset.url, asset.publicId);
      cerrar();
    }
  };

  const renderContenido = () => {
    if (loading && assets.length === 0) {
      return (
        <div className="flex items-center justify-center py-12" role="status">
          <Loader2 className="w-6 h-6 animate-spin text-emerald-500" aria-hidden="true" />
          <span className="sr-only">Cargando imágenes...</span>
        </div>
      );
    }
    if (loadError && assets.length === 0) {
      return (
        <div className="flex flex-col items-center gap-3 py-12 text-center" role="alert">
          <ImageOff className="w-8 h-8 text-slate-500" aria-hidden="true" />
          <p className="text-sm text-slate-300">No se pudo cargar la biblioteca de imágenes.</p>
          <button type="button" onClick={() => fetchAssets(null)}
            className="px-4 py-2 bg-slate-800 hover:bg-slate-700 border border-slate-700 text-slate-200 rounded-lg text-sm flex items-center gap-2">
            <RefreshCw className="w-4 h-4" aria-hidden="true" /> Intentar de nuevo
          </button>
        </div>
      );
    }
    if (assets.length === 0) {
      return (
        <div className="flex flex-col items-center gap-3 py-12 text-center" role="status">
          <ImageOff className="w-8 h-8 text-slate-500" aria-hidden="true" />
          <p className="text-sm text-slate-300 max-w-sm">
            Todavía no hay imágenes en la biblioteca. Suba una desde su computadora.
          </p>
        </div>
      );
    }
    if (visibles.length === 0) {
      return <p className="text-center text-sm text-slate-400 py-12" role="status">Ninguna imagen coincide con "{search}".</p>;
    }
    return (
      <>
        <div className="grid grid-cols-3 sm:grid-cols-5 md:grid-cols-6 gap-2">
          {visibles.map(asset => {
            const seleccionada = selectedId === asset.publicId;
            return (
              <button key={asset.publicId} type="button"
                aria-pressed={seleccionada}
                aria-label={nombreVisible(asset.publicId)}
                title={nombreVisible(asset.publicId)}
                onClick={() => setSelectedId(asset.publicId)}
                onDoubleClick={() => { setSelectedId(asset.publicId); onSelect(asset.url, asset.publicId); cerrar(); }}
                className={`relative aspect-square rounded-lg overflow-hidden transition-all border-2 focus:outline-none focus-visible:ring-2 focus-visible:ring-emerald-400 ${seleccionada ? 'border-emerald-500 ring-2 ring-emerald-500/30' : 'border-transparent hover:border-slate-600'}`}>
                <img src={getThumbnailUrl(asset.url, 150)} alt="" className="w-full h-full object-cover" loading="lazy" />
                {seleccionada && (
                  <span className="absolute inset-0 bg-emerald-500/20 flex items-center justify-center">
                    <span className="w-7 h-7 bg-emerald-500 rounded-full flex items-center justify-center">
                      <Check className="w-4 h-4 text-white" aria-hidden="true" />
                    </span>
                  </span>
                )}
              </button>
            );
          })}
        </div>
        {nextCursor && (
          <div className="flex justify-center mt-4">
            <button type="button" onClick={() => fetchAssets(nextCursor)} disabled={loading}
              className="px-4 py-2 bg-slate-800 hover:bg-slate-700 border border-slate-700 text-slate-200 rounded-lg text-sm flex items-center gap-2 disabled:opacity-50">
              {loading && <Loader2 className="w-4 h-4 animate-spin" aria-hidden="true" />} Cargar más imágenes
            </button>
          </div>
        )}
        {loadError && <p className="text-center text-xs text-red-400 mt-2" role="alert">No se pudieron cargar más imágenes.</p>}
      </>
    );
  };

  return (
    <>
      <div className="flex gap-2">
        <button ref={triggerRef} type="button" onClick={abrir}
          className="px-4 py-2 bg-slate-800 hover:bg-slate-700 border border-slate-700 text-slate-300 rounded-lg flex items-center gap-2 transition-colors text-sm">
          <FolderOpen className="w-4 h-4" aria-hidden="true" /> {buttonText}
        </button>
        {currentUrl && (
          <img src={getThumbnailUrl(currentUrl, 40)} alt="" className="w-10 h-10 rounded-lg object-cover border border-slate-700" />
        )}
      </div>

      {open && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/60 backdrop-blur-sm p-3" onClick={cerrar}>
          <div role="dialog" aria-modal="true" aria-labelledby={titleId}
            className="bg-slate-900 border border-slate-700 rounded-2xl shadow-2xl w-full max-w-3xl max-h-[85vh] flex flex-col" onClick={e => e.stopPropagation()}>
            {/* Header */}
            <div className="flex items-center justify-between px-5 py-4 border-b border-slate-700">
              <h3 id={titleId} className="font-semibold text-slate-100">Elegir imagen de la biblioteca</h3>
              <button type="button" onClick={cerrar} aria-label="Cerrar" className="p-1 hover:bg-slate-800 rounded-lg">
                <X className="w-5 h-5 text-slate-400" aria-hidden="true" />
              </button>
            </div>

            {/* Search */}
            <div className="px-5 py-3 border-b border-slate-700/50">
              <div className="relative">
                <Search className="absolute left-3 top-1/2 -translate-y-1/2 w-4 h-4 text-slate-500" aria-hidden="true" />
                <input ref={searchRef} type="search" value={search} onChange={e => setSearch(e.target.value)}
                  placeholder="Buscar por nombre..."
                  aria-label="Buscar imagen por nombre"
                  className="w-full pl-9 pr-4 py-2 text-sm bg-slate-800 border border-slate-700 rounded-lg text-slate-200 placeholder:text-slate-500 focus:outline-none focus:ring-1 focus:ring-emerald-500" />
              </div>
            </div>

            {/* Grid / states */}
            <div className="flex-1 overflow-y-auto p-5">
              {renderContenido()}
            </div>

            {/* Footer */}
            <div className="px-5 py-3 border-t border-slate-700 flex justify-end gap-2">
              <button type="button" onClick={cerrar}
                className="px-4 py-2 bg-slate-800 hover:bg-slate-700 text-slate-300 rounded-lg text-sm transition-colors">
                Cancelar
              </button>
              <button type="button" onClick={handleConfirm} disabled={!selectedId}
                className="px-4 py-2 bg-emerald-600 hover:bg-emerald-500 disabled:opacity-30 text-white rounded-lg text-sm font-medium transition-colors">
                Seleccionar
              </button>
            </div>
          </div>
        </div>
      )}
    </>
  );
}
