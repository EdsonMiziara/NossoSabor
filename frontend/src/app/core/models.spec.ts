import { ratingLevel } from './models';

describe('ratingLevel', () => {
  it.each([
    [5, 'Inesquecível'],
    [4.75, 'Muito bom'],
    [4, 'Muito bom'],
    [2.5, 'Regular'],
    [0.5, 'Não voltaríamos'],
  ])('a nota %s é "%s"', (rating, label) => expect(ratingLevel(rating).label).toBe(label));
});
