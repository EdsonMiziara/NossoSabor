import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { EmptyState } from '../../shared/ui/empty-state/empty-state';

@Component({
  selector: 'app-not-found-page',
  imports: [RouterLink, EmptyState],
  template: `
    <section class="container section">
      <app-empty-state
        icon="no_meals"
        title="Essa página saiu do cardápio"
        description="O endereço que você procurou não existe (ou mudou de lugar)."
      >
        <a routerLink="/" class="btn btn-soft btn-sm">Voltar ao início</a>
      </app-empty-state>
    </section>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NotFoundPage {}
