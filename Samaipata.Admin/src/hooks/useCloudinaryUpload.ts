import imageCompression from 'browser-image-compression';
import apiClient from '../lib/api/axios-client';

interface CloudinarySignature {
  signature: string;
  timestamp: number;
  apiKey: string;
  cloudName: string;
}

interface CloudinaryUploadResult {
  publicId: string;
  url: string;
}

export async function compressImage(file: File): Promise<File> {
  return imageCompression(file, {
    maxSizeMB: 0.5,
    maxWidthOrHeight: 2000,
    useWebWorker: true,
    fileType: 'image/webp',
  });
}

export async function uploadToCloudinary(compressedFile: File, folder?: string): Promise<CloudinaryUploadResult> {
  const sig = await apiClient.get<CloudinarySignature>('/v1/media/signature');

  const formData = new FormData();
  formData.append('file', compressedFile);
  formData.append('timestamp', String(sig.timestamp));
  formData.append('api_key', sig.apiKey);
  formData.append('signature', sig.signature);
  if (folder) formData.append('folder', folder);

  const uploadRes = await fetch(
    `https://api.cloudinary.com/v1_1/${sig.cloudName}/image/upload`,
    { method: 'POST', body: formData }
  );

  if (!uploadRes.ok) {
    const err = await uploadRes.json().catch(() => ({}));
    throw new Error(err.error?.message || `Cloudinary upload failed: ${uploadRes.statusText}`);
  }

  const result = await uploadRes.json();

  return {
    publicId: result.public_id as string,
    url: result.secure_url as string,
  };
}
