import {
  ChangeDetectionStrategy,
  Component,
  effect,
  inject,
  signal,
  untracked,
} from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { problemMessage } from '../../../core/api/problem';
import { Profile, roleLabel } from '../../../core/models';
import { AuthStore } from '../../../core/auth/auth-store';
import { MIN_PASSWORD_LENGTH, passwordsMatch } from '../../../core/auth/password-rules';
import { ToastService } from '../../../core/toast/toast-service';
import { ImageUpload } from '../image-upload/image-upload';

@Component({
  selector: 'app-account-page',
  imports: [ReactiveFormsModule, RouterLink, ImageUpload],
  templateUrl: './account-page.html',
  styleUrl: './account-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AccountPage {
  protected readonly auth = inject(AuthStore);
  protected readonly roleLabel = roleLabel;
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly toast = inject(ToastService);

  protected readonly minLength = MIN_PASSWORD_LENGTH;
  protected readonly saving = signal(false);

  protected readonly savingProfile = signal(false);
  protected readonly savingEmail = signal(false);
  protected readonly sendingLink = signal(false);

  protected readonly profileForm = this.fb.group({
    avatarUrl: this.fb.control<string | null>(null),
    displayName: ['', [Validators.required, Validators.maxLength(80)]],
    title: ['', Validators.maxLength(80)],
    bio: ['', Validators.maxLength(600)],
    favoriteCuisine: ['', Validators.maxLength(80)],
    favoriteDish: ['', Validators.maxLength(80)],
    instagramUrl: ['', [Validators.maxLength(1024), Validators.pattern(/^\s*https?:\/\/\S+\s*$/i)]],
  });

  protected readonly emailForm = this.fb.group({
    newEmail: ['', [Validators.required, Validators.email]],
    currentPassword: ['', Validators.required],
  });

  protected readonly form = this.fb.group(
    {
      currentPassword: ['', Validators.required],
      newPassword: ['', [Validators.required, Validators.minLength(MIN_PASSWORD_LENGTH)]],
      confirmPassword: ['', Validators.required],
    },
    { validators: passwordsMatch },
  );

  constructor() {
    effect(() => {
      const user = this.auth.user();
      // Os dados chegam de novo da API ao abrir o site: não podem apagar o que a pessoa já digitou.
      if (!user || untracked(() => this.profileForm.dirty)) return;
      this.profileForm.reset({
        avatarUrl: user.avatarUrl,
        displayName: user.displayName,
        title: user.title ?? '',
        bio: user.bio ?? '',
        favoriteCuisine: user.favoriteCuisine ?? '',
        favoriteDish: user.favoriteDish ?? '',
        instagramUrl: user.instagramUrl ?? '',
      });
    });
  }

  protected invalid(name: keyof typeof this.profileForm.controls): boolean {
    const control = this.profileForm.controls[name];
    return control.touched && control.invalid;
  }

  protected saveProfile(): void {
    if (this.profileForm.controls.avatarUrl.hasError('uploading')) {
      this.toast.error('Aguarde o envio da foto terminar.');
      return;
    }
    if (this.profileForm.invalid) {
      this.profileForm.markAllAsTouched();
      return;
    }

    this.savingProfile.set(true);
    this.auth.updateProfile(this.toProfile()).subscribe({
      next: () => {
        this.savingProfile.set(false);
        this.profileForm.markAsPristine();
        this.toast.success('Perfil atualizado!');
      },
      error: (error: unknown) => {
        this.savingProfile.set(false);
        this.toast.error(problemMessage(error));
      },
    });
  }

  protected saveEmail(): void {
    if (this.emailForm.invalid) {
      this.emailForm.markAllAsTouched();
      return;
    }

    const { newEmail, currentPassword } = this.emailForm.getRawValue();
    this.savingEmail.set(true);
    this.auth.changeEmail(currentPassword, newEmail).subscribe({
      next: ({ user }) => {
        this.savingEmail.set(false);
        this.emailForm.reset();
        // Com o envio de e-mails ligado, a API só troca depois que a pessoa abre o link.
        this.toast.success(
          user.email === newEmail.trim().toLowerCase()
            ? `Pronto! Agora você entra com ${user.email}.`
            : `Enviamos um link para ${newEmail.trim()}. O e-mail muda quando você abrir.`,
        );
      },
      error: (error: unknown) => {
        this.savingEmail.set(false);
        this.toast.error(problemMessage(error));
      },
    });
  }

  protected resendConfirmation(): void {
    this.sendingLink.set(true);
    this.auth.resendConfirmation().subscribe({
      next: () => {
        this.sendingLink.set(false);
        this.toast.success('Link enviado! Confira também a caixa de spam.');
      },
      error: (error: unknown) => {
        this.sendingLink.set(false);
        this.toast.error(problemMessage(error));
      },
    });
  }

  private toProfile(): Profile {
    const v = this.profileForm.getRawValue();
    const orNull = (value: string) => value.trim() || null;
    return {
      avatarUrl: v.avatarUrl,
      displayName: v.displayName.trim(),
      title: orNull(v.title),
      bio: orNull(v.bio),
      favoriteCuisine: orNull(v.favoriteCuisine),
      favoriteDish: orNull(v.favoriteDish),
      instagramUrl: orNull(v.instagramUrl),
    };
  }

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const { currentPassword, newPassword } = this.form.getRawValue();
    this.saving.set(true);
    this.auth.changePassword(currentPassword, newPassword).subscribe({
      next: () => {
        this.saving.set(false);
        this.form.reset();
        this.toast.success('Senha alterada! Os outros aparelhos vão precisar entrar de novo.');
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.toast.error(problemMessage(error));
      },
    });
  }
}
