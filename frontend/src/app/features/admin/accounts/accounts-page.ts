import { DatePipe } from '@angular/common';
import { httpResource } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Observable } from 'rxjs';
import { AccountsApi } from '../../../core/api/accounts-api';
import { problemMessage } from '../../../core/api/problem';
import { toParams } from '../../../core/api/restaurants-api';
import { safeValue } from '../../../core/api/safe-value';
import { Account, ASSIGNABLE_ROLES, PagedResult, roleLabel, UserRole } from '../../../core/models';
import { ToastService } from '../../../core/toast/toast-service';
import { EmptyState } from '../../../shared/ui/empty-state/empty-state';

const PAGE_SIZE = 20;

/** Só o superadmin abre esta página. */
@Component({
  selector: 'app-accounts-page',
  imports: [DatePipe, RouterLink, EmptyState],
  templateUrl: './accounts-page.html',
  styleUrl: './accounts-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AccountsPage {
  protected readonly safeValue = safeValue;
  protected readonly roleLabel = roleLabel;
  protected readonly roles = ASSIGNABLE_ROLES;

  private readonly api = inject(AccountsApi);
  private readonly toast = inject(ToastService);

  protected readonly search = signal('');
  protected readonly role = signal('');
  protected readonly page = signal(1);
  protected readonly savingId = signal<string | null>(null);

  protected readonly accounts = httpResource<PagedResult<Account>>(() => ({
    url: this.api.urls.list,
    params: toParams({
      search: this.search(),
      role: this.role(),
      page: this.page(),
      pageSize: PAGE_SIZE,
    }),
  }));

  protected readonly pageCount = computed(() =>
    Math.max(1, Math.ceil((safeValue(this.accounts)?.total ?? 0) / PAGE_SIZE)),
  );

  protected applySearch(event: Event, term: string): void {
    event.preventDefault();
    this.search.set(term.trim());
    this.page.set(1);
  }

  protected filterByRole(role: string): void {
    this.role.set(role);
    this.page.set(1);
  }

  protected changeRole(account: Account, select: HTMLSelectElement): void {
    const role = select.value as UserRole;
    // A lista só muda quando a API confirma.
    select.value = account.role;

    const warning =
      role === 'member'
        ? 'A pessoa perde o acesso ao painel na hora.'
        : account.emailConfirmed
          ? 'A permissão vale na hora.'
          : 'Esta pessoa ainda não confirmou o e-mail. Confira se a conta é mesmo dela.';
    const question = `Mudar ${account.displayName} (${account.email}) de ${roleLabel(account.role)} para ${roleLabel(role)}?`;
    if (!confirm(`${question}\n\n${warning}`)) return;

    this.save(
      account,
      this.api.changeRole(account.id, role),
      `${account.displayName} agora é ${roleLabel(role)}.`,
    );
  }

  protected toggleBlocked(account: Account): void {
    const blocked = !account.isBlocked;
    if (
      blocked &&
      !confirm(
        `Bloquear ${account.displayName} (${account.email})? A pessoa sai na hora e não consegue mais entrar. Dá para desbloquear depois.`,
      )
    )
      return;

    this.save(
      account,
      this.api.setBlocked(account.id, blocked),
      `${account.displayName} foi ${blocked ? 'bloqueado(a)' : 'desbloqueado(a)'}.`,
    );
  }

  private save(account: Account, request: Observable<Account>, message: string): void {
    this.savingId.set(account.id);
    request.subscribe({
      next: () => {
        this.savingId.set(null);
        this.toast.success(message);
        this.accounts.reload();
      },
      error: (error: unknown) => {
        this.savingId.set(null);
        this.toast.error(problemMessage(error));
      },
    });
  }
}
