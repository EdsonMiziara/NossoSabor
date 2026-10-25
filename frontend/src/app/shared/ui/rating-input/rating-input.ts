import {
  ChangeDetectionStrategy,
  Component,
  computed,
  forwardRef,
  input,
  signal,
} from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import { RatingPipe } from '../../pipes';

const MIN = 0.5;
const MAX = 5;
const STEP = 0.5;

/**
 * Campo de nota com meia estrela, compatível com Reactive Forms.
 * Mouse: metade esquerda da estrela = x,5. Teclado: setas ←/→, Home/End, Delete limpa.
 */
@Component({
  selector: 'app-rating-input',
  imports: [RatingPipe],
  templateUrl: './rating-input.html',
  styleUrl: './rating-input.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  providers: [
    { provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => RatingInput), multi: true },
  ],
})
export class RatingInput implements ControlValueAccessor {
  readonly label = input.required<string>();
  readonly clearable = input(false);

  protected readonly value = signal<number | null>(null);
  protected readonly hover = signal<number | null>(null);
  protected readonly disabled = signal(false);
  protected readonly shown = computed(() => this.hover() ?? this.value() ?? 0);
  protected readonly stars = [1, 2, 3, 4, 5];

  private onChange: (value: number | null) => void = () => {};
  protected onTouched: () => void = () => {};

  writeValue(value: number | null): void {
    this.value.set(value);
  }

  registerOnChange(fn: (value: number | null) => void): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }

  setDisabledState(disabled: boolean): void {
    this.disabled.set(disabled);
  }

  protected fillOf(star: number): 'full' | 'half' | 'empty' {
    const shown = this.shown();
    return shown >= star ? 'full' : shown >= star - STEP ? 'half' : 'empty';
  }

  protected valueAt(star: number, event: MouseEvent): number {
    const target = event.currentTarget as HTMLElement;
    const isLeftHalf = event.offsetX < target.clientWidth / 2;
    return isLeftHalf ? star - STEP : star;
  }

  protected select(value: number | null): void {
    if (this.disabled()) return;
    this.value.set(value);
    this.onChange(value);
    this.onTouched();
  }

  protected onKeydown(event: KeyboardEvent): void {
    const current = this.value() ?? 0;
    const next: Record<string, number | null> = {
      ArrowRight: Math.min(MAX, current + STEP),
      ArrowUp: Math.min(MAX, current + STEP),
      ArrowLeft: Math.max(MIN, current - STEP),
      ArrowDown: Math.max(MIN, current - STEP),
      Home: MIN,
      End: MAX,
      ...(this.clearable() ? { Delete: null, Backspace: null } : {}),
    };

    if (event.key in next) {
      event.preventDefault();
      this.select(next[event.key]);
    }
  }
}
