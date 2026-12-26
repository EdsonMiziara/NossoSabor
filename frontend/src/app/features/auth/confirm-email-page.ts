import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { problemMessage } from '../../core/api/problem';
import { AuthStore } from '../../core/auth/auth-store';
import { EmailConfirmation } from '../../core/models';

/**
 * Aberta pelo link do e-mail. Espera um clique porque alguns serviços de e-mail abrem os links sozinhos,
 * para procurar vírus, e gastariam o código.
 */
@Component({
  selector: 'app-confirm-email-page',
  imports: [RouterLink],
  templateUrl: './confirm-email-page.html',
  styleUrl: './login-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ConfirmEmailPage {
  protected readonly auth = inject(AuthStore);

  protected readonly code = toSignal(inject(ActivatedRoute).fragment);
  protected readonly submitting = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly result = signal<EmailConfirmation | null>(null);

  protected confirm(code: string): void {
    this.submitting.set(true);
    this.error.set(null);
    this.auth.confirmEmail(code).subscribe({
      next: (result) => this.result.set(result),
      error: (error: unknown) => {
        this.submitting.set(false);
        this.error.set(problemMessage(error));
      },
    });
  }
}
