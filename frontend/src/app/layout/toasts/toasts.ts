import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { ToastService } from '../../core/toast/toast-service';

const ICONS = { success: 'check_circle', error: 'error', info: 'info' } as const;

@Component({
  selector: 'app-toasts',
  template: `
    @for (toast of toasts.toasts(); track toast.id) {
      <div class="toast" [class]="toast.kind" role="status">
        <span class="icon filled" aria-hidden="true">{{ icons[toast.kind] }}</span>
        <span>{{ toast.message }}</span>
        <button type="button" (click)="toasts.dismiss(toast.id)" aria-label="Fechar">
          <span class="icon" aria-hidden="true">close</span>
        </button>
      </div>
    }
  `,
  styles: `
    :host {
      position: fixed;
      right: 16px;
      bottom: 16px;
      z-index: 100;
      display: grid;
      gap: 10px;
      width: min(380px, calc(100vw - 32px));
    }
    .toast {
      display: flex;
      align-items: center;
      gap: 12px;
      padding: 14px 16px;
      border-radius: var(--radius);
      background: var(--ink);
      color: var(--bg);
      box-shadow: var(--shadow-lg);
      animation: fade-up 0.35s var(--ease);
      font-size: 0.92rem;
    }
    .success .icon:first-child {
      color: #7fd18f;
    }
    .error .icon:first-child {
      color: #ff9b8f;
    }
    .info .icon:first-child {
      color: var(--star);
    }
    button {
      margin-left: auto;
      border: 0;
      background: none;
      color: inherit;
      opacity: 0.7;
      cursor: pointer;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Toasts {
  protected readonly toasts = inject(ToastService);
  protected readonly icons = ICONS;
}
