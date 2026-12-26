import { afterNextRender, ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { AuthStore } from './core/auth/auth-store';
import { Footer } from './layout/footer/footer';
import { Header } from './layout/header/header';
import { Toasts } from './layout/toasts/toasts';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, Header, Footer, Toasts],
  template: `
    <a class="skip-link" href="#conteudo">Pular para o conteúdo</a>
    <app-header />
    <main id="conteudo" tabindex="-1">
      <router-outlet />
    </main>
    <app-footer />
    <app-toasts />
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      min-height: 100dvh;
    }
    main {
      flex: 1;
      outline: none;
    }
    .skip-link {
      position: absolute;
      left: 16px;
      top: -48px;
      z-index: 100;
      padding: 8px 16px;
      border-radius: var(--radius-pill);
      background: var(--ink);
      color: var(--bg);
    }
    .skip-link:focus {
      top: 12px;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class App {
  constructor() {
    const auth = inject(AuthStore);
    afterNextRender(() => {
      if (auth.isAuthenticated()) auth.refreshUser().subscribe();
    });
  }
}
