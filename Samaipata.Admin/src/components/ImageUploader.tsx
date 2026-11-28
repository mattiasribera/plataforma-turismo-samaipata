import { useCallback, useState, useRef, useEffect } from 'react';
import { X, Loader2, Image as ImageIcon, CloudUpload, Trash2, CheckCircle } from 'lucide-react';
import type { GaleriaImagen } from '../types';
import { compressImage, uploadToCloudinary } from '../hooks/useCloudinaryUpload';
import { ImagePickerFromLibrary } from './media/ImagePickerFromLibrary';

interface ImageUploaderProps {
  images: GaleriaImagen[];
  onImagesChange: (images: GaleriaImagen[]) => void;
  folder?: string;
  maxFiles?: number;
  accept?: string;
  onError?: (message: string) => void;
}

interface UploadTask {
  file: File;
  progress: number;
  status: 'pending' | 'uploading' | 'done' | 'error';
  result?: GaleriaImagen;
  error?: string;
  abortController?: AbortController;
}

export function ImageUploader({
  images,
  onImagesChange,
  folder = 'samaipata/general',
  maxFiles = 10,
  accept = 'image/jpeg,image/png,image/webp,image/gif',
  onError,
}: ImageUploaderProps) {
  const [isDragging, setIsDragging] = useState(false);
  const [isUploading, setIsUploading] = useState(false);
  const [uploadProgress, setUploadProgress] = useState<Record<string, number>>({});

  // ── Staging queues ─────────────────────────────────────
  const [pendingDeletes, setPendingDeletes] = useState<GaleriaImagen[]>([]);
  const [pendingUploads, setPendingUploads] = useState<UploadTask[]>([]);
  const initialImagesRef = useRef<GaleriaImagen[]>(images);

  // Track initial images when they change from outside (e.g., after form load)
  useEffect(() => {
    if (!isUploading && pendingDeletes.length === 0 && pendingUploads.length === 0) {
      initialImagesRef.current = images;
    }
  }, [images, isUploading, pendingDeletes.length, pendingUploads.length]);

  // ── Compress + Upload to Cloudinary (direct signed upload) ─
  const processFile = useCallback(async (file: File, idx: number) => {
    setPendingUploads((prev) => {
      const updated = [...prev];
      const t = updated.find((u) => u.file.name === file.name && u.status === 'pending');
      if (t) { t.status = 'uploading'; t.progress = 10; }
      return updated;
    });

    const compressed = await compressImage(file);

    setPendingUploads((prev) => {
      const updated = [...prev];
      const t = updated.find((u) => u.file.name === file.name && u.status === 'uploading');
      if (t) t.progress = 50;
      return updated;
    });

    const result = await uploadToCloudinary(compressed, folder);

    return {
      id: `pending-${file.name}-${idx}-${Date.now()}`,
      url: result.url,
      publicId: result.publicId,
      orden: images.length + idx,
    };
  }, [images.length, folder]);

  // ── Handle files — parallel compress + upload ──────────
  const handleFiles = useCallback(async (files: FileList | null) => {
    if (!files || files.length === 0) return;

    const remaining = maxFiles - (images.length - pendingDeletes.length) - pendingUploads.length;
    if (remaining <= 0) {
      onError?.(`Máximo ${maxFiles} imágenes permitidas.`);
      return;
    }

    const fileArray = Array.from(files).slice(0, remaining);
    const validFiles = fileArray.filter((file) => {
      if (!file.type.startsWith('image/')) {
        onError?.(`${file.name} no es una imagen válida.`);
        return false;
      }
      if (file.size > 20 * 1024 * 1024) {
        onError?.(`${file.name} excede 20MB.`);
        return false;
      }
      return true;
    });

    if (validFiles.length === 0) return;

    setIsUploading(true);

    const tasks: UploadTask[] = validFiles.map((file) => ({
      file,
      progress: 0,
      status: 'pending',
    }));

    setPendingUploads((prev) => [...prev, ...tasks]);

    const results = await Promise.allSettled(
      tasks.map((task, idx) => processFile(task.file, idx))
    );

    const successfulUploads: GaleriaImagen[] = [];
    const failedUploads: string[] = [];

    results.forEach((result, idx) => {
      if (result.status === 'fulfilled') {
        successfulUploads.push(result.value);
      } else {
        failedUploads.push(tasks[idx].file.name);
      }
    });

    if (successfulUploads.length > 0) {
      onImagesChange([...images, ...successfulUploads]);
    }

    if (failedUploads.length > 0) {
      onError?.(`Error subiendo: ${failedUploads.join(', ')}`);
    }

    setPendingUploads([]);
    setUploadProgress({});
    setIsUploading(false);
  }, [images, maxFiles, onError, pendingDeletes.length, pendingUploads.length, processFile]);

  // ── Handle drop / click ────────────────────────────────
  const handleDrop = useCallback(
    (e: React.DragEvent) => {
      e.preventDefault();
      setIsDragging(false);
      handleFiles(e.dataTransfer.files);
    },
    [handleFiles],
  );

  // ── Staged remove (mark for deletion, don't delete yet) ─
  const handleRemove = useCallback(
    (id: string) => {
      const image = images.find((img) => img.id === id);
      if (!image) return;

      const isPendingUpload = id.startsWith('pending-') || id.startsWith('uploading-');

      if (isPendingUpload) {
        // Just remove from UI — not yet uploaded or just staged
        onImagesChange(images.filter((img) => img.id !== id));
      } else {
        // Mark for deletion (staged) — will delete from Cloudinary on save
        setPendingDeletes((prev) => [...prev, image]);
        // Remove from visible images
        onImagesChange(images.filter((img) => img.id !== id));
      }
    },
    [images, onImagesChange],
  );

  // ── Set primary ────────────────────────────────────────
  const handleSetPrimary = useCallback(
    (id: string) => {
      const reordered = images.filter((img) => img.id !== id);
      const primary = images.find((img) => img.id === id);
      if (primary) {
        reordered.unshift({ ...primary, orden: 0 });
        reordered.forEach((img, idx) => (img.orden = idx));
        onImagesChange([...reordered]);
      }
    },
    [images, onImagesChange],
  );
  
  // Cleanup on unmount
  useEffect(() => {
    return () => {
      pendingUploads.forEach((task) => task.abortController?.abort());
    };
  }, [pendingUploads]);

  // ── Compute effective image count for display ──────────
  const effectiveCount = images.length + pendingUploads.filter((t) => t.status === 'done').length;

  return (
    <div className="space-y-4">
      {/* Staging indicators */}
      {(pendingDeletes.length > 0 || pendingUploads.length > 0) && (
        <div className="flex flex-wrap gap-2">
          {pendingDeletes.map((img) => (
            <div
              key={img.id}
              className="flex items-center gap-1.5 px-3 py-1.5 rounded-full bg-red-500/10 border border-red-500/20 text-red-400 text-xs"
            >
              <Trash2 className="w-3 h-3" />
              <span>Se eliminará al guardar</span>
            </div>
          ))}
          {pendingUploads.filter((t) => t.status === 'uploading').map((task) => (
            <div
              key={task.file.name}
              className="flex items-center gap-1.5 px-3 py-1.5 rounded-full bg-sky-500/10 border border-sky-500/20 text-sky-400 text-xs"
            >
              <Loader2 className="w-3 h-3 animate-spin" />
              <span>Subiendo {task.file.name}... {task.progress}%</span>
            </div>
          ))}
        </div>
      )}

      {/* Drop Zone */}
      <div
        onDragOver={(e) => {
          e.preventDefault();
          setIsDragging(true);
        }}
        onDragLeave={() => setIsDragging(false)}
        onDrop={handleDrop}
        className={`
          relative border-2 border-dashed rounded-2xl p-8 text-center transition-all duration-200 cursor-pointer
          ${isDragging ? 'border-sky-400 bg-sky-500/10' : 'border-slate-600 hover:border-slate-400 hover:bg-slate-800/50'}
          ${isUploading ? 'pointer-events-none opacity-60' : ''}
        `}
        onClick={() => {
          const input = document.createElement('input');
          input.type = 'file';
          input.accept = accept;
          input.multiple = maxFiles > 1;
          input.onchange = (e) => handleFiles((e.target as HTMLInputElement).files);
          input.click();
        }}
      >
        {isUploading ? (
          <div className="flex flex-col items-center gap-3">
            <Loader2 className="w-10 h-10 text-sky-500 animate-spin" />
            <p className="text-slate-400 font-bold">Subiendo imágenes a Cloudinary...</p>
          </div>
        ) : (
          <div className="flex flex-col items-center gap-3">
            <div className="w-14 h-14 bg-slate-700 rounded-full flex items-center justify-center">
              <CloudUpload className="w-7 h-7 text-slate-400" />
            </div>
            <div>
              <p className="text-slate-300 font-bold">
                Arrastra imágenes aquí o{' '}
                <span className="text-sky-400 underline">haz clic para buscar</span>
              </p>
              <p className="text-slate-500 text-sm mt-1">
                JPG, PNG, WebP, GIF · Máx. 10MB · {effectiveCount}/{maxFiles} imágenes
              </p>
              <div className="mt-3" onClick={e => e.stopPropagation()}>
                <ImagePickerFromLibrary
                  onSelect={(url, publicId) => {
                    const newImg: GaleriaImagen = {
                      id: '00000000-0000-0000-0000-' + Date.now().toString(16).padStart(12, '0'),
                      url,
                      publicId,
                      orden: images.length,
                    };
                    onImagesChange([...images, newImg]);
                  }}
                  folder={folder}
                  buttonText="Elegir de Biblioteca"
                />
              </div>
            </div>
          </div>
        )}
      </div>

      {/* Image Grid */}
      {images.length > 0 && (
        <div className="grid grid-cols-2 sm:grid-cols-3 md:grid-cols-4 gap-3">
          {images.map((img, index) => {
            const isPendingDelete = pendingDeletes.some((d) => d.id === img.id);
            return (
              <div
                key={img.id || `img-${index}`}
                className={`
                  relative aspect-video rounded-xl overflow-hidden border-2 transition-all
                  ${isPendingDelete ? 'border-red-500/50 opacity-50 line-through' : index === 0 ? 'border-amber-400 ring-2 ring-amber-400/30' : 'border-slate-700'}
                `}
              >
                <img src={img.url} alt={`Imagen ${index + 1}`} className="w-full h-full object-cover" />

                {/* Upload progress overlay */}
                {img.id && uploadProgress[img.id] !== undefined && (
                  <div className="absolute inset-0 bg-black/60 flex items-center justify-center">
                    <div className="w-16 h-16 relative">
                      <svg className="w-full h-full -rotate-90" viewBox="0 0 36 36">
                        <circle cx="18" cy="18" r="16" fill="none" stroke="#334155" strokeWidth="2" />
                        <circle
                          cx="18"
                          cy="18"
                          r="16"
                          fill="none"
                          stroke="#0ea5e9"
                          strokeWidth="2"
                          strokeDasharray={`${uploadProgress[img.id]} 100`}
                          className="transition-all duration-200"
                        />
                      </svg>
                      <span className="absolute inset-0 flex items-center justify-center text-white text-xs font-bold">
                        {uploadProgress[img.id]}%
                      </span>
                    </div>
                  </div>
                )}

                {/* Pending delete badge */}
                {isPendingDelete && (
                  <div className="absolute inset-0 bg-red-900/40 flex items-center justify-center">
                    <div className="flex items-center gap-1 px-3 py-1.5 bg-red-600 rounded-full text-white text-xs font-bold">
                      <Trash2 className="w-3 h-3" />
                      Se eliminará
                    </div>
                  </div>
                )}

                {/* Primary badge */}
                {index === 0 && !isPendingDelete && (
                  <div className="absolute top-2 left-2 px-2 py-0.5 bg-amber-400 text-stone-900 text-[10px] font-black uppercase rounded-full">
                    Principal
                  </div>
                )}

                {/* Hover overlay */}
                <div className="absolute inset-0 bg-black/0 hover:bg-black/60 transition-all flex items-center justify-center gap-2 opacity-0 hover:opacity-100">
                  <button
                    type="button"
                    onClick={() => img.id && handleSetPrimary(img.id)}
                    className="p-2 bg-white/20 backdrop-blur-sm text-white rounded-full hover:bg-white/40 transition-colors"
                    title="Establecer como principal"
                  >
                    <ImageIcon className="w-4 h-4" />
                  </button>
                  <button
                    type="button"
                    onClick={() => img.id && handleRemove(img.id)}
                    className="p-2 bg-red-500/80 text-white rounded-full hover:bg-red-600 transition-colors"
                    title={isPendingDelete ? 'Restaurar imagen' : 'Eliminar'}
                  >
                    {isPendingDelete ? <CheckCircle className="w-4 h-4" /> : <X className="w-4 h-4" />}
                  </button>
                </div>

                {/* Index */}
                <div className="absolute bottom-2 right-2 px-1.5 py-0.5 bg-black/50 text-white text-[10px] font-bold rounded">
                  {index + 1}
                </div>
              </div>
            );
          })}
        </div>
      )}

      {/* Pending uploads grid */}
      {pendingUploads.filter((t) => t.status === 'uploading' || t.status === 'done').length > 0 && (
        <div className="grid grid-cols-2 sm:grid-cols-3 md:grid-cols-4 gap-3">
          {pendingUploads
            .filter((t) => t.status === 'uploading' || t.status === 'done')
            .map((task) => (
              <div
                key={task.file.name}
                className={`relative aspect-video rounded-xl overflow-hidden border-2 ${
                  task.status === 'done' ? 'border-emerald-500' : 'border-sky-500'
                }`}
              >
                <div className="w-full h-full bg-slate-800 flex items-center justify-center">
                  {task.status === 'done' ? (
                    <div className="flex flex-col items-center gap-2">
                      <CheckCircle className="w-8 h-8 text-emerald-400" />
                      <span className="text-xs text-emerald-400 font-bold">Lista</span>
                    </div>
                  ) : (
                    <div className="flex flex-col items-center gap-2">
                      <Loader2 className="w-8 h-8 text-sky-400 animate-spin" />
                      <span className="text-xs text-sky-400 font-bold">{task.progress}%</span>
                    </div>
                  )}
                </div>
                <div className="absolute bottom-2 left-2 right-2 px-2 py-1 bg-black/60 text-white text-[10px] rounded truncate">
                  {task.file.name}
                </div>
              </div>
            ))}
        </div>
      )}

      {images.length > 0 && (
        <p className="text-[10px] text-slate-500">
          Primera imagen = imagen principal. Click en el icono de imagen para establecer como principal.
          {pendingDeletes.length > 0 && (
            <span className="text-red-400 ml-1">· {pendingDeletes.length} imagen(es) se eliminarán al guardar.</span>
          )}
        </p>
      )}
    </div>
  );
}
