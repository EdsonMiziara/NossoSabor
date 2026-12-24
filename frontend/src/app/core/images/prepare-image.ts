export const ACCEPTED_IMAGE_TYPES = 'image/jpeg,image/png,image/webp,image/gif';

const MB = 1024 * 1024;
/** Limite do arquivo escolhido: abrir uma foto maior pode travar o celular. */
const MAX_SOURCE_BYTES = 30 * MB;
/** Limite da API para o que é enviado. */
const MAX_UPLOAD_BYTES = 5 * MB;
/** Maior lado da foto que o site guarda. */
const MAX_SIDE = 1600;
const JPEG_QUALITY = 0.86;

/** A mensagem pode ser mostrada ao autor. */
export class InvalidImageError extends Error {}

/**
 * Redesenha a foto antes do envio: só passa o que o navegador consegue abrir como imagem,
 * no tamanho que o site usa e sem os metadados (entre eles, a localização de onde foi tirada).
 */
export async function prepareImage(file: File): Promise<File> {
  if (!ACCEPTED_IMAGE_TYPES.split(',').includes(file.type)) {
    throw new InvalidImageError('Use uma imagem JPG, PNG, WEBP ou GIF.');
  }
  if (file.size > MAX_SOURCE_BYTES) {
    throw new InvalidImageError('A imagem deve ter até 30 MB.');
  }

  const image = await redraw(file);
  if (image.size > MAX_UPLOAD_BYTES) {
    throw new InvalidImageError('A imagem ficou grande demais. Tente outra foto.');
  }
  return new File([image], 'foto.jpg', { type: image.type });
}

async function redraw(file: File): Promise<Blob> {
  const bitmap = await createImageBitmap(file).catch(() => {
    throw new InvalidImageError('Não conseguimos abrir esse arquivo como imagem.');
  });
  const scale = Math.min(1, MAX_SIDE / Math.max(bitmap.width, bitmap.height));

  const canvas = document.createElement('canvas');
  canvas.width = Math.round(bitmap.width * scale);
  canvas.height = Math.round(bitmap.height * scale);

  const context = canvas.getContext('2d')!;
  // JPEG não tem transparência; sem o fundo, ela viraria preto.
  context.fillStyle = '#fff';
  context.fillRect(0, 0, canvas.width, canvas.height);
  context.drawImage(bitmap, 0, 0, canvas.width, canvas.height);
  bitmap.close();

  const blob = await new Promise<Blob | null>((resolve) =>
    canvas.toBlob(resolve, 'image/jpeg', JPEG_QUALITY),
  );
  if (!blob) throw new InvalidImageError('Não conseguimos preparar essa imagem. Tente outra foto.');
  return blob;
}
