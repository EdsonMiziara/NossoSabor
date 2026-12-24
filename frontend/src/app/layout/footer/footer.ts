import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CONTACT } from '../../features/contact/contact-info';

@Component({
  selector: 'app-footer',
  imports: [RouterLink],
  template: `
    <div class="container inner">
      <div class="brand">
        <img src="images/logo.webp" alt="" width="40" height="40" />
        <div>
          <strong>Nosso Sabor</strong>
          <p>Um casal, muitas mesas e memórias em Uberaba e região.</p>
        </div>
      </div>

      <nav aria-label="Rodapé">
        <a routerLink="/restaurantes">Restaurantes</a>
        <a routerLink="/sobre">Sobre nós</a>
        <a routerLink="/contato">Contato</a>
        <a [href]="whatsappUrl" target="_blank" rel="noopener">WhatsApp</a>
      </nav>

      <p class="copy">
        © {{ year }} Nosso Sabor · Feito com
        <span class="icon filled" aria-hidden="true">favorite</span> e fome
      </p>
    </div>
  `,
  styleUrl: './footer.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Footer {
  protected readonly year = new Date().getFullYear();
  protected readonly whatsappUrl = `https://wa.me/${CONTACT.whatsapp}`;
}
