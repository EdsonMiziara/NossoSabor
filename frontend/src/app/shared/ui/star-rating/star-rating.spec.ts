import { TestBed } from '@angular/core/testing';
import { StarRating } from './star-rating';

describe('StarRating', () => {
  async function render(value: number | null) {
    const fixture = TestBed.createComponent(StarRating);
    fixture.componentRef.setInput('value', value);
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  }

  it('mostra estrelas cheias, meia estrela e vazias', async () => {
    const element = await render(3.5);
    const icons = [...element.querySelectorAll('.icon')].map((i) => i.textContent?.trim());

    expect(icons).toEqual(['star', 'star', 'star', 'star_half', 'star']);
    expect(element.querySelectorAll('.is-empty').length).toBe(1);
  });

  it('descreve a nota para leitores de tela', async () => {
    const element = await render(4);
    expect(element.getAttribute('aria-label')).toBe('Nota 4 de 5');
  });

  it('indica quando não há avaliação', async () => {
    const element = await render(null);
    expect(element.getAttribute('aria-label')).toBe('Sem avaliação');
    expect(element.querySelectorAll('.is-empty').length).toBe(5);
  });
});
