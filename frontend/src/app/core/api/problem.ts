import { HttpErrorResponse } from '@angular/common/http';

interface ProblemDetails {
  title?: string;
  status?: number;
  code?: string;
  errors?: Record<string, string[]>;
}

/** Extrai uma mensagem amigável de um erro HTTP no formato ProblemDetails (RFC 9457). */
export function problemMessage(
  error: unknown,
  fallback = 'Algo deu errado. Tente novamente.',
): string {
  if (!(error instanceof HttpErrorResponse)) return fallback;

  if (error.status === 0) return 'Não foi possível conectar ao servidor.';
  if (error.status === 429) return 'Muitas tentativas. Aguarde um pouco e tente de novo.';
  if (error.status === 403) return 'Sua conta não tem permissão para fazer isso.';

  const problem = error.error as ProblemDetails | null;
  const firstValidationError = problem?.errors && Object.values(problem.errors).flat()[0];

  return firstValidationError ?? problem?.title ?? fallback;
}
