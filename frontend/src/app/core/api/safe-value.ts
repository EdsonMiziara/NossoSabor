import { Resource } from '@angular/core';

/**
 * Lê o valor de um recurso sem quebrar a tela quando a requisição falha.
 * A partir do Angular 20, `resource.value()` lança um erro se o recurso estiver em estado de erro.
 */
export function safeValue<T>(resource: Resource<T>): T | undefined {
  return resource.hasValue() ? resource.value() : undefined;
}
