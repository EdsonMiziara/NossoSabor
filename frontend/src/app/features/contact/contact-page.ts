import { HttpClient } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { problemMessage } from '../../core/api/problem';
import { ToastService } from '../../core/toast/toast-service';
import { CONTACT } from './contact-info';

@Component({
  selector: 'app-contact-page',
  imports: [ReactiveFormsModule],
  templateUrl: './contact-page.html',
  styleUrl: './contact-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ContactPage {
  private readonly http = inject(HttpClient);
  private readonly toast = inject(ToastService);
  private readonly fb = inject(NonNullableFormBuilder);

  protected readonly sending = signal(false);
  protected readonly sent = signal(false);

  protected readonly emailForm = this.fb.group({
    nome: ['', [Validators.required, Validators.maxLength(100)]],
    email: ['', [Validators.required, Validators.email]],
    mensagem: ['', [Validators.required, Validators.maxLength(2000)]],
  });

  protected readonly whatsappForm = this.fb.group({
    text: ['', Validators.required],
  });

  protected sendEmail(): void {
    if (this.emailForm.invalid) {
      this.emailForm.markAllAsTouched();
      return;
    }

    this.sending.set(true);
    this.http
      .post(CONTACT.formspreeEndpoint, this.emailForm.getRawValue(), {
        headers: { Accept: 'application/json' },
      })
      .subscribe({
        next: () => {
          this.sending.set(false);
          this.sent.set(true);
          this.emailForm.reset();
        },
        error: (error: unknown) => {
          this.sending.set(false);
          this.toast.error(problemMessage(error, 'Não foi possível enviar sua mensagem.'));
        },
      });
  }

  protected openWhatsapp(): void {
    if (this.whatsappForm.invalid) {
      this.whatsappForm.markAllAsTouched();
      return;
    }

    const text = encodeURIComponent(this.whatsappForm.getRawValue().text);
    window.open(`https://wa.me/${CONTACT.whatsapp}?text=${text}`, '_blank', 'noopener');
  }
}
