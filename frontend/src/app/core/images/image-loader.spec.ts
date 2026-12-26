import { imageLoader } from './image-loader';

describe('imageLoader', () => {
  const photo = 'https://res.cloudinary.com/casal/image/upload/v1/nossosabor/abc.jpg';

  it('pede ao Cloudinary a largura da tela', () => {
    expect(imageLoader({ src: photo, width: 800 })).toBe(
      'https://res.cloudinary.com/casal/image/upload/f_auto,q_auto,c_limit,w_800/v1/nossosabor/abc.jpg',
    );
  });

  it('não mexe em fotos de fora do Cloudinary', () => {
    const local = 'http://localhost:5174/uploads/abc.jpg';
    expect(imageLoader({ src: local, width: 800 })).toBe(local);
  });
});
