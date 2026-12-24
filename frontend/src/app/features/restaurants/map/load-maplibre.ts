export type MapLibre = typeof import('maplibre-gl');

/** Baixa o MapLibre, o CSS e o worker dele, que o build copia para /maplibre (veja o angular.json). */
export async function loadMapLibre(): Promise<MapLibre> {
  const library = await import('maplibre-gl');
  // A versão na URL evita que o navegador reaproveite arquivos antigos depois de uma atualização.
  const assetUrl = (file: string) =>
    new URL(`maplibre/${file}?v=${library.getVersion()}`, document.baseURI).href;

  library.setWorkerUrl(assetUrl('maplibre-gl-worker.mjs'));
  await loadStylesheet(assetUrl('maplibre-gl.css'));
  return library;
}

function loadStylesheet(href: string): Promise<void> {
  if (document.head.querySelector(`link[href="${href}"]`)) return Promise.resolve();

  return new Promise((resolve, reject) => {
    const link = document.createElement('link');
    link.rel = 'stylesheet';
    link.href = href;
    link.onload = () => resolve();
    link.onerror = () => {
      link.remove();
      reject(new Error('O CSS do mapa não carregou.'));
    };
    document.head.append(link);
  });
}
