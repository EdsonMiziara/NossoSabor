import { formatCoordinates, parseCoordinates } from './coordinates';

describe('coordenadas do formulário', () => {
  it('lê o texto copiado do Google Maps', () => {
    const expected = { latitude: -19.7472, longitude: -47.9392 };
    expect(parseCoordinates('-19.7472, -47.9392')).toEqual(expected);
    expect(parseCoordinates('(-19.7472,-47.9392)')).toEqual(expected);
  });

  it.each(['', '-19.7472', '-19,7472, -47,9392', '91, 0', '0, 181', 'Rua A, 10'])(
    'recusa "%s"',
    (text) => expect(parseCoordinates(text)).toBeNull(),
  );

  it('mostra de volta as coordenadas recebidas da API', () => {
    expect(formatCoordinates({ latitude: -19.7472, longitude: -47.9392 })).toBe(
      '-19.7472, -47.9392',
    );
    expect(formatCoordinates({ latitude: null, longitude: null })).toBe('');
  });
});
