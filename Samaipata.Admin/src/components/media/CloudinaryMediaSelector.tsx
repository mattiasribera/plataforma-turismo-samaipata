import { useState, useRef, useEffect, useCallback } from 'react';
import { FolderOpen, Loader2, Upload } from 'lucide-react';
import { getBaseUrl } from '../../lib/api/config';
import { toast } from 'sonner';

declare global {
  interface Window {
    cloudinary: {
      createMediaLibrary: (config: Record<string, unknown>, widgetOptions?: Record<string, unknown>) => { show: () => void; close: () => void };
      openUploadWidget: (config: Record<string, unknown>, callback: (error: unknown | null, result: unknown) => void) => void;
    };
  }
}

export interface CloudinaryMediaAsset {
  url: string;
  publicId: string;
  format?: string;
  width?: number;
  height?: number;
}

export interface CloudinaryMediaSelectorProps {
  onImageSelected?: (url: string, publicId: string) => void;
  onImagesSelected?: (assets: CloudinaryMediaAsset[]) => void;
  buttonText?: string;
  uploadButtonText?: string;
  initialImageUrl?: string;
  folder?: string;
  mode?: 'single' | 'multiple';
  disabled?: boolean;
  allowUpload?: boolean;
}

interface SignatureData {
  signature: string;
  timestamp: number;
  apiKey: string;
  cloudName: string;
}

