import { ImageLoaderConfig } from '@angular/common';

const CLOUDINARY_UPLOAD = /^(https:\/\/res\.cloudinary\.com\/[^/]+\/image\/upload\/)(.+)$/;

/** Insere uma transformação do Cloudinary na URL. Fotos de outros lugares ficam como estão. */
export function transformCloudinary(url: string, transformation: string): string {
  return url.replace(CLOUDINARY_UPLOAD, `$1${transformation}/$2`);
}

/** Pede ao Cloudinary a foto na largura que a tela precisa e no formato mais leve que o navegador aceita. */
export function imageLoader({ src, width }: ImageLoaderConfig): string {
  return transformCloudinary(src, `f_auto,q_auto${width ? `,c_limit,w_${width}` : ''}`);
}
