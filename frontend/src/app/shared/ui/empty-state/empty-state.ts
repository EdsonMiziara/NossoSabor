import { ChangeDetectionStrategy, Component, input } from '@angular/core';

@Component({
  selector: 'app-empty-state',
  template: `
    <span class="icon" aria-hidden="true">{{ icon() }}</span>
    <h3>{{ title() }}</h3>
    @if (description()) {
      <p>{{ description() }}</p>
    }
    <ng-content />
  `,
  styles: `
    :host {
      display: grid;
      justify-items: center;
      gap: 10px;
      padding: 56px 24px;
      text-align: center;
      border: 1.5px dashed var(--line);
      border-radius: var(--radius-lg);
      color: var(--ink-soft);
    }
    .icon {
      display: grid;
      place-items: center;
      width: 64px;
      height: 64px;
      border-radius: 50%;
      background: var(--primary-soft);
      color: var(--primary);
      font-size: 2rem;
    }
    h3 {
      font-size: 1.35rem;
      color: var(--ink);
    }
    p {
      max-width: 42ch;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EmptyState {
  readonly icon = input('restaurant');
  readonly title = input.required<string>();
  readonly description = input<string>();
}