export function CloudinaryMediaSelector({
  onImageSelected,
  onImagesSelected,
  buttonText = 'Abrir Biblioteca de Medios',
  uploadButtonText = 'Subir Nuevo Archivo',
  initialImageUrl,
  folder = 'samaipata/media',
  mode = 'single',
  disabled = false,
  allowUpload = false,
}: CloudinaryMediaSelectorProps) {
  const [loading, setLoading] = useState(false);
  const [isAuthenticating, setIsAuthenticating] = useState(true);
  const [signatureData, setSignatureData] = useState<SignatureData | null>(null);
  const [envError, setEnvError] = useState<string | null>(null);
  const widgetContainerRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    const cloudName = import.meta.env.VITE_CLOUDINARY_CLOUD_NAME;
    
    if (!cloudName) {
      setEnvError('Cloudinary no configurado');
      setIsAuthenticating(false);
      return;
    }

    const fetchSignature = async () => {
      try {
        const res = await fetch(`${getBaseUrl()}/v1/media/signature`, {
          credentials: 'include',
        });
        
        if (res.ok) {
          const data = await res.json();
          if (data.signature && data.timestamp && data.apiKey) {
            setSignatureData(data);
          }
        }
      } catch (err) {
        if (import.meta.env.DEV) console.warn('Error fetching signature:', err);
      } finally {
        setIsAuthenticating(false);
      }
    };

    fetchSignature();
  }, []);

  const openWidget = useCallback(async () => {
    const cloudName = import.meta.env.VITE_CLOUDINARY_CLOUD_NAME;

    if (!signatureData) {
      toast.error('Autenticación no disponible. Recarga la página.');
      return;
    }

    if (!window.cloudinary) {
      toast.error('Cloudinary widget no cargado');
      return;
    }

    setLoading(true);

    const username = import.meta.env.VITE_CLOUDINARY_USERNAME;
    const uploadPreset = import.meta.env.VITE_CLOUDINARY_UPLOAD_PRESET || 'samaipata_unsigned';

    const widgetConfig: Record<string, unknown> = {
      cloud_name: cloudName,
      username: username || undefined,
      uploadPreset: uploadPreset,
      folder: { path: folder },
      inlineContainer: widgetContainerRef.current || undefined,
      authenticated: true,
      signature: signatureData.signature,
      timestamp: signatureData.timestamp,
      api_key: signatureData.apiKey,
    };

    if (import.meta.env.DEV) console.log('[CloudinaryMediaSelector] Config:', {
      cloud_name: widgetConfig.cloud_name,
      username: widgetConfig.username,
      api_key: widgetConfig.api_key,
    });

    interface CloudinaryRawAsset {
      secure_url?: string;
      url?: string;
      public_id: string;
      format?: string;
      width?: number;
      height?: number;
    }

    const handleInsert = (data: unknown) => {
      if (import.meta.env.DEV) console.log('[CloudinaryMediaSelector] Insert:', data);

      let rawItems: CloudinaryRawAsset[] = [];
      if (Array.isArray(data)) {
        rawItems = data as CloudinaryRawAsset[];
      } else if (data && typeof data === 'object' && 'assets' in data && Array.isArray((data as Record<string, unknown>).assets)) {
        rawItems = (data as Record<string, unknown>).assets as CloudinaryRawAsset[];
      } else if (
        data && typeof data === 'object' && 'data' in data &&
        (data as Record<string, unknown>).data && typeof (data as Record<string, unknown>).data === 'object' &&
        'assets' in ((data as Record<string, unknown>).data as Record<string, unknown>) &&
        Array.isArray(((data as Record<string, unknown>).data as Record<string, unknown>).assets)
      ) {
        rawItems = ((data as Record<string, unknown>).data as Record<string, unknown>).assets as CloudinaryRawAsset[];
      } else {
        if (import.meta.env.DEV) console.error('[CloudinaryMediaSelector] Unexpected data format:', data);
        toast.error('Error al procesar selección');
        return;
      }

      if (rawItems.length === 0) return;

      const assets: CloudinaryMediaAsset[] = rawItems.map((item) => ({
        url: item.secure_url || item.url || '',
        publicId: item.public_id,
        format: item.format,
        width: item.width,
        height: item.height,
      }));

      if (mode === 'single') {
        const asset = assets[0];
        onImageSelected?.(asset.url, asset.publicId);
      } else {
        onImagesSelected?.(assets);
      }

      toast.success(`${assets.length} imagen(es) seleccionada(s)`);
    };

    const widget = window.cloudinary.createMediaLibrary(
      widgetConfig,
      { insertHandler: handleInsert }
    );

    widget.show();
    setLoading(false);
  }, [signatureData, folder, mode, onImageSelected, onImagesSelected]);

  const openUploadWidget = useCallback(() => {
    const cloudName = import.meta.env.VITE_CLOUDINARY_CLOUD_NAME;

    if (!window.cloudinary) {
      toast.error('Cloudinary widget no cargado');
      return;
    }

    setLoading(true);

    const uploadPreset = import.meta.env.VITE_CLOUDINARY_UPLOAD_PRESET || 'samaipata_unsigned';

    const uploadConfig: Record<string, unknown> = {
      cloud_name: cloudName,
      uploadPreset: uploadPreset,
      folder: folder,
      sources: ['local'],
      multiple: mode === 'multiple',
    };

    const callback = (error: unknown | null, result: unknown) => {
      setLoading(false);

      if (error) {
        if (import.meta.env.DEV) console.error('[CloudinaryUploadWidget] Error:', error);
        toast.error('Error al subir archivo');
        return;
      }

      if (result && typeof result === 'object' && 'event' in result && (result as Record<string, unknown>).event === 'success') {
        const info = (result as Record<string, unknown>).info as Record<string, unknown> | undefined;
        if (info) {
          const url = info.secure_url as string;
          const publicId = info.public_id as string;
          onImageSelected?.(url, publicId);
          toast.success('Archivo subido correctamente');
        }
      }
    };

    window.cloudinary.openUploadWidget(uploadConfig, callback);
  }, [folder, mode, onImageSelected]);

  const isReady = !isAuthenticating && !envError && signatureData && !disabled;

  return (
    <>
      <div className="flex flex-wrap gap-3">
        <button
          onClick={openWidget}
          disabled={!isReady || loading}
          className="inline-flex items-center gap-2 px-4 py-2 bg-purple-600 hover:bg-purple-700 disabled:bg-purple-400 disabled:cursor-not-allowed text-white font-medium rounded-lg transition-colors"
        >
          {loading || isAuthenticating ? (
            <Loader2 className="w-4 h-4 animate-spin" />
          ) : (
            <FolderOpen className="w-4 h-4" />
          )}
          {isAuthenticating ? 'Autenticando...' : loading ? 'Abriendo...' : buttonText}
        </button>

        {allowUpload && (
          <button
            onClick={openUploadWidget}
            disabled={!isReady || loading}
            className="inline-flex items-center gap-2 px-4 py-2 bg-emerald-600 hover:bg-emerald-700 disabled:bg-emerald-400 disabled:cursor-not-allowed text-white font-medium rounded-lg transition-colors"
          >
            <Upload className="w-4 h-4" />
            {uploadButtonText}
          </button>
        )}
      </div>

      {envError && (
        <p className="mt-2 text-sm text-red-500">{envError}</p>
      )}

      <div ref={widgetContainerRef} className="hidden" />
    </>
  );
}