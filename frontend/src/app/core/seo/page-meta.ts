import { DOCUMENT, inject, Injectable } from '@angular/core';
import { Meta, Title } from '@angular/platform-browser';
import { RouterStateSnapshot, TitleStrategy } from '@angular/router';
import { ImageUrlPipe } from '../../shared/pipes';
import { transformCloudinary } from '../images/image-loader';
import { RestaurantDetail } from '../models';

/** Endereço público do site, usado nos links que saem dele (prévia, canonical e sitemap). */
const SITE_URL = 'https://nossosabor.edsonmiziara.com';
const DEFAULT_IMAGE = `${SITE_URL}/images/previa.jpg`;
const DEFAULT_DESCRIPTION =
  'Um casal apaixonado por comida avaliando, com carinho e sinceridade, os restaurantes de Uberaba e região.';

/** O WhatsApp ignora prévias acima de 600 KB: JPEG neste tamanho fica bem abaixo. */
const PREVIEW_TRANSFORMATION = 'f_jpg,q_auto,c_fill,w_1200,h_630';

interface PageMeta {
  title: string;
  description: string;
  path: string;
  image: string;
}

/** A cada navegação, atualiza o título e os dados que buscadores e a prévia do WhatsApp leem. */
@Injectable({ providedIn: 'root' })
export class PageMetaStrategy extends TitleStrategy {
  private readonly title = inject(Title);
  private readonly meta = inject(Meta);
  private readonly document = inject(DOCUMENT);
  private readonly imageUrl = new ImageUrlPipe();

  override updateTitle(snapshot: RouterStateSnapshot): void {
    this.apply({
      title: this.buildTitle(snapshot) ?? 'Nosso Sabor',
      description: DEFAULT_DESCRIPTION,
      path: snapshot.url.split(/[?#]/)[0],
      image: DEFAULT_IMAGE,
    });
  }

  describeRestaurant({ name, summary, slug, coverImageUrl }: RestaurantDetail): void {
    const cover = this.imageUrl.transform(coverImageUrl);
    this.apply({
      title: `${name} · Nosso Sabor`,
      description: summary,
      path: `/restaurantes/${slug}`,
      image: cover ? transformCloudinary(cover, PREVIEW_TRANSFORMATION) : DEFAULT_IMAGE,
    });
  }

  private apply({ title, description, path, image }: PageMeta): void {
    const url = SITE_URL + path;

    this.title.setTitle(title);
    this.meta.updateTag({ name: 'description', content: description });
    this.meta.updateTag({ name: 'twitter:card', content: 'summary_large_image' });

    const openGraph = { title, description, url, image, type: 'website', locale: 'pt_BR' };
    for (const [name, content] of Object.entries(openGraph)) {
      this.meta.updateTag({ property: `og:${name}`, content });
    }

    this.setCanonical(url);
  }

  private setCanonical(url: string): void {
    let link = this.document.head.querySelector<HTMLLinkElement>('link[rel="canonical"]');
    if (!link) {
      link = this.document.createElement('link');
      link.rel = 'canonical';
      // O DOM do servidor não tem o método append().
      this.document.head.appendChild(link);
    }
    link.href = url;
  }
}
