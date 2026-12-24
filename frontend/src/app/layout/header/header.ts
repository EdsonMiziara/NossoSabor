import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { NavigationEnd, Router, RouterLink, RouterLinkActive } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { filter } from 'rxjs';
import { AuthStore } from '../../core/auth/auth-store';
import { ToastService } from '../../core/toast/toast-service';

@Component({
  selector: 'app-header',
  imports: [RouterLink, RouterLinkActive],
  templateUrl: './header.html',
  styleUrl: './header.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    '[class.scrolled]': 'scrolled()',
    '(window:scroll)': 'onScroll()',
    '(document:keydown.escape)': 'menuOpen.set(false)',
  },
})
export class Header {
  protected readonly auth = inject(AuthStore);
  private readonly toast = inject(ToastService);
  protected readonly menuOpen = signal(false);
  protected readonly scrolled = signal(false);

  protected readonly links = [
    { path: '/', label: 'Início', exact: true },
    { path: '/restaurantes', label: 'Restaurantes', exact: false },
    { path: '/sobre', label: 'Sobre nós', exact: false },
    { path: '/contato', label: 'Contato', exact: false },
  ];

  constructor() {
    inject(Router)
      .events.pipe(
        filter((e) => e instanceof NavigationEnd),
        takeUntilDestroyed(),
      )
      .subscribe(() => this.menuOpen.set(false));
  }

  protected onScroll(): void {
    this.scrolled.set(window.scrollY > 8);
  }

  protected logout(): void {
    this.auth.logout().subscribe((confirmed) => {
      if (confirmed) this.toast.success('Você saiu em todos os aparelhos.');
      else
        this.toast.error(
          'Você saiu deste aparelho, mas as sessões em outros podem continuar abertas.',
        );
    });
  }

  protected firstName(): string {
    return this.auth.user()?.displayName.split(' ')[0] ?? '';
  }
}
