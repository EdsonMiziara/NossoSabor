import { HttpErrorResponse } from '@angular/common/http';
import { problemMessage } from './problem';

describe('problemMessage', () => {
  it('usa o título do ProblemDetails', () => {
    const error = new HttpErrorResponse({
      status: 401,
      error: { title: 'E-mail ou senha inválidos.' },
    });
    expect(problemMessage(error)).toBe('E-mail ou senha inválidos.');
  });

  it('prioriza o primeiro erro de validação', () => {
    const error = new HttpErrorResponse({
      status: 400,
      error: {
        title: 'One or more validation errors occurred.',
        errors: { name: ['Nome é obrigatório.'] },
      },
    });
    expect(problemMessage(error)).toBe('Nome é obrigatório.');
  });

  it('trata falta de conexão e excesso de tentativas', () => {
    expect(problemMessage(new HttpErrorResponse({ status: 0 }))).toContain('conectar');
    expect(problemMessage(new HttpErrorResponse({ status: 429 }))).toContain('Muitas tentativas');
  });

  it('usa a mensagem padrão para erros desconhecidos', () => {
    expect(problemMessage(new Error('boom'), 'padrão')).toBe('padrão');
  });
});
